using System;
using System.Collections.Generic;
using Rocket.API;
using Rocket.Core;
using Rocket.Unturned.Player;
using RaidRepairCooldown.Models;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace RaidRepairCooldown.Services
{
    public sealed class RepairCooldownManager
    {
        public const string BypassPermission = "repaircooldown.bypass";
        public const string CheckPermission = "repaircooldown.check";

        private static readonly int InspectMask =
            RayMasks.BARRICADE_INTERACT | RayMasks.STRUCTURE_INTERACT | RayMasks.VEHICLE | RayMasks.TIRE;

        private readonly RaidRepairCooldownPlugin _plugin;
        private readonly Dictionary<CooldownKey, float> _cooldowns = new Dictionary<CooldownKey, float>();
        private readonly Dictionary<ulong, float> _lastMessageAt = new Dictionary<ulong, float>();
        private readonly List<CooldownKey> _expiredKeysScratch = new List<CooldownKey>();
        private readonly List<ulong> _expiredPlayersScratch = new List<ulong>();

        public RepairCooldownManager(RaidRepairCooldownPlugin plugin)
        {
            _plugin = plugin;
        }

        public float GetDurationSeconds(CooldownTargetType targetType)
        {
            var cfg = _plugin.Configuration.Instance;
            return targetType switch
            {
                CooldownTargetType.Structure => cfg.StructureSeconds,
                CooldownTargetType.Barricade => cfg.BarricadeSeconds,
                CooldownTargetType.Vehicle => cfg.VehicleSeconds,
                _ => 0f
            };
        }

        public void RecordDamage(
            CooldownTargetType targetType,
            uint instanceId,
            CSteamID instigatorSteamId,
            EDamageOrigin origin,
            ulong ownerId,
            ulong groupId)
        {
            if (instanceId == 0)
            {
                return;
            }

            float duration = GetDurationSeconds(targetType);
            if (duration <= 0f)
            {
                return;
            }

            var cfg = _plugin.Configuration.Instance;
            ulong instigatorId = instigatorSteamId.m_SteamID;

            if (cfg.CountPlayerDamageOnly)
            {
                if (IsNonPlayerOrigin(origin) || !IsValidIndividualSteamId(instigatorSteamId))
                {
                    return;
                }
            }

            if (cfg.IgnoreOwnerDamage && instigatorId != 0 && IsOwnerOrGroupMember(instigatorSteamId, ownerId, groupId))
            {
                return;
            }

            _cooldowns[new CooldownKey(targetType, instanceId)] = Time.realtimeSinceStartup + duration;
        }

        public bool ShouldBlockAction(
            CooldownTargetType targetType,
            uint instanceId,
            CSteamID actorSteamId,
            bool isSalvage)
        {
            if (instanceId == 0 || actorSteamId == CSteamID.Nil || actorSteamId.m_SteamID == 0)
            {
                return false;
            }

            if (GetDurationSeconds(targetType) <= 0f)
            {
                return false;
            }

            if (!TryGetRemainingSeconds(targetType, instanceId, out int remainingSeconds))
            {
                return false;
            }

            SteamPlayer client = PlayerTool.getSteamPlayer(actorSteamId);
            if (client != null && HasBypassPermission(client))
            {
                return false;
            }

            if (client != null)
            {
                SendThrottledCooldownMessage(client, targetType, remainingSeconds, isSalvage ? "salvage_blocked" : "repair_blocked");
            }

            return true;
        }

        public bool TryGetRemainingSeconds(CooldownTargetType targetType, uint instanceId, out int remainingSeconds)
        {
            remainingSeconds = 0;
            if (instanceId == 0)
            {
                return false;
            }

            var key = new CooldownKey(targetType, instanceId);
            if (!_cooldowns.TryGetValue(key, out float expiresAt))
            {
                return false;
            }

            float remaining = expiresAt - Time.realtimeSinceStartup;
            if (remaining <= 0f)
            {
                _cooldowns.Remove(key);
                return false;
            }

            remainingSeconds = Mathf.CeilToInt(remaining);
            return true;
        }

        public void RemoveCooldown(CooldownTargetType targetType, uint instanceId)
        {
            if (instanceId != 0)
            {
                _cooldowns.Remove(new CooldownKey(targetType, instanceId));
            }
        }

        public void RemovePlayerMessageCooldown(ulong steamId)
        {
            _lastMessageAt.Remove(steamId);
        }

        public void PruneExpired()
        {
            float now = Time.realtimeSinceStartup;

            _expiredKeysScratch.Clear();
            foreach (var pair in _cooldowns)
            {
                if (pair.Value <= now)
                {
                    _expiredKeysScratch.Add(pair.Key);
                }
            }
            for (int i = 0; i < _expiredKeysScratch.Count; i++)
            {
                _cooldowns.Remove(_expiredKeysScratch[i]);
            }
            _expiredKeysScratch.Clear();

            float messageTtl = Math.Max(10f, _plugin.Configuration.Instance.MessageCooldownSeconds * 2f);
            _expiredPlayersScratch.Clear();
            foreach (var pair in _lastMessageAt)
            {
                if (now - pair.Value >= messageTtl)
                {
                    _expiredPlayersScratch.Add(pair.Key);
                }
            }
            for (int i = 0; i < _expiredPlayersScratch.Count; i++)
            {
                _lastMessageAt.Remove(_expiredPlayersScratch[i]);
            }
            _expiredPlayersScratch.Clear();
        }

        public void Clear()
        {
            _cooldowns.Clear();
            _lastMessageAt.Clear();
            _expiredKeysScratch.Clear();
            _expiredPlayersScratch.Clear();
        }

        public bool TryResolveLookTarget(Player player, out CooldownTargetType targetType, out uint instanceId)
        {
            targetType = CooldownTargetType.Barricade;
            instanceId = 0;

            if (player == null || player.look == null || player.look.aim == null)
            {
                return false;
            }

            Ray ray = new Ray(player.look.aim.position, player.look.aim.forward);
            RaycastInfo hit = DamageTool.raycast(ray, 15f, InspectMask, player);

            if (hit.transform != null)
            {
                Transform barricadeRoot = DamageTool.getBarricadeRootTransform(hit.transform);
                BarricadeDrop barricade = BarricadeManager.FindBarricadeByRootTransform(barricadeRoot != null ? barricadeRoot : hit.transform);
                if (barricade != null)
                {
                    targetType = CooldownTargetType.Barricade;
                    instanceId = barricade.instanceID;
                    return instanceId != 0;
                }

                Transform structureRoot = DamageTool.getStructureRootTransform(hit.transform);
                StructureDrop structure = StructureManager.FindStructureByRootTransform(structureRoot != null ? structureRoot : hit.transform);
                if (structure != null)
                {
                    targetType = CooldownTargetType.Structure;
                    instanceId = structure.instanceID;
                    return instanceId != 0;
                }
            }

            InteractableVehicle vehicle = hit.vehicle ?? (hit.transform != null ? hit.transform.GetComponentInParent<InteractableVehicle>() : null);
            if (vehicle != null && !vehicle.isDead)
            {
                targetType = CooldownTargetType.Vehicle;
                instanceId = vehicle.instanceID;
                return instanceId != 0;
            }

            return false;
        }

        public void SendChat(SteamPlayer target, string message)
        {
            if (target == null || string.IsNullOrEmpty(message))
            {
                return;
            }

            string icon = _plugin.Configuration.Instance.ChatIcon?.Trim();
            bool hasCustomIcon = !string.IsNullOrEmpty(icon);
            ChatManager.serverSendMessage(
                message,
                Color.white,
                hasCustomIcon ? null : target,
                target,
                EChatMode.SAY,
                hasCustomIcon ? icon : null,
                useRichTextFormatting: true);
        }

        public string GetTargetLabel(CooldownTargetType targetType)
        {
            return targetType switch
            {
                CooldownTargetType.Structure => _plugin.Translate("target_structure"),
                CooldownTargetType.Barricade => _plugin.Translate("target_barricade"),
                CooldownTargetType.Vehicle => _plugin.Translate("target_vehicle"),
                _ => targetType.ToString().ToLowerInvariant()
            };
        }

        private void SendThrottledCooldownMessage(SteamPlayer client, CooldownTargetType targetType, int remainingSeconds, string translationKey)
        {
            float now = Time.realtimeSinceStartup;
            ulong steamId = client.playerID.steamID.m_SteamID;
            float throttle = Math.Max(0f, _plugin.Configuration.Instance.MessageCooldownSeconds);

            if (throttle > 0f && _lastMessageAt.TryGetValue(steamId, out float lastSent) && now - lastSent < throttle)
            {
                return;
            }

            _lastMessageAt[steamId] = now;
            string label = GetTargetLabel(targetType);
            SendChat(client, _plugin.Translate(translationKey, label, remainingSeconds));
        }

        private static bool HasBypassPermission(SteamPlayer client)
        {
            if (client.isAdmin)
            {
                return true;
            }

            UnturnedPlayer rocketPlayer = UnturnedPlayer.FromSteamPlayer(client);
            return rocketPlayer != null && rocketPlayer.HasPermission(BypassPermission);
        }

        private static bool IsOwnerOrGroupMember(CSteamID instigatorSteamId, ulong ownerId, ulong groupId)
        {
            ulong instigatorId = instigatorSteamId.m_SteamID;
            if (ownerId != 0 && instigatorId == ownerId)
            {
                return true;
            }

            if (groupId == 0)
            {
                return false;
            }

            SteamPlayer client = PlayerTool.getSteamPlayer(instigatorSteamId);
            return client != null &&
                client.player != null &&
                client.player.quests != null &&
                client.player.quests.groupID.m_SteamID == groupId;
        }

        private static bool IsValidIndividualSteamId(CSteamID steamId)
        {
            return steamId != CSteamID.Nil &&
                steamId.m_SteamID != 0 &&
                steamId.GetEAccountType() == EAccountType.k_EAccountTypeIndividual;
        }

        private static bool IsNonPlayerOrigin(EDamageOrigin origin)
        {
            switch (origin)
            {
                case EDamageOrigin.Mega_Zombie_Boulder:
                case EDamageOrigin.Horde_Beacon_Self_Destruct:
                case EDamageOrigin.Trap_Wear_And_Tear:
                case EDamageOrigin.Carepackage_Timeout:
                case EDamageOrigin.Plant_Harvested:
                case EDamageOrigin.Zombie_Swipe:
                case EDamageOrigin.Radioactive_Zombie_Explosion:
                case EDamageOrigin.Flamable_Zombie_Explosion:
                case EDamageOrigin.Zombie_Electric_Shock:
                case EDamageOrigin.Zombie_Stomp:
                case EDamageOrigin.Zombie_Fire_Breath:
                case EDamageOrigin.Animal_Attack:
                case EDamageOrigin.Kill_Volume:
                case EDamageOrigin.Vehicle_Collision_Self_Damage:
                case EDamageOrigin.Lightning:
                case EDamageOrigin.VehicleDecay:
                case EDamageOrigin.ExplosionSpawnerComponent:
                    return true;
                default:
                    return false;
            }
        }
    }
}

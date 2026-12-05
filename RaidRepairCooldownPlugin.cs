using System;
using System.Collections;
using RaidRepairCooldown.Models;
using RaidRepairCooldown.Services;
using Rocket.API.Collections;
using Rocket.Core.Plugins;
using Rocket.Unturned;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;

namespace RaidRepairCooldown
{
    public class RaidRepairCooldownPlugin : RocketPlugin<RaidRepairCooldownConfiguration>
    {
        public static RaidRepairCooldownPlugin Instance { get; private set; }

        public RepairCooldownManager Manager { get; private set; }

        private Coroutine _pruneCoroutine;

        protected override void Load()
        {
            Instance = this;
            Manager = new RepairCooldownManager(this);

            BarricadeManager.onDamageBarricadeRequested += OnDamageBarricadeRequested;
            StructureManager.onDamageStructureRequested += OnDamageStructureRequested;
            VehicleManager.onDamageVehicleRequested += OnDamageVehicleRequested;

            BarricadeManager.OnRepairRequested += OnBarricadeRepairRequested;
            StructureManager.OnRepairRequested += OnStructureRepairRequested;
            VehicleManager.onRepairVehicleRequested += OnVehicleRepairRequested;

            BarricadeDrop.OnSalvageRequested_Global += OnBarricadeSalvageRequested;
            StructureDrop.OnSalvageRequested_Global += OnStructureSalvageRequested;

            VehicleManager.OnPreDestroyVehicle += OnPreDestroyVehicle;
            U.Events.OnPlayerDisconnected += OnPlayerDisconnected;

            _pruneCoroutine = StartCoroutine(PruneExpiredLoop());

            if (Configuration.Instance.DebugMode)
            {
                Logger.Log($"RaidRepairCooldown v{Assembly.GetName().Version} loaded.", ConsoleColor.Green);
            }
        }

        protected override void Unload()
        {
            if (_pruneCoroutine != null)
            {
                StopCoroutine(_pruneCoroutine);
                _pruneCoroutine = null;
            }
            StopAllCoroutines();

            BarricadeManager.onDamageBarricadeRequested -= OnDamageBarricadeRequested;
            StructureManager.onDamageStructureRequested -= OnDamageStructureRequested;
            VehicleManager.onDamageVehicleRequested -= OnDamageVehicleRequested;

            BarricadeManager.OnRepairRequested -= OnBarricadeRepairRequested;
            StructureManager.OnRepairRequested -= OnStructureRepairRequested;
            VehicleManager.onRepairVehicleRequested -= OnVehicleRepairRequested;

            BarricadeDrop.OnSalvageRequested_Global -= OnBarricadeSalvageRequested;
            StructureDrop.OnSalvageRequested_Global -= OnStructureSalvageRequested;

            VehicleManager.OnPreDestroyVehicle -= OnPreDestroyVehicle;
            U.Events.OnPlayerDisconnected -= OnPlayerDisconnected;

            Manager?.Clear();
            Manager = null;
            Instance = null;

            if (Configuration.Instance.DebugMode)
            {
                Logger.Log("RaidRepairCooldown unloaded.", ConsoleColor.Yellow);
            }
        }

        public override TranslationList DefaultTranslations => new TranslationList
        {
            { "repair_blocked", "<color=#ef4444>[RaidRepairCooldown]</color> This <color=#fbbf24>{0}</color> took damage recently. Wait <color=#ffffff>{1}s</color> before repairing." },
            { "salvage_blocked", "<color=#ef4444>[RaidRepairCooldown]</color> This <color=#fbbf24>{0}</color> took damage recently. Wait <color=#ffffff>{1}s</color> before salvaging." },
            { "check_active", "<color=#f59e0b>[RaidRepairCooldown]</color> <color=#fbbf24>{0}</color> repair cooldown: <color=#ffffff>{1}s</color> remaining." },
            { "check_ready", "<color=#22c55e>[RaidRepairCooldown]</color> This <color=#fbbf24>{0}</color> has no active repair cooldown." },
            { "check_disabled", "<color=#94a3b8>[RaidRepairCooldown]</color> Repair cooldown is disabled for <color=#fbbf24>{0}</color>." },
            { "check_no_target", "<color=#94a3b8>[RaidRepairCooldown]</color> Look at a structure, barricade, or vehicle within 15m to check its cooldown." },
            { "target_structure", "structure" },
            { "target_barricade", "barricade" },
            { "target_vehicle", "vehicle" }
        };

        private void OnDamageBarricadeRequested(
            CSteamID instigatorSteamID,
            Transform barricadeTransform,
            ref ushort pendingTotalDamage,
            ref bool shouldAllow,
            EDamageOrigin damageOrigin)
        {
            if (!shouldAllow || pendingTotalDamage == 0 || barricadeTransform == null)
            {
                return;
            }

            Transform root = DamageTool.getBarricadeRootTransform(barricadeTransform);
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(root != null ? root : barricadeTransform);
            if (drop == null)
            {
                return;
            }

            BarricadeData data = drop.GetServersideData();
            if (data == null || data.barricade == null || data.barricade.isDead)
            {
                Manager.RemoveCooldown(CooldownTargetType.Barricade, drop.instanceID);
                return;
            }

            Manager.RecordDamage(CooldownTargetType.Barricade, drop.instanceID, instigatorSteamID, damageOrigin, data.owner, data.group);
        }

        private void OnDamageStructureRequested(
            CSteamID instigatorSteamID,
            Transform structureTransform,
            ref ushort pendingTotalDamage,
            ref bool shouldAllow,
            EDamageOrigin damageOrigin)
        {
            if (!shouldAllow || pendingTotalDamage == 0 || structureTransform == null)
            {
                return;
            }

            Transform root = DamageTool.getStructureRootTransform(structureTransform);
            StructureDrop drop = StructureManager.FindStructureByRootTransform(root != null ? root : structureTransform);
            if (drop == null)
            {
                return;
            }

            StructureData data = drop.GetServersideData();
            if (data == null || data.structure == null || data.structure.isDead)
            {
                Manager.RemoveCooldown(CooldownTargetType.Structure, drop.instanceID);
                return;
            }

            Manager.RecordDamage(CooldownTargetType.Structure, drop.instanceID, instigatorSteamID, damageOrigin, data.owner, data.group);
        }

        private void OnDamageVehicleRequested(
            CSteamID instigatorSteamID,
            InteractableVehicle vehicle,
            ref ushort pendingTotalDamage,
            ref bool canRepair,
            ref bool shouldAllow,
            EDamageOrigin damageOrigin)
        {
            if (!shouldAllow || pendingTotalDamage == 0 || vehicle == null || vehicle.isDead)
            {
                return;
            }

            Manager.RecordDamage(
                CooldownTargetType.Vehicle,
                vehicle.instanceID,
                instigatorSteamID,
                damageOrigin,
                vehicle.lockedOwner.m_SteamID,
                vehicle.lockedGroup.m_SteamID);
        }

        private void OnBarricadeRepairRequested(
            CSteamID instigatorSteamID,
            Transform barricadeTransform,
            ref float pendingTotalHealing,
            ref bool shouldAllow)
        {
            if (!shouldAllow || pendingTotalHealing <= 0f || barricadeTransform == null)
            {
                return;
            }

            Transform root = DamageTool.getBarricadeRootTransform(barricadeTransform);
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(root != null ? root : barricadeTransform);
            if (drop == null)
            {
                return;
            }

            if (Manager.ShouldBlockAction(CooldownTargetType.Barricade, drop.instanceID, instigatorSteamID, isSalvage: false))
            {
                shouldAllow = false;
            }
        }

        private void OnStructureRepairRequested(
            CSteamID instigatorSteamID,
            Transform structureTransform,
            ref float pendingTotalHealing,
            ref bool shouldAllow)
        {
            if (!shouldAllow || pendingTotalHealing <= 0f || structureTransform == null)
            {
                return;
            }

            Transform root = DamageTool.getStructureRootTransform(structureTransform);
            StructureDrop drop = StructureManager.FindStructureByRootTransform(root != null ? root : structureTransform);
            if (drop == null)
            {
                return;
            }

            if (Manager.ShouldBlockAction(CooldownTargetType.Structure, drop.instanceID, instigatorSteamID, isSalvage: false))
            {
                shouldAllow = false;
            }
        }

        private void OnVehicleRepairRequested(
            CSteamID instigatorSteamID,
            InteractableVehicle vehicle,
            ref ushort pendingTotalHealing,
            ref bool shouldAllow)
        {
            if (!shouldAllow || pendingTotalHealing == 0 || vehicle == null)
            {
                return;
            }

            if (Manager.ShouldBlockAction(CooldownTargetType.Vehicle, vehicle.instanceID, instigatorSteamID, isSalvage: false))
            {
                shouldAllow = false;
            }
        }

        private void OnBarricadeSalvageRequested(BarricadeDrop barricade, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            if (!shouldAllow || !Configuration.Instance.BlockSalvage || barricade == null || instigatorClient == null)
            {
                return;
            }

            if (Manager.ShouldBlockAction(CooldownTargetType.Barricade, barricade.instanceID, instigatorClient.playerID.steamID, isSalvage: true))
            {
                shouldAllow = false;
            }
        }

        private void OnStructureSalvageRequested(StructureDrop structure, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            if (!shouldAllow || !Configuration.Instance.BlockSalvage || structure == null || instigatorClient == null)
            {
                return;
            }

            if (Manager.ShouldBlockAction(CooldownTargetType.Structure, structure.instanceID, instigatorClient.playerID.steamID, isSalvage: true))
            {
                shouldAllow = false;
            }
        }

        private void OnPreDestroyVehicle(InteractableVehicle vehicle)
        {
            if (vehicle != null)
            {
                Manager?.RemoveCooldown(CooldownTargetType.Vehicle, vehicle.instanceID);
            }
        }

        private void OnPlayerDisconnected(UnturnedPlayer player)
        {
            if (player != null)
            {
                Manager?.RemovePlayerMessageCooldown(player.CSteamID.m_SteamID);
            }
        }

        private IEnumerator PruneExpiredLoop()
        {
            var wait = new WaitForSeconds(30f);
            while (true)
            {
                yield return wait;
                Manager?.PruneExpired();
            }
        }
    }
}

using System.Collections.Generic;
using RaidRepairCooldown.Models;
using RaidRepairCooldown.Services;
using Rocket.API;
using Rocket.Unturned.Player;

namespace RaidRepairCooldown.Commands
{
    public class RepairCooldownCommand : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "repaircd";
        public string Help => "Shows the remaining repair cooldown on the structure, barricade, or vehicle you are looking at.";
        public string Syntax => "/repaircd";
        public List<string> Aliases => new List<string>();
        public List<string> Permissions => new List<string> { RepairCooldownManager.CheckPermission };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            if (caller is not UnturnedPlayer player || player.Player == null)
            {
                return;
            }

            RaidRepairCooldownPlugin plugin = RaidRepairCooldownPlugin.Instance;
            if (plugin == null)
            {
                return;
            }

            RepairCooldownManager manager = plugin.Manager;
            if (!manager.TryResolveLookTarget(player.Player, out CooldownTargetType targetType, out uint instanceId))
            {
                manager.SendChat(player.SteamPlayer(), plugin.Translate("check_no_target"));
                return;
            }

            string label = manager.GetTargetLabel(targetType);
            if (manager.GetDurationSeconds(targetType) <= 0f)
            {
                manager.SendChat(player.SteamPlayer(), plugin.Translate("check_disabled", label));
                return;
            }

            if (manager.TryGetRemainingSeconds(targetType, instanceId, out int remainingSeconds))
            {
                manager.SendChat(player.SteamPlayer(), plugin.Translate("check_active", label, remainingSeconds));
            }
            else
            {
                manager.SendChat(player.SteamPlayer(), plugin.Translate("check_ready", label));
            }
        }
    }
}

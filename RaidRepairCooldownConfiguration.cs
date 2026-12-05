using Rocket.API;

namespace RaidRepairCooldown
{
    public class RaidRepairCooldownConfiguration : IRocketPluginConfiguration
    {
        public bool DebugMode { get; set; } = false;
        public float StructureSeconds { get; set; } = 30f;
        public float BarricadeSeconds { get; set; } = 30f;
        public float VehicleSeconds { get; set; } = 30f;
        public bool BlockSalvage { get; set; } = false;
        public bool CountPlayerDamageOnly { get; set; } = true;
        public bool IgnoreOwnerDamage { get; set; } = true;
        public float MessageCooldownSeconds { get; set; } = 1.5f;
        public string ChatIcon { get; set; } = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";

        public void LoadDefaults()
        {
            DebugMode = false;
            StructureSeconds = 30f;
            BarricadeSeconds = 30f;
            VehicleSeconds = 30f;
            BlockSalvage = false;
            CountPlayerDamageOnly = true;
            IgnoreOwnerDamage = true;
            MessageCooldownSeconds = 1.5f;
            ChatIcon = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";
        }
    }
}

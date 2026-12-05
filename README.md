# 🔧 RaidRepairCooldown

**Stop instant repairs during raids: damaged structures, barricades and vehicles stay locked for a while.**

![RocketMod](https://img.shields.io/badge/RocketMod-LDM-2563eb?style=for-the-badge) [![Release](https://img.shields.io/github/v/release/NasivaTR/RaidRepairCooldown?style=for-the-badge&color=16a34a)](https://github.com/NasivaTR/RaidRepairCooldown/releases/latest) [![License](https://img.shields.io/badge/License-MIT-64748b?style=for-the-badge)](https://github.com/NasivaTR/RaidRepairCooldown/blob/main/LICENSE)

[**⬇️ Download**](https://github.com/NasivaTR/RaidRepairCooldown/releases/latest) · [OpenMod version](https://github.com/NasivaTR/RaidRepairCooldown.OpenMod)

## ✨ Features

- Separate cooldowns for structures, barricades and vehicles.
- Optionally blocks salvaging during the cooldown.
- Ignores owner, group, zombie and environmental damage by default.
- `/repaircd` shows the time left on whatever you look at.

## ⚡ Setup

1. Download the zip from [Releases](https://github.com/NasivaTR/RaidRepairCooldown/releases/latest).
2. Copy `RaidRepairCooldown.dll` to `U3DS/Servers/<Server>/Rocket/Plugins/`.
3. Restart the server, edit the files in `Plugins/RaidRepairCooldown/`, then run `/rocket reload RaidRepairCooldown`.

## 🎮 Commands

| Command | Permission | What it does |
| --- | --- | --- |
| `/repaircd` | `repaircooldown.check` | Shows the remaining cooldown (15 m). |
| *(permission)* | `repaircooldown.bypass` | Repairs and salvages during a cooldown. |

Permission example:

```xml
<!-- Players -->
<Permission Cooldown="0">repaircooldown.check</Permission>
```

## ⚙️ Configuration

`RaidRepairCooldown.configuration.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<RaidRepairCooldownConfiguration>
  <!-- Print startup and diagnostic logs -->
  <DebugMode>false</DebugMode>
  <!-- 0 = off -->
  <StructureSeconds>30</StructureSeconds>
  <!-- 0 = off -->
  <BarricadeSeconds>30</BarricadeSeconds>
  <!-- 0 = off -->
  <VehicleSeconds>30</VehicleSeconds>
  <!-- Also block salvaging -->
  <BlockSalvage>false</BlockSalvage>
  <!-- Ignore zombies, decay and environment -->
  <CountPlayerDamageOnly>true</CountPlayerDamageOnly>
  <!-- Ignore owner and group hits -->
  <IgnoreOwnerDamage>true</IgnoreOwnerDamage>
  <!-- Seconds between warnings -->
  <MessageCooldownSeconds>1.5</MessageCooldownSeconds>
  <!-- Empty = Steam avatar -->
  <ChatIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png</ChatIcon>
</RaidRepairCooldownConfiguration>
```

## 💬 Translations

`RaidRepairCooldown.en.translation.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Translations>
  <Translation Id="repair_blocked" Value="&lt;color=#ef4444&gt;[RaidRepairCooldown]&lt;/color&gt; This &lt;color=#fbbf24&gt;{0}&lt;/color&gt; took damage recently. Wait &lt;color=#ffffff&gt;{1}s&lt;/color&gt; before repairing." />
  <Translation Id="salvage_blocked" Value="&lt;color=#ef4444&gt;[RaidRepairCooldown]&lt;/color&gt; This &lt;color=#fbbf24&gt;{0}&lt;/color&gt; took damage recently. Wait &lt;color=#ffffff&gt;{1}s&lt;/color&gt; before salvaging." />
  <Translation Id="check_active" Value="&lt;color=#f59e0b&gt;[RaidRepairCooldown]&lt;/color&gt; &lt;color=#fbbf24&gt;{0}&lt;/color&gt; repair cooldown: &lt;color=#ffffff&gt;{1}s&lt;/color&gt; remaining." />
  <Translation Id="check_ready" Value="&lt;color=#22c55e&gt;[RaidRepairCooldown]&lt;/color&gt; This &lt;color=#fbbf24&gt;{0}&lt;/color&gt; has no active repair cooldown." />
  <Translation Id="check_disabled" Value="&lt;color=#94a3b8&gt;[RaidRepairCooldown]&lt;/color&gt; Repair cooldown is disabled for &lt;color=#fbbf24&gt;{0}&lt;/color&gt;." />
  <Translation Id="check_no_target" Value="&lt;color=#94a3b8&gt;[RaidRepairCooldown]&lt;/color&gt; Look at a structure, barricade, or vehicle within 15m to check its cooldown." />
  <Translation Id="target_structure" Value="structure" />
  <Translation Id="target_barricade" Value="barricade" />
  <Translation Id="target_vehicle" Value="vehicle" />
</Translations>
```

## 📌 Good to Know

- A hit cancelled by another plugin *after* this one has seen it may still start a cooldown.

## 🤝 Support & Contact

Discord: `nasiva` · [Report an issue](https://github.com/NasivaTR/RaidRepairCooldown/issues)

MIT licensed, provided "as is" without warranty. Default chat icons are [Twemoji](https://github.com/twitter/twemoji) graphics, CC-BY 4.0.

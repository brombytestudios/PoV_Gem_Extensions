# PoV Gem Extensions

BepInEx and Jötunn plugin that extends the gem system of Path of Valheiman: gem levels beyond rank 5 and many additional auras, supports, triggers, curses, effects and ghost-weapon gems. It exists as two lines, one per Path of Valheiman version.

## Lines

- **2.x** (source in `src/`) for **Path of Valheiman 7**. Gems with a maximum rank of 5 (triggers, supports, auras) keep levelling from kills up to a configurable level (default 15) and also receive PoV's "+gem level" from the tree (up to +5). Added content includes the Uncut Aura Gem, auras, aura supports, curses, effect gems, triggers on PoV's energy system, and ghost gems (Einherjar Blades, Wraith Stars, Phantom Bows) built on PoV's ethereal projectile system. Cutting follows PoV's character-level ladder. Gems are registered through PoV's gem catalog. On PoV 6 this line disables itself.
- **1.6.x** (source in `linie-1.6/`) for **Path of Valheiman 6.0.16**. Adds gem levels above rank 5, limited by a capacity gem, a fixed Eitr reserve per aura, and a similar set of added gems. It is kept as a separate, frozen line.

Both lines use the same plugin GUID, so only one of them can be installed.

## Features (2.x)

- Kill XP levelling for rank-5 gems; XP curve and cost per level are configurable.
- Uncut Aura Gem: all auras are cut from it, with its own drop weight.
- Optional Uncut Aura Gem offer at Beyond's merchant when Beyond is present.
- Fixed Eitr reserve per aura, set per gem in the config.
- Spell gems that take from the weapon can count other weapon damage as the gem's damage type.
- Server-synced settings through Jötunn.

## Requirements

- Valheim with BepInEx and Jötunn.
- Path of Valheiman 7.0.1 (2.x) or 6.0.16 (1.6.x).
- Beyond by Brom8 is optional and only used for the merchant offer.

Unofficial add-on for Path of Valheiman by treextr, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.

## Installation

Put the DLL into `BepInEx/plugins/PoV_Gem_Extensions/` and install **the line that matches your Path of Valheiman version**.

Install on the server and on every player. Gameplay settings are admin-only and synced to players when they connect.

## Configuration

`BepInEx/config/senfdeckel.povgemlevels.cfg` (descriptions in the file are in German). Main settings of the 2.x line:

| Section | Setting | Default | Meaning |
|---|---|---|---|
| 0 - Unlock | Cut levels | true | Gems can be cut from the character level of their tier; off = all at once |
| 2 - Gem levels | Enabled | true | Rank-5 gems level further through kills |
| 2 - Gem levels | Max XP level | 15 | Highest level from kill XP (5 to 100) |
| 2 - Gem levels | Strength per level | 0.1 | Added share of the base value per level above 5 |
| 2 - Gem levels | Capacity cost per level | 0.13333 | Capacity cost increase per XP level above 5 |
| 2 - Gem levels | XP factor | 2 | XP per level = factor x PoV's character curve |
| 2 - Gem levels | Level-up messages | true | Message when a gem levels up (local only) |
| 5 - Uncut Aura Gem | Auras only from Uncut Aura Gem | true | All auras are cut from the Uncut Aura Gem |
| 5 - Uncut Aura Gem | Drop weight | 130 | Weight in PoV's gem currency pool |
| 9 - Spell gems | Other weapon damage counts | true | Other weapon damage counts as the gem's damage type |

There are further sections for Eitr reserve per aura and the ghost gems.

## Building

C# 5, compiled with `csc` from .NET Framework 4 via `Build-PoVGemLevels.ps1` (one script in the main folder for 2.x, one in `linie-1.6/` for 1.6.x). The scripts expect a local Valheim dedicated server with BepInEx, Jötunn and Path of Valheiman next to the Tools folder; adjust the paths to build elsewhere. Tests are in `test/` and `linie-1.6/test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or redistribute it.

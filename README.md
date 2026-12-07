![PoV Gem Extensions](https://cdn.hexium.gg/upload/3518/images/527c3aed353690ad412666bf.png)

# PoV Gem Extensions (PoV 7 temporary)

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

> **Temporary package for Path of Valheiman 7 (beta).** PoV 7 is not on Hexium yet, so this package lists no PoV dependency: install **Path of Valheiman 7.3.0** yourself. This package exists until PoV 7 is released. For PoV 6.0.16 use [PoV Gem Extensions](https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Gem_Extensions) instead; never install both.

> **Updating to PoV 7.3.0:** put version 2.3.6 of this mod on the server and on every player **before** the first start with PoV 7.3.0. **Never run PoV 7.3.0 with a version of this mod older than 2.3.5** (on Hexium: 2.3.3 or older). Those versions create none of the 15 trigger gems under PoV 7.3.0, and PoV then discards these gems from the skill board when a character loads. Back up your world and characters first.

Unofficial add-on for **Path of Valheiman 7.3.0**: many additional gems for PoV's skill board, registered through PoV's own gem catalog.

## Features

- **One Uncut Gem:** a single "Uncut Gem" (ranks 1 to 5) replaces PoV's uncut Effect, Support and Trigger gems and our Uncut Aura Gem. It cuts every gem those could cut. It drops with the combined weight of the old kinds, multiplied by a factor for the larger gem pool (all cuttable gems divided by the number without the 37 gems of 2.3; ×1.149 in our PoV 7.3.0 setup, where the log counts 286 cuttable gems, and ×1.147 with PoV 7.2.1; configurable). Old uncut gems turn into Uncut Gems with the same rank when they enter an inventory (login, chest, pick-up).
- **Cut window** in the style of PoV 7.0.3: type tabs above the grid (Suitable, Attack, Spell, Aura, Minion, Curse, Trigger, Support, All), each with its number of gems; filter chips on the left for element, weapon and kind (Area, Projectile, Melee, Movement) that can be combined, with a hit counter and "Clear filters"; search; 7 × 4 tiles per page with paging instead of scrolling. Every gem is in exactly one type tab. "Suitable" lists supports for the skills on your board, spells for your hotbar weapons and triggers. The search also finds type and weapon words. Cutting and raising stay PoV's own logic. While you type in the search field, game keys do nothing. On PoV 7.3.0, spells cast by hand that do not work with any weapon carry the "Scepters" chip as well as "Staves", because PoV 7.3.0 casts them with a staff or a scepter.
- **Gem levels:** gems with a maximum rank of 5 (auras, supports, triggers) keep levelling from kills up to level 15 (configurable) and also receive PoV's "+gem level" from the tree, like PoV's skill gems.
- **Auras:** cut from the Uncut Gem. Each active aura holds a fixed Eitr reserve. Every linked support raises it by PoV's own rule: on PoV 7.3.0 by PoV's share of the fixed value (20% per support by default, so an aura with 50 Eitr holds 60 with one support and 70 with two), on PoV 7.2.1 by 5 Eitr. The extra Eitr of our own supports (see the table below) is added on top.
- **Skill gems (new in 2.2 and 2.3):** 46 gems in PoV 7's own roles: 10 weapon techniques (clubs, fists, bows, spears, swords, knives, axes, sledges), 18 spells (among them two brands, three cries, four golems, Ember Wights, Gleipnir Snare and Nithing Pole), 6 curses (four of them marks, one mark per player and target), 4 auras (Rime Mantle and three Skalds, for the bearer only), 4 supports and 4 triggers (among them the Runestone). The 37 gems of 2.3 form four tiers; the server can switch each tier off.
- **Supports, triggers (on PoV's energy system), curses and effect gems.** Narrow Focus, Keen Facet, Frost and Storm Infusion and Afterburn also fit PoV 7's spells and techniques where PoV allows it, also when cast by hand; Hair Trigger and Twin Echo only fit our effect gems. The tooltip lists all supports that fit a gem ("Compatible supports"); on the gem card of PoV 7.3.0 this line appears under "Tags" while you hold Alt.
- **Current values in the tooltip:** a socketed, active aura or effect shows the value it gives right now, with supports and tree nodes, e.g. "10% (now 13.2%)" and a line saying where the difference comes from.
- **PoV 7.3.0's gem card:** PoV 7.3.0 shows gems on a new card. The mod adds its lines there: the current values, the gold line with level and XP, and for auras with a fixed reserve the "Eitr reserve" in Eitr instead of PoV's percentage (in the skill board: what the aura reserves right now). With Alt held, "Damage types" also says as which type the rest of the weapon damage counts. Title and description use the gem's level. PoV 7.2.1 has no gem card; there the lines stay in the old tooltip.
- **One payment per attack:** PoV charges stamina and Eitr again for every extra projectile of a volley (staves, bows, crossbows, throwing weapons). This mod charges once per attack; ammunition per projectile stays as in PoV. Configurable.
- **Magic_Supremacy weapons** (optional, by Dreanegade): its 16 magic weapons grant skill gems, 6 of them PoV spells and 10 own gems. PoV's rules apply: one staff spell at a time; the weapon must be in the top row of your inventory, and its granted gem must sit in the skill board (not only in storage).
- **Ghost-weapon gems:** Einherjar Blades, Wraith Stars and Phantom Bows, built on PoV's ethereal projectiles; Fenrir's Pup calls a wolf.
- **Spell gems with any weapon:** when PoV triggers a spell gem for you (for example with the meta gem "with any weapon"), it keeps the matching damage types of the weapon, and the rest of the weapon damage counts as the gem's type. This works with all staves and weapons; casting by hand still needs a weapon with the spell's damage types.
- With SeneaL UI the cut window uses SeneaL's look and tooltips; without it, PoV's own look. SeneaL is optional. Settings are server-synced through Jötunn.

## Screenshots

Both screenshots were taken before 2.3.1 and still show the category list and the element bar; since 2.3.1 the window has type tabs and filter chips instead.

The cut window with SeneaL UI:

![Cut window with SeneaL UI](https://cdn.hexium.gg/upload/3518/images/9423de70fc7be4d902838812.jpg)

The same window with PoV's own look (without SeneaL UI):

![Cut window with PoV's own look](https://cdn.hexium.gg/upload/3518/images/3f4fd6f8f9de45dd698844c7.jpg)

## All gems

131 own gems as of version 2.3.6 (the list has not changed since 2.3.3); six Magic_Supremacy weapons also grant PoV spells. All own gems except the weapon gems are cut from the Uncut Gem. The numbers are base values; most grow with rank and gem level.

### Auras (37)

For the bearer and allies nearby unless noted. Each active aura reserves a fixed amount of Eitr (configurable); linked supports raise it (see Features).

| Aura | Effect | Eitr |
|---|---|---|
| Second Wind | +10% maximum stamina | 25 |
| Oaken Heart | +8% maximum health | 25 |
| Iron Bulwark | +20% armour | 25 |
| Prism Ward | +10% elemental resistance | 25 |
| Mist Step | +12% evasion rating | 25 |
| Wellspring | +10% maximum Eitr | 25 |
| Hawk's Eye | +3% critical strike chance, +15% critical damage | 50 |
| Broad Shoulders | +60 carry weight | 25 |
| Swift Steel | +8% attack and cast speed | 50 |
| Groundbreaker | +20% increased area of slams | 50 |
| Threefold Gift | +8 Strength, Dexterity and Intelligence | 25 |
| Forge Breath | +15% increased fire damage | 50 |
| Rime Breath | +15% increased frost damage | 50 |
| Thunderhead | +15% increased lightning damage | 50 |
| Spirit Song | +15% increased spirit damage | 50 |
| Serpent's Tooth | +15% increased poison damage | 50 |
| Hammerfall | +15% increased blunt damage | 50 |
| Keen Edge | +15% increased slash damage | 50 |
| Spearpoint | +15% increased pierce damage | 50 |
| Skjaldborg | +15% increased block power | 25 |
| Berserker's Howl | +10% increased rage effect | 50 |
| Slow Rot | +8% damage over time multiplier | 50 |
| Onrush | +15% increased onslaught power | 50 |
| Living Pyre | Enemies nearby take fire damage per second: 30% of your maximum health plus 30% of your maximum energy shield, +2% per 10 Intelligence; can crit. You burn for 10% of your maximum health per second (never below 1 health). | 50 |
| Tailwind | +8% movement speed, +15% projectile speed | 25 |
| Blood Feast | Leech 1.5% of damage as health | 50 |
| Bramble Ward | Reflect 20% of damage taken to the attacker | 25 |
| Dread Presence | Enemies nearby take 8% more physical damage | 50 |
| Fimbulwinter | Enemies nearby: 10% less movement and attack speed (bosses half) | 50 |
| Thunder Circle | Every 2 s lightning strikes a random enemy nearby for 20% of your weapon's base damage | 50 |
| Hearthfire Cloak | No cold or freezing from the weather | 25 |
| Mead Hall Spirit | +50% Rested duration | 25 |
| Calm Waters | Burning, poison, frost and shock end 20% sooner | 25 |
| Rime Mantle | Bearer only. While you stand still, you take 12% less fire and physical damage from hits. While you move, you leave cold ground behind for 2 s that chills and slows enemies. | 25 |
| Thunder Skald | Bearer only. Your hits that deal lightning damage deal 6% of their damage as extra lightning damage. When you kill a shocked enemy, lightning strikes up to 4 enemies within 10 m of you over 3 s, each for 40% of your weapon's base damage. | 25 |
| Rime Skald | Bearer only. Your hits that deal frost damage deal 6% of their damage as extra frost damage. A chilled or frozen enemy you kill shatters: 8% of its maximum health as frost damage to enemies within 4 m, at most a quarter of their own maximum health (bosses take half). | 25 |
| Ember Skald | Bearer only. Your hits that deal fire damage deal 6% of their damage as extra fire damage. When you kill an enemy with more damage than it had health left, enemies within 5 m of it burn for 4 s, each second for 25% of that overkill (counted up to the enemy's maximum health; fire, poison and spirit damage of the killing hit do not count). | 25 |

### Supports (19)

| Support | Fits | Effect |
|---|---|---|
| Kindled Will | buff auras and all own auras | 25% increased aura effect; reserves 10 more Eitr |
| Far Reach | buff auras and all own auras except Rime Mantle | 50% increased radius; reserves 5 more Eitr |
| Lingering Echo | buff auras | Buffs last 6 s after leaving the area; 15% less aura effect |
| Battle Hymn | buff auras | Also +8% movement speed; reserves 5 more Eitr; supports only one aura |
| Quiet Mind | any aura | Reserves 10% less Eitr (at most 40%, never below half); does not stack |
| Tempered Facet | any aura | Once this support is at its maximum level, the aura can grow 5 levels beyond its maximum |
| Hair Trigger | effects | Connected triggers rest 25% shorter; the effect costs 50% more Eitr |
| Twin Echo | damage effects | Strikes again 0.5 s later with 40% of its damage; triggers rest 30% longer |
| Narrow Focus | area effects | 25% more damage, 30% smaller area |
| Keen Facet | damage effects | Can crit with your crit chance +5%; 10% less damage |
| Frost Infusion | damage effects | All damage as frost |
| Storm Infusion | damage effects | All damage as lightning |
| Afterburn | area effects | Leaves burning ground for 3 s (10% of the hit's damage per second as fire); 15% less hit damage. Einherjar Blades and Mjölnir burn the ground under the enemy they hit |
| Thousand Edges | Wraith Stars, Einherjar Blades | +2 stars (more from rank 3 and 5) or +1 blade (2 from rank 5); 15% less damage each |
| Phantom Host | Phantom Bows | +1 bow (2 from rank 5) and +1 arrow per volley (at most 3); 20% less damage per arrow |
| Splintering Blow | melee hits (not area skills, minions or constructs) | Hits also strike other enemies within 2.5 m of the target for 60% of the hit; the main hit deals 10% less damage |
| Twin Ravens | projectiles (not Fylgja Blade, Rime Edge, Surtr's Strike) | When a projectile hits an enemy for the first time, it splits into 2 ethereal projectiles that fly on at 25 degrees to either side and deal 25% less damage; the split costs nothing |
| Thread-Cutter | damaging hits | Kills enemies that fall to 10% of their maximum health or below (7% for enemies with modifiers, never bosses); 20% more damage against enemies below 35% health |
| Starkad's Fury | melee techniques (not area skills) | Each hit strikes again by itself 2 times, 0.15 s apart, each for 40% of the hit; 10% faster attacks |

### Triggers (15)

Triggers use PoV's energy system: at 100 energy a trigger casts the next spell beside it, in turn.

| Trigger | Energy | Where / limit |
|---|---|---|
| On Kill | 20 per kill | at the corpse |
| When Struck | 25 per enemy hit on you that is not blocked | at most every 2 s |
| On Dodge | 100 per dodge roll that avoids a hit | aimed at the attacker, at most every 1 s |
| Last Stand | 100 when your health falls below 35% | then rests 30 s, shorter with rank and level |
| On Stagger | 100 per blow that staggers an enemy | at that enemy, at most every 1 s |
| On Killing a Poisoned Enemy | 35 per kill of a poisoned enemy | at the corpse |
| On Killing a Chilled Enemy | 35 per kill of a chilled enemy | at the corpse |
| On Killing a Shocked Enemy | 35 per kill of a shocked enemy | at the corpse |
| On Spell Cast | 25 per spell cast by hand with a staff (not by meta gems) | where you aim, at most every 1.5 s |
| On Sneak Attack | 100 per sneak attack on an unaware enemy | at that enemy, at most every 1 s |
| Battle Rhythm | 10 every 0.6 s in combat without an action of your own | |
| Ragnar's Destiny | 25 per hit against a boss or an enemy with more maximum health than you | at that enemy, at most every 0.5 s |
| Death-Song | 50 per minion of yours that dies (not minions you send away) | at the corpse, at most every 0.5 s |
| Seiðr Chant | 20 every 0.5 s while you hold a channelled attack or spell | where you aim, at most every 1 s |
| Runestone | Your first hit on an enemy raises a runestone beside it for 12 s (one at a time); every 1.2 s the stone casts the next spell | from the stone at the nearest enemy within 15 m of it; those spells deal 30% less damage |

### Curses (9)

Curses last 6 s; bosses get half the effect. The four marks are curses too: one mark of yours per enemy, a new mark replaces the old.

| Curse | Effect |
|---|---|
| Death Mark | The target takes 8% more damage from all sources |
| Thirsting Wound | Every hit against the target heals the attacker for 2% of the damage dealt |
| Hel's Grasp | The target heals and regenerates 50% less |
| Doom | The target stores 25% of all damage it takes. When the curse ends or the target dies, the stored damage hits it and enemies within 4 m as spirit damage |
| Damnation | The target takes 10% more fire and spirit damage. If it dies cursed, its soul burns: 1.5 times the curse value of its maximum health as spirit damage to enemies within 5 m, at most a quarter of their own maximum health |
| Loki's Mark | The target takes 30% more damage from critical hits. If it dies marked, you get 10 Eitr back and your next hit within 4 s is critical (1.5 times its damage) |
| Ullr's Mark | The target takes 20% more damage from projectiles. Each projectile hit on it sends 2 ethereal splinters to other enemies within 8 m, each for 25% of that hit |
| Skadi's Mark | Cold and frost build up 40% faster on the target. If it dies marked, it bursts: 10% of its maximum health as frost damage to enemies within 4 m, at most a quarter of their own maximum health |
| Thor's Mark | Shock builds up 40% faster on the target. If it dies marked, lightning leaps to up to 3 enemies within 8 m, each for 8% of its maximum health as lightning damage, at most a quarter of their own maximum health |

### Effect gems (31)

Spells for triggers. Damage is a share of your weapon's base damage. Golems: one of each kind and at most two at once; a golem stays until its gem stops working on your board, and a golem that dies can be called again after 20 s.

| Gem | Effect |
|---|---|
| Skyfall Hammer | 50%, half blunt and half lightning, to enemies within 3 m; staggers (not bosses) |
| Bog Breath | Poisons the struck or nearest enemy for 60% as poison damage over time |
| Fenrir's Pup | A wolf fights for 20 s; each bite deals 50%, raised by minion damage. One at a time, rests 10 s |
| War Cry | For 6 s enemies within 8 m take 10% more damage, you and allies deal 5% increased damage. Rests 12 s |
| Rune Ward | Absorbs damage equal to 15% of your maximum health for 6 s. Rests 10 s |
| Blood Draught | Heals you for 20% of the triggering hit's damage |
| Eitr Siphon | Restores 8 Eitr |
| Swift Fury | 15% increased attack and movement speed for 4 s. Rests 8 s |
| Ymir's Rift | The ground splits for 6 m: 60% as blunt damage; staggers (not bosses) |
| Hail of Shafts | 6 copies of the triggering shot rain down, each with 25% of its damage; no ammunition used |
| Einherjar Blades | 2 spectral blades circle you for 12 s, 20% per hit with the weapon's damage types; more per trigger, up to 10 |
| Wraith Stars | 3 ethereal stars at the nearest enemies within 15 m, 25% each with the weapon's damage types |
| Phantom Bows | A phantom bow for 6 s, one ethereal arrow per second for 30%; more per trigger, up to 5 |
| Odin's Wrath | 3 lightning bolts onto different enemies within 6 m of the target, each for 40% as lightning damage |
| Black Hole | A black hole at the target for 3 s: every 0.5 s it drags enemies within 5 m towards its centre and hits them for 8% as spirit damage. One at a time |
| Freya's Touch | Heals you and allies within 8 m for 12% of their maximum health over 4 s and washes burning, poison and frost off you |
| Astrid's Lead | You surge 5 m forward; then you and allies within 10 m have 20% increased movement speed for 5 s. Rests 8 s |
| Thrudheim Brand | Brands the target or the nearest enemy within 6 m for 6 s: every 1 s lightning leaps from the bearer to up to 3 enemies within 6 m, the bearer included, each for 35% as lightning damage. At most 2 at once |
| Niflheim Brand | Brands the target or the nearest enemy within 6 m for 8 s: every second it gains a stack, up to 8; each stack deals 4% per second as frost damage over time. If the bearer dies, the brand leaps with its stacks to the nearest enemy within 8 m. At most 2 at once |
| Valkyrie's Cry | You and allies within 10 m heal 8% of maximum health over 4 s, 1.5% more for each enemy within the radius (up to 5), and have 30% increased endurance for 6 s. Rests 12 s |
| Forefathers' Cry | For 6 s your melee hits also strike 2 more enemies near the target for 50% of the hit, and you have 20% increased armour. Each enemy within 10 m when you cry adds 1 s, up to 10 s. Rests 12 s |
| Jötunn's Bellow | Enemies within 8 m stagger (not bosses). Your next 3 slams within 30 s cause an aftershock for 60% of the slam. Rests 12 s |
| Draugr's Kiss | A slow bolt flies up to 25 m; the first enemy it touches takes 20% per second as poison and spirit damage over 4 s, and you heal for 30% of that damage |
| Sword-Age | Swords fall in 5 waves along a 10 m line in front of you, 0.25 s apart; each wave hits enemies within 2.2 m for 45% as slash and pierce damage, each further wave 15% less |
| Berg-Golem | A small stone golem follows you and fights for you: 150% of your maximum health, blows for 60% as blunt damage, raised by minion damage. While it lives, you and the golem regenerate 0.5% of maximum health per second |
| Muspel-Golem | A golem of glowing slag: 150% of your maximum health, blows for 60% as fire damage, raised by minion damage. While it lives, you deal 10% more damage |
| Hrim-Golem | A golem of rime-covered rock: 150% of your maximum health, blows for 60% as frost damage, raised by minion damage. While it lives, you have 15% more critical strike chance |
| Elding-Golem | A golem of storm-charged stone: 150% of your maximum health, blows for 60% as lightning damage, raised by minion damage. While it lives, you have 8% more attack and cast speed |
| Ember Wights | 2 burning wights fly at your enemies for 6 s; each bite deals 15% as fire and spirit damage, raised by minion damage. At most 10 at once |
| Gleipnir Snare | A snare waits at the target for up to 20 s. When an enemy comes within 1.5 m it snaps shut: it holds the enemy for 3 s (bosses are only slowed) and deals 100% as pierce damage that causes bleeding. At most 3 snares |
| Nithing Pole | A pole at the target point for 10 s: enemies within 12 m are provoked and attack it. It withstands damage equal to 50% of your maximum health. One at a time |

### Techniques (10)

Weapon attacks. A technique sits on the weapon's attack or alternative attack; "Weapon damage" is the share of the weapon's damage that attack deals.

| Technique | Weapon, attack | Weapon damage | Effect |
|---|---|---|---|
| Mjölnir | Clubs, alternative attack | 110% | Calls lightning onto the enemy it hits: 40% of the blow's damage as lightning damage, raised once more by your damage bonuses. The lightning leaps on to up to 2 more enemies within 6 m |
| Björn's Ironfist | Fists, alternative attack | 160% | A slow, crushing blow. Enemies other than bosses stagger and are thrown back; an enemy that is already staggering takes 50% more damage from it |
| Thunder Shaft | Bows, attack | 90% | The bow attack stays as it is. When a shot hits an enemy, lightning leaps to up to 3 other enemies within 6 m, each for 50% of the shot as lightning damage |
| Hraesvelg's Arrow | Bows, alternative attack | 80% | Looses an arrow at once, without drawing. Where it lands it bursts into 6 ethereal arrows that fly outward in a circle, each for 40% of the shot |
| Gungnir's Flight | Spears, alternative attack | 100% | Throws an ethereal copy of the spear; the spear stays in your hand. Where the copy strikes, lightning hits up to 4 enemies within 8 m, each for 60% of the spear's base damage as lightning damage |
| Fylgja Blade | Swords, alternative attack | 70% | Throws an ethereal copy of the sword 14 m ahead; the sword stays in your hand. The copy hits every enemy in its path, slows down, then returns to you and hits them once more |
| Rime Edge | Swords and knives, attack | 100% | The attacks stay as they are. Each blow that hits also sends 3 ice splinters onward; they pierce and hit other enemies within 12 m for 35% of the blow as frost damage |
| Surtr's Strike | One-handed swords, axes and clubs, attack | 100% | The attacks stay as they are. Each blow that hits also hurls 3 balls of magma that land within 5 m around the target; each one burns enemies within 1.5 m for 30% of the blow as fire damage |
| Hrimthurs Maul | Clubs, attack | 100% | The attacks stay as they are, but 40% of their physical damage is dealt as frost damage instead, which builds up chill. The last blow of a combo makes an enemy that is already frozen shatter for 80% of the blow as extra frost damage |
| Jökull's Fall | Sledges and two-handed clubs, alternative attack | 100% | A heavy slam in up to 3 stages. It hits everything within 3 m and deals the weapon's damage as frost. Press again within 1 s to strike again: each further stage reaches 1 m wider and deals 20% less of the weapon's damage |

### Magic_Supremacy weapons (optional)

Only with Magic_Supremacy by Dreanegade. The weapon grants the gem while it is in the top row of your inventory; the gem works once it sits in the skill board, one staff spell at a time. The own gems cost Eitr of the weapon.

| Weapon | Gem | Effect |
|---|---|---|
| Mushroom Branch | Spore Cap | A spore cap for 8 s: enemies within 4 m are 30% slower and take 15% more poison damage |
| Totemaku | Rite Totem | A totem for 12 s: every 2 s 60% of the weapon's blunt damage to enemies within 5 m; allies beside it take 10% less damage |
| Totemic Boomerang | Spirit Boomerang | Slash and spirit damage as a spell; its spirit flies back and strikes every enemy on the way |
| Graveblight | Grave Rot | Poison blast; enemies that die within 6 s burst into a poison cloud |
| Incinerator | Ember Torrent | Fire torrent that also burns every enemy on the way (20% increased burning buildup) |
| Orbit of Embers | Ember Halo | Slash and fire ring, plus 2 embers that circle you for 8 s |
| Candle of Vital Light | Mending Glow | For 6 s you and allies within 5 m regain 2% of maximum health per second |
| Luminaris | Judging Light | Spirit sphere that hits every enemy on its line; staggers undead |
| Springbloom Parasol | Petal Shelter | For 10 s you and allies within 6 m take 10% less damage and move 10% faster |
| Blood Requiem | Crimson Spiral | The weapon's damage as a spell; 5% returns to you as health |
| Frostspike, Crystaldraw | Rime Volley | PoV spell |
| Prime Monolith | Fracture | PoV spell |
| Thundersurge | Thunder Scatter | PoV spell |
| Tempest Eye | Thunderfall | PoV spell |
| Sanguine Concord | Blood Ward | PoV spell |

### Changes to PoV's own gems

- PoV's auras, supports and triggers (maximum rank 5) keep levelling from kills up to level 15.
- PoV's uncut Effect, Support and Trigger gems become the one Uncut Gem.
- The Uncut Gem drops more often, in proportion to the gems added in version 2.3 (configurable).
- PoV's auras reserve a fixed amount of Eitr instead of a share (configurable per aura). On PoV 7.3.0, PoV's raise per linked support is applied to that fixed amount. Murder (PoV 7.3.0's merged raven gem) has no fixed amount and keeps PoV's share, as Thought and Memory did before.

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Gem_Extensions_PoV_7_temporary/`.

**Install on the server and on every player.** Gameplay settings come from the server when players connect.

## Configuration

`BepInEx/config/senfdeckel.povgemlevels.cfg` (the descriptions in the file are in German for now). Main settings:

| Section | Setting | Default | Meaning |
|---|---|---|---|
| 0 - Unlock | Cut levels | true | Gems can be cut from the character level of their tier |
| 2 - Gem levels | Max XP level | 15 | Highest level from kill XP |
| 2 - Gem levels | XP factor | 2 | XP per level = factor × PoV's character curve |
| 9 - Spell gems | Other weapon damage counts | true | Other weapon damage counts as the gem's damage type |
| 10 - Uncut Gem | One Uncut Gem | true | One Uncut Gem instead of four kinds; false = four kinds as in 2.0.6 (converted gems stay Uncut Gems) |
| 10 - Cut window | Compact cut window | true | The new cut window; false = PoV's window (local, per player) |
| 11 - Projectiles | Extra projectiles cost resources | false | true = PoV's behaviour (stamina and Eitr for every extra projectile) |
| 12 - Skill-Gems 2.3 | Tier A gems, Tier B gems, Tier C gems, Tier D gems | true | One switch per tier of the 2.3 gems; false = the tier's gems cannot be cut and have no effect |
| 12 - Skill-Gems 2.3 | Uncut Gem factor | 0 | Factor on the Uncut Gem's drop weight; 0 = automatic (see Features), a value above 0 replaces it |

## Compatibility

- Built for Path of Valheiman **7.3.0 (beta)**; requires Jötunn. On PoV 6 it switches itself off; use PoV Gem Extensions 1.6.x there.
- **PoV 7.3.0 needs version 2.3.5 or newer of this mod; on Hexium that is 2.3.6.** PoV 7.3.0 changed how a gem's tags are stored. Versions older than 2.3.5 do not find them there: none of the 15 trigger gems is created, and PoV discards trigger gems from the skill board when a character loads (probably from bags and chests too). Splintering Blow, Twin Ravens, Thread-Cutter and Starkad's Fury then fit no gem, and "spell gems with any weapon" is off. An offline test shows the failure with 2.3.4 and passes with 2.3.5 and 2.3.6. Since 2.3.5 the log has a self-check line at start (in German, "Selbstpruefung: Trigger 15/15, ..."), or an error line if gems are missing.
- PoV 7.2.1: the same file is built to run there too and passes the same offline tests against 7.2.1. Version 2.3.6 itself was not run in game on PoV 7.2.1. On PoV 7.2.1 the aura reserve keeps the old rule (5 Eitr per support) and there is no gem card.
- PoV 7.4.0: not supported by this version. Our offline tests against PoV 7.4.0 find changed internals in four test programs (21 of 26 pass); not run in game. Do not use 2.3.6 with PoV 7.4.
- Other PoV 7 versions: there is no version lock. The same file passes our offline tests against PoV 7.1.2 and 7.0.2, but the automated in-game runs used PoV 7.2.1 (versions 2.2.x to 2.3.3) and PoV 7.3.0 (version 2.3.6) only. If PoV's internals do not match, the affected part stays off and the log names it. Where PoV's creature API is missing (older PoV 7 versions), PoV scales golems, Ember Wights and Fenrir's Pup like tamed creatures.
- Version 2.1.3 ran on our server from 2026-12-05 to 2026-12-07 (PoV 7.0.2). There the Uncut Gem, gem levels and the cut window in its old layout passed our playtests. The current-value tooltips, "Compatible supports", one payment per attack and the Magic_Supremacy staves were checked offline or with automated client runs (staves: all 16 weapons, single player), not yet in multiplayer.
- Version 2.3.3 ran on our server on 2026-12-07 (PoV 7.2.1), until the change to PoV 7.3.0. Automated client runs in single player on PoV 7.2.1 (local world): each of the 37 gems of 2.3 has one short case. The first run (2.3.0) ended with 273 checks passed and 4 failed, the second (2.3.1, with the new cut window) with 307 and 5, the last (2.3.3, the 24 cases touched by the fixes) with 195 and 0. The nine gems of 2.2 were checked the same way with 2.2.4 and 2.2.5.
- **Version 2.3.6 runs on our server in regular play since 2026-12-07 (PoV 7.3.0).** What was checked before that, all on 2026-12-07:
  - Offline tests against PoV 7.3.0, 7.2.1, 7.1.2 and 7.0.2: 25 of 26 test programs pass on each; the 26th (an older Eitr reserve test) crashes, as it did before this version. The new reserve rule and the gem card lines have their own test program, which passes.
  - Test server alone on PoV 7.3.0: the log shows the self-check with all 15 trigger gems.
  - One automated client run in single player on PoV 7.3.0 (local world), 12 short cases: 158 checks passed, 2 failed. Passed, among others: Death-Song, Seiðr Chant and Runestone through their real trigger path, Splintering Blow, Thread-Cutter, Twin Ravens, both cut window cases, and the aura reserve with and without Far Reach together with our lines on PoV's gem card. One failed check was the test tool itself (it expected PoV 7.2.1); the other is the Starkad's Fury issue below.
  - Visual check by the server operator on a test server (PoV 7.3.0): the list had the cut window, the gem card of an own gem (level line, "Eitr reserve", the line under "Tags" with Alt), the "Scepters" chip and whether trigger gems were still in place. The operator reported no findings. The client log of that session shows the cut window opened and none of the font warnings that 2.3.4 removes.
  - Not checked under PoV 7.3.0: the other gems of 2.2 and 2.3 one by one (only the cases above ran there), the multiplayer paths of the new gems, and balance; Battle Hymn's one-aura rule only offline.
- **Updating from 2.0.6 or older converts old uncut gems in inventories and chests.** Back up your world and characters first.
- **Do not remove the mod once its gems exist in your world.** Valheim deletes items it does not know.

## Known issues

- **Starkad's Fury after Cyclone:** once you have used PoV's Cyclone, Starkad's Fury no longer repeats hits later in the same session. Seen in automated runs with Björn's Ironfist on PoV 7.2.1 and 7.3.0; in a run on PoV 7.2.1 without Cyclone before it, the repeats worked. In the failed check the blow carried Cyclone's area and channelled tags and did not count as a melee hit. Read from the code, not confirmed in game: Splintering Blow and Forefathers' Cry would be affected the same way. Not new in 2.3.6; the code of Starkad's Fury is unchanged since 2.3.3. No gems or items are lost.
- **PoV's first gem lesson** (new characters) does not run with this mod. "One Uncut Gem" turns the two uncut gems that PoV hands out for the lesson into Uncut Gems at once, so the guided steps do not start. Nothing is lost: an Uncut Gem cuts every gem the two could cut. This is read from the code; nobody has watched it in game with a new character yet.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Source in this repository

- `src`: the 2.3 line (2.3.6) that this page describes, built for Path of Valheiman 7.3.0.
- `linie-1.6`: the 1.6 line for Path of Valheiman 6.0.16, published on Hexium as [PoV Gem Extensions](https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Gem_Extensions).

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Gem_Extensions_PoV_7_temporary

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.

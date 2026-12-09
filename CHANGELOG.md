# Changelog

From 2.4.5 on, this package carries the PoV 7 line (2.x). Up to 2.3.6 that line was published as "PoV Gem Extensions PoV 7 temporary"; the entries from 2.3.6 down come from there. The PoV 6 line ended with 1.6.3.

## 2.4.5 (2026-12-09)
- For Path of Valheiman 7.5.1. **Never run PoV 7.5.1 with an older version of this mod** (on Hexium: 2.3.6 or older; see 2.4.4).
- First PoV 7 version in this package; it replaces "PoV Gem Extensions PoV 7 temporary". Same plugin, same settings file: remove the old package first and never install both.
- Thunder Shaft on PoV 7.5: under PoV 7.5 the arrow's hit no longer reached the place where the mod attaches the lightning, so no lightning leapt. Now the mod also watches the arrow's own hit: when an arrow of a Thunder Shaft attack hits a living enemy, the lightning leaps, at most once per shot and enemy and up to 6 s after the shot. The old path stays; both share that limit, so there is never a double lightning. Checked offline only; whether the lightning leaps in game has not been confirmed yet.
- On the new path the lightning is computed from the arrow's damage before PoV's scaling (on the old path from the finished hit), so it can be stronger or weaker than on PoV 7.4. Not measured.
- On the old path too, Thunder Shaft now leaps at most once per shot and enemy (before: once per arrow and enemy, 0.1 s apart), like PoV's volley rule. Hraesvelg's Arrow, Gungnir's Flight and plain bow shots are not affected.
- New log line at start: "Thunder Shaft 2.4.5: Umgehung fuer PoV 7.5 an (Projectile.OnHit-Postfix)".

## 2.4.4 (2026-12-08)
- Not published on its own; included in 2.4.5.
- Runs on Path of Valheiman 7.5.0. PoV 7.5.0 changed how gems fire projectiles; with 2.4.3 and older, Hail of Shafts, Wraith Stars, Phantom Bows, Hraesvelg's Arrow and Twin Ravens did not work there. If the mod cannot find that PoV method, the log now has an error line at start ("PFLICHTZIEL FEHLT: ...").
- One hit per volley: on PoV 7.5, projectiles of the same gem fired in the same frame are one volley and hit a target only once. This now applies to those five gems too, as in PoV; there is no exception for our gems. Against a single enemy they can deal less.
- Own auras on PoV 7.5: PoV 7.5 added a tenth aura kind (Hird's Bulwark) and moved its "in the air" mark. The mod now reads that mark from PoV; with the old fixed value our aura rings counted as in the air while you stood and never while you jumped.
- A boss's first-kill loot stays as PoV makes it. PoV 7.5 gives every uncut gem of these tables once (two per boss); merging them into one "Uncut Gem" line would have turned two gems into one. The old kinds drop there as in PoV and turn into Uncut Gems when you pick them up. Other loot tables are merged as before.

## 2.4.3 (2026-12-08)
- Not published on its own; included in 2.4.5.
- Black Hole: light bending, the image bends around the black core. New local config setting "Black Hole: Lichtbeugung" (section "13 - Black Hole", default on); it takes effect after the next game start and switches itself off if the graphics card cannot run the shader.

## 2.4.2 (2026-12-08)
- Not published on its own; included in 2.4.5.
- The cost reduction of a support (PoV's Thrifty Facet) grows with the level up to 97.5% at most, its value at level 30. Up to level 30 nothing changes; a spell never becomes free.
- Magic_Supremacy staves with rolled affixes: the rule "the old first socket goes to PoV's new gem" now applies to them too (2.4.0 and 2.4.1 put their gem in the tray). The socket is passed on only if PoV knows the new gem and the weapon lies in the top row of the inventory. Otherwise PoV's gem goes to the tray, and an old place marker on the weapon is cleared, so that PoV does not later put the gem next to a trigger.
- If one of the PoV methods this mod needs is missing, the log has an error line at start ("PFLICHTZIEL FEHLT: ...").

## 2.4.1 (2026-12-08)
- Not published on its own; included in 2.4.5.
- Black Hole has a new look: a black core with a bright rim, a disc around it, streaks running inwards, a ring in time with the pulses, a mark on the ground that shows the radius, and a collapse at the end; with its own sounds. The old effects borrowed from PoV are gone. **Damage, radius, duration, cost and pull are unchanged**, and so is the gem's text. Every player nearby sees the same hole. If the caster casts it again or dies, the hole collapses at once. Server and players need the same version.

## 2.4.0 (2026-12-08)
- Not published on its own; included in 2.4.5.
- Runs on Path of Valheiman 7.4.0.
- Magic_Supremacy staves: PoV now gives the 16 weapons their gems itself, one for the attack and one for the alternative attack. Our ten staff spells (Spore Cap, Rite Totem, Spirit Boomerang, Grave Rot, Ember Torrent, Ember Halo, Mending Glow, Judging Light, Petal Shelter, Crimson Spiral) and the six links to PoV spells are gone, without compensation. Staff gems never held XP or levels.
- At the first login the old staff gems leave the board; they were never items, nothing drops. If one sat in the first socket of a row with only supports beside it, PoV's new attack gem takes that socket. With a trigger in the row, PoV's gem waits in the tray and you rebuild the row yourself. The gem for the alternative attack always waits in the tray. The hotbar link of the old staff gem is gone.
- Gem levels above 20: bonuses from the tree and gear now come on top without a cap, as for PoV's gems since PoV 7.4. Kill XP still ends at level 15 (20 with Tempered Facet). The balance above level 20 is not tested.
- Answering Heat is a PoV skill gem with 15 levels since PoV 7.4 and no longer levels through this mod (PoV's change). The levels it gained from kills beyond rank 5 are lost.

## 2.3.6 (2026-12-07)
- For Path of Valheiman 7.3.0. **If you use PoV 7.3.0, you need this version: never run PoV 7.3.0 with 2.3.3 or older** (see 2.3.5). The same file is built for PoV 7.2.1 too; there 2.3.6 was only checked offline.
- Aura reserve on PoV 7.3.0: every linked support raises the fixed Eitr reserve by PoV's share (20% by default) instead of 5 Eitr. An aura with 50 Eitr holds 60 with one support and 70 with two. The extra Eitr of Far Reach, Battle Hymn and Kindled Will is added as before. On PoV 7.2.1 nothing changes.
- PoV 7.3.0 shows gems on a new card. The mod adds its lines there: current values "(now X)", the gold line with level and XP, and "Eitr reserve" in Eitr for auras with a fixed reserve. With Alt held: "Compatible supports (n)" under "Tags", and as which type the rest of the weapon damage counts behind "Damage types". On the card, "Compatible supports" only shows with Alt.
- Fixed: for an aura, support or trigger above level 5, title and description in the tooltip showed the values of level 5; only the level line was right. Also fixed for the old tooltip on PoV 7.2.1.
- Cut window on PoV 7.3.0: spells cast by hand that do not work with any weapon carry the "Scepters" chip as well as "Staves".

## 2.3.5 (2026-12-07)
- Not published on its own; included in 2.3.6.
- Runs on Path of Valheiman 7.3.0. PoV 7.3.0 stores a gem's tags in a different way. With 2.3.4 and older, none of the 15 trigger gems was created there (PoV then discards them from the skill board), Splintering Blow, Twin Ravens, Thread-Cutter and Starkad's Fury fitted no gem, and "spell gems with any weapon" was off.
- At start the log has a self-check line (in German): "Selbstpruefung: Trigger 15/15, ...". If the trigger gems cannot be created, an error line starting with "TRIGGER-GEMS FEHLEN" names what is missing in PoV.

## 2.3.4 (2026-12-07)
- Not published on its own; included in 2.3.6.
- Cut window with SeneaL UI: no more font warnings in the log. Before, every redraw of the window (opening it, a tab, a chip, each typed letter) wrote 35 Unity warnings ("The character used for Ellipsis is not available in font asset ..."). Texts that do not fit are cut off as before.

## 2.3.3 (2026-12-06)
- Gems that look for enemies near a point or near a struck target (Splintering Blow, Ullr's Mark, Thunder Shaft and others) also reach enemies you can see yourself and, next to a struck target, enemies whose bodies touch it. Before, a neighbour without a clear line of sight from the search point was skipped.
- Starkad's Fury: the blow of a supported melee technique now repeats even when PoV does not count it as a melee hit. One set of repeats per attack and target.

## 2.3.2 (2026-12-06)
- Swift Steel (aura) grants attack and cast speed; before, attack speed only.
- Battle Hymn supports only one aura: linked to several auras, it gives its movement speed through one of them only. Before, every supported aura carried the bonus.

## 2.3.1 (2026-12-06)
- Cut window: type tabs above the grid (Suitable, Attack, Spell, Aura, Minion, Curse, Trigger, Support, All), each with its number of gems, replace the category list. Every gem is in exactly one type tab.
- Cut window: filter chips for element, weapon and kind (Area, Projectile, Melee, Movement) replace the element bar. Chips combine, each one narrows the list; a counter shows the hits and "Clear filters" resets them.
- The search also finds type and weapon words, and "frost" for cold gems.
- After the first automated run: gems that hit neighbours also search from an eye point above the ground (Forefathers' Cry and Splintering Blow could miss small enemies on uneven ground). Starkad's Fury is also found on the gem of the hit, not only on the gem of the technique.

## 2.3.0 (2026-12-06)
- 37 new skill gems in four tiers, each with a server-synced switch (`12 - Skill-Gems 2.3`):
  - Tier A (17): Thrudheim Brand, Niflheim Brand; the marks Loki's Mark, Ullr's Mark, Skadi's Mark and Thor's Mark (curses, one mark per player and target); Valkyrie's Cry, Forefathers' Cry, Jötunn's Bellow; Draugr's Kiss; Sword-Age; the aura Rime Mantle; the supports Splintering Blow, Twin Ravens and Thread-Cutter; the triggers Death-Song and Seiðr Chant.
  - Tier B (8): the auras Thunder Skald, Rime Skald and Ember Skald; Berg-Golem, Muspel-Golem, Hrim-Golem, Elding-Golem; Ember Wights.
  - Tier C (9): the weapon techniques Thunder Shaft, Hraesvelg's Arrow, Gungnir's Flight, Fylgja Blade, Rime Edge, Surtr's Strike, Hrimthurs Maul and Jökull's Fall; the support Starkad's Fury.
  - Tier D (3): Gleipnir Snare, Nithing Pole, Runestone.
- The Uncut Gem drops more often, in proportion to the larger gem pool. New config `Uncut Gem factor` (0 = automatic).
- Blood Draught and Freya's Touch count the healing effect once, at whoever receives the healing.
- Fenrir's Pup is no longer scaled like a tamed creature (needs PoV's creature API, PoV 7.2).
- Björn's Ironfist counts as a melee skill, so melee supports fit it. Mjölnir's tooltip now says that its lightning is raised once more by your damage bonuses.

## 2.2.5 (2026-12-06)
- Astrid's Lead pushes the full distance; before, the character's knockback reduction shortened it.
- Doom and Damnation search from the feet of the cursed enemy, so their radius is right around large enemies.

## 2.2.4 (2026-12-06)
- With Afterburn, Mjölnir's club blow counts for the burning ground as well as its lightning.

## 2.2.3 (2026-12-06)
- Afterburn works on Einherjar Blades and Mjölnir: burning ground at the impact, the damage of several hits is collected, at most one patch every 3 s.

## 2.2.2 (2026-12-06)
- Einherjar Blades and Mjölnir carry the Area tag, so their search radius and leap range keep growing with area bonuses on PoV 7.2.

## 2.2.1 (2026-12-06)
- Runs on PoV 7.2.1 as well as 7.0.2 and 7.1.2 (on PoV 7.2, 2.2.0 lost Living Pyre). With PoV 7.2's supports that borrow weapon damage, a spell gem converts the rest of the weapon damage only once.

## 2.2.0 (2026-12-05)
- Nine new skill gems: the attacks Mjölnir (clubs) and Björn's Ironfist (fists); the spells Odin's Wrath, Black Hole, Freya's Touch and Astrid's Lead (movement); the trigger Ragnar's Destiny; the curses Doom and Damnation.
- Runs on PoV 7.1.2 as well as 7.0.2.

## 2.1.3 (2026-12-05)
- Magic_Supremacy's 16 magic weapons grant skill gems: 6 use PoV spells, 10 use own gems. Crystaldraw fires a drawn volley; Prime Monolith and Thundersurge fire single shots.
- Fixed in 2.1.1–2.1.3 after testing: the single shots of Prime Monolith and Thundersurge now trigger in game.

## 2.0.12 (2026-12-05)
- One stamina and Eitr payment per attack instead of one per extra projectile. New config `11 - Projectiles / Extra projectiles cost resources` (default false).

## 2.0.11 (2026-12-05)
- Our tooltip line is now called "Compatible supports (n)", so it no longer looks like PoV's own "Supported by" line.

## 2.0.10 (2026-12-05)
- Tooltips of socketed, active auras and effects show the value they give right now ("10% (now 13.2%)") and where the difference comes from.

## 2.0.9 (2026-12-05)
- While the search field of the cut window has focus, game keys do nothing (for example "I" no longer closes the inventory through AdventureBackpacks). Esc and Enter work as in PoV's search field.
- With SeneaL UI: SeneaL's item tooltip on tiles and raise buttons, tiles drawn as SeneaL slots.

## 2.0.8 (2026-12-05)
- The cut window stays above the Clans chat panel.
- Swift Steel and Swift Fury now grow with the gem's rank (Swift Fury's effect, Swift Steel's tooltip).
- With SeneaL UI the cut window uses SeneaL's theme; without it, PoV's wood look.

## 2.0.7 (2026-12-05)
- One "Uncut Gem" replaces the four uncut gem kinds, with the same total drop weight. Old uncut gems are converted with their rank when they enter an inventory.
- New cut window like PoV 7.0.3: categories, search, element bar, 7 × 4 tiles with paging.
- Our effect supports fit PoV 7's new skill gems where PoV allows it and work on hand-cast spells and techniques. New tooltip line listing all supports that fit a gem.
- Beyond's merchant no longer gets our own Uncut Aura Gem offer; the uncut gem it sells turns into an Uncut Gem.

## 2.0.6 (2026-12-04)
- First release on Hexium (PoV 7 line).
- Triggered spell gems keep the matching damage types of the weapon; the rest of the weapon damage counts as the gem's type, for all staves and other weapons.
- Gem levels from kill XP up to 15 plus PoV's "+gem level" from the tree; cutting follows PoV's character-level ladder.

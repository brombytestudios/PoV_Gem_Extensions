// PoV Gem Extensions 1.6.0, Stufe 2 (Auftrag des Hauptchats 03.12.2026): neue Flueche (Raven's Mark, Thirsting Wound,
// Hel's Grasp), Effekte (Skyfall Hammer, Bog Breath, Fenrir's Pup, Raven's Cry, Rune Ward, Blood Draught, Eitr Siphon,
// Swift Fury) und zwei Aura-Supports (Quiet Mind, Tempered Facet).
// Flueche laufen ganz ueber PoVs Fluch-Pfad (GemRuntime.Run -> Curses.Cast, Fluchlimit, Circle of Malice); hier steht nur
// ihre Wirkung beim Besitzer des Ziels. Effekte laufen ueber einen Prefix auf GemRuntime.Run und bauen auf PoVs eigene
// Bausteine (WeaponBase, Heart, EnemiesNear, GemHits.Deal, WaveFx, GemAuras.Buff/Received, AppliedWard), damit Supports,
// Baum und Rang wie bei PoVs Effekten wirken. PoV 6.0.16 nur per Reflection, mit Mono.Cecil geprueft.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten

        enum EffectKind { Skyfall, BogBreath, Pup, RavensCry, RuneWard, BloodDraught, EitrSiphon, SwiftFury, Rift, Hail, Blades, Stars, Bows, OdinsWrath, BlackHole, FreyasTouch, AstridsLead,
                          ThrudBrand, NiflBrand, ValkyrieCry, ForefathersCry, JotunnBellow, DraugrKiss, SwordAge, // 2.3.0 Stufe A (Gems23.cs); // Rift, Hail: Stufe 4; Blades, Stars, Bows: Stufe 5
                          // >>> 2.3 Stufe B: EffectKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                          GolemBerg, GolemMuspel, GolemHrim, GolemElding, EmberWights, // 2.3.0 Stufe B (Gems23B.cs)
                          // <<< 2.3 Stufe B
                          // >>> 2.3 Stufe C: EffectKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                          // <<< 2.3 Stufe C
                          // >>> 2.3 Stufe D: EffectKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                          Gleipnir, NithingPole, // Gems23D.cs
                          // <<< 2.3 Stufe D
        }

        sealed class EffectSpec
        {
            public readonly string Id, Name, Glyph, Text, Flavor;
            public readonly EffectKind Kind;
            public readonly long Tags; // 2.0.0: PoV 7 hat Tags ueber 32 Bit (Movement)
            public readonly int Needs, Any;
            public readonly List<string> Params = new List<string>();
            public readonly List<float> Values = new List<float>();
            public readonly List<bool> Pcts = new List<bool>();
            public EffectSpec(string id, string name, EffectKind kind, long tags, int needs, int any, string glyph, string text, string flavor)
            {
                Id = id; Name = name; Kind = kind; Tags = tags; Needs = needs; Any = any; Glyph = glyph; Text = text; Flavor = flavor;
            }
            public EffectSpec N(string param, float value, bool pct) { Params.Add(param); Values.Add(value); Pcts.Add(pct); return this; }
            public readonly List<string> Grows = new List<string>(); // 2.0.8: Werte, die trotz PoVs rankFree-Namen wachsen
            public EffectSpec G(string param) { Grows.Add(param); return this; }
        }

        sealed class CurseSpec
        {
            public readonly string Id, Name, Glyph, Text, Flavor, Param;
            public readonly float Value;
            public CurseSpec(string id, string name, string glyph, string text, string param, float value, string flavor)
            {
                Id = id; Name = name; Glyph = glyph; Text = text; Param = param; Value = value; Flavor = flavor;
            }
            // 2.3.0: weitere Werte fuer den Text der Marken (wachsen mit dem Rang, ausser der Name steht in rankFree)
            public readonly List<string> Extras = new List<string>();
            public readonly List<float> ExtraValues = new List<float>();
            public readonly List<bool> ExtraPcts = new List<bool>();
            public CurseSpec X(string param, float value, bool pct) { Extras.Add(param); ExtraValues.Add(value); ExtraPcts.Add(pct); return this; }
        }

        // Tags (PoV): Damage 1, Area 4, Duration 32, Ailment 64, Minion 128, Knockback 256, Lightning 1024, Poison 16384,
        // Heal 65536, Periodic 262144. Ctx: Target 1, Position 2, Weapon 4. Werte an PoVs Effekte angeglichen (Fire Burst 50 %,
        // Victor's Blood 8 %, Night Brood mit eigener Ruhezeit); Rang 5 = +40 %, Gem-Level darueber wie bei allen Gems.
        static readonly EffectSpec[] Effects =
        {
            // 2.0.4 (Entscheidung des Nutzers 04.12.2026): Skyfall Hammer und Bog Breath heben sich von PoVs Comet und Mire Bloom
            // ab. Skyfall: Hammerschlag, halb Wucht, halb Blitz, Gegner ausser Bossen taumeln (Tag Physical 8192 dazu).
            // Bog Breath: Gift auf ein Ziel statt Giftwolke (Tags Duration 32 und Periodic 262144 weg, Area bleibt fuer den Suchradius).
            new EffectSpec("senf-skyfall", "Skyfall Hammer", EffectKind.Skyfall, 1 | 4 | 64 | 256 | 1024 | 8192, 0, 3, "v2:shock",
                           "A hammer of thunder falls on the target: {share} of the weapon's base damage, half as blunt and half as lightning " +
                           "damage, to enemies within {radius} m. Enemies hit stagger; bosses do not.",
                           "The sky remembers every oath.")
                .N("share", 0.5f, true).N("radius", 3f, false).N("push", 4f, false),
            new EffectSpec("senf-bog-breath", "Bog Breath", EffectKind.BogBreath, 1 | 4 | 64 | 16384, 0, 3, "v2:poison",
                           "Poisons the struck enemy, or the nearest enemy within {radius} m of the target point: {share} of the weapon's base " +
                           "damage as poison damage, which works over time like any poison.",
                           "The swamp breathes on one throat at a time.")
                .N("share", 0.6f, true).N("radius", 2f, false),
            new EffectSpec("senf-fenrir-pup", "Fenrir's Pup", EffectKind.Pup, 128 | 32, 0, 0, "v2:minions",
                           "Summons a wolf that fights for {duration} s, with {health} of a wolf's health; each bite deals {bite} of the weapon's " +
                           "base damage, raised by your minion damage. Only one pup at a time; it rests {cooldown} s between summons.",
                           "Small teeth, large ancestry.")
                .N("health", 1f, true).N("bite", 0.5f, true).N("duration", 20f, false).N("limit", 1f, false).N("cooldown", 10f, false),
            // 2.0.4: Anzeigename "War Cry" statt "Raven's Cry" (PoV 7 hat viele Raben-Namen; Entscheidung des Nutzers 04.12.2026).
            // Die Id bleibt, Gems auf Boards und Items bleiben gueltig.
            new EffectSpec("senf-ravens-cry", WarCryName, EffectKind.RavensCry, 4 | 32, 0, 0, "v2:armour-break",
                           "A war cry: for {duration} s, enemies within {radius} m of you take {more} more damage, and you and allies within " +
                           "{radius} m deal {ally} increased damage. Rests {cooldown} s between cries.",
                           "One shout, and the whole battle listens.")
                .N("more", 0.1f, true).N("ally", 0.05f, true).N("radius", 8f, false).N("duration", 6f, false).N("cooldown", 12f, false),
            new EffectSpec("senf-rune-ward", "Rune Ward", EffectKind.RuneWard, 32 | 65536, 0, 0, "v2:energy-shield",
                           "A rune ward absorbs damage equal to {ward} of your maximum health for {duration} s. Rests {cooldown} s between wards.",
                           "Carved in haste, held in faith.")
                .N("ward", 0.15f, true).N("duration", 6f, false).N("cooldown", 10f, false),
            new EffectSpec("senf-blood-draught", "Blood Draught", EffectKind.BloodDraught, 65536, 1 | 4, 0, "v2:life-leech",
                           "Heals you for {heal} of the triggering hit's damage. Healing is raised by the healing effect of whoever receives it.", "Every wound pours a cup.")
                .N("heal", 0.2f, true),
            new EffectSpec("senf-eitr-siphon", "Eitr Siphon", EffectKind.EitrSiphon, 65536, 0, 0, "v2:mana",
                           "Restores {eitr} eitr.", "The rune drinks, and so do you.")
                .N("eitr", 8f, false),
            new EffectSpec("senf-swift-fury", "Swift Fury", EffectKind.SwiftFury, 32 | TagMovement, 0, 0, "v2:movement",
                           "For {duration} s, you gain {speed} increased attack and movement speed. Rests {cooldown} s in between.",
                           "Faster than doubt.")
                .N("speed", 0.15f, true).N("duration", 4f, false).N("cooldown", 8f, false)
                .G("speed"), // 2.0.8: Tempo waechst (15 -> 21 % bei Rang 5), Dauer und Ruhe bleiben fest
            // Stufe 4 (PoVGemLevels.Effects4.cs). Tags: Hit 2, Projectile 8, Physical 8192. Ctx: Projectile 8.
            new EffectSpec("senf-ymirs-rift", "Ymir's Rift", EffectKind.Rift, 1 | 4 | 64 | 256 | 8192, 0, 3, "v2:slam",
                           "The ground splits for {length} m towards the target: {share} of the weapon's base damage as blunt damage to " +
                           "enemies within {radius} m of the rift. Enemies other than bosses stagger.",
                           "The giant's bones still crack when the earth remembers him.")
                .N("share", 0.6f, true).N("length", 6f, false).N("radius", 1.5f, false).N("push", 6f, false),
            new EffectSpec("senf-hail-of-shafts", "Hail of Shafts", EffectKind.Hail, 1 | 2 | 4 | 8 | 64, 1 | 8, 0, "v2:projectiles",
                           "{count} copies of the triggering shot rain down within {radius} m of the target over one second, each for {share} " +
                           "of its damage. Only from a shot, never from the arrows of Arrow Rain; the shafts leave no ammunition.",
                           "Look up, and count to six.")
                .N("count", 6f, false).N("share", 0.25f, true).N("radius", 2.5f, false),
            // Stufe 5 (PoVGemLevels.Ghosts.cs): Geisterwaffen mit eigenen Modellen. Werte wie Night Brood (2 je Ruf, 12 s, Ruhe 8 s)
            // bzw. wie vom Nutzer vorgeschlagen. 2.0.3: Tag Spirit (524288) weg, die Schwerter treffen mit den Waffenarten (Nutzer 04.12.2026).
            // 2.2.2: Tag Area (4), Entscheidung des Nutzers 06.12.2026: der Suchradius waechst unter PoV 7.2 weiter mit Flaeche (SkillReach.Area).
            new EffectSpec(BladesId, "Einherjar Blades", EffectKind.Blades, 1 | 2 | 4 | 32 | TagEthereal, 0, 0, "v2:phantom-strikes",
                           "Summons {count} spectral blades that circle you for {duration} s and strike enemies within {radius} m for {share} " +
                           "of the weapon's base damage per hit, with the weapon's damage types. Each further trigger while blades are active " +
                           "adds {count} more, up to {limit} at once. A new set rests {cooldown} s after the previous one.",
                           "The fallen still keep their oaths.")
                .N("count", 2f, false).N("share", 0.20f, true).N("duration", 12f, false).N("limit", 10f, false).N("radius", 10f, false)
                .N("cooldown", 8f, false),
            new EffectSpec(StarsId, "Wraith Stars", EffectKind.Stars, 1 | 2 | 8 | TagEthereal, 0, 0, "v2:throwing",
                           "Throws {count} <link=\"ethereal\">ethereal</link> stars at the nearest enemies within {range} m, each dealing {share} of the weapon's base " +
                           "damage with the weapon's damage types.", "Cold light, quick hands.")
                .N("count", 3f, false).N("share", 0.25f, true).N("range", 15f, false),
            new EffectSpec(BowsId, "Phantom Bows", EffectKind.Bows, 1 | 2 | 8 | 32 | TagEthereal, 0, 0, "v2:bow",
                           "Summons a phantom bow beside you for {duration} s. Every second it looses an <link=\"ethereal\">ethereal</link> arrow at the nearest enemy within " +
                           "{range} m for {share} of the weapon's base damage with the weapon's damage types. Each further trigger while bows " +
                           "are active adds another, up to {limit} at once. A new set rests {cooldown} s after the previous one.",
                           "The bowstring hums though no hand draws it.")
                .N("share", 0.30f, true).N("duration", 6f, false).N("limit", 5f, false).N("range", 20f, false).N("cooldown", 6f, false),
            // 2.2.0 (PoVGemLevels.Gems22.cs, Docs\SkillGems-2.2-Entwurf.md). Tags: Spirit 524288, Periodic 262144, Heal 65536.
            new EffectSpec(OdinId, "Odin's Wrath", EffectKind.OdinsWrath, 1 | 4 | 1024, 0, 3, "v2:shock",
                           "Calls down {count} lightning bolts onto different enemies within {radius} m of the target, each for {share} of " +
                           "the weapon's base damage as lightning damage.",
                           "The Allfather does not ask twice.")
                .N("share", 0.4f, true).N("count", 3f, false).N("radius", 6f, false),
            new EffectSpec(HoleId, "Black Hole", EffectKind.BlackHole, 1 | 4 | 32 | 262144 | 524288, 0, 3, "v2:minions",
                           "Opens a black hole at the target for {duration} s. Every 0.5 s it drags enemies within {radius} m towards its " +
                           "centre and hits them for {share} of the weapon's base damage as spirit damage. One black hole at a time; a new " +
                           "one closes the old.",
                           "Even Ginnungagap had a middle.")
                .N("share", 0.08f, true).N("radius", 5f, false).N("duration", 3f, false).N("push", 8f, false),
            new EffectSpec(FreyaId, "Freya's Touch", EffectKind.FreyasTouch, 4 | 32 | 65536, 0, 0, "v2:healing",
                           "Heals you and allies within {radius} m for {heal} of their maximum health over {duration} s, and washes " +
                           "burning, poison and frost off you. A new touch starts the healing anew. Healing is raised by the healing effect of whoever receives it.",
                           "Her hand is warm even in Niflheim.")
                .N("heal", 0.12f, true).N("radius", 8f, false).N("duration", 4f, false),
            // 2.2.1: Tag Area (4) dazu. Der Verbuendeten-Radius laeuft ueber GemCast.Radius; PoV 7.2 skaliert dort nur noch Gems mit
            // Tag Area (SkillReach.Area), vorher jeden Gem.
            new EffectSpec(AstridId, "Astrid's Lead", EffectKind.AstridsLead, 4 | 32 | TagMovement, 0, 0, "v2:movement",
                           "You surge {dash} m forward. Then you and allies within {radius} m have {speed} increased movement speed for {duration} s. Rests " +
                           "{cooldown} s in between.",
                           "Follow the shieldmaiden.")
                .N("speed", 0.2f, true).N("dash", 5f, false).N("radius", 10f, false).N("duration", 5f, false).N("cooldown", 8f, false)
                .G("speed"),
            // 2.3.0 Stufe A (PoVGemLevels.Gems23.cs, Docs\SkillGems-2.3-Entwurf.md). Tags: Hit 2, Cold 4096, Physical 8192.
            new EffectSpec(ThrudId, "Thrudheim Brand", EffectKind.ThrudBrand, 1 | 2 | 4 | 32 | 64 | 1024, 0, 3, "v2:shock",
                           "Brands the target, or the nearest enemy within {attach} m of the target point, for {duration} s. Every {every} s " +
                           "lightning leaps from the bearer to up to {targets} enemies within {radius} m, the bearer included, each for {share} " +
                           "of the weapon's base damage as lightning damage. Without a bearer the brand lies on the ground and takes the first " +
                           "enemy that comes within {attach} m. At most {limit} of these brands at once.",
                           "Thor's own hall, burnt into the skin.")
                .N("share", 0.35f, true).N("every", 1f, false).N("targets", 3f, false).N("radius", 6f, false).N("duration", 6f, false)
                .N("attach", 6f, false).N("limit", 2f, false),
            new EffectSpec(NiflId, "Niflheim Brand", EffectKind.NiflBrand, 1 | 32 | 64 | 4096 | 262144, 0, 3, "v2:cold",
                           "Brands the target, or the nearest enemy within {attach} m of the target point, for {duration} s. Every second it " +
                           "gains a stack, up to {stacks}. Each stack deals {share} of the weapon's base damage per second as frost damage over " +
                           "time, which builds up cold. If the bearer dies, the brand leaps with its stacks to the nearest enemy within 8 m. " +
                           "At most {limit} of these brands at once.",
                           "The mist-world keeps what it has marked.")
                .N("share", 0.04f, true).N("stacks", 8f, false).N("duration", 8f, false).N("attach", 6f, false).N("limit", 2f, false),
            new EffectSpec(ValkId, "Valkyrie's Cry", EffectKind.ValkyrieCry, 4 | 32 | 65536, 0, 0, "v2:healing",
                           "You and allies within {radius} m heal {heal} of maximum health over 4 s, {per} more for each enemy within the " +
                           "radius (up to 5 enemies), and have {endurance} increased endurance for {duration} s. Healing is raised by the healing effect of whoever receives it. Rests {cooldown} s in between.",
                           "She chooses who rises again.")
                .N("heal", 0.08f, true).N("per", 0.015f, true).N("endurance", 0.3f, true).N("duration", 6f, false).N("radius", 10f, false)
                .N("cooldown", 12f, false),
            new EffectSpec(ForeId, "Forefathers' Cry", EffectKind.ForefathersCry, 4 | 32, 0, 0, "v2:general-combat",
                           "For {duration} s your melee hits also strike {extra} more enemies near the target for {share} of the hit, and you " +
                           "have {armour} increased armour. Each enemy within {radius} m when you cry adds 1 s, up to 10 s. Rests {cooldown} s in " +
                           "between.",
                           "They stand behind you. All of them.")
                .N("extra", 2f, false).N("share", 0.5f, true).N("armour", 0.2f, true).N("duration", 6f, false).N("radius", 10f, false)
                .N("cooldown", 12f, false),
            new EffectSpec(JotunnId, "Jötunn's Bellow", EffectKind.JotunnBellow, 4 | 256, 0, 0, "v2:slam",
                           "Enemies within {radius} m stagger, bosses excepted. Your next {slams} slams within 30 s (club techniques, Ground " +
                           "Strike, Quake) cause an aftershock for {share} of the slam. Rests {cooldown} s in between.",
                           "The mountain answers.")
                .N("slams", 3f, false).N("share", 0.6f, true).N("radius", 8f, false).N("cooldown", 12f, false),
            new EffectSpec(KissId, "Draugr's Kiss", EffectKind.DraugrKiss, 1 | 32 | 16384 | 262144 | 524288, 0, 3, "v2:poison",
                           "A slow bolt flies up to {range} m towards the target. The first enemy it touches takes {share} of the weapon's base " +
                           "damage per second as poison and spirit damage over {duration} s, and you heal for {leech} of that damage, before the enemy's resistances.",
                           "Cold lips, colder grave.")
                .N("share", 0.2f, true).N("duration", 4f, false).N("leech", 0.3f, true).N("speed", 14f, false).N("range", 25f, false),
            new EffectSpec(SwordAgeId, "Sword-Age", EffectKind.SwordAge, 1 | 2 | 4 | 8192, 0, 0, "v2:strikes",
                           "Swords fall in {waves} waves along a {length} m line in front of you, 0.25 s apart. Each wave hits enemies within " +
                           "{radius} m for {share} of the weapon's base damage as slash and pierce damage; each further wave deals 15% less.",
                           "An axe-age, a sword-age, shields are cloven.")
                .N("waves", 5f, false).N("share", 0.45f, true).N("radius", 2.2f, false).N("length", 10f, false),
            // >>> 2.3 Stufe B: EffectSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // 2.3.0 Stufe B (PoVGemLevels.Gems23B.cs). Tags: Minion 128, Duration 32, Lightning 1024, Fire 2048, Cold 4096. Golems ohne Tag
            // Duration: sie haben keine Dauer, Dauer-Supports wuerden passen und nichts tun. "bite" und "health" rechnet FxNow mit den
            // Minion-Werten aus Baum und Supports (wie Fenrir's Pup); "speed" waechst trotz PoVs rankFree (.G).
            new EffectSpec(GolemBergId, "Berg-Golem", EffectKind.GolemBerg, 128, 0, 0, "v2:minions",
                           "Summons a small stone golem that follows you and fights for you. It has {health} of your maximum health, and its " +
                           "blows deal {bite} of your weapon's base damage as blunt damage, raised by your minion damage. While it lives, you and " +
                           "the golem regenerate {regen} of maximum health per second, raised by healing effect. One golem of each kind and at most two golems at once; it " +
                           "leaves when its gem stops working on your board. If it dies, it can be called again after {cooldown} s.",
                           "The mountain lends you a fist.")
                .N("regen", 0.005f, true).N("health", 1.5f, true).N("bite", 0.6f, true).N("cooldown", 20f, false),
            new EffectSpec(GolemMuspelId, "Muspel-Golem", EffectKind.GolemMuspel, 128 | 2048, 0, 0, "v2:minions",
                           "Summons a small golem of glowing slag that follows you and fights for you. It has {health} of your maximum health, " +
                           "and its blows deal {bite} of your weapon's base damage as fire damage, raised by your minion damage. While it lives, " +
                           "you deal {damage} more damage. One golem of each kind and at most two golems at once; it leaves when its gem stops " +
                           "working on your board. If it dies, it can be called again after {cooldown} s.",
                           "Muspelheim's smallest son still burns.")
                .N("damage", 0.1f, true).N("health", 1.5f, true).N("bite", 0.6f, true).N("cooldown", 20f, false),
            new EffectSpec(GolemHrimId, "Hrim-Golem", EffectKind.GolemHrim, 128 | 4096, 0, 0, "v2:minions",
                           "Summons a small golem of rime-covered rock that follows you and fights for you. It has {health} of your maximum " +
                           "health, and its blows deal {bite} of your weapon's base damage as frost damage, raised by your minion damage. While it " +
                           "lives, you have {crit} more critical strike chance. One golem of each kind and at most two golems at once; it leaves " +
                           "when its gem stops working on your board. If it dies, it can be called again after {cooldown} s.",
                           "Hoarfrost given a spine.")
                .N("crit", 0.15f, true).N("health", 1.5f, true).N("bite", 0.6f, true).N("cooldown", 20f, false),
            new EffectSpec(GolemEldingId, "Elding-Golem", EffectKind.GolemElding, 128 | 1024, 0, 0, "v2:minions",
                           "Summons a small golem of storm-charged stone that follows you and fights for you. It has {health} of your maximum " +
                           "health, and its blows deal {bite} of your weapon's base damage as lightning damage, raised by your minion damage. " +
                           "While it lives, you have {speed} more attack and cast speed. One golem of each kind and at most two golems at once; " +
                           "it leaves when its gem stops working on your board. If it dies, it can be called again after {cooldown} s.",
                           "Thunder, taught to walk.")
                .N("speed", 0.08f, true).N("health", 1.5f, true).N("bite", 0.6f, true).N("cooldown", 20f, false)
                .G("speed"),
            new EffectSpec(WightsId, "Ember Wights", EffectKind.EmberWights, 128 | 32 | 2048, 0, 0, "v2:minions",
                           "Summons {count} burning wights that fly at your enemies for {duration} s. Each bite deals {bite} of your weapon's " +
                           "base damage as fire and spirit damage, raised by your minion damage. At most {limit} wights at once; a new call " +
                           "sends the oldest away.",
                           "Small flames with long memories.")
                .N("count", 2f, false).N("duration", 6f, false).N("limit", 10f, false).N("bite", 0.15f, true),
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: EffectSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: EffectSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // Tags: Damage 1, Hit 2, Area 4, Duration 32, Physical 8192, Construct 2147483648. "hold" und "trigger" stehen in rankFree;
            // "share" und "life" wachsen mit dem Rang.
            new EffectSpec(GleipnirId, SnareName, EffectKind.Gleipnir, 1 | 2 | 32 | 8192 | TagConstruct, 0, 3, "v2:traps",
                           "Throws a snare at the target or the target point. It waits for up to {duration} s. When an enemy comes within " +
                           "{trigger} m it snaps shut: it holds the enemy for {hold} s (bosses are only slowed) and deals {share} of the weapon's " +
                           "base damage as pierce damage that causes bleeding. At most {limit} snares.",
                           "A ribbon soft as silk, and the wolf could not break it.")
                .N("share", 1f, true).N("duration", 20f, false).N("trigger", 1.5f, false).N("hold", 3f, false).N("limit", 3f, false),
            new EffectSpec(PoleId, PoleName, EffectKind.NithingPole, 4 | 32 | TagConstruct, 0, 3, "v2:fortification",
                           "Raises a nithing pole at the target point for {duration} s. Enemies within {radius} m are provoked and attack it. " +
                           "It withstands damage equal to {life} of your maximum health. One at a time.",
                           "Here I set up a pole of scorn.")
                .N("life", 0.5f, true).N("duration", 10f, false).N("radius", 12f, false),
            // <<< 2.3 Stufe D
        };

        // Flueche wie PoVs: 6 s, Bosse die Haelfte (GemCatalog.Curse), Wert ueber Curses.Value (Fluchwirkung, Supports).
        static readonly CurseSpec[] CurseSpecs =
        {
            new CurseSpec("senf-curse-mark", DeathMarkName, "v2:armour-break", // 2.0.4: bis 2.0.3 "Raven's Mark"
                          "Curses the target: it takes {more} more damage from all sources for {duration} s. Bosses: {boss} of the effect.",
                          "more", 0.08f, "Marked once, and every blow lands twice."),
            new CurseSpec("senf-curse-thirst", "Thirsting Wound", "v2:life-leech",
                          "Curses the target: every hit against it heals the attacker for {leech} of the damage dealt, for {duration} s. " +
                          "Bosses: {boss} of the effect.", "leech", 0.02f, "The wound drinks for you."),
            new CurseSpec("senf-curse-grasp", "Hel's Grasp", "v2:healing",
                          "Curses the target: it heals and regenerates {less} less for {duration} s. Bosses: {boss} of the effect.",
                          "less", 0.5f, "Hel keeps what she touches."),
            // 2.2.0 (PoVGemLevels.Gems22.cs): Wirkung beim Besitzer des Ziels
            new CurseSpec(CurseDoom, "Doom", "v2:armour-break",
                          "Curses the target: it stores {store} of all damage it takes for {duration} s. When the curse ends or the " +
                          "target dies, the doom breaks loose: the stored damage as spirit damage to it and to enemies within 4 m. " +
                          "Bosses: {boss} of the effect.", "store", 0.25f, "Every blow is written down. The bill comes later."),
            new CurseSpec(CurseDamn, "Damnation", "v2:life-leech",
                          "Curses the target: it takes {more} more fire and spirit damage for {duration} s. If it dies cursed, its soul " +
                          "burns: 1.5 times the curse value of its maximum health as spirit damage to enemies within 5 m, at most a " +
                          "quarter of their own maximum health. Bosses: {boss} of the effect.", "more", 0.1f, "Some doors only open downwards."),
            // 2.3.0 Stufe A: Marken (PoVGemLevels.Gems23.cs). Eine Marke je Spieler und Ziel; sie zaehlen wie Flueche gegen das Fluchlimit.
            new CurseSpec(MarkLoki, "Loki's Mark", "v2:crit",
                          "Marks the target for {duration} s: it takes {more} more damage from critical hits. If it dies marked, you get " +
                          "{refund} eitr back and your next hit within 4 s is critical (1.5 times its damage). One mark of yours per enemy; a new mark replaces the " +
                          "old. Bosses: {boss} of the effect.", "more", 0.3f, "A liar's kiss on the brow.")
                .X("refund", 10f, false),
            new CurseSpec(MarkUllr, "Ullr's Mark", "v2:bow",
                          "Marks the target for {duration} s: it takes {more} more damage from projectiles (arrows, bolts, throws, spell " +
                          "projectiles). Each projectile hit on it sends {splinters} ethereal splinters to other enemies within 8 m, each for " +
                          "{share} of that hit. One mark of yours per enemy; a new mark replaces the old. Bosses: {boss} of the effect.",
                          "more", 0.2f, "The hunter's eye never leaves it.")
                .X("splinters", 2f, false).X("share", 0.25f, true),
            new CurseSpec(MarkSkadi, "Skadi's Mark", "v2:cold",
                          "Marks the target for {duration} s: cold and frost build up {buildup} faster on it. If it dies marked, it bursts: " +
                          "{burst} of its maximum health as frost damage to enemies within {radius} m, at most a quarter of their own maximum " +
                          "health. One mark of yours per enemy; a new mark replaces the old. Bosses: {boss} of the effect.",
                          "buildup", 0.4f, "Winter remembers its prey.")
                .X("burst", 0.1f, true).X("radius", 4f, false),
            new CurseSpec(MarkThor, "Thor's Mark", "v2:shock",
                          "Marks the target for {duration} s: shock builds up {buildup} faster on it. If it dies marked, lightning leaps to up " +
                          "to {targets} enemies within 8 m, each for {burst} of its maximum health as lightning damage, at most a quarter of " +
                          "their own maximum health. One mark of yours per enemy; a new mark replaces the old. Bosses: {boss} of the effect.",
                          "buildup", 0.4f, "Where the hammer points, the storm follows.")
                .X("burst", 0.08f, true).X("targets", 3f, false),
        };

        const string CurseMark = "senf-curse-mark", CurseThirst = "senf-curse-thirst", CurseGrasp = "senf-curse-grasp";
        const string PupPrefab = "Senf_FenrirPup";
        const string PupName = "Fenrir's Pup";
        static readonly int BiteKey = StableHash("senfdeckel.pup.bite");

        // PoV-Enums (WaveFx.Cue, Stat): Zahlen aus PoV 6.0.16
        const int CueRageFull = 1, CueSporeBorn = 7, CueSporeBurst = 8, CueLinkStart = 13, CueCompanion = 20, CueHeal = 23,
                  CueRecoil = 24, CueGemCurse = 39, CueShieldRecharge = 45;

        static readonly Dictionary<object, EffectSpec> effectByDef = new Dictionary<object, EffectSpec>();
        static readonly Dictionary<object, CurseSpec> curseByDef = new Dictionary<object, CurseSpec>();
        static readonly List<KeyValuePair<object, object>> packFresh = new List<KeyValuePair<object, object>>(); // (Spec, Def)

        // ---------------------------------------------------------------- Config (server-synchron)

        static ConfigEntry<float> cfgQuietBase, cfgQuietMax;
        static ConfigEntry<int> cfgTemperBonus;
        const float QuietFloor = 0.5f; // eine Aura reserviert nie weniger als die Haelfte ihres festen Werts
        const string QuietId = "senf-quiet-mind", TemperId = "senf-tempered-facet";

        static void BindEffectConfig(ConfigFile cfg)
        {
            const string s = "6 - Aura-Supports 1.6.0";
            cfgQuietBase = cfg.Bind(s, "Quiet Mind reduction", 0.10f, Synced(
                "Quiet Mind: um so viel weniger Eitr-Reserve verbundener Auren auf Rang 1 (0.10 = 10 %). Steigt wie jeder Gem-Wert mit " +
                "Rang (Rang 5: +40 %) und Gem-Level. Eine Aura reserviert nie weniger als die Haelfte ihres festen Werts.",
                new AcceptableValueRange<float>(0f, 0.5f)));
            cfgQuietMax = cfg.Bind(s, "Quiet Mind max reduction", 0.40f, Synced(
                "Quiet Mind: hoechstens so viel weniger Reserve, auch mit hohem Gem-Level (0.40 = 40 %).",
                new AcceptableValueRange<float>(0f, 0.5f)));
            cfgTemperBonus = cfg.Bind(s, "Tempered Facet extra levels", 5, Synced(
                "Tempered Facet: um so viele Level steigt das Hoechstlevel verbundener Auren, sobald der Support selbst auf Hoechstlevel " +
                "ist (XP-Level 15 -> 20; Boni aus Baum und Ausruestung kommen seit 2.4.0 ohne Deckel dazu). Ohne ihn wirken die Auren wieder hoechstens als XP-Level 15; " +
                "Level und XP bleiben gespeichert.",
                new AcceptableValueRange<int>(0, 20)));
            cfgQuietBase.SettingChanged += delegate { ApplySupportKnobs(); };
            cfgQuietMax.SettingChanged += delegate { ApplySupportKnobs(); };
            cfgTemperBonus.SettingChanged += delegate
            {
                needGem = null;
                levelCache.Clear();
                temperChanged = true;
                ApplySupportKnobs();
            };
        }

        // Quiet Mind / Tempered Facet: Werte als PoV-Tunables, damit Tooltip und Board die (synchronisierten) Config-Werte zeigen.
        static void ApplySupportKnobs()
        {
            SetKnob("gem." + QuietId + ".less", cfgQuietBase.Value);
            SetKnob("gem." + QuietId + ".quiet-max", cfgQuietMax.Value);
            SetKnob("gem." + TemperId + ".temper-levels", cfgTemperBonus.Value);
            ApplyGhostKnobs(); // Stufe 5
        }

        static void SetKnob(string key, float v)
        {
            if (fTunById == null || fKnobBase == null) return;
            try
            {
                var table = fTunById.GetValue(null) as IDictionary;
                if (table == null || !table.Contains(key)) return;
                object knob = table[key];
                if (knob != null) fKnobBase.SetValue(knob, v);
            }
            catch (Exception e) { Fail("Support-Werte", e); }
        }

        static int TemperBonus { get { return cfgTemperBonus != null ? Math.Max(0, cfgTemperBonus.Value) : 0; } }

        // ---------------------------------------------------------------- Tempered Facet: Hoechstlevel je Gem

        static readonly HashSet<string> temperedIids = new HashSet<string>();
        static bool temperChanged, grantDirty;

        static int MaxForIid(string iid)
        {
            return iid != null && temperedIids.Contains(iid) ? gemMax + TemperBonus : gemMax;
        }

        static int MaxFor(object gi) { return MaxForIid(gi != null ? giIid(gi) : null); }

        // Nach jeder echten Board-Rechnung: Auren, an denen ein Tempered Facet auf Hoechstlevel haengt. Gezaehlt wird die
        // Verbindung, nicht der Zustand "wirkt" (sonst kippt es bei voller Kapazitaet hin und her).
        static void UpdateTempered(IDictionary nodes)
        {
            if (temperDef == null || nodes == null || fNodeSupports == null || fDefRole == null) return;
            var now = new HashSet<string>();
            if (TemperBonus > 0 && gemOn)
                foreach (object node in nodes.Values)
                {
                    object gi = node != null ? nodeGem(node) : null;
                    object def = gi != null ? giDef(gi) : null;
                    if (def == null || Convert.ToInt32(fDefRole.GetValue(def)) != RoleAura) continue;
                    var links = fNodeSupports.GetValue(node) as IList;
                    if (links == null) continue;
                    foreach (object link in links)
                    {
                        object sg = link != null ? nodeGem(link) : null;
                        if (sg == null || !ReferenceEquals(giDef(sg), temperDef) || giRank(sg) < MaxRank) continue;
                        if (LevelOf(sg) < gemMax) continue;
                        string iid = giIid(gi);
                        if (!string.IsNullOrEmpty(iid)) now.Add(iid);
                        break;
                    }
                }
            if (now.SetEquals(temperedIids)) return;
            foreach (string old in temperedIids) if (!now.Contains(old)) TemperDrop(old);
            temperedIids.Clear();
            foreach (string s in now) temperedIids.Add(s);
            levelCache.Clear();
            temperChanged = true; // Board neu rechnen (aus Update, nicht aus der laufenden Rechnung)
        }

        // Aura verliert den Facet: Stand auf das normale Hoechstlevel. Kommt der Facet zurueck, steigt sie ueber ProcessRaises
        // (1.5.0) nur so weit zurueck, wie die Kapazitaet traegt; die XP bleiben, das Board kippt nie ueber die Kapazitaet.
        static void TemperDrop(string iid)
        {
            int g;
            if (grantByIid.TryGetValue(iid, out g) && g > gemMax) { SetGrant(iid, gemMax); grantDirty = true; }
        }

        static void TemperTick()
        {
            if (!temperChanged) return;
            temperChanged = false;
            if (grantDirty && Player.m_localPlayer != null) { grantDirty = false; Save(Player.m_localPlayer); }
            raiseCheck = true;
            InvalidateBoard();
        }

        static object quietDef, temperDef;

        // Quiet Mind: weniger Reserve an der Aura, hoechstens cfgQuietMax, nie unter die Haelfte des festen Werts.
        static float QuietCut(object auraNode)
        {
            if (quietDef == null || fNodeSupports == null) return 0f;
            var links = fNodeSupports.GetValue(auraNode) as IList;
            if (links == null) return 0f;
            float best = 0f;
            foreach (object link in links)
            {
                object sg = link != null ? nodeGem(link) : null;
                if (sg == null || !ReferenceEquals(giDef(sg), quietDef)) continue;
                float v = SupportValue(quietDef, "less", EffRank(sg));
                if (v > best) best = v; // stapelt nicht
            }
            return Mathf.Clamp(best, 0f, cfgQuietMax != null ? cfgQuietMax.Value : 0.4f);
        }

        // ---------------------------------------------------------------- Defs anlegen (aus InjectGems, vor dem Katalog-Tausch)

        static MethodInfo mCatE, mCatCurse;
        static Type tCtx;

        static void MakePackDefs(List<object> fresh)
        {
            packFresh.Clear();
            packAttempted = true; // 2.3.5: Selbstpruefung beim Start (SelfCheck)
            Type tCat = PoVGemLevelsPlugin.tCat;
            mCatE = AccessTools.Method(tCat, "E");
            mCatCurse = AccessTools.Method(tCat, "Curse", new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(float) });
            tCtx = AccessTools.TypeByName("PassiveTree.Gems.Ctx");
            if (mDefNum != null) MakeTriggerDefs(fresh); // Stufe 3
            if (mCatE == null || tCtx == null || mDefNum == null)
            {
                log.LogWarning("Effekte 1.6.0 bleiben aus: GemCatalog.E/Ctx fehlt in PoV.");
                return;
            }
            foreach (EffectSpec fx in Effects)
            {
                try
                {
                    object d = mCatFind.Invoke(null, new object[] { fx.Id });
                    if (d == null)
                    {
                        d = mCatE.Invoke(null, new object[] { fx.Id, fx.Name, Enum.ToObject(tTag, fx.Tags), Enum.ToObject(tCtx, fx.Needs),
                                                              Enum.ToObject(tCtx, fx.Any), fx.Glyph, fx.Text });
                        for (int i = 0; i < fx.Params.Count; i++) mDefNum.Invoke(d, new object[] { fx.Params[i], fx.Values[i], fx.Pcts[i] });
                        mDefNum.Invoke(d, new object[] { "capacity", 3f, false }); // wie PoVs Effekte (Katalog-Aufbau)
                        MarkGrows(d, fx.Grows); // 2.0.8
                        if (fDefFlavor != null) fDefFlavor.SetValue(d, fx.Flavor);
                        if (fDefNotInDrops != null) fDefNotInDrops.SetValue(d, false);
                        Unlock(d);
                        fresh.Add(d);
                    }
                    packFresh.Add(new KeyValuePair<object, object>(fx, d));
                }
                catch (Exception e) { Fail("Effekt " + fx.Id, e); }
            }
            if (mCatCurse == null) log.LogWarning("Flueche 1.6.0 bleiben aus: GemCatalog.Curse fehlt in PoV.");
            else
                foreach (CurseSpec c in CurseSpecs)
                {
                    try
                    {
                        object d = mCatFind.Invoke(null, new object[] { c.Id });
                        if (d == null)
                        {
                            d = mCatCurse.Invoke(null, new object[] { c.Id, c.Name, c.Glyph, c.Text, c.Param, c.Value });
                            for (int i = 0; i < c.Extras.Count; i++) mDefNum.Invoke(d, new object[] { c.Extras[i], c.ExtraValues[i], c.ExtraPcts[i] }); // 2.3.0
                            mDefNum.Invoke(d, new object[] { "capacity", 3f, false });
                            if (fDefFlavor != null) fDefFlavor.SetValue(d, c.Flavor);
                            if (fDefNotInDrops != null) fDefNotInDrops.SetValue(d, false);
                            Unlock(d);
                            fresh.Add(d);
                        }
                        packFresh.Add(new KeyValuePair<object, object>(c, d));
                    }
                    catch (Exception e) { Fail("Fluch " + c.Id, e); }
                }
            MakeTechDefs(fresh); // 2.2.0: Angriffe (Mjoelnir, Ironfist)
        }

        // Nach dem Katalog-Tausch: Knobs, Farbe, Icon-Schluessel, Nachschlage-Tabellen.
        static void RegisterPackDefs()
        {
            // PoVs Feld rankFree: eigene Werte, die nicht mit dem Rang steigen (Tempered Facet: Level, Quiet Mind: Deckel)
            try
            {
                var rankFree = PovField(tCat, "rankFree");
                var set = rankFree != null ? rankFree.GetValue(null) as HashSet<string> : null;
                if (set != null) { set.Add("temper-levels"); set.Add("quiet-max"); set.Add("length"); set.Add("extra"); set.Add("bows"); set.Add("chains"); set.Add("dash");
                                   set.Add("refund"); set.Add("splinters"); set.Add("slams"); set.Add("waves"); set.Add("trail"); set.Add("cull");
                                   // >>> 2.3 Stufe B: rankFree-Namen: set.Add("name"); (nur zwischen diesen zwei Zeilen einfuegen)
                                   // <<< 2.3 Stufe B
                                   // >>> 2.3 Stufe C: rankFree-Namen: set.Add("name"); (nur zwischen diesen zwei Zeilen einfuegen)
                                   set.Add("stages"); set.Add("repeats"); // Joekull's Fall, Starkad's Fury (delay, grow, fall, size, interval, speed stehen schon in PoVs Liste)
                                   // <<< 2.3 Stufe C
                                   // >>> 2.3 Stufe D: rankFree-Namen: set.Add("name"); (nur zwischen diesen zwei Zeilen einfuegen)
                                   set.Add("hold"); set.Add("trigger"); // Gleipnir Snare: Haltezeit und Ausloese-Abstand
                                   // <<< 2.3 Stufe D
                                   } // 2.3.0 // chains, dash: 2.2.0 // length: Ymir's Rift; extra, bows: Stufe 5
            }
            catch (Exception e) { Fail("rankFree", e); }
            Color effectColour = new Color(0.4f, 0.677f, 1f); // PoVs Rollenfarbe "Effect" (auch fuer Flueche)
            Color triggerColour = new Color(1f, 0.569f, 0.26f); // PoVs Rollenfarbe "Trigger"
            foreach (KeyValuePair<object, object> kv in packFresh)
            {
                RegisterKnobs(kv.Value);
                var fx = kv.Key as EffectSpec;
                var cs = kv.Key as CurseSpec;
                var ts = kv.Key as TriggerSpec;
                var tk = kv.Key as TechSpec; // 2.2.0
                if (!Register(kv.Value, ts != null ? triggerColour : tk != null ? G22Rt.TechniqueColour : effectColour))
                {
                    log.LogWarning((fx != null ? "Effekt " + fx.Id : cs != null ? "Fluch " + cs.Id : ts != null ? "Trigger " + ts.Id : "Angriff " + tk.Id) + " nicht sauber im PoV-Katalog.");
                    continue;
                }
                if (fx != null) effectByDef[kv.Value] = fx;
                else if (cs != null) curseByDef[kv.Value] = cs;
                else if (ts != null) triggerByDef[kv.Value] = ts;
                else if (tk != null) { techByDef[kv.Value] = tk; techById[tk.Id] = tk; techDefById[tk.Id] = kv.Value; }
            }
            SupportSpec s;
            if (supportById.TryGetValue(QuietId, out s)) quietDef = mCatFind.Invoke(null, new object[] { QuietId });
            if (supportById.TryGetValue(TemperId, out s)) temperDef = mCatFind.Invoke(null, new object[] { TemperId });
            ApplySupportKnobs();
        }

        static void UnlockPackDefs()
        {
            foreach (object d in effectByDef.Keys) Unlock(d);
            foreach (object d in curseByDef.Keys) Unlock(d);
            foreach (object d in triggerByDef.Keys) Unlock(d);
            foreach (object d in techByDef.Keys) Unlock(d); // 2.2.0
        }

        // ---------------------------------------------------------------- Effekte ausfuehren (Prefix auf GemRuntime.Run)

        static FieldInfo fEvTarget, fEvPos, fEvWeapon, fEvHitDamage, fEvIncoming, fEvHasHit, fEvHasIncoming, fMinionDamageMore;
        static MethodInfo mHeart, mPaySelf, mCastRadius, mCastWith, mWaveArea, mWavePlay, mReceived, mEncode, mStatusShow, mStatusKey, mWardGrant,
                          mContentPrefab, mDiffEnsure, mDiffScaled, mMinionHealth, mProgressCur;
        static FieldInfo fProgressStats;
        static Type tCue, tMarkComp;
        static object statAttackSpeed, statMoveSpeed, statDamage, statHealing;
        static readonly Dictionary<string, float> ownReady = new Dictionary<string, float>();
        static readonly HashSet<string> warnedFx = new HashSet<string>();
        static int effectsWorking;

        // 2.0.4: Bog Breath ohne Giftwolke (Cloud, clouds und CloudTick entfernt)

        // Fenrir's Pup
        static GameObject pupPrefab, summonShelf;
        static List<Character> pups;
        static bool anyBite;

        static bool RunOwn(object e, object ev, Player me)
        {
            object gi = nodeGem(e);
            object def = gi != null ? giDef(gi) : null;
            EffectSpec fx;
            if (def == null || !effectByDef.TryGetValue(def, out fx)) return false;
            if (me == null || me.IsDead()) return true;
            if (!Tier23On(fx.Id)) return true; // 2.3.0: Stufe abgeschaltet
            try
            {
                object mods = fNodeMods.GetValue(e);
                int rank = EffRank(gi);
                var self = new List<float>();
                switch (fx.Kind)
                {
                    case EffectKind.Skyfall: Skyfall(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.BogBreath: BogBreath(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.Pup: SummonPup(e, ev, me, def, mods, rank, gi); break;
                    case EffectKind.RavensCry: RavensCry(e, me, def, mods, rank, gi); break;
                    case EffectKind.RuneWard: RuneWard(me, def, mods, rank, gi); break;
                    case EffectKind.BloodDraught: BloodDraught(e, ev, me, def, mods, rank); break;
                    case EffectKind.EitrSiphon: me.AddEitr(FxNow(def, "eitr", rank, mods, e, null)); Wave(CueGemCurse, me.GetCenterPoint(), 0.6f, false); break;
                    case EffectKind.SwiftFury: SwiftFury(me, def, mods, rank, gi); break;
                    case EffectKind.Rift: Rift(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.Hail: HailOfShafts(e, ev, me, def, mods, rank); break;
                    case EffectKind.Blades: SummonBlades(e, ev, me, def, mods, rank, gi, self); break;
                    case EffectKind.Stars: ThrowStars(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.Bows: SummonBows(e, ev, me, def, mods, rank, gi, self); break;
                    case EffectKind.OdinsWrath: OdinsWrath(e, ev, me, def, mods, rank, self); break; // 2.2.0
                    case EffectKind.BlackHole: BlackHole(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.FreyasTouch: FreyasTouch(e, me, def, mods, rank); break;
                    case EffectKind.AstridsLead: AstridsLead(e, me, def, mods, rank, gi); break;
                    case EffectKind.ThrudBrand: Brand23(e, ev, me, def, mods, rank, self, false); break; // 2.3.0 Stufe A
                    case EffectKind.NiflBrand: Brand23(e, ev, me, def, mods, rank, self, true); break;
                    case EffectKind.ValkyrieCry: ValkyrieCry(e, me, def, mods, rank, gi); break;
                    case EffectKind.ForefathersCry: ForefathersCry(e, me, def, mods, rank, gi); break;
                    case EffectKind.JotunnBellow: JotunnBellow(e, me, def, mods, rank, gi); break;
                    case EffectKind.DraugrKiss: DraugrKiss(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.SwordAge: SwordAge(e, ev, me, def, mods, rank, self); break;
                    // >>> 2.3 Stufe B: RunOwn-Faelle (nur zwischen diesen zwei Zeilen einfuegen)
                    case EffectKind.GolemBerg: SummonGolem(e, ev, me, def, mods, rank, gi, 0); break; // 2.3.0 Stufe B (Gems23B.cs)
                    case EffectKind.GolemMuspel: SummonGolem(e, ev, me, def, mods, rank, gi, 1); break;
                    case EffectKind.GolemHrim: SummonGolem(e, ev, me, def, mods, rank, gi, 2); break;
                    case EffectKind.GolemElding: SummonGolem(e, ev, me, def, mods, rank, gi, 3); break;
                    case EffectKind.EmberWights: SummonWights(e, ev, me, def, mods, rank); break;
                    // <<< 2.3 Stufe B
                    // >>> 2.3 Stufe C: RunOwn-Faelle (nur zwischen diesen zwei Zeilen einfuegen)
                    // <<< 2.3 Stufe C
                    // >>> 2.3 Stufe D: RunOwn-Faelle (nur zwischen diesen zwei Zeilen einfuegen)
                    case EffectKind.Gleipnir: Gleipnir(e, ev, me, def, mods, rank, self); break;
                    case EffectKind.NithingPole: NithingPole(e, ev, me, def, mods, rank); break;
                    // <<< 2.3 Stufe D
                }
                if (self.Count > 0 && mPaySelf != null) mPaySelf.Invoke(null, new object[] { me, self });
            }
            catch (Exception ex) { Fail("Effekt " + fx.Id, ex); }
            return true;
        }

        static float V(object def, string p, int rank) { return Convert.ToSingle(mCatValue.Invoke(null, new object[] { def, p, rank })); }
        static float P(object def, string p) { return Convert.ToSingle(mDefP.Invoke(def, new object[] { p })); }

        // 2.0.10 (Wunsch des Nutzers 05.12.2026: der Tooltip zeigt den Wert, der gerade wirkt): EINE Quelle fuer Wirkung und Anzeige.
        // Jeder rangabhaengige Effektwert (GemCatalog.Value ueber V) wird nur hier gelesen, mit genau den Faktoren der Wirkung:
        // Supports der Reihe (Node.Mods), Minion-Werte und Heilungs-Wirkung aus Baum und Ausruestung. Der Tooltip ruft dieselbe
        // Funktion (PoVGemLevels.Now.cs) und zeigt "(now X)"; CutWindowTest prueft, dass ausser FxNow niemand V aufruft.
        // why sammelt die Herkunft fuer die Tooltip-Zeile (bei der Wirkung null).
        static readonly string[] FxNowParams = { "share", "bite", "health", "more", "ally", "ward", "speed", "eitr", "heal" };

        static float FxNow(object def, string p, int rank, object mods, object node, NowWhy why)
        {
            float v = V(def, p, rank);
            switch (p)
            {
                case "share": // Schaden aus der Waffe: Supports "more damage"
                {
                    float m = More(fDamageMore, mods);
                    if (why != null) why.More("dmg", m, "damage");
                    return v * m;
                }
                case "bite": // Fenrir's Pup: Supports "more minion damage" und Minion-Schaden aus Baum und Gaben
                {
                    float m = More(fMinionDamageMore, mods), f = MinionDamageFactor();
                    if (why != null) { why.More("mdmg", m, "minion damage"); why.Tree("mdmg", f, "minion damage"); }
                    return v * m * f;
                }
                case "health": // Fenrir's Pup: Minion-Leben aus Baum und Gaben
                {
                    float f = MinionHealthFactor();
                    if (why != null) why.Tree("mlife", f, "minion life");
                    return v * f;
                }
                case "more": // Raven's Cry, Gegner-Teil: hoechstens 50 %
                {
                    float i = 1f + Inc(mods), r = Mathf.Min(v * i, 0.5f);
                    if (why != null) { why.Inc("eff", i, "effect"); if (v * i > 0.5f) why.Note("cap", "enemy part capped at 50%"); }
                    return r;
                }
                case "ally": case "ward": case "speed": case "eitr": // Raven's Cry (Verbuendete), Rune Ward, Swift Fury, Eitr Siphon
                {
                    float i = 1f + Inc(mods);
                    if (why != null) why.Inc("eff", i, "effect");
                    return v * i;
                }
                case "heal": // Supports. PoVs Heilungs-Wirkung wendet PoV beim Empfaenger an (Prefix auf Character.RPC_Heal): GE schickt
                {            // den Betrag ohne sie (FxHealSent), die Anzeige "(now X)" rechnet sie fuer den eigenen Charakter dazu.
                    float i = 1f + Inc(mods), h = fxHealRaw ? 1f : HealingFactor(node);
                    if (why != null) { why.Inc("eff", i, "effect"); why.Tree("heal", h, "healing"); }
                    return v * i * h;
                }
            }
            return v;
        }

        // Entscheidung des Nutzers 06.12.2026 („einmal zaehlen“): der gesendete Heilbetrag traegt die Heilungs-Wirkung nicht mehr,
        // PoV legt sie beim Empfaenger genau einmal dazu. Vorher zaehlte sie doppelt (hier und in PoVs RPC_Heal-Prefix).
        static bool fxHealRaw;
        static float FxHealSent(object def, int rank, object mods, object node)
        {
            fxHealRaw = true;
            try { return FxNow(def, "heal", rank, mods, node, null); }
            finally { fxHealRaw = false; }
        }

        // Heilungs-Wirkung (Stat Healing) aus GemCast.With(node), wie Blood Draught sie bis 2.0.9 direkt rechnete; ohne Node 1.
        static float HealingFactor(object node)
        {
            if (node == null || mCastWith == null || mStatGet == null || statHealing == null) return 1f;
            try
            {
                object s = mCastWith.Invoke(null, new[] { node });
                if (s != null) return Mathf.Max(0f, 1f + Convert.ToSingle(mStatGet.Invoke(s, new[] { statHealing })));
            }
            catch (Exception) { }
            return 1f;
        }
        static float Inc(object mods) { return mods != null && fEffectInc != null ? (float)fEffectInc.GetValue(mods) : 0f; }
        static float More(FieldInfo f, object mods) { return mods != null && f != null ? (float)f.GetValue(mods) : 1f; }

        static float Radius(object e, float r)
        {
            if (mCastRadius == null) return r;
            try { return Convert.ToSingle(mCastRadius.Invoke(null, new object[] { e, r })); }
            catch (Exception) { return r; }
        }

        static Vector3 EvPos(object ev)
        {
            Character t = fEvTarget != null ? fEvTarget.GetValue(ev) as Character : null;
            if (t != null && !t.IsDead()) return t.transform.position;
            return fEvPos != null ? (Vector3)fEvPos.GetValue(ev) : Vector3.zero;
        }

        static float WeaponBase(Player me, object ev)
        {
            var w = fEvWeapon != null ? fEvWeapon.GetValue(ev) as ItemDrop.ItemData : null;
            return Convert.ToSingle(mWeaponBase.Invoke(null, new object[] { me, w ?? me.GetCurrentWeapon() }));
        }

        static void Heart(ref HitData.DamageTypes d, object mods, Player me, List<float> self)
        {
            if (mHeart == null) return;
            var args = new object[] { d, mods, me, self };
            mHeart.Invoke(null, args);
            d = (HitData.DamageTypes)args[0];
        }

        static void Wave(int cue, Vector3 at, float size, bool area)
        {
            MethodInfo m = area ? mWaveArea : mWavePlay;
            if (m == null || tCue == null) return;
            try { m.Invoke(null, new object[] { Enum.ToObject(tCue, cue), at, Vector3.up, size }); }
            catch (Exception) { }
        }

        static void DealArea(Vector3 pos, float r, HitData.DamageTypes d, object e, Player me, float push)
        {
            var near = mEnemiesNear.Invoke(null, new object[] { pos, r, me }) as IList;
            if (near == null) return;
            foreach (object o in near)
            {
                var c = o as Character;
                if (c != null) mDeal.Invoke(null, new object[] { c, me, d, pos, e, push, true });
            }
        }

        static bool Resting(object gi, object def, object mods)
        {
            string key = giIid(gi) ?? defId(def);
            float t;
            if (ownReady.TryGetValue(key, out t) && Time.time < t) return true;
            ownReady[key] = Time.time + P(def, "cooldown") * Mathf.Max(1f, More(fCooldownMore, mods));
            return false;
        }

        // Skyfall Hammer (2.0.4): Hammerschlag aus dem Himmel, halb Wucht, halb Blitz; Gegner ausser Bossen taumeln wie bei
        // Ymir's Rift. Bis 2.0.3 reiner Blitz wie Fire Burst (zu nah an PoVs Comet).
        static void Skyfall(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            Vector3 pos = EvPos(ev);
            float r = Radius(e, P(def, "radius"));
            var d = HammerDamage(WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null));
            Heart(ref d, mods, me, self);
            if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { pos + new Vector3(0.5f, 16f, 0.3f), pos + Vector3.up * 0.6f }); } catch (Exception) { } }
            Wave(CueLinkStart, pos + Vector3.up * 0.6f, r, true);
            Wave(CueSlamImpact, pos, r, false);
            var near = mEnemiesNear.Invoke(null, new object[] { pos, r, me }) as IList;
            if (near == null) return;
            float push = P(def, "push");
            foreach (object o in near)
            {
                var c = o as Character;
                if (c == null || c.IsDead()) continue;
                mDeal.Invoke(null, new object[] { c, me, d, pos, e, push, true });
                if (c.IsBoss() || c.IsDead()) continue;
                Vector3 dir = c.transform.position - pos;
                dir.y = 0f;
                c.Stagger(dir.sqrMagnitude > 0.0001f ? dir.normalized : me.transform.forward);
            }
        }

        // Rein (offline getestet): Skyfall-Schaden je zur Haelfte Wucht und Blitz
        internal static HitData.DamageTypes HammerDamage(float total)
        {
            var d = new HitData.DamageTypes();
            float half = Mathf.Max(0f, total) * 0.5f;
            d.m_blunt = half;
            d.m_lightning = half;
            return d;
        }

        // Bog Breath (2.0.4): Gift auf ein Ziel statt einer Giftwolke ueber 4 s (bis 2.0.3, zu nah an PoVs Mire Bloom). Trifft das
        // ausloesende Ziel oder, ohne lebendes Ziel, den naechsten Gegner im Radius um den Zielpunkt. Der Giftschaden laeuft wie jedes
        // Gift in Valheim ueber die Zeit. 0,6 = bisherige Summe (0,15 je Sekunde x 4 s), jetzt auf einen Gegner.
        static void BogBreath(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            Character t = fEvTarget != null ? fEvTarget.GetValue(ev) as Character : null;
            if (t == null || t.IsDead()) t = NearestFoe(EvPos(ev), Radius(e, P(def, "radius")), me);
            if (t == null) return;
            var d = new HitData.DamageTypes();
            d.m_poison = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            Heart(ref d, mods, me, self);
            Vector3 at = t.GetCenterPoint();
            Wave(CueSporeBurst, at, 0.8f, false);
            mDeal.Invoke(null, new object[] { t, me, d, at, e, 0f, true });
        }

        static Character NearestFoe(Vector3 pos, float r, Player me)
        {
            var near = mEnemiesNear.Invoke(null, new object[] { pos, r, me }) as IList;
            if (near == null) return null;
            Character best = null;
            float bestSq = float.MaxValue;
            foreach (object o in near)
            {
                var c = o as Character;
                if (c == null || c.IsDead()) continue;
                float sq = (c.transform.position - pos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            return best;
        }

        // Fenrir's Pup: ein Wolf (eigener Prefab-Klon wie PoVs Brood Bat), hoechstens einer, mit eigener Ruhezeit
        static void SummonPup(object e, object ev, Player me, object def, object mods, int rank, object gi)
        {
            if (pupPrefab == null)
            {
                if (warnedFx.Add("pup")) log.LogWarning(PupName + ": Wolf-Prefab fehlt (ZNetScene), der Effekt ruft nichts.");
                return;
            }
            pups.RemoveAll(delegate(Character c) { return c == null || c.IsDead(); });
            int limit = Mathf.Max(1, Mathf.RoundToInt(P(def, "limit")));
            if (pups.Count >= limit) { PupNote("limit", PupName + ": es lebt schon ein Wolf (hoechstens " + limit + "), kein neuer Ruf."); return; }
            if (Resting(gi, def, mods)) { PupNote("rest", PupName + ": ruht noch, kein neuer Ruf."); return; }
            Vector3 at = me.transform.position + Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 1.5f + Vector3.up * 0.5f;
            GameObject go = UnityEngine.Object.Instantiate(pupPrefab, at, Quaternion.identity);
            Character pup = go.GetComponent<Character>();
            if (pup == null) { UnityEngine.Object.Destroy(go); PupNote("char", PupName + ": Prefab ohne Character, Wolf verworfen."); return; }
            // 2.0.3 (Wunsch des Nutzers 04.12.2026): Biss auch mit dem Minion-Schaden des Spielers, wie PoVs Stab-Minions
            float minion = MinionDamageFactor(); // nur fuer die Log-Zeile; der Biss rechnet ihn in FxNow ("bite") mit
            float bite = Mathf.Max(0f, WeaponBase(me, ev) * FxNow(def, "bite", rank, mods, e, null));
            ZDO zdo = zoneZdo != null ? zoneZdo(pup) : null;
            if (zdo != null) zdo.Set(BiteKey, bite);
            pup.SetTamed(true);
            float life = Mathf.Max(0.1f, FxNow(def, "health", rank, mods, e, null));
            if (mDiffEnsure != null && mDiffScaled != null)
            {
                mDiffEnsure.Invoke(null, new object[] { pup });
                mDiffScaled.Invoke(null, new object[] { pup, pup.GetMaxHealth() * life });
            }
            else pup.SetMaxHealth(pup.GetMaxHealth() * life);
            pup.SetHealth(pup.GetMaxHealth());
            MonsterAI ai = go.GetComponent<MonsterAI>();
            if (ai != null)
            {
                ai.MakeTame();
                ai.SetFollowTarget(me.gameObject);
            }
            CharacterTimedDestruction ctd = go.GetComponent<CharacterTimedDestruction>();
            if (ctd != null) ctd.Trigger(Mathf.Max(1f, P(def, "duration")));
            pups.Add(pup);
            try { ZDO pz = zoneZdo != null ? zoneZdo(pup) : null; if (pz != null) pz.Set(PupOwnerKey, me.GetPlayerID()); } // 2.3.0: Halter (Death-Song)
            catch (Exception) { }
            if (pupWatch != null) pupWatch.Add(new PupSeen { C = pup, At = Time.time });
            PupNote("ok", PupName + ": Wolf gerufen (Leben " + pup.GetMaxHealth().ToString("0", Inv) + ", Biss " + bite.ToString("0.0", Inv) +
                          ", Minion-Schaden x" + minion.ToString("0.00", Inv) + ", " + P(def, "duration").ToString("0", Inv) + " s).");
            Wave(CueCompanion, at, 0.8f, false);
        }

        // 2.0.3 Diagnose (Spieltest 04.12.2026: der Wolf erschien beim Ausloesen nicht): jeder Ausgang des Rufs hoechstens alle
        // 30 s ins Log; ist der Wolf in den ersten 3 s wieder weg, steht auch das im Log (PupWatchTick).
        sealed class PupSeen { public Character C; public float At; }
        static List<PupSeen> pupWatch;
        static readonly Dictionary<string, float> pupNoted = new Dictionary<string, float>();

        static void PupNote(string key, string text)
        {
            float t;
            if (pupNoted.TryGetValue(key, out t) && Time.time < t) return;
            pupNoted[key] = Time.time + 30f;
            log.LogInfo(text);
        }

        static void PupWatchTick()
        {
            if (pupWatch == null || pupWatch.Count == 0) return;
            for (int i = pupWatch.Count - 1; i >= 0; i--)
            {
                PupSeen s = pupWatch[i];
                float age = Time.time - s.At;
                if (s.C == null) { PupNote("gone", PupName + ": Wolf nach " + age.ToString("0.0", Inv) + " s wieder weg (Objekt entfernt, nicht gestorben)."); pupWatch.RemoveAt(i); }
                else if (s.C.IsDead()) { PupNote("dead", PupName + ": Wolf nach " + age.ToString("0.0", Inv) + " s gestorben."); pupWatch.RemoveAt(i); }
                else if (age > 3f) pupWatch.RemoveAt(i);
            }
        }

        // 2.0.3: wie PoVs Stab-Minions (StarterStaves.SheetOf): 1 + MinionDamagePct + Minion-Schaden aus Baum-Slots und Gaben
        // (CreatureBonuses.MinionDamageIncrease), mindestens 0. Ohne PoV-Werte 1.
        static MethodInfo mMinionDamage;
        static object minionDamageStat;

        static float MinionDamageFactor()
        {
            if (mProgressCur == null || fProgressStats == null) return 1f;
            try
            {
                object prog = mProgressCur.Invoke(null, null);
                object stats = prog != null ? fProgressStats.GetValue(prog) : null;
                if (stats == null) return 1f;
                if (minionDamageStat == null && tStat != null) minionDamageStat = Enum.Parse(tStat, "MinionDamagePct");
                float inc = 0f;
                if (mStatGet != null && minionDamageStat != null) inc += Convert.ToSingle(mStatGet.Invoke(stats, new[] { minionDamageStat }));
                if (mMinionDamage != null) inc += Convert.ToSingle(mMinionDamage.Invoke(null, new[] { stats }));
                return Mathf.Max(0f, 1f + inc);
            }
            catch (Exception) { return 1f; }
        }

        static float MinionHealthFactor()
        {
            if (mMinionHealth == null || mProgressCur == null || fProgressStats == null) return 1f;
            try
            {
                object prog = mProgressCur.Invoke(null, null);
                object stats = prog != null ? fProgressStats.GetValue(prog) : null;
                float f = Convert.ToSingle(mMinionHealth.Invoke(null, new[] { stats }));
                return f > 0f ? f : 1f;
            }
            catch (Exception) { return 1f; }
        }

        // Raven's Cry: Gegner-Teil als zeitweise Zone um den Rufer (wie Dread Presence, alle Schadensarten), Verbuendeten-Teil
        // ueber PoVs Aura-Buff (DamagePct), beides fuer die Dauer
        static void RavensCry(object e, Player me, object def, object mods, int rank, object gi)
        {
            if (Resting(gi, def, mods)) return;
            float r = Radius(e, P(def, "radius"));
            float dur = Mathf.Clamp(P(def, "duration"), 1f, 10f);
            float more = FxNow(def, "more", rank, mods, e, null);
            float ally = FxNow(def, "ally", rank, mods, e, null);
            timedZones.Add(new TimedZone { Kind = ZoneKind.Cry, Radius = r, Value = more, Until = Time.time + dur });
            ZonesPublish(me);
            if (statDamage != null && mBuff != null)
            {
                Array m = Array.CreateInstance(tMod, 1);
                m.SetValue(cMod.Invoke(new object[] { statDamage, ally, false }), 0);
                mBuff.Invoke(null, new object[] { me, e, r, dur, m });
            }
            OwnStatus(def, dur);
            Wave(CueRageFull, me.GetCenterPoint(), 1f, false);
            Wave(CueGemCurse, me.transform.position, r, true);
        }

        // Rune Ward: PoVs eigener Ward (AppliedWard, wie der Schild des Schutzstabs), Optik des Stab-Schilds
        static void RuneWard(Player me, object def, object mods, int rank, object gi)
        {
            if (mWardGrant == null)
            {
                if (warnedFx.Add("ward")) log.LogWarning("Rune Ward: PoVs AppliedWard.Grant fehlt, der Effekt wirkt nicht.");
                return;
            }
            if (Resting(gi, def, mods)) return;
            float amount = me.GetMaxHealth() * FxNow(def, "ward", rank, mods, null, null);
            float ttl = Mathf.Max(1f, P(def, "duration"));
            mWardGrant.Invoke(null, new object[] { me, StaffShield(), amount, ttl });
            Wave(CueShieldRecharge, me.GetCenterPoint(), 1f, false);
        }

        static SE_Shield staffShield;
        static bool staffShieldLooked;

        static SE_Shield StaffShield()
        {
            if (staffShield != null || staffShieldLooked || ObjectDB.instance == null) return staffShield;
            staffShieldLooked = true;
            try
            {
                staffShield = ObjectDB.instance.GetStatusEffect(StableHash("Staff_shield")) as SE_Shield; // = GetStableHashCode
                if (staffShield == null)
                    foreach (StatusEffect se in ObjectDB.instance.m_StatusEffects)
                        if (se is SE_Shield) { staffShield = (SE_Shield)se; break; }
            }
            catch (Exception) { staffShield = null; }
            return staffShield;
        }

        // Blood Draught: Anteil am ausloesenden Treffer (bei Block/Parade: am abgewehrten Treffer), mit PoVs Heilungs-Wirkung
        static void BloodDraught(object e, object ev, Player me, object def, object mods, int rank)
        {
            float dmg = 0f;
            if (fEvHasHit != null && (bool)fEvHasHit.GetValue(ev)) dmg = ((HitData.DamageTypes)fEvHitDamage.GetValue(ev)).GetTotalDamage();
            else if (fEvHasIncoming != null && (bool)fEvHasIncoming.GetValue(ev)) dmg = ((HitData.DamageTypes)fEvIncoming.GetValue(ev)).GetTotalDamage();
            if (!(dmg > 0f)) return;
            float heal = dmg * FxHealSent(def, rank, mods, e); // 2.0.10: Heilungs-Wirkung jetzt in FxNow
            me.Heal(heal, true);
            Wave(CueHeal, me.transform.position, 0.8f, false);
        }

        // Swift Fury: PoV-Werte AttackSpeedPct und MoveSpeedPct auf den Traeger, ueber PoVs Buff-Speicher (wie eigene Auren)
        static void SwiftFury(Player me, object def, object mods, int rank, object gi)
        {
            if (mReceived == null || mEncode == null || statAttackSpeed == null || statMoveSpeed == null)
            {
                if (warnedFx.Add("fury")) log.LogWarning("Swift Fury: PoVs GemAuras.Received/Encode fehlt, der Effekt wirkt nicht.");
                return;
            }
            if (Resting(gi, def, mods)) return;
            float v = FxNow(def, "speed", rank, mods, null, null);
            float dur = Mathf.Clamp(P(def, "duration"), 1f, 10f);
            Array m = Array.CreateInstance(tMod, 2);
            m.SetValue(cMod.Invoke(new object[] { statAttackSpeed, v, false }), 0);
            m.SetValue(cMod.Invoke(new object[] { statMoveSpeed, v, false }), 1);
            string payload = (string)mEncode.Invoke(null, new object[] { m });
            mReceived.Invoke(null, new object[] { me.GetPlayerID(), defId(def), payload, dur });
            OwnStatus(def, dur);
            Wave(CueRecoil, me.transform.position, 0.8f, false);
        }

        // Anzeige im Status-Feld ueber PoVs TimedStatus.Show (mit dem Gem-Icon). PoVs GemAuras.OwnStatus passt nicht: dessen Text
        // sagt "reserves eitr while it works".
        static void OwnStatus(object def, float seconds)
        {
            if (mStatusShow == null) return;
            try
            {
                string id = defId(def);
                EffectSpec fx;
                string name = effectByDef.TryGetValue(def, out fx) ? fx.Name : id;
                string tip = fx != null && fx.Kind == EffectKind.RavensCry
                    ? name + ": you and allies nearby deal more damage, enemies near you take more damage."
                    : fx != null && fx.Kind == EffectKind.AstridsLead ? name + ": you and allies nearby move faster." // 2.2.0
                    : fx != null && fx.Kind == EffectKind.ValkyrieCry ? name + ": you and allies nearby have increased endurance." // 2.3.0
                    : fx != null && fx.Kind == EffectKind.ForefathersCry ? name + ": your melee hits strike more enemies, and you have increased armour."
                    : fx != null && fx.Kind == EffectKind.JotunnBellow ? name + ": your next slams cause an aftershock."
                    : name + ": faster attacks and movement.";
                string icon = mStatusKey != null ? mStatusKey.Invoke(null, new[] { def }) as string : null;
                mStatusShow.Invoke(null, PadArgs(mStatusShow, new object[] { "GemEffect.own." + id, name, tip, icon, seconds, false, null, false, false, null }));
            }
            catch (Exception) { }
        }

        // ---------------------------------------------------------------- Wolf-Prefab (ZNetScene.Awake, wie PoVs Brood Bat)

        // Entscheidung des Nutzers 06.12.2026 („volles Leben“): PoV skaliert zahme Kreaturen (Config "Tamed creature strength",
        // Vorgabe 0,5, dazu die Biom-Leiter); der Wolf hatte dadurch etwa halbes Leben. Wie die Golems ist er jetzt ausgenommen.
        static bool pupLeftAlone;
        static void PupLeaveAlone()
        {
            if (pupLeftAlone) return;
            pupLeftAlone = true;
            try
            {
                Type t = AccessTools.TypeByName("Valheiman.Api.Creatures");
                MethodInfo m = t != null ? AccessTools.Method(t, "LeaveAlone", new[] { typeof(string), typeof(string) }) : null;
                if (m == null || !m.IsStatic) { WarnOnce("leavealone-pup", PupName + ": PoV Api.Creatures.LeaveAlone fehlt, PoV skaliert das Leben des Wolfs wie bei zahmen Kreaturen."); return; }
                m.Invoke(null, new object[] { PupPrefab, "PoV Gem Extensions" });
            }
            catch (Exception e) { Fail("LeaveAlone (" + PupName + ")", e); }
        }

        static void ScenePostfix(ZNetScene __instance)
        {
            try
            {
                if (__instance == null) return;
                PupLeaveAlone();
                GameObject have = __instance.GetPrefab(PupPrefab);
                if (have != null) { pupPrefab = have; return; }
                GameObject wolf = __instance.GetPrefab("Wolf");
                if (wolf == null || mContentPrefab == null) return;
                if (summonShelf == null)
                {
                    summonShelf = new GameObject("Senf_SummonShelf");
                    summonShelf.SetActive(false);
                    UnityEngine.Object.DontDestroyOnLoad(summonShelf);
                }
                GameObject go = UnityEngine.Object.Instantiate(wolf, summonShelf.transform);
                go.name = PupPrefab;
                Character c = go.GetComponent<Character>();
                if (c != null)
                {
                    c.m_faction = Character.Faction.PlayerSpawned;
                    c.m_name = PupName;
                    c.m_boss = false;
                }
                // keine Beute, keine Jungen; nach spaetestens 60 s weg, auch nach Neuladen (Trigger beim Rufen: Dauer des Effekts)
                CharacterDrop drop = go.GetComponent<CharacterDrop>();
                if (drop != null) UnityEngine.Object.DestroyImmediate(drop);
                Procreation proc = go.GetComponent<Procreation>();
                if (proc != null) UnityEngine.Object.DestroyImmediate(proc);
                CharacterTimedDestruction ctd = go.GetComponent<CharacterTimedDestruction>() ?? go.AddComponent<CharacterTimedDestruction>();
                ctd.m_triggerOnAwake = true;
                ctd.m_timeoutMin = ctd.m_timeoutMax = 60f;
                if (tMarkComp != null) go.AddComponent(tMarkComp); // PoV: Minion (schont Gebaeude, kein Ziel eigener Gems)
                mContentPrefab.Invoke(null, new object[] { go });
                pupPrefab = go;
                log.LogInfo(PupName + ": Prefab " + PupPrefab + " angelegt (Klon von Wolf).");
            }
            catch (Exception e) { Fail("Wolf-Prefab", e); }
        }

        // ---------------------------------------------------------------- Wirkung beim Besitzer des Ziels

        // Character.RPC_Damage (Prioritaet First): Biss des Wolfs als Grundschaden, dann Raven's Mark und Raven's Cry
        static void PackDamagePrefix(Character __instance, HitData hit)
        {
            if (__instance == null || hit == null) return;
            try
            {
                if (anyBite)
                {
                    Character a = hit.GetAttacker();
                    if (a != null && zoneZdo != null && a.gameObject.name.StartsWith(PupPrefab, StringComparison.Ordinal))
                    {
                        ZDO zdo = zoneZdo(a);
                        float bite = zdo != null ? zdo.GetFloat(BiteKey, 0f) : 0f;
                        if (bite > 0f)
                        {
                            float total = hit.m_damage.GetTotalDamage();
                            if (total > 0f) hit.m_damage.Modify(bite / total);
                            else hit.m_damage.m_slash = bite;
                        }
                    }
                }
                float k = 1f;
                if (anyCry) { float v; if (cryNow.TryGetValue(__instance, out v)) k *= 1f + v; }
                if (curseByDef.Count > 0) k *= 1f + Mathf.Max(0f, CurseOf(__instance, CurseMark));
                if (k != 1f) hit.m_damage.Modify(k);
            }
            catch (Exception e) { Fail("Schaden 1.6.0", e); }
        }

        // Thirsting Wound: nach Ruestung und Resistenz (Character.ApplyDamage) heilt der Treffer den Angreifer
        static void ThirstPrefix(Character __instance, HitData hit)
        {
            if (__instance == null || hit == null || curseByDef.Count == 0) return;
            try
            {
                float v = CurseOf(__instance, CurseThirst);
                if (!(v > 0f)) return;
                Character a = hit.GetAttacker();
                if (a == null || ReferenceEquals(a, __instance) || a.IsDead()) return;
                float dmg = hit.GetTotalDamage();
                if (dmg > 0f) a.Heal(dmg * v, true);
            }
            catch (Exception e) { Fail("Thirsting Wound", e); }
        }

        // Hel's Grasp: jede Heilung beim Besitzer (Character.RPC_Heal, auch die Regeneration von BaseAI) wird kleiner
        static void GraspPrefix(Character __instance, ref float hp)
        {
            if (__instance == null || curseByDef.Count == 0 || !(hp > 0f)) return;
            try
            {
                float v = CurseOf(__instance, CurseGrasp);
                if (v > 0f) hp *= Mathf.Clamp01(1f - v);
            }
            catch (Exception e) { Fail("Hel's Grasp", e); }
        }

        static MethodInfo mCurseAny;

        static float CurseOf(Character c, string id)
        {
            if (mCurseOf == null) return 0f;
            if (mCurseAny != null && !(bool)mCurseAny.Invoke(null, new object[] { c })) return 0f;
            return Convert.ToSingle(mCurseOf.Invoke(null, new object[] { c, id }));
        }

        // ---------------------------------------------------------------- Einbau (aus InitPack)

        static string InitEffects(Harmony harmony, List<string> failed, Type tRuntime, Type tHits)
        {
            pups = new List<Character>();
            pupWatch = new List<PupSeen>();
            cryNow = new Dictionary<Character, float>();
            Type tCast = AccessTools.TypeByName("PassiveTree.Gems.GemCast");
            Type tEvent = AccessTools.TypeByName("PassiveTree.Gems.GemEvent");
            Type tWave = AccessTools.TypeByName("PassiveTree.WaveFx");
            Type tAuras = AccessTools.TypeByName("PassiveTree.Gems.GemAuras");
            Type tWard = AccessTools.TypeByName("PassiveTree.AppliedWard");
            Type tContent = AccessTools.TypeByName("PassiveTree.Content");
            Type tMinions = AccessTools.TypeByName("PassiveTree.Minions");
            Type tDiff = AccessTools.TypeByName("PassiveTree.EnemyDifficulty");
            Type tBonus = AccessTools.TypeByName("PassiveTree.CreatureBonuses");
            Type tProgress = AccessTools.TypeByName("PassiveTree.Progress");
            Type tCurses = AccessTools.TypeByName("PassiveTree.Gems.Curses");
            Type tMods = fNodeMods != null ? fNodeMods.FieldType : null;
            if (tEvent != null)
            {
                fEvTarget = PovField(tEvent, "Target");
                fEvPos = PovField(tEvent, "Pos");
                fEvWeapon = PovField(tEvent, "Weapon");
                fEvHitDamage = PovField(tEvent, "HitDamage");
                fEvIncoming = PovField(tEvent, "Incoming");
                fEvHasHit = PovField(tEvent, "HasHit");
                fEvHasIncoming = PovField(tEvent, "HasIncoming");
            }
            if (tMods != null)
            {
                if (fDamageMore == null) fDamageMore = PovField(tMods, "DamageMore");
                if (fCooldownMore == null) fCooldownMore = PovField(tMods, "CooldownMore");
                fMinionDamageMore = PovField(tMods, "MinionDamageMore");
            }
            if (tRuntime != null)
            {
                mHeart = AccessTools.Method(tRuntime, "Heart");
                mPaySelf = AccessTools.Method(tRuntime, "PaySelf", new[] { typeof(Player), typeof(List<float>) });
            }
            if (tCast != null)
            {
                mCastRadius = AccessTools.Method(tCast, "Radius", new[] { tNode, typeof(float) });
                mCastWith = AccessTools.Method(tCast, "With", new[] { tNode });
            }
            if (tWave != null)
            {
                tCue = tWave.GetNestedType("Cue", BindingFlags.Public | BindingFlags.NonPublic);
                if (tCue != null)
                {
                    mWaveArea = AccessTools.Method(tWave, "Area", new[] { tCue, typeof(Vector3), typeof(Vector3), typeof(float) });
                    mWavePlay = AccessTools.Method(tWave, "Play", new[] { tCue, typeof(Vector3), typeof(Vector3), typeof(float) });
                }
            }
            if (tAuras != null)
            {
                mReceived = AccessTools.Method(tAuras, "Received", new[] { typeof(long), typeof(string), typeof(string), typeof(float) });
                mEncode = tMod != null ? AccessTools.Method(tAuras, "Encode", new[] { tMod.MakeArrayType() }) : null;
            }
            Type tTimed = AccessTools.TypeByName("PassiveTree.TimedStatus");
            if (tTimed != null)
                foreach (MethodInfo m in tTimed.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                    if (m.Name == "Show" && m.GetParameters().Length >= 10 && m.GetParameters()[4].ParameterType == typeof(float)) { mStatusShow = m; break; } // 2.2.0: ab PoV 7.1.0 mit "string wiki" (11)
            Type tArt = AccessTools.TypeByName("PassiveTree.Gems.GemArt");
            if (tArt != null) mStatusKey = AccessTools.Method(tArt, "StatusKey", new[] { tGemDef });
            if (tWard != null) mWardGrant = AccessTools.Method(tWard, "Grant", new[] { typeof(Character), typeof(SE_Shield), typeof(float), typeof(float) });
            if (tContent != null) mContentPrefab = AccessTools.Method(tContent, "Prefab", new[] { typeof(GameObject) });
            if (tMinions != null) tMarkComp = tMinions.GetNestedType("Mark", BindingFlags.Public | BindingFlags.NonPublic);
            if (tDiff != null)
            {
                mDiffEnsure = AccessTools.Method(tDiff, "Ensure", new[] { typeof(Character) });
                mDiffScaled = AccessTools.Method(tDiff, "SetScaledMaxHealth", new[] { typeof(Character), typeof(float) });
            }
            if (tProgress != null)
            {
                mProgressCur = AccessTools.PropertyGetter(tProgress, "Current");
                fProgressStats = PovField(tProgress, "Stats");
                if (tBonus != null && fProgressStats != null)
                {
                    mMinionHealth = AccessTools.Method(tBonus, "MinionHealthFactor", new[] { fProgressStats.FieldType });
                    mMinionDamage = AccessTools.Method(tBonus, "MinionDamageIncrease", new[] { fProgressStats.FieldType }); // 2.0.3
                }
            }
            if (tCurses != null) mCurseAny = AccessTools.Method(tCurses, "Any", new[] { typeof(Character) });
            statAttackSpeed = ParseStat("AttackSpeedPct");
            statMoveSpeed = ParseStat("MoveSpeedPct");
            statDamage = ParseStat("DamagePct");
            statHealing = ParseStat("HealingEffectPct");
            InitShafts(harmony, tRuntime, tCast, tEvent, failed); // Stufe 4: Hail of Shafts
            // 2.0.4: Thunder Circle neben PoVs Will of Thunder. Abfragen wie PoV selbst (StormLord.Tick): GemGrants.Working(ThunderWill)
            // = verliehener Gem arbeitet auf dem Board; StormLord.Wet = nass (netzwerkfest ueber DamageNet).
            Type tStorm = AccessTools.TypeByName("PassiveTree.StormLord");
            Type tGrants = AccessTools.TypeByName("PassiveTree.Gems.GemGrants");
            thunderWillStat = ParseStat("ThunderWill");
            if (tStorm != null) mStormWet = AccessTools.Method(tStorm, "Wet", new[] { typeof(Character) });
            if (tGrants != null && tStat != null) mGrantWorking = AccessTools.Method(tGrants, "Working", new[] { tStat });
            if (mGrantWorking != null && mGrantWorking.ReturnType != typeof(bool)) mGrantWorking = null;
            if (mGrantWorking == null || thunderWillStat == null)
                failed.Add("PoV GemGrants.Working/ThunderWill fehlt (Thunder Circle laesst nasse Gegner immer aus)");
            // 2.0.5: "+Gem-Level" aus dem Baum fuer Gems mit Hoechstrang 5 wie PoVs GemLevels.Bonus (ChipsOf + StatSet.Get)
            Type tLevels = AccessTools.TypeByName("PassiveTree.Gems.GemLevels");
            Type tStatSet = AccessTools.TypeByName("PassiveTree.StatSet");
            mChipsOf = tLevels != null && tGemDef != null ? AccessTools.Method(tLevels, "ChipsOf", new[] { tGemDef }) : null;
            mStatGetChips = mChipsOf != null && tStatSet != null && tStat != null
                ? AccessTools.Method(tStatSet, "Get", new[] { tStat, mChipsOf.ReturnType }) : null;
            if (mStatGetChips != null && mStatGetChips.ReturnType != typeof(float)) mStatGetChips = null;
            statGemLevel = ParseStat("GemLevel");
            if (mChipsOf == null || mStatGetChips == null || statGemLevel == null || mProgressCur == null || fProgressStats == null)
                failed.Add("PoV GemLevels.ChipsOf/StatSet.Get/Stat GemLevel fehlt (kein +Gem-Level aus dem Baum fuer Auren, Supports, Trigger)");

            int before = failed.Count;
            bool core = mRun != null && mDeal != null && mWeaponBase != null && mEnemiesNear != null && fEvTarget != null && fEvPos != null &&
                        fEvWeapon != null && mCatValue != null && mDefP != null;
            if (effectByDef.Count > 0)
            {
                if (core)
                {
                    effectsWorking = effectByDef.Count;
                    // RunPrefix (Pack) ist schon an GemRuntime.Run, wenn es Effekt-Supports gibt; sonst hier anhaengen
                    if (!runPatched) Try(failed, "GemRuntime.Run (Effekte)", delegate { harmony.Patch(mRun, Hm("RunPrefix"), Hm("RunPostfix")); runPatched = true; });
                }
                else failed.Add("GemRuntime/GemEvent/GemHits fehlt (Effekte 1.6.0 ohne Wirkung)");
                if (mContentPrefab != null)
                {
                    MethodInfo mSceneAwake = AccessTools.Method(typeof(ZNetScene), "Awake");
                    if (mSceneAwake != null) Try(failed, "ZNetScene.Awake (Wolf)", delegate { harmony.Patch(mSceneAwake, null, Hm("ScenePostfix")); });
                    if (ZNetScene.instance != null) ScenePostfix(ZNetScene.instance);
                }
                else failed.Add("PoV Content.Prefab fehlt (Fenrir's Pup ruft keinen Wolf)");
                if (mWardGrant == null) failed.Add("PoV AppliedWard.Grant fehlt (Rune Ward ohne Wirkung)");
                if (mReceived == null || mEncode == null) failed.Add("PoV GemAuras.Received/Encode fehlt (Swift Fury ohne Wirkung)");
            }
            string ghosts = effectByDef.Count > 0 ? InitGhosts(harmony, failed) : "Geisterwaffen 0"; // Stufe 5
            string gems22 = InitGems22(harmony, failed); // 2.2.0
            string gems23 = InitGems23(harmony, failed); // 2.3.0
            // >>> 2.3 Stufe B: Einbau der Stufe (z. B. InitGems23B(harmony, failed);) (nur zwischen diesen zwei Zeilen einfuegen)
            log.LogInfo(InitGems23B(harmony, failed)); // 2.3.0 Stufe B: Herolde, Golems, Ember Wights
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: Einbau der Stufe (z. B. InitGems23B(harmony, failed);) (nur zwischen diesen zwei Zeilen einfuegen)
            InitGems23C(harmony, failed); // acht Waffen-Techniken und Starkad's Fury (Gems23C.cs)
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: Einbau der Stufe (z. B. InitGems23B(harmony, failed);) (nur zwischen diesen zwei Zeilen einfuegen)
            log.LogInfo(InitGems23D(harmony, failed) + "."); // Fallen und Totems (Gems23D.cs)
            // <<< 2.3 Stufe D
            MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage", new[] { typeof(long), typeof(HitData) });
            MethodInfo mApply = AccessTools.Method(typeof(Character), "ApplyDamage");
            MethodInfo mRpcHeal = AccessTools.Method(typeof(Character), "RPC_Heal", new[] { typeof(long), typeof(float), typeof(bool) });
            if (mRpcDamage != null)
            {
                var first = Hm("PackDamagePrefix");
                first.priority = Priority.First;
                Try(failed, "Character.RPC_Damage (1.6.0)", delegate { harmony.Patch(mRpcDamage, first); });
                anyBite = pupPrefab != null || mContentPrefab != null;
            }
            else failed.Add("Character.RPC_Damage fehlt (" + DeathMarkName + ", " + WarCryName + ", Wolfsbiss ohne Wirkung)");
            if (curseByDef.Count > 0)
            {
                if (mApply != null) Try(failed, "Character.ApplyDamage (Thirsting Wound)", delegate { harmony.Patch(mApply, Hm("ThirstPrefix")); });
                else failed.Add("Character.ApplyDamage fehlt (Thirsting Wound ohne Wirkung)");
                if (mRpcHeal != null) Try(failed, "Character.RPC_Heal (Hel's Grasp)", delegate { harmony.Patch(mRpcHeal, Hm("GraspPrefix")); });
                else failed.Add("Character.RPC_Heal fehlt (Hel's Grasp ohne Wirkung)");
                if (mCurseOf == null) failed.Add("Curses.Of fehlt (neue Flueche ohne Wirkung)");
            }
            return "Effekte " + effectsWorking + "/" + Effects.Length + ", Flueche " + curseByDef.Count + "/" + CurseSpecs.Length +
                   (failed.Count > before ? " (teilweise)" : "") + ", Quiet Mind " + (quietDef != null ? "an" : "AUS") +
                   ", Tempered Facet " + (temperDef != null ? "an (+" + TemperBonus + " Level)" : "AUS") + ", " + ghosts + ", " + gems22 + ", " + gems23;
        }

        static object ParseStat(string name)
        {
            if (tStat == null) return null;
            try { return StatOf(name); } // 2.2.0: alte und neue Attributnamen
            catch (Exception) { return null; }
        }
    }
}

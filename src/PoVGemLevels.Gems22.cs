// PoV Gem Extensions 2.2.0 (05.12.2026, Wunsch des Nutzers ueber den Hauptchat: "Mach noch weitere Skill Gems, interpretiere
// selber was diese machen, ich gebe dir nur die Namen"): neun neue Skill-Gems. Entwurf und Werte: Docs\SkillGems-2.2-Entwurf.md.
// - Angriffe (PoV-Rolle Technique, gebaut wie PoVs Final Palm): Mjoelnir (Keulen) und Bjoern's Ironfist (Faeuste). GemDef ueber
//   HandSkills.Gem, Angriff ueber AltAttacks.Provider (HandSkills.Technique, AltAttacks.Add); PoV multipliziert den Angriff mit
//   GemDef.WeaponDamage (AltAttacks.Get). Die Sonderwirkung kommt beim Angreifer in Character.Damage (AltAttacks.MadeBy des
//   laufenden Angriffs), Folgetreffer erst im naechsten Update (kein Damage im Damage).
// - Zauber (Effekte ueber RunOwn wie Stufe 2): Odin's Wrath, Black Hole, Freya's Touch, Astrid's Lead (Tag Movement).
// - Trigger: Ragnar's Destiny (Ereignis 112 beim Besitzer des Gegners, RPC zum Angreifer wie On Stagger).
// - Flueche: Doom und Damnation, Wirkung beim Besitzer des Ziels (wie Thirsting Wound/Hel's Grasp).
// Je Ausloesung eine Zeile "[Gem-Diag]" im Log (Gem, Level/Wert, Weg, Treffer, Schaden, Kosten).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten

        const string MjolnirId = "senf-tech-mjolnir", IronfistId = "senf-tech-ironfist", OdinId = "senf-odins-wrath",
                     HoleId = "senf-black-hole", FreyaId = "senf-freyas-touch", AstridId = "senf-astrids-lead",
                     DestinyId = "senf-ragnars-destiny", CurseDoom = "senf-curse-doom", CurseDamn = "senf-curse-damnation";
        const int SlotAlt = 2;                                  // PoV ActionSlot.AltAttack
        const int SubClubs = 26, SubFists = 37, SubAltAttack = 12; // PoV Subject
        const float DoomRadius = 4f, DamnRadius = 5f, DamnBurstFactor = 1.5f, DamnCap = 0.25f, HolePulse = 0.5f, StrikeGap = 0.5f;

        sealed class TechSpec
        {
            public readonly string Id, Name, Weapons, Anim, Glyph, Text, Flavor;
            public readonly long Tags;
            public readonly int[] Chips;
            public readonly float WeaponDamage, AnimSpeed;
            public readonly List<string> Params = new List<string>();
            public readonly List<float> Values = new List<float>();
            public readonly List<bool> Pcts = new List<bool>();
            public TechSpec(string id, string name, string weapons, long tags, int[] chips, float weaponDamage, string anim, float animSpeed,
                            string glyph, string text, string flavor)
            {
                Id = id; Name = name; Weapons = weapons; Tags = tags; Chips = chips; WeaponDamage = weaponDamage; Anim = anim;
                AnimSpeed = animSpeed; Glyph = glyph; Text = text; Flavor = flavor;
            }
            public TechSpec N(string param, float value, bool pct) { Params.Add(param); Values.Add(value); Pcts.Add(pct); return this; }
            // 2.3 Stufe C (additiv): Platz der Technik (PoV ActionSlot), Standard wie bisher der Alternativangriff
            public int Slot = SlotAlt;
            public TechSpec S(int slot) { Slot = slot; return this; }
        }

        // Tags: Damage 1, Hit 2, Area 4, Knockback 256, Lightning 1024, Physical 8192, Attack 1048576, Strike 134217728.
        // 2.2.2: Mjoelnir mit Area (Entscheidung des Nutzers 06.12.2026): die Sprungweite waechst unter PoV 7.2 weiter mit Flaeche.
        static readonly TechSpec[] Techs =
        {
            new TechSpec(MjolnirId, "Mjölnir", "Clubs", 1 | 2 | 4 | 1024 | 1048576 | 134217728, new[] { SubClubs, SubAltAttack }, 1.1f,
                         "mace_secondary", 1f, "v2:shock",
                         "Your alternative attack with a club becomes Mjölnir's blow. It calls lightning onto the enemy it hits: {bolt} " +
                         "of the blow's damage as lightning damage, raised once more by your damage bonuses. The lightning leaps on to up to {chains} more enemies within {range} m.",
                         "Thrown or swung, it always finds its way home.")
                .N("bolt", 0.4f, true).N("chains", 2f, false).N("range", 6f, false),
            // 2.3.0: Tag Melee (34359738368) wie PoVs eigene Faust-Technik Final Palm (GemCatalog.MeleeSkills). Ohne es passt unter PoV 7.2
            // kein Nahkampf-Support (Ancestor's Strike, Combo Culmination, Splintering Blow). Mjoelnir bleibt ohne: mit Tag Area zaehlt
            // sein Schlag bei PoV nicht als Nahkampftreffer (HitKinds.IsMeleeAttackHit), die Supports passten und taeten nichts.
            new TechSpec(IronfistId, "Björn's Ironfist", "Fists", 1 | 2 | 256 | 8192 | 1048576 | 134217728 | TagMelee, new[] { SubFists, SubAltAttack }, 1.6f,
                         "unarmed_attack1", 0.8f, "v2:fists",
                         "Your alternative attack with fists becomes a slow, crushing blow. Enemies other than bosses stagger and are " +
                         "thrown back. An enemy that is already staggering takes {crush} more damage from it.",
                         "Björn never needed an axe to open a door.")
                .N("crush", 0.5f, true).N("push", 30f, false),
            // >>> 2.3 Stufe B: TechSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: TechSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // Platz Angriff (S(SlotAttack)): der Angriff der Waffe bleibt (Kopie des eigenen Erstangriffs), die Wirkung haengt am Treffer.
            // Tag Melee nur ohne Area (sonst zaehlen die Hiebe bei PoV nicht als Nahkampftreffer): Surtr's Strike deshalb ohne Area.
            new TechSpec(ThunderId, "Thunder Shaft", "Bows", 1 | 2 | TagProjectile | TagLightning | TagAttack, new[] { SubBows, SubPrimary }, 0.9f,
                         "", 1f, "v2:shock",
                         "Your bow attack stays as it is. When a shot from it hits an enemy, lightning leaps from it to up to {targets} other " +
                         "enemies within {radius} m, each for {share} of the shot as lightning damage.",
                         "The string hums, and the sky answers.")
                .S(SlotAttack).N("targets", 3f, false).N("share", 0.5f, true).N("radius", 6f, false),
            new TechSpec(HraesId, "Hraesvelg's Arrow", "Bows", 1 | 2 | TagArea | TagProjectile | TagEthereal | TagAttack, new[] { SubBows, SubAltAttack }, 0.8f,
                         "bow_fire", 1f, "v2:bow",
                         "Your alternative attack with a bow looses an arrow at once, without drawing. Where it lands it bursts into {count} " +
                         "ethereal arrows that fly outward in a circle, each for {share} of the shot.",
                         "Where the corpse-eater beats his wings, the wind is full of feathers.")
                .N("count", 6f, false).N("share", 0.4f, true),
            new TechSpec(GungnirId, "Gungnir's Flight", "Spears", 1 | 2 | TagArea | TagProjectile | TagLightning | TagEthereal | TagAttack,
                         new[] { SubSpears, SubAltAttack }, 1f, "", 1f, "v2:throwing",
                         "Your alternative attack with a spear throws an ethereal copy of it; the spear stays in your hand. Where the copy " +
                         "strikes, lightning hits up to {targets} enemies within {radius} m, each for {share} of the spear's base damage as lightning damage.",
                         "It never misses, and it never stays away.")
                .N("targets", 4f, false).N("radius", 8f, false).N("share", 0.6f, true),
            new TechSpec(FylgjaId, "Fylgja Blade", "Swords", 1 | 2 | TagProjectile | TagPhysical | TagEthereal | TagAttack, new[] { SubSwords, SubAltAttack }, 0.7f,
                         "throw_bomb", 1f, "v2:throwing",
                         "Your alternative attack with a sword throws an ethereal copy of it {range} m ahead; the sword stays in your hand. " +
                         "The copy hits every enemy in its path, slows down, then returns to you and hits them once more.",
                         "Your fylgja walks ahead of you, and she is armed.")
                .N("range", 14f, false),
            new TechSpec(RimeEdgeId, "Rime Edge", "Swords, Knives", 1 | 2 | TagProjectile | TagCold | TagMelee | TagAttack, new[] { SubSwords, SubKnives, SubPrimary }, 1f,
                         "", 1f, "v2:cold",
                         "Your attacks with swords and knives stay as they are. Each blow that hits also sends {count} ice splinters onward. " +
                         "They pierce and hit other enemies within {range} m for {share} of the blow as frost damage.",
                         "The edge is gone before the cold is.")
                .S(SlotAttack).N("count", 3f, false).N("share", 0.35f, true).N("range", 12f, false),
            new TechSpec(SurtrId, "Surtr's Strike", "One-handed swords, axes and clubs", 1 | 2 | TagProjectile | TagFire | TagMelee | TagAttack,
                         new[] { SubSwords, SubAxes, SubClubs, SubOneHanded, SubPrimary }, 1f, "", 1f, "v2:fire",
                         "Your attacks with one-handed swords, axes and clubs stay as they are. Each blow that hits also hurls {count} balls " +
                         "of magma that land within {radius} m around the target. Each one burns enemies within {size} m for {share} of the " +
                         "blow as fire damage.",
                         "He swings once. The world burns for it.")
                .S(SlotAttack).N("count", 3f, false).N("share", 0.3f, true).N("radius", 5f, false).N("size", 1.5f, false),
            new TechSpec(HrimId, "Hrimthurs Maul", "Clubs", 1 | 2 | TagCold | TagMelee | TagStrike | TagAttack, new[] { SubClubs, SubPrimary }, 1f,
                         "", 1f, "v2:cold",
                         "Your attacks with clubs stay as they are, but {conv} of their physical damage is dealt as frost damage instead, " +
                         "which builds up chill. The last blow of a combo makes an enemy that is already frozen shatter for {share} of the " +
                         "blow as extra frost damage.",
                         "The frost giants do not knock twice.")
                .S(SlotAttack).N("conv", 0.4f, true).N("share", 0.8f, true),
            new TechSpec(JokullId, "Jökull's Fall", "Sledges and two-handed clubs", 1 | 2 | TagArea | TagCold | TagSlam | TagAttack,
                         new[] { SubClubs, SubTwoHanded, SubAltAttack }, 1f, "swing_sledge", 1f, "v2:slam",
                         "Your alternative attack with a sledgehammer or two-handed club is a heavy slam in up to {stages} stages. It hits " +
                         "everything within {radius} m and deals the weapon's damage as frost. Press again within {delay} s to strike " +
                         "again: each further stage reaches {grow} m wider and deals {fall} less of the weapon's damage.",
                         "A glacier falls slowly. Then all at once.")
                .N("stages", 3f, false).N("radius", 3f, false).N("delay", 1f, false).N("grow", 1f, false).N("fall", 0.2f, true),
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: TechSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe D
        };

        // Zustand
        static readonly Dictionary<object, TechSpec> techByDef = new Dictionary<object, TechSpec>();
        static readonly Dictionary<string, TechSpec> techById = new Dictionary<string, TechSpec>();
        static readonly Dictionary<string, object> techDefById = new Dictionary<string, object>();
        static readonly Dictionary<string, object> techProvById = new Dictionary<string, object>();
        static MethodInfo mHandGem, mHandTech, mHandPlain, mHandIsFists, mNodeOfAttack, mCostOfNode, mCostOfAttack;
        static FieldInfo fProvAnimSpeed;
        static MethodInfo mAltMadeBy; // 2.4.0: aus MsStaves.cs hierher (auch Gems23C.cs)
        static FieldInfo fProvId;
        static FieldInfo fCurAttack; // Humanoid.m_currentAttack (C# 5: kein FieldRef)
        static bool destinyOn, doomOn, damnOn;
        static float lastStrikeAt = -10f;
        static readonly List<Action> gems22Pending = new List<Action>();

        // ---------------------------------------------------------------- rein (offline getestet)

        // Indizes der count naechsten Punkte zu at (stabil nach Abstand, dann Index)
        internal static List<int> NearestIdx(IList<Vector3> pts, Vector3 at, int count)
        {
            var idx = new List<int>();
            if (pts == null || count <= 0) return idx;
            for (int i = 0; i < pts.Count; i++) idx.Add(i);
            idx.Sort(delegate (int a, int b)
            {
                int c = (pts[a] - at).sqrMagnitude.CompareTo((pts[b] - at).sqrMagnitude);
                return c != 0 ? c : a.CompareTo(b);
            });
            if (idx.Count > count) idx.RemoveRange(count, idx.Count - count);
            return idx;
        }

        // Black Hole: GemHits.Deal stoesst in Richtung (Ziel - pos). Mit pos = Ziel + (Ziel - Mitte) zeigt der Stoss zur Mitte.
        internal static Vector3 PullFrom(Vector3 centre, Vector3 target)
        {
            Vector3 d = target - centre;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = Vector3.forward * 0.01f;
            return target + d;
        }

        // Astrid's Lead: Valheims Character.ApplyPushback(dir, f) setzt |m_pushForce| = f * Clamp01(1 + Ausruestung) / Masse * 2,5;
        // AddPushbackForce haelt dabei 20 m/s in Stossrichtung, UpdatePushback baut |m_pushForce| mit 100 je s ab.
        // Weg = 20 * |m_pushForce| / 100 = 0,2 * |m_pushForce|  ->  f = Weg * 5 * Masse / (2,5 * Clamp01(1 + Ausruestung)).
        // 2.2.5: Staerke von m_pushForce fuer einen Weg (Weg = 0,2 x |m_pushForce|, siehe oben), ohne Masse und Ausruestung:
        // der Stoss wird direkt gesetzt und ist fuer jeden Charakter so weit wie im Tooltip.
        internal static float DashForce(float metres) { return Mathf.Max(0f, metres) * 5f; }

        internal static float DashPush(float metres, float mass, float equipMod)
        {
            float k = Mathf.Max(0.05f, Mathf.Clamp01(1f + equipMod));
            return Mathf.Max(0f, metres) * 5f * Mathf.Max(0.01f, mass) / (2.5f * k);
        }

        internal static float DashMetres(float push, float mass, float equipMod)
        {
            float k = Mathf.Max(0.05f, Mathf.Clamp01(1f + equipMod));
            return 0.2f * push * k / Mathf.Max(0.01f, mass) * 2.5f;
        }

        // Damnation: Seelenbrand je Gegner = Fluchwert x 1,5 des maximalen Lebens des Toten, hoechstens 25 % des eigenen.
        internal static float DamnBurst(float deadMaxHp, float curse, float victimMaxHp)
        {
            float b = Mathf.Max(0f, deadMaxHp) * Mathf.Max(0f, curse) * DamnBurstFactor;
            return Mathf.Min(b, Mathf.Max(0f, victimMaxHp) * DamnCap);
        }

        // Bjoern's Ironfist: Faktor auf den Treffer
        internal static float IronfistFactor(bool staggering, float crush) { return staggering ? 1f + Mathf.Max(0f, crush) : 1f; }

        // Freya's Touch: Heilung je Sekunde
        internal static float HealPerSecond(float maxHp, float share, float seconds)
        {
            return seconds > 0f ? Mathf.Max(0f, maxHp) * Mathf.Max(0f, share) / seconds : 0f;
        }

        // ---------------------------------------------------------------- Defs (aus MakePackDefs)

        static void MakeTechDefs(List<object> fresh)
        {
            Type tHand = AccessTools.TypeByName("PassiveTree.Gems.HandSkills");
            Type tSlot = AccessTools.TypeByName("PassiveTree.Gems.ActionSlot");
            Type tSubject = AccessTools.TypeByName("PassiveTree.Subject");
            Type tModT = AccessTools.TypeByName("PassiveTree.Mod");
            mHandGem = tHand != null ? AccessTools.Method(tHand, "Gem") : null;
            if (mHandGem == null || tSlot == null || tSubject == null || tModT == null || mDefNum == null)
            {
                log.LogWarning("Angriffe 2.2.0 bleiben aus: HandSkills.Gem/ActionSlot/Subject fehlt in PoV.");
                return;
            }
            foreach (TechSpec t in Techs)
            {
                try
                {
                    object d = mCatFind.Invoke(null, new object[] { t.Id });
                    if (d == null)
                    {
                        Array chips = Array.CreateInstance(tSubject, t.Chips.Length);
                        for (int i = 0; i < t.Chips.Length; i++) chips.SetValue(Enum.ToObject(tSubject, t.Chips[i]), i);
                        d = mHandGem.Invoke(null, new object[] { t.Id, t.Name, Enum.ToObject(tSlot, t.Slot), t.Weapons, Enum.ToObject(tTag, t.Tags), // 2.3 Stufe C: t.Slot statt fest SlotAlt
                                                                 chips, t.Glyph, t.Text, t.WeaponDamage, Array.CreateInstance(tModT, 0) });
                        for (int i = 0; i < t.Params.Count; i++) mDefNum.Invoke(d, new object[] { t.Params[i], t.Values[i], t.Pcts[i] });
                        if (fDefFlavor != null) fDefFlavor.SetValue(d, t.Flavor);
                        if (fDefNotInDrops != null) fDefNotInDrops.SetValue(d, false);
                        Unlock(d);
                        fresh.Add(d);
                    }
                    packFresh.Add(new KeyValuePair<object, object>(t, d));
                }
                catch (Exception e) { Fail("Angriff " + t.Id, e); }
            }
        }

        // ---------------------------------------------------------------- Einbau (aus InitEffects)

        static string InitGems22(Harmony harmony, List<string> failed)
        {
            int before = failed.Count;
            Type tHand = AccessTools.TypeByName("PassiveTree.Gems.HandSkills");
            Type tAltT = AccessTools.TypeByName("PassiveTree.AltAttacks");
            Type tProv = AccessTools.TypeByName("PassiveTree.AltAttacks+Provider");
            Type tTech = AccessTools.TypeByName("PassiveTree.Gems.GemTechniques");
            Type tCost = AccessTools.TypeByName("PassiveTree.Gems.GemCost");
            Type tNodeT = AccessTools.TypeByName("PassiveTree.Gems.Node");
            if (tHand != null)
            {
                mHandTech = AccessTools.Method(tHand, "Technique");
                mHandPlain = AccessTools.Method(tHand, "Plain", new[] { typeof(Attack) });
                mHandIsFists = AccessTools.Method(tHand, "IsFists", new[] { typeof(ItemDrop.ItemData) });
            }
            if (tAltT != null && mAltMadeBy == null) mAltMadeBy = AccessTools.Method(tAltT, "MadeBy", new[] { typeof(Attack) });
            if (tProv != null) { fProvId = PovField(tProv, "Id"); fProvAnimSpeed = PovField(tProv, "AnimSpeed"); }
            if (tTech != null && tProv != null) mNodeOfAttack = AccessTools.Method(tTech, "NodeOfAttack", new[] { typeof(Attack), tProv, typeof(ItemDrop.ItemData) });
            if (tCost != null)
            {
                if (tNodeT != null) mCostOfNode = AccessTools.Method(tCost, "Of", new[] { tNodeT });
                mCostOfAttack = AccessTools.Method(tCost, "OfAttack", new[] { typeof(Attack), typeof(ItemDrop.ItemData), typeof(bool) });
            }
            fCurAttack = PovField(typeof(Humanoid), "m_currentAttack");

            // Angriffe: Provider wie PoVs Final Palm
            int provs = 0;
            MethodInfo mAdd = AltAddOf(tAltT, tProv); // 2.4.0: PoV 7.4.0 hat Add(Provider, bool refresh = true)
            if (techByDef.Count > 0)
            {
                if (mHandTech == null || mAdd == null || mAltMadeBy == null || fProvId == null || fCurAttack == null)
                    failed.Add("PoV HandSkills.Technique/AltAttacks.Add/MadeBy fehlt (Mjoelnir und Ironfist ohne Angriff)");
                else
                {
                    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(tAltT.TypeHandle);
                    foreach (TechSpec t in techByDef.Values)
                    {
                        TechSpec spec = t;
                        Func<ItemDrop.ItemData, bool> weapon = spec.Id == IronfistId ? (Func<ItemDrop.ItemData, bool>)TechFists : TechClubs;
                        Func<ItemDrop.ItemData, Attack, Attack> make = delegate (ItemDrop.ItemData it, Attack own) { return TechMake(spec, own); };
                        bool primary = false;
                        // 2.3 Stufe C (additiv): die acht Techniken aus Gems23C.cs bringen Waffenregel, Angriff und Platz selbst mit
                        if (IsTechC(spec.Id))
                        {
                            weapon = delegate (ItemDrop.ItemData it) { return TechWeaponC(spec.Id, it); };
                            make = delegate (ItemDrop.ItemData it, Attack own) { return TechMakeC(spec, it, own); };
                            primary = spec.Slot == SlotAttack;
                        }
                        Try(failed, "Provider " + spec.Id, delegate
                        {
                            object prov = mHandTech.Invoke(null, new object[] { spec.Id, primary, weapon, make });
                            if (fProvAnimSpeed != null && spec.AnimSpeed > 0f && spec.AnimSpeed != 1f)
                            {
                                float s = spec.AnimSpeed;
                                fProvAnimSpeed.SetValue(prov, (Func<Attack, float>)delegate (Attack a) { return s; });
                            }
                            mAdd.Invoke(null, PadArgs(mAdd, new object[] { prov }));
                            mustAltAdd = true; // 2.4.2: Pflichtziel AltAttacks.Add gebunden (MustCheck)
                            techProvById[spec.Id] = prov;
                            provs++;
                        });
                    }
                    MethodInfo mDamage = AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) });
                    if (mDamage != null) Try(failed, "Character.Damage (Angriffe 2.2.0)", delegate { harmony.Patch(mDamage, Hm("TechDamagePrefix")); });
                    else failed.Add("Character.Damage fehlt (Mjoelnir und Ironfist ohne Sonderwirkung)");
                }
            }

            // Flueche und Trigger beim Besitzer des Ziels
            doomOn = damnOn = destinyOn = false;
            foreach (KeyValuePair<object, CurseSpec> kv in curseByDef)
            {
                if (kv.Value.Id == CurseDoom) doomOn = true;
                if (kv.Value.Id == CurseDamn) damnOn = true;
            }
            foreach (KeyValuePair<object, TriggerSpec> kv in triggerByDef) if (kv.Value.Id == DestinyId) destinyOn = true;
            MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage", new[] { typeof(long), typeof(HitData) });
            MethodInfo mApply = AccessTools.Method(typeof(Character), "ApplyDamage");
            MethodInfo mOnDeath = AccessTools.Method(typeof(Character), "OnDeath");
            if (doomOn || damnOn || destinyOn)
            {
                if (mRpcDamage != null)
                {
                    var first = Hm("Gems22RpcPrefix");
                    first.priority = Priority.First;
                    Try(failed, "Character.RPC_Damage (2.2.0)", delegate { harmony.Patch(mRpcDamage, first, Hm("Gems22RpcPostfix")); });
                }
                else failed.Add("Character.RPC_Damage fehlt (Damnation, Ragnar's Destiny ohne Wirkung)");
            }
            if (doomOn)
            {
                if (mApply != null) Try(failed, "Character.ApplyDamage (Doom)", delegate { harmony.Patch(mApply, Hm("DoomApplyPrefix")); });
                else failed.Add("Character.ApplyDamage fehlt (Doom speichert nichts)");
            }
            if (doomOn || damnOn)
            {
                if (mOnDeath != null) Try(failed, "Character.OnDeath (Doom, Damnation)", delegate { harmony.Patch(mOnDeath, Hm("Gems22DeathPrefix")); });
                else failed.Add("Character.OnDeath fehlt (Doom/Damnation ohne Ausbruch beim Tod)");
            }
            return "Skill-Gems 2.2.0: Angriffe " + provs + "/" + Techs.Length + ", Doom " + (doomOn ? "an" : "AUS") + ", Damnation " +
                   (damnOn ? "an" : "AUS") + ", Ragnar's Destiny " + (destinyOn ? "an" : "AUS") + (failed.Count > before ? " (teilweise)" : "");
        }

        static bool TechClubs(ItemDrop.ItemData it)
        {
            return it != null && it.m_shared != null && it.m_shared.m_skillType == Skills.SkillType.Clubs;
        }

        static bool TechFists(ItemDrop.ItemData it)
        {
            if (it == null || it.m_shared == null) return false;
            if (mHandIsFists != null)
            {
                try { return (bool)mHandIsFists.Invoke(null, new object[] { it }); }
                catch (Exception) { }
            }
            return it.m_shared.m_skillType == Skills.SkillType.Unarmed;
        }

        // Angriff aus dem eigenen Alternativangriff der Waffe (Keule: ihr schwerer Schlag; ohne eigenen Alternativangriff wie ein
        // Streitkolben), Faeuste: ein einzelner Hieb wie PoVs Final Palm.
        static Attack TechMake(TechSpec t, Attack own)
        {
            if (own == null) return null;
            Attack a = null;
            if (mHandPlain != null) { try { a = mHandPlain.Invoke(null, new object[] { own }) as Attack; } catch (Exception) { a = null; } }
            if (a == null) a = own.Clone();
            bool fist = t.Id == IronfistId;
            if (fist || string.IsNullOrEmpty(a.m_attackAnimation))
            {
                a.m_attackAnimation = t.Anim;
                a.m_attackChainLevels = 0;
                a.m_attackRandomAnimations = 0;
                a.m_attackType = Attack.AttackType.Horizontal;
            }
            a.m_attackRange = Mathf.Max(a.m_attackRange, 2.2f);
            a.m_attackAngle = Mathf.Max(a.m_attackAngle, 60f);
            return a;
        }

        // ---------------------------------------------------------------- Angriffe: Treffer beim Angreifer

        static TechSpec TechOfAttack(Attack a, out object prov)
        {
            prov = null;
            if (a == null || mAltMadeBy == null || fProvId == null) return null;
            prov = mAltMadeBy.Invoke(null, new object[] { a });
            string id = prov != null ? fProvId.GetValue(prov) as string : null;
            TechSpec t;
            return id != null && techById.TryGetValue(id, out t) ? t : null;
        }

        static void TechDamagePrefix(Character __instance, HitData hit)
        {
            if (techById.Count == 0 || __instance == null || hit == null || fCurAttack == null) return;
            Player me = Player.m_localPlayer;
            if (me == null || ReferenceEquals(__instance, me) || hit.m_attacker != me.GetZDOID() || GemHit(hit)) return;
            try
            {
                Attack a = fCurAttack.GetValue(me) as Attack;
                object prov;
                TechSpec t = TechOfAttack(a, out prov);
                if (t == null) return;
                if (t.Id != MjolnirId && t.Id != IronfistId) return; // 2.3 Stufe C (additiv): andere Techniken haben eigene Treffer-Hooks, hier nur die zwei aus 2.2
                object def;
                if (!techDefById.TryGetValue(t.Id, out def)) return;
                ItemDrop.ItemData w = me.GetCurrentWeapon();
                object node = mNodeOfAttack != null ? mNodeOfAttack.Invoke(null, new object[] { a, prov, w }) : null;
                object gi = node != null ? nodeGem(node) : null;
                int rank = gi != null ? EffRank(gi) : 1;
                float blow = hit.GetTotalDamage();
                string cost = AttackCost(a, w);
                if (t.Id == IronfistId)
                {
                    bool stag = __instance.IsStaggering();
                    float k = IronfistFactor(stag, FxNow(def, "crush", rank, null, node, null));
                    if (k != 1f) hit.m_damage.Modify(k);
                    hit.m_pushForce = Mathf.Max(hit.m_pushForce, P(def, "push"));
                    Character target = __instance;
                    Vector3 dir = target.transform.position - me.transform.position;
                    dir.y = 0f;
                    if (!target.IsBoss()) gems22Pending.Add(delegate { if (target != null && !target.IsDead()) target.Stagger(dir.sqrMagnitude > 0.0001f ? dir.normalized : me.transform.forward); });
                    GemDiag(t.Name, rank, "Alternativangriff Faeuste (" + (a != null ? a.m_attackAnimation : "?") + ")", 1, blow * k,
                            cost + ", Ziel " + Utils.GetPrefabName(target.gameObject) + (stag ? ", taumelte: +" + Pct(k - 1f) : ", taumelte nicht") +
                            (target.IsBoss() ? ", Boss: kein Taumeln" : ", Taumeln + Rueckstoss " + P(def, "push").ToString("0")));
                    return;
                }
                // 2.2.4 (Variante B): der Keulenschlag zaehlt fuer Afterburn mit; der Blitz im naechsten Update legt die Flaeche aus
                // Schlag + Blitz (SupportFix.cs). PoV bekommt den Schlag unveraendert.
                if (t.Id == MjolnirId) ImpactBlow(node, __instance, blow);
                // Mjoelnir: ein Blitz je Schlag (der schwere Schlag trifft selten mehrere), im naechsten Update
                if (Time.time - lastStrikeAt < StrikeGap) return;
                lastStrikeAt = Time.time;
                float bolt = blow * FxNow(def, "bolt", rank, null, node, null);
                int chains = Mathf.Clamp(Mathf.RoundToInt(P(def, "chains")), 0, 10);
                float range = node != null ? Radius(node, P(def, "range")) : P(def, "range");
                Character first = __instance;
                string anim = a != null ? a.m_attackAnimation : "?";
                gems22Pending.Add(delegate { MjolnirStrike(me, first, bolt, chains, range, node, t.Name, rank, anim, blow, cost); });
            }
            catch (Exception e) { Fail("Angriff 2.2.0", e); }
        }

        static void MjolnirStrike(Player me, Character first, float bolt, int chains, float range, object node, string name, int rank,
                                  string anim, float blow, string cost)
        {
            if (me == null || first == null || mDeal == null || node == null) return;
            var d = new HitData.DamageTypes();
            d.m_lightning = bolt;
            var hitList = new List<Character>();
            Vector3 from = first.GetCenterPoint() + new Vector3(0.4f, 14f, 0.3f);
            if (!first.IsDead()) hitList.Add(first);
            if (chains > 0 && mEnemiesNear != null)
            {
                var near = mEnemiesNear.Invoke(null, new object[] { first.transform.position, range, me }) as IList;
                var cands = new List<Character>();
                var pts = new List<Vector3>();
                if (near != null)
                    foreach (object o in near)
                    {
                        var c = o as Character;
                        if (c == null || c.IsDead() || ReferenceEquals(c, first)) continue;
                        cands.Add(c); pts.Add(c.transform.position);
                    }
                foreach (int i in NearestIdx(pts, first.transform.position, chains)) hitList.Add(cands[i]);
            }
            Vector3 prev = from;
            int n = 0;
            foreach (Character c in hitList)
            {
                Vector3 at = c.GetCenterPoint();
                if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { prev, at }); } catch (Exception) { } }
                impactSkip = n++ > 0; // 2.2.3: Afterburn nur am Einschlag beim Hauptziel, Spruenge zaehlen nicht (SupportFix.cs)
                try { mDeal.Invoke(null, new object[] { c, me, d, at + Vector3.up, node, 0f, false }); }
                finally { impactSkip = false; }
                prev = at;
            }
            Wave(104, first.GetCenterPoint(), 1f, false); // StormBolt
            GemDiag(name, rank, "Alternativangriff Keule (" + anim + ")", hitList.Count, bolt * hitList.Count,
                    cost + ", Schlag " + blow.ToString("0") + ", Blitz je Ziel " + bolt.ToString("0.#") + " (Ziel + " + Mathf.Max(0, hitList.Count - 1) +
                    " Spruenge, " + range.ToString("0.#") + " m)");
        }

        static string AttackCost(Attack a, ItemDrop.ItemData w)
        {
            if (a == null) return "Ausdauer ?";
            float st = a.m_attackStamina, ei = a.m_attackEitr;
            if (mCostOfAttack != null)
            {
                try
                {
                    st = Convert.ToSingle(mCostOfAttack.Invoke(null, new object[] { a, w, false }));
                    ei = Convert.ToSingle(mCostOfAttack.Invoke(null, new object[] { a, w, true }));
                }
                catch (Exception) { }
            }
            return "Ausdauer " + st.ToString("0.#") + (ei > 0f ? ", Eitr " + ei.ToString("0.#") : "") + " (einmal je Angriff)";
        }

        static string Pct(float v) { return Mathf.RoundToInt(v * 100f) + " %"; }

        static void GemDiag(string gem, int level, string way, int hits, float damage, string rest)
        {
            log.LogInfo("[Gem-Diag] " + gem + " L" + level + ": Weg " + way + ", Treffer " + hits + ", Schaden " + damage.ToString("0.#") +
                        (string.IsNullOrEmpty(rest) ? "" : ", " + rest));
        }

        static string EffectCost(object node)
        {
            if (mCostOfNode == null || node == null) return "Kosten PoV ?";
            try { return "Kosten PoV " + Convert.ToSingle(mCostOfNode.Invoke(null, new[] { node })).ToString("0.#") + " (einmal je Ausloesung)"; }
            catch (Exception) { return "Kosten PoV ?"; }
        }

        // ---------------------------------------------------------------- Zauber (aus RunOwn)

        // Odin's Wrath: count Blitze in verschiedene Gegner um den Zielpunkt
        static void OdinsWrath(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            Vector3 pos = EvPos(ev);
            float r = Radius(e, P(def, "radius"));
            int count = Mathf.Clamp(Mathf.RoundToInt(P(def, "count")), 1, 12);
            var d = new HitData.DamageTypes();
            d.m_lightning = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            Heart(ref d, mods, me, self);
            var near = mEnemiesNear.Invoke(null, new object[] { pos, r, me }) as IList;
            var cands = new List<Character>();
            var pts = new List<Vector3>();
            if (near != null)
                foreach (object o in near)
                {
                    var c = o as Character;
                    if (c == null || c.IsDead()) continue;
                    cands.Add(c); pts.Add(c.transform.position);
                }
            List<int> pick = NearestIdx(pts, pos, count);
            foreach (int i in pick)
            {
                Character c = cands[i];
                Vector3 at = c.GetCenterPoint();
                if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { at + new Vector3(UnityEngine.Random.Range(-1f, 1f), 16f, UnityEngine.Random.Range(-1f, 1f)), at }); } catch (Exception) { } }
                mDeal.Invoke(null, new object[] { c, me, d, at + Vector3.up, e, 0f, true });
            }
            Wave(CueLinkStart, pos + Vector3.up * 0.6f, r, true);
            GemDiag("Odin's Wrath", rank, "Zauber ueber Trigger", pick.Count, d.GetTotalDamage() * pick.Count,
                    EffectCost(e) + ", Blitz je Ziel " + d.GetTotalDamage().ToString("0.#") + ", " + count + " Blitze, Radius " + r.ToString("0.#") + " m");
        }

        sealed class HoleState { public Vector3 Pos; public float Until, Next, Radius, Push; public HitData.DamageTypes D; public object Node; public Player Me; public int Rank, Pulses, Hits; public float Dealt; }

        // Black Hole: ein Loch je Spieler, Pulse alle 0,5 s im Update (Gems22Tick)
        static void BlackHole(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            if (G22Rt.hole != null) CloseHole("ersetzt");
            Vector3 pos = EvPos(ev);
            var d = new HitData.DamageTypes();
            d.m_spirit = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            Heart(ref d, mods, me, self);
            G22Rt.hole = new HoleState
            {
                Pos = pos, Until = Time.time + Mathf.Clamp(P(def, "duration"), 0.5f, 10f), Next = Time.time, Radius = Radius(e, P(def, "radius")),
                Push = P(def, "push"), D = d, Node = e, Me = me, Rank = rank
            };
            // 2.4.1: neues Aussehen (PoVGemLevels.HoleFx.cs) statt WhirlStart und GemCurse; ein RPC an alle, jeder Client zeichnet selbst
            HoleFxSend(pos, G22Rt.hole.Radius, G22Rt.hole.Until - Time.time);
            log.LogInfo("[Gem-Diag] Black Hole L" + rank + ": offen am Zielpunkt, " + (G22Rt.hole.Until - Time.time).ToString("0.#") + " s, Radius " +
                        G22Rt.hole.Radius.ToString("0.#") + " m, Geist je Puls " + d.GetTotalDamage().ToString("0.#") + ", " + EffectCost(e));
        }

        static void HoleTick()
        {
            HoleState h = G22Rt.hole;
            if (h == null) return;
            // 2.4.1: der Tod des Wirkenden ist ein vorzeitiges Ende (das Bild stuerzt dann bei allen ein); Werte und Pulse wie bisher
            if (h.Me == null || h.Me.IsDead()) { CloseHole("Tod"); return; }
            if (Time.time > h.Until) { CloseHole("Ende"); return; }
            if (Time.time < h.Next) return;
            h.Next = Time.time + HolePulse;
            h.Pulses++;
            var near = mEnemiesNear.Invoke(null, new object[] { h.Pos, h.Radius, h.Me }) as IList;
            if (near != null)
                foreach (object o in near)
                {
                    var c = o as Character;
                    if (c == null || c.IsDead()) continue;
                    mDeal.Invoke(null, new object[] { c, h.Me, h.D, PullFrom(h.Pos, c.GetCenterPoint()), h.Node, h.Push, true });
                    h.Hits++;
                    h.Dealt += h.D.GetTotalDamage();
                }
            // 2.4.1: kein WhirlTick mehr (der Puls-Ring laeuft im Bild von selbst im Takt von HolePulse)
        }

        static void CloseHole(string why)
        {
            HoleState h = G22Rt.hole;
            G22Rt.hole = null;
            if (h == null) return;
            // 2.4.1: am regulaeren Ende endet das Bild von selbst; vorzeitig ("ersetzt", "Tod") stuerzt es auf Zuruf ein
            if (why != "Ende") HoleFxSend(h.Pos, 0f, 0f);
            GemDiag("Black Hole", h.Rank, "Zauber ueber Trigger (" + why + ", " + h.Pulses + " Pulse)", h.Hits, h.Dealt,
                    "Sog " + h.Push.ToString("0") + " je Puls");
        }

        sealed class HealState { public float Until, Next, Share, Seconds, Radius; public Player Me; public int Rank, Ticks; public float Healed; }

        // Freya's Touch: Heilung ueber die Dauer (je Sekunde), eine neue Ausloesung beginnt neu
        static void FreyasTouch(object e, Player me, object def, object mods, int rank)
        {
            if (G22Rt.freya != null) FreyaDiag("neu ausgeloest");
            float secs = Mathf.Clamp(P(def, "duration"), 1f, 10f);
            G22Rt.freya = new HealState
            {
                Until = Time.time + secs, Next = Time.time, Share = FxHealSent(def, rank, mods, e), Seconds = secs,
                Radius = Radius(e, P(def, "radius")), Me = me, Rank = rank
            };
            int cleansed = 0;
            SEMan se = me.GetSEMan();
            if (se != null)
                foreach (int h in new[] { SEMan.s_statusEffectBurning, SEMan.s_statusEffectPoison, SEMan.s_statusEffectFrost })
                    if (se.RemoveStatusEffect(h, true)) cleansed++;
            Wave(22, me.transform.position, 1f, false); // Cleanse
            log.LogInfo("[Gem-Diag] Freya's Touch L" + rank + ": Heilung " + Pct(G22Rt.freya.Share) + " des max. Lebens ueber " + secs.ToString("0.#") +
                        " s, Radius " + G22Rt.freya.Radius.ToString("0.#") + " m, abgewaschen " + cleansed + ", " + EffectCost(e));
        }

        static void FreyaTick()
        {
            HealState f = G22Rt.freya;
            if (f == null) return;
            if (f.Me == null || f.Me.IsDead() || Time.time > f.Until + 0.05f) { FreyaDiag("Ende"); G22Rt.freya = null; return; }
            if (Time.time < f.Next) return;
            f.Next = Time.time + 1f;
            f.Ticks++;
            var players = new List<Player>();
            Player.GetPlayersInRange(f.Me.transform.position, f.Radius, players);
            if (!players.Contains(f.Me)) players.Add(f.Me);
            foreach (Player p in players)
            {
                if (p == null || p.IsDead()) continue;
                float hp = HealPerSecond(p.GetMaxHealth(), f.Share, f.Seconds);
                p.Heal(hp, true);
                f.Healed += hp;
            }
            Wave(CueHeal, f.Me.transform.position, 0.8f, false);
        }

        static void FreyaDiag(string why)
        {
            HealState f = G22Rt.freya;
            if (f == null) return;
            GemDiag("Freya's Touch", f.Rank, "Zauber ueber Trigger (" + why + ", " + f.Ticks + " Heilstoesse)", f.Ticks, 0f, "geheilt " + f.Healed.ToString("0.#"));
        }

        // Astrid's Lead: Stoss nach vorn ueber Valheims Rueckstoss (Waende bremsen ihn), dann Tempo fuer dich und Verbuendete
        static void AstridsLead(object e, Player me, object def, object mods, int rank, object gi)
        {
            if (Resting(gi, def, mods)) return;
            float metres = Mathf.Clamp(P(def, "dash"), 0f, 12f);
            Rigidbody body = me.GetComponent<Rigidbody>();
            float mass = body != null ? body.mass : 1f;
            float equip = me.GetEquipmentMovementModifier();
            Vector3 dir = me.GetLookDir();
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = me.transform.forward;
            // 2.2.5: Stoss direkt in Character.m_pushForce statt ueber Character.ApplyPushback. PoVs Prefix KnockbackTaken.Push (und
            // JotunHeir.Rooted) mindert dort die Kraft am eigenen Spieler um seine Rueckstoss-Minderung (Stat KnockbackTakenPct);
            // der Stoss war dann kuerzer als im Tooltip (Spieltest-Charakter 06.12.: 2,1 statt 5 m, bei 100 % gar keiner).
            float force = DashForce(metres), push = 0f;
            bool direct = SetPush(me, dir.normalized, force);
            if (!direct) { push = DashPush(metres, mass, equip); me.ApplyPushback(dir.normalized, push); } // Feld fehlt: wie bis 2.2.4
            Wave(90, me.transform.position, 1f, false); // DashStart
            float v = FxNow(def, "speed", rank, mods, e, null);
            float r = Radius(e, P(def, "radius"));
            float dur = Mathf.Clamp(P(def, "duration"), 1f, 10f);
            int allies = 0;
            if (statMoveSpeed != null && mBuff != null)
            {
                Array m = Array.CreateInstance(tMod, 1);
                m.SetValue(cMod.Invoke(new object[] { statMoveSpeed, v, false }), 0);
                mBuff.Invoke(null, new object[] { me, e, r, dur, m });
                var players = new List<Player>();
                Player.GetPlayersInRange(me.transform.position, r, players);
                foreach (Player p in players) if (p != null && !ReferenceEquals(p, me)) allies++;
            }
            OwnStatus(def, dur);
            GemDiag("Astrid's Lead", rank, "Zauber ueber Trigger", 0, 0f, EffectCost(e) + ", Stoss " + metres.ToString("0.#") + " m (" +
                    (direct ? "direkt gesetzt, Staerke " + force.ToString("0.#")
                            : "Kraft " + push.ToString("0.#") + ", Masse " + mass.ToString("0.##") + ", Ausruestung " + equip.ToString("0.##")) +
                    "), Tempo +" + Pct(v) + " fuer " + dur.ToString("0.#") + " s, Verbuendete im Radius " + allies);
        }

        // 2.2.5: setzt Valheims Rueckstoss am Charakter direkt (|m_pushForce| = force, Weg = 0,2 x force). Wie Valheim nur, wenn der
        // neue Stoss staerker ist als ein laufender. false = Feld nicht da oder Fehler, der Aufrufer nimmt dann ApplyPushback.
        static bool SetPush(Character c, Vector3 dir, float force)
        {
            try
            {
                if (G22Rt.fPushForce == null) G22Rt.fPushForce = PovField(typeof(Character), "m_pushForce");
                if (c == null || G22Rt.fPushForce == null) return false;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f || !(force > 0f)) return true;
                Vector3 cur = (Vector3)G22Rt.fPushForce.GetValue(c);
                if (cur.magnitude < force) G22Rt.fPushForce.SetValue(c, dir.normalized * force);
                return true;
            }
            catch (Exception ex) { Fail("Astrid's Lead Stoss", ex); return false; }
        }

        // ---------------------------------------------------------------- Flueche beim Besitzer des Ziels

        sealed class DoomState { public float Stored, Value; public ZDOID Attacker; }
        static float doomCheckAt;

        static void Gems22RpcPrefix(Character __instance, HitData hit)
        {
            if (__instance == null || hit == null || !damnOn) return;
            try
            {
                float v = CurseOf(__instance, CurseDamn);
                if (!(v > 0f)) return;
                hit.m_damage.m_fire *= 1f + v;
                hit.m_damage.m_spirit *= 1f + v;
                if (hit.m_attacker != ZDOID.None && hit.GetAttacker() is Player) G22Rt.damnedBy[__instance] = hit.m_attacker;
            }
            catch (Exception e) { Fail("Damnation", e); }
        }

        // Ragnar's Destiny beim Besitzer des Gegners: Treffer gegen einen Boss oder einen Gegner mit mehr Leben als der Angreifer

        static void Gems22RpcPostfix(Character __instance, HitData hit)
        {
            if (!destinyOn || !TriggersOn || __instance == null || hit == null) return;
            try
            {
                if (!IsPlayerFoe(__instance) || GemHit(hit)) return;
                var attacker = hit.GetAttacker() as Player;
                if (attacker == null || !BaseAI.IsEnemy(attacker, __instance)) return;
                bool boss = __instance.IsBoss();
                if (!boss && !(__instance.GetMaxHealth() > attacker.GetMaxHealth())) return;
                float t;
                if (G22Rt.destinyAt.TryGetValue(hit.m_attacker, out t) && Time.time - t < 0.25f) return;
                G22Rt.destinyAt[hit.m_attacker] = Time.time;
                if (G22Rt.destinyAt.Count > 64) G22Rt.destinyAt.Clear();
                SendEvent(attacker, EvDestiny | ((boss ? 8 : 0) << 16), __instance, hit.m_point, __instance.GetMaxHealth());
            }
            catch (Exception e) { Fail("Ragnar's Destiny", e); }
        }

        // Doom: speichert den Anteil am Schaden nach Ruestung und Resistenz
        static void DoomApplyPrefix(Character __instance, HitData hit)
        {
            if (!doomOn || __instance == null || hit == null) return;
            try
            {
                float v = CurseOf(__instance, CurseDoom);
                if (!(v > 0f)) return;
                float dmg = hit.GetTotalDamage();
                if (!(dmg > 0f)) return;
                DoomState s;
                if (!G22Rt.doomed.TryGetValue(__instance, out s)) { s = new DoomState(); G22Rt.doomed[__instance] = s; }
                s.Stored += dmg * v;
                s.Value = v;
                if (hit.m_attacker != ZDOID.None && hit.GetAttacker() is Player) s.Attacker = hit.m_attacker;
            }
            catch (Exception e) { Fail("Doom", e); }
        }

        static void Gems22DeathPrefix(Character __instance)
        {
            if (__instance == null) return;
            try
            {
                DoomState s;
                if (doomOn && G22Rt.doomed.TryGetValue(__instance, out s))
                {
                    G22Rt.doomed.Remove(__instance);
                    Vector3 at = __instance.GetCenterPoint(), foot = __instance.transform.position;
                    Character self = __instance;
                    gems22Pending.Add(delegate { DoomBurst(self, at, foot, s, "Tod"); });
                }
                if (damnOn)
                {
                    float v = CurseOf(__instance, CurseDamn);
                    ZDOID by;
                    if (!G22Rt.damnedBy.TryGetValue(__instance, out by)) by = ZDOID.None;
                    G22Rt.damnedBy.Remove(__instance);
                    if (v > 0f)
                    {
                        Vector3 at = __instance.GetCenterPoint(), foot = __instance.transform.position;
                        float maxHp = __instance.GetMaxHealth();
                        Character self = __instance;
                        gems22Pending.Add(delegate { DamnBurstNow(self, at, foot, maxHp, v, by); });
                    }
                }
            }
            catch (Exception e) { Fail("Doom/Damnation Tod", e); }
        }

        static void DoomTick()
        {
            if (!doomOn || G22Rt.doomed.Count == 0 || Time.time < doomCheckAt) return;
            doomCheckAt = Time.time + 0.2f;
            List<Character> done = null;
            foreach (KeyValuePair<Character, DoomState> kv in G22Rt.doomed)
            {
                Character c = kv.Key;
                if (c == null || c.IsDead()) { (done = done ?? new List<Character>()).Add(c); continue; }
                if (CurseOf(c, CurseDoom) > 0f) continue;
                (done = done ?? new List<Character>()).Add(c);
                DoomBurst(c, c.GetCenterPoint(), c.transform.position, kv.Value, "Fluchende");
            }
            if (done != null) foreach (Character c in done) G22Rt.doomed.Remove(c);
        }

        // 2.2.5: gesucht wird vom Fuss des Verfluchten (foot), nicht mehr von seiner Mitte (at). Valheims GetCharactersInRange misst in 3D
        // bis zum Fuss der anderen; von der Mitte eines Trolls (3,3 m hoch) reichten 4 m am Boden nur 2,3 m weit. Effekte bleiben an der Mitte.
        static void DoomBurst(Character self, Vector3 at, Vector3 foot, DoomState s, string why)
        {
            if (s == null || !(s.Stored > 0f)) { log.LogInfo("[Gem-Diag] Doom (Fluch " + Pct(s != null ? s.Value : 0f) + "): Weg " + why + ", nichts gespeichert"); return; }
            var list = new List<Character>();
            Character.GetCharactersInRange(foot, DoomRadius, list);
            int hits = 0;
            foreach (Character c in list)
            {
                if (c == null || c.IsDead() || !IsPlayerFoe(c)) continue;
                var hit = new HitData();
                hit.m_damage.m_spirit = s.Stored;
                hit.m_point = c.GetCenterPoint();
                Vector3 dir = c.transform.position - at; dir.y = 0f;
                hit.m_dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
                hit.m_attacker = s.Attacker;
                hit.m_skill = Skills.SkillType.None;
                hit.m_hitType = HitData.HitType.PlayerHit;
                Burst23(c, hit);
                hits++;
            }
            Wave(44, at, DoomRadius, false); // Execute
            Wave(CueGemCurse, at, DoomRadius, true);
            log.LogInfo("[Gem-Diag] Doom (Fluch " + Pct(s.Value) + "): Weg " + why + (self != null ? " von " + Utils.GetPrefabName(self.gameObject) : "") +
                        ", Treffer " + hits + ", Schaden je Treffer " + s.Stored.ToString("0.#") + " Geist, Radius " + DoomRadius + " m, Kosten – (Fluch)");
        }

        static void DamnBurstNow(Character dead, Vector3 at, Vector3 foot, float maxHp, float v, ZDOID by) // 2.2.5: Suche vom Fuss, wie DoomBurst
        {
            var list = new List<Character>();
            Character.GetCharactersInRange(foot, DamnRadius, list);
            int hits = 0;
            float sum = 0f;
            foreach (Character c in list)
            {
                if (c == null || c.IsDead() || ReferenceEquals(c, dead) || !IsPlayerFoe(c)) continue;
                float dmg = DamnBurst(maxHp, v, c.GetMaxHealth());
                if (!(dmg > 0f)) continue;
                var hit = new HitData();
                hit.m_damage.m_spirit = dmg;
                hit.m_point = c.GetCenterPoint();
                Vector3 dir = c.transform.position - at; dir.y = 0f;
                hit.m_dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
                hit.m_attacker = by;
                hit.m_skill = Skills.SkillType.None;
                hit.m_hitType = HitData.HitType.PlayerHit;
                Burst23(c, hit);
                hits++;
                sum += dmg;
            }
            Wave(38, at, DamnRadius, false); // GemCorpseFire
            log.LogInfo("[Gem-Diag] Damnation (Fluch " + Pct(v) + "): Weg Tod von " + (dead != null ? Utils.GetPrefabName(dead.gameObject) : "?") +
                        " (max. Leben " + maxHp.ToString("0") + "), Treffer " + hits + ", Schaden " + sum.ToString("0.#") + " Geist, Radius " + DamnRadius +
                        " m, je Ziel hoechstens " + Pct(DamnCap) + " seines Lebens, Kosten – (Fluch)");
        }

        // Statische Felder mit Valheim-/Unity-Typen nur hier (wie MsRt): sonst laedt schon der Typ-Initialisierer des Plugins
        // Valheim und Unity, und die Offline-Tests (.NET Framework) brechen mit TypeLoadException ab.
        static class G22Rt
        {
            internal static readonly Color TechniqueColour = new Color(0.93f, 0.42f, 0.36f); // PoVs GemCatalog.TechniqueColour
            internal static FieldInfo fPushForce; // 2.2.5: Character.m_pushForce (Astrid's Lead), beim ersten Stoss gebunden
            internal static HoleState hole;
            internal static HealState freya;
            internal static readonly Dictionary<Character, DoomState> doomed = new Dictionary<Character, DoomState>();
            internal static readonly Dictionary<Character, ZDOID> damnedBy = new Dictionary<Character, ZDOID>();
            internal static readonly Dictionary<ZDOID, float> destinyAt = new Dictionary<ZDOID, float>();
        }

        // ---------------------------------------------------------------- Update

        static void Gems22Tick()
        {
            EnsureHoleRpc(); // 2.4.1: auch wer nie Black Hole wirkt, muss das Bild der anderen empfangen
            if (gems22Pending.Count > 0)
            {
                var now = new List<Action>(gems22Pending);
                gems22Pending.Clear();
                foreach (Action a in now)
                {
                    try { a(); }
                    catch (Exception e) { Fail("Skill-Gems 2.2.0", e); }
                }
            }
            if (G22Rt.hole == null && G22Rt.freya == null && G22Rt.doomed.Count == 0) return;
            try
            {
                HoleTick();
                FreyaTick();
                DoomTick();
            }
            catch (Exception e) { Fail("Skill-Gems 2.2.0 Update", e); }
        }
    }
}

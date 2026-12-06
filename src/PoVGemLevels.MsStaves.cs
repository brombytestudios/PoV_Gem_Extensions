// PoV Gem Extensions 2.1.0 (Auftrag des Hauptchats 05.12.2026, Entscheidung des Nutzers: "Alle wie Entwurf", Crystaldraw "A:
// Zieh-Salve", Prime Monolith und Thundersurge "Ja, Einzelschuss"): Die 16 Waffen von Magic_Supremacy verleihen Skill-Gems wie
// PoVs Staebe ("Grants skill: Level n ..."). Plan und PoV-Aufbau: Docs\MS-Staebe-Bau-2.1.md, Entwurf: Docs\MagicSupremacy-Skillgems-Entwurf.md.
//
// (a) sechs Waffen bekommen einen vorhandenen PoV-Stab-Zauber: Prefab an Spell.Staves und byStaff, ItemGrants.Register(Prefab, Row).
// (b) zehn Waffen bekommen einen neuen Gem "senf-granted-...": eigener StaffSpells.Spell mit Stat-Zeile 9101-9110, gebaut wie
//     PoVs statischer Konstruktor (Provider) und GrantedGems() (GemDef), angemeldet ueber GemCatalog.Register plus Liste granted.
//     Der Zauber ist wie bei PoV der eigene Haupt-Angriff der Waffe (StaffSpells.Make); die Sonderwirkung haengt an PoVs
//     Markierung (SpellMark der Geschosse, StaffSpells.OfAttack beim Ausloesen, "hitting" beim Treffer).
// Vorlagen: Prime Monolith und Thundersurge feuern als Zauber einen Einzelschuss statt Dauerfeuer, Crystaldraw eine Zieh-Salve
// aus Valheims Eissplittern (StaffIceShards). Nur Valheim- und PoV-Prefabs, nie Prefabs von Magic_Supremacy (README des Mods);
// die Waffe selbst bleibt unveraendert, PoV nutzt wie bei jedem Stab ihren eigenen Angriff.
// Sichteffekte nur lokal beim Zaubernden (Vanilla-Effekte ohne Netz); Schaden, Heilung, Taumeln und Status-Effekte laufen ueber
// Valheims RPCs auch bei anderen Spielern.
// 2.1.1 (Spieltest des Nutzers 05.12.2026): Projektilzahl bleibt die der Waffe, PoV zaehlt Zusatz-Projektile dazu (wie angezeigt;
// 2.1.0 ueberschrieb sie mit 1-5 bzw. 5/6). Vorlage nach dem Original-Angriff der Waffe statt nach der Hand (PoV baut fuers ganze
// Inventar). Glut und Rueckflug treffen jetzt (Abstand zu den Fuessen). PoV vergroessert MS-Flaechen nur im Radius, nicht im
// Modell (Steinpfeiler). Verliehene Zauber nur mit dem verleihenden Item. Diagnose [MS-Diag] je Ausloesung.
// 2.1.2 (Nachtrag Hauptchat 05.12.: Bumerang zaubert Rime Volley statt Spirit Boomerang): Diagnose "Gem-Wahl" je Linksklick mit
// Stab oder MS-Waffe: eigener Gem, oberste Inventarreihe (PoV verleiht nur dort), Zelle, UID, Zustand, Meta-Eingang, PoVs Wahl.
// 2.1.3: Gem-Wahl sagt, ob der Gem nur in der Ablage liegt (Autopilot 05.12.: mit PoV Gem Rows wirken verliehene Gems erst im
// Board; ohne Zauber macht PoV den Linksklick eines Stabs zum Nahkampf "staff-melee").
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten (offline getestet)

        // (a): Prefab, PoV-Zauber, Name der Waffe
        internal static readonly string[][] MsJoins =
        {
            new[] { "StaffFrostcallerShotgun_DO", "spell-rime-volley", "Frostspike" },
            new[] { "BowFrostcallerIce_DO", "spell-rime-volley", "Crystaldraw" },
            new[] { "StaffStonecallerBurst_DO", "spell-fracture", "Prime Monolith" },
            new[] { "StaffStormcallerShocker_DO", "spell-thunder-scatter", "Thundersurge" },
            new[] { "StaffStormcallerSphere_DO", "spell-thunderfall", "Tempest Eye" },
            new[] { "StaffBloodcallerHeal_DO", "spell-blood-ward", "Sanguine Concord" },
        };

        internal const int MsSpore = 1, MsTotem = 2, MsBoomerang = 3, MsGrave = 4, MsTorrent = 5, MsHalo = 6, MsMending = 7,
                           MsJudging = 8, MsPetal = 9, MsCrimson = 10;

        internal sealed class MsGem
        {
            public int Kind, Row, Takes;
            public long Tags;
            public string Id, Name, Prefab, Weapon, Like, Text;
        }

        const long TgDamage = 1, TgHit = 2, TgArea = 4, TgProjectile = 8, TgDuration = 32, TgAilment = 64, TgFire = 2048,
                   TgPhysical = 8192, TgPoison = 16384, TgHeal = 65536, TgSpirit = 524288, TgSpell = 16777216;
        internal const string MsCost = " Costs {eitr} of the weapon's eitr.";

        // (b): Texte im Stil von PoVs StaffSpells.Cast ("Your attack casts ...: {share} of the weapon's ... damage as a spell")
        internal static readonly MsGem[] MsGems =
        {
            G(MsSpore, "senf-granted-spore-cap", "Spore Cap", "StaffMushroomcallerMushroom_DO", "Mushroom Branch", 9101, 0,
              TgArea | TgDuration | TgPoison | TgSpell, "spell-wild-roots",
              "Your attack sows a spore cap where it lands for 8 s: enemies within 4 m are slowed by 30% and take 15% more poison damage. Area and duration from supports change it." + MsCost),
            G(MsTotem, "senf-granted-rite-totem", "Rite Totem", "StaffTotemcallerTotem_DO", "Totemaku", 9102, DtBlunt,
              TgDamage | TgHit | TgArea | TgDuration | TgPhysical | TgSpell, "spell-fracture",
              "Your attack sets a rite totem where it lands for 12 s: every 2 s it pulses 60% of the weapon's blunt damage as a spell to enemies within 5 m, and allies beside it take 10% less damage. Area and duration from supports change it." + MsCost),
            G(MsBoomerang, "senf-granted-spirit-boomerang", "Spirit Boomerang", "StaffTotemcallerBoomerang_DO", "Totemic Boomerang", 9103, DtSlash | DtSpirit,
              TgDamage | TgHit | TgProjectile | TgPhysical | TgSpirit | TgSpell, "spell-echo-spike",
              "Your attack throws a spirit boomerang: {share} of the weapon's slash and spirit damage as a spell, its other damage types left out. Where it lands, its spirit flies back into your hand and strikes every enemy on the way for the same damage." + MsCost),
            G(MsGrave, "senf-granted-grave-rot", "Grave Rot", "StaffDeathcallerBlaster_DO", "Graveblight", 9104, DtPoison,
              TgDamage | TgHit | TgArea | TgDuration | TgAilment | TgPoison | TgSpell, "spell-wild-roots",
              "Your attack looses a blast of decay: {share} of the weapon's poison damage as a spell, its other damage types left out. Enemies it hits that die within 6 s burst into a poison cloud: half that poison again to enemies within 4 m." + MsCost),
            G(MsTorrent, "senf-granted-ember-torrent", "Ember Torrent", "StaffFirecallerBlaster_DO", "Incinerator", 9105, DtFire,
              TgDamage | TgHit | TgArea | TgAilment | TgFire | TgSpell, "spell-fireball",
              "Your attack pours a torrent of flame: {share} of the weapon's fire damage as a spell, its other damage types left out. Every other enemy between you and where it lands is burned for the same damage with 20% increased burning build-up." + MsCost),
            G(MsHalo, "senf-granted-ember-halo", "Ember Halo", "StaffFirecallerRing_DO", "Orbit of Embers", 9106, DtSlash | DtFire,
              TgDamage | TgHit | TgArea | TgDuration | TgFire | TgPhysical | TgSpell, "spell-frost-orbs",
              "Your attack throws the ring for {share} of the weapon's slash and fire damage as a spell and sends 2 embers to circle you for 8 s, 3 m out: each strikes the enemies it crosses for 60% of that damage, at most once a second each. Area and duration from supports change it." + MsCost),
            G(MsMending, "senf-granted-mending-glow", "Mending Glow", "StaffLightcallerHeal_DO", "Candle of Vital Light", 9107, 0,
              TgArea | TgDuration | TgHeal | TgSpell, "spell-blood-ward",
              "Your attack lights a mending glow around you for 6 s: you and the allies within 5 m regain 2% of their maximum health each second. It grows with the gem's level; area and duration from supports change it." + MsCost),
            G(MsJudging, "senf-granted-judging-light", "Judging Light", "StaffLightcallerSphere_DO", "Luminaris", 9108, DtSpirit,
              TgDamage | TgHit | TgProjectile | TgSpirit | TgSpell, "spell-echo-spike",
              "Your attack sends a sphere of judging light: {share} of the weapon's spirit damage as a spell, its other damage types left out, and the same to every other enemy between you and where it lands. Undead it strikes are staggered." + MsCost),
            G(MsPetal, "senf-granted-petal-shelter", "Petal Shelter", "StaffWindcallerBuff_DO", "Springbloom Parasol", 9109, 0,
              TgArea | TgDuration | TgSpell, "spell-blood-ward",
              "Your attack opens a petal shelter for 10 s: you and the allies within 6 m take 10% less damage and move 10% faster. Area and duration from supports change it." + MsCost),
            G(MsCrimson, "senf-granted-crimson-spiral", "Crimson Spiral", "StaffBloodcallerShotgun_DO", "Blood Requiem", 9110, DtDamage,
              TgDamage | TgHit | TgProjectile | TgPhysical | TgSpell, "spell-thunder-scatter",
              "Your attack looses a crimson spiral: {share} of the weapon's damage as a spell; 5% of the damage it deals returns to you as health." + MsCost),
        };

        static MsGem G(int kind, string id, string name, string prefab, string weapon, int row, int takes, long tags, string like, string text)
        {
            return new MsGem { Kind = kind, Id = id, Name = name, Prefab = prefab, Weapon = weapon, Row = row, Takes = takes, Tags = tags, Like = like, Text = text };
        }

        internal static MsGem MsGemById(string id)
        {
            if (id == null) return null;
            foreach (MsGem g in MsGems) if (g.Id == id) return g;
            return null;
        }

        // Text der Item-Zeile wie PoVs StatText (1950: Grants skill: Fireball)
        internal static string MsGrantLine(MsGem g)
        {
            return "<link=\"grants-skill\">Grants skill</link>: <link=\"gem:" + g.Id + "\">" + g.Name + "</link>";
        }

        // Einzelschuss: Animation je Prefab, sonst null. 2.1.1: Projektile, Streuung und Eitr bleiben die der Waffe (ein Schuss
        // = ein Burst des Dauerfeuers); PoV zaehlt Zusatz-Projektile dazu, wie es sie anzeigt.
        internal static string MsSingleShot(string prefab)
        {
            if (prefab == "StaffStonecallerBurst_DO") return "staff_fireball";
            if (prefab == "StaffStormcallerShocker_DO") return "staff_lightningshot";
            return null;
        }

        // Kettenstufen der Vanilla-Waffe mit dieser Animation (StaffFireball: 2, StaffLightning: keine); ohne ObjectDB fester Wert
        internal static int MsChainOf(string anim, int current)
        {
            string vanilla = anim == "staff_fireball" ? "StaffFireball" : anim == "staff_lightningshot" ? "StaffLightning" : null;
            int fallback = anim == "staff_fireball" ? 2 : current;
            try
            {
                GameObject go = vanilla != null && ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(vanilla) : null;
                ItemDrop d = go != null ? go.GetComponent<ItemDrop>() : null;
                Attack a = d != null && d.m_itemData != null && d.m_itemData.m_shared != null ? d.m_itemData.m_shared.m_attack : null;
                if (a != null && a.m_attackAnimation == anim) return a.m_attackChainLevels;
            }
            catch (Exception) { }
            return fallback;
        }

        // 2.1.1: Treffer um einen Punkt in der Luft (Glutkugel, Rueckflug). Valheims GetCharactersInRange misst zu den Fuessen;
        // ein Punkt in 1,1 m Hoehe traf mit 1,2 m Radius waagerecht nur ~0,5 m (2.1.0: Glutkugeln ohne Schaden).
        // Hier: waagerecht bis Radius + Koerperradius, senkrecht innerhalb der Koerperhoehe (+ Radius).
        internal static bool MsNear(float dx, float dz, float dy, float radius, float bodyRadius, float bodyHeight)
        {
            float flat = Mathf.Sqrt(dx * dx + dz * dz);
            return flat <= radius + Mathf.Max(0f, bodyRadius) && dy >= -radius && dy <= Mathf.Max(0.5f, bodyHeight) + radius;
        }

        internal static float MsScale(float baseValue, float inc) { return baseValue * Mathf.Max(0.1f, 1f + inc); }

        // ---------------------------------------------------------------- Einbau

        static Type tSS, tSpell, tProvider, tAlt, tMark, tStatText;
        static FieldInfo fSsAll, fSsByStaff, fSsByProvider, fSsProviders, fSsHitting, fSpId, fSpName, fSpWeapons, fSpText, fSpGlyph,
                         fSpRow, fSpStaves, fSpTakes, fSpTags, fSpChips, fSpOwn, fSpLevel, fSpShape, fSpTheme, fSpReach, fSpDef, fSpProvider,
                         fMarkSpell, fMarkLevel, fMsNodeMods, fModsArea, fModsDur, fCatGranted, fStI, fStA, fDefWeapons;
        static MethodInfo mSsOfAttack, mSsMarkOf, mSsLevelNow, mSsGrow, mSsHandNode, mStFlag;
        static readonly Dictionary<object, MsGem> msBySpell = new Dictionary<object, MsGem>(); // eigener Spell -> MsGem
        internal static int msJoined, msGemsMade;
        internal static string msState = "nicht eingebaut";

        static string InitMs(Harmony harmony, List<string> failed)
        {
            tSS = AccessTools.TypeByName("PassiveTree.Gems.StaffSpells");
            tSpell = AccessTools.TypeByName("PassiveTree.Gems.StaffSpells+Spell");
            tMark = AccessTools.TypeByName("PassiveTree.Gems.StaffSpells+SpellMark");
            tAlt = AccessTools.TypeByName("PassiveTree.AltAttacks");
            tProvider = AccessTools.TypeByName("PassiveTree.AltAttacks+Provider");
            tStatText = AccessTools.TypeByName("PassiveTree.StatText");
            if (tSS == null || tSpell == null || tMark == null || tAlt == null || tProvider == null || tStatText == null || tGemDef == null || tCat == null)
            {
                failed.Add("PoV StaffSpells/AltAttacks/StatText fehlt (Magic_Supremacy-Staebe ohne Gems)");
                return msState = "MS-Staebe: AUS (PoV-Typen fehlen)";
            }
            fSsAll = AccessTools.Field(tSS, "All"); fSsByStaff = AccessTools.Field(tSS, "byStaff"); fSsByProvider = AccessTools.Field(tSS, "byProvider");
            fSsProviders = AccessTools.Field(tSS, "Providers"); fSsHitting = AccessTools.Field(tSS, "hitting");
            fSpId = AccessTools.Field(tSpell, "Id"); fSpName = AccessTools.Field(tSpell, "Name"); fSpWeapons = AccessTools.Field(tSpell, "Weapons");
            fSpText = AccessTools.Field(tSpell, "Text"); fSpGlyph = AccessTools.Field(tSpell, "Glyph"); fSpRow = AccessTools.Field(tSpell, "Row");
            fSpStaves = AccessTools.Field(tSpell, "Staves"); fSpTakes = AccessTools.Field(tSpell, "Takes"); fSpTags = AccessTools.Field(tSpell, "Tags");
            fSpChips = AccessTools.Field(tSpell, "Chips"); fSpOwn = AccessTools.Field(tSpell, "Own"); fSpLevel = AccessTools.Field(tSpell, "Level");
            fSpShape = AccessTools.Field(tSpell, "Shape"); fSpTheme = AccessTools.Field(tSpell, "Theme"); fSpReach = AccessTools.Field(tSpell, "Reach");
            fSpDef = AccessTools.Field(tSpell, "Def"); fSpProvider = AccessTools.Field(tSpell, "Provider");
            fMarkSpell = AccessTools.Field(tMark, "Spell"); fMarkLevel = AccessTools.Field(tMark, "Level");
            fMsNodeMods = tNode != null ? AccessTools.Field(tNode, "Mods") : null;
            Type tMods = AccessTools.TypeByName("PassiveTree.Gems.SupportMods");
            fModsArea = tMods != null ? AccessTools.Field(tMods, "AreaInc") : null;
            fModsDur = tMods != null ? AccessTools.Field(tMods, "DurationInc") : null;
            fCatGranted = AccessTools.Field(tCat, "granted");
            fStI = AccessTools.Field(tStatText, "I"); fStA = AccessTools.Field(tStatText, "A");
            fDefWeapons = AccessTools.Field(tGemDef, "Weapons");
            mSsOfAttack = AccessTools.Method(tSS, "OfAttack", new[] { typeof(Attack) });
            mSsMarkOf = AccessTools.Method(tSS, "MarkOf", new[] { typeof(GameObject) });
            mSsLevelNow = AccessTools.Method(tSS, "LevelNow", new[] { tSpell });
            mSsGrow = AccessTools.Method(tSS, "Grow", new[] { tSpell, typeof(int) });
            mSsHandNode = AccessTools.Method(tSS, "HandNode", new[] { typeof(ItemDrop.ItemData) });
            mStFlag = AccessTools.Method(tStatText, "Flag", new[] { typeof(string) });
            MethodInfo mApplies = AccessTools.Method(tSS, "Applies"), mMake = MsMakeMethod(),
                       mEitrOf = AccessTools.Method(tSS, "EitrOf"), mCanTrigger = AccessTools.Method(tSS, "CanTrigger"),
                       mRunTriggered = AccessTools.Method(tSS, "RunTriggered"), mTriggered = AccessTools.Method(tSS, "Triggered", new[] { tSpell }),
                       mAltAdd = AccessTools.Method(tAlt, "Add", new[] { tProvider }), mCatName = AccessTools.Method(tCat, "Name", new[] { tGemDef }),
                       mGrant = AccessTools.Method(tCat, "Grant"), mRegisterItem = AccessTools.Method(AccessTools.TypeByName("PassiveTree.Gems.ItemGrants"), "Register",
                           new[] { typeof(string), tStat, typeof(bool) });
            var need = new object[] { fSsAll, fSsByStaff, fSsByProvider, fSsProviders, fSsHitting, fSpId, fSpStaves, fSpRow, fSpDef, fSpProvider,
                fMarkSpell, fMarkLevel, fCatGranted, fStI, fStA, mSsOfAttack, mSsMarkOf, mSsLevelNow, mSsGrow, mSsHandNode, mStFlag, mApplies, mMake,
                mEitrOf, mCanTrigger, mRunTriggered, mTriggered, mAltAdd, mCatName, mGrant, mRegisterItem, mCatRegister, mDefNum };
            for (int i = 0; i < need.Length; i++)
                if (need[i] == null)
                {
                    failed.Add("PoV-Baustein fuer MS-Staebe fehlt (Nr. " + i + ")");
                    return msState = "MS-Staebe: AUS (PoV-Baustein " + i + " fehlt)";
                }
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(tAlt.TypeHandle); // AltAttacks uebernimmt Providers einmal
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(tSS.TypeHandle);

            Array all = (Array)fSsAll.GetValue(null);
            var byId = new Dictionary<string, object>();
            foreach (object sp in all) byId[(string)fSpId.GetValue(sp)] = sp;
            var byStaff = (IDictionary)fSsByStaff.GetValue(null);

            // (a)
            foreach (string[] j in MsJoins)
            {
                object sp;
                if (!byId.TryGetValue(j[1], out sp)) { failed.Add("PoV-Zauber " + j[1] + " fehlt (" + j[2] + ")"); continue; }
                Try(failed, "MS (a) " + j[2], delegate
                {
                    var staves = new List<string>((string[])fSpStaves.GetValue(sp));
                    if (!staves.Contains(j[0])) staves.Add(j[0]);
                    fSpStaves.SetValue(sp, staves.ToArray());
                    byStaff[j[0]] = sp;
                    mRegisterItem.Invoke(null, new object[] { j[0], fSpRow.GetValue(sp), false });
                    string w = (string)fSpWeapons.GetValue(sp);
                    if (w == null || !w.Contains(j[2])) fSpWeapons.SetValue(sp, string.IsNullOrEmpty(w) ? j[2] : w + ", " + j[2]);
                    object def = fSpDef.GetValue(sp);
                    if (def != null && fDefWeapons != null) fDefWeapons.SetValue(def, fSpWeapons.GetValue(sp));
                    msJoined++;
                });
            }

            // (b)
            var newSpells = new List<object>();
            var newProviders = new List<object>();
            foreach (MsGem g in MsGems)
            {
                MsGem gem = g;
                object like;
                byId.TryGetValue(gem.Like, out like);
                Try(failed, "MS (b) " + gem.Name, delegate
                {
                    object row = Enum.ToObject(fSpRow.FieldType, gem.Row);
                    object sp = Activator.CreateInstance(tSpell);
                    fSpId.SetValue(sp, gem.Id); fSpName.SetValue(sp, gem.Name); fSpWeapons.SetValue(sp, gem.Weapon);
                    fSpText.SetValue(sp, gem.Text); fSpRow.SetValue(sp, row); fSpStaves.SetValue(sp, new[] { gem.Prefab });
                    fSpTakes.SetValue(sp, Enum.ToObject(fSpTakes.FieldType, gem.Takes));
                    fSpTags.SetValue(sp, Enum.ToObject(fSpTags.FieldType, gem.Tags));
                    fSpGlyph.SetValue(sp, like != null ? fSpGlyph.GetValue(like) : "v2:fire");
                    if (like != null)
                    {
                        fSpChips.SetValue(sp, fSpChips.GetValue(like));
                        fSpTheme.SetValue(sp, fSpTheme.GetValue(like));
                        fSpReach.SetValue(sp, fSpReach.GetValue(like));
                    }
                    fSpOwn.SetValue(sp, Array.CreateInstance(tMod, 0));
                    fSpLevel.SetValue(sp, Array.CreateInstance(tMod, 0));
                    fSpShape.SetValue(sp, Enum.ToObject(fSpShape.FieldType, 0)); // Projectile: Treffer und Ausloesung wie Fireball

                    // Provider wie PoVs statischer Konstruktor
                    object prov = Activator.CreateInstance(tProvider);
                    tProvider.GetField("Id").SetValue(prov, "spell:" + gem.Id);
                    tProvider.GetField("Primary").SetValue(prov, true);
                    tProvider.GetField("Spell").SetValue(prov, true);
                    tProvider.GetField("Applies").SetValue(prov, Lambda(tProvider.GetField("Applies").FieldType, mApplies, sp, 1));
                    tProvider.GetField("Make").SetValue(prov, Lambda(tProvider.GetField("Make").FieldType, mMake, sp, 2));
                    tProvider.GetField("Name").SetValue(prov, NameLambda(tProvider.GetField("Name").FieldType, mCatName, sp));
                    MsSetVariant(prov); // PoV 7.0.3: Provider.Variant = StaffSpells.Variant(ItemData)
                    fSpProvider.SetValue(sp, prov);

                    // GemDef wie PoVs GrantedGems()
                    mRegisterItem.Invoke(null, new object[] { gem.Prefab, row, false });
                    string text = gem.Text + (string)mTriggered.Invoke(null, new[] { sp });
                    object def = mGrant.Invoke(null, new object[] { gem.Id, gem.Name, Enum.ToObject(mGrant.GetParameters()[2].ParameterType, 1), row,
                        Enum.ToObject(mGrant.GetParameters()[4].ParameterType, 1), gem.Weapon, fSpTags.GetValue(sp), fSpChips.GetValue(sp),
                        fSpGlyph.GetValue(sp), text, Array.CreateInstance(tMod, 0) });
                    SetDef(def, "ByRows", true);
                    SetDef(def, "Takes", fSpTakes.GetValue(sp));
                    SetDef(def, "CostOf", Lambda(AccessTools.Field(tGemDef, "CostOf").FieldType, mEitrOf, sp, 0));
                    SetDef(def, "SpellCanRun", Lambda(AccessTools.Field(tGemDef, "SpellCanRun").FieldType, mCanTrigger, sp, 0));
                    SetDef(def, "SpellRun", Lambda(AccessTools.Field(tGemDef, "SpellRun").FieldType, mRunTriggered, sp, 0));
                    FieldInfo fKinds = AccessTools.Field(tGemDef, "OnKinds");
                    Array kinds = Array.CreateInstance(fKinds.FieldType.GetElementType(), 2);
                    kinds.SetValue(Enum.ToObject(kinds.GetType().GetElementType(), 33), 0);
                    kinds.SetValue(Enum.ToObject(kinds.GetType().GetElementType(), 34), 1);
                    fKinds.SetValue(def, kinds);
                    var fixedSet = (HashSet<string>)AccessTools.Field(tGemDef, "Fixed").GetValue(def);
                    if (gem.Takes != 0) { mDefNum.Invoke(def, new object[] { "share", 1f, true }); fixedSet.Add("share"); }
                    mDefNum.Invoke(def, new object[] { "eitr", 1f, true });
                    fixedSet.Add("eitr");
                    AccessTools.Method(tGemDef, "PaidIn").Invoke(def, new object[] { new[] { "eitr" } });
                    SetDef(def, "Own", fSpOwn.GetValue(sp));
                    SetDef(def, "LevelRows", fSpLevel.GetValue(sp));
                    SetDef(def, "Leveled", gem.Takes == 0);
                    fSpDef.SetValue(sp, def);
                    if (!CatalogAdd(def)) throw new Exception("GemCatalog.Register lehnt " + gem.Id + " ab");
                    ((IList)fCatGranted.GetValue(null)).Add(def);
                    Register(def, new Color(0.59f, 0.16f, 0.17f));

                    // Text der Item-Zeile und Kurzname
                    ((IDictionary)fStI.GetValue(null))[row] = mStFlag.Invoke(null, new object[] { MsGrantLine(gem) });
                    ((IDictionary)fStA.GetValue(null))[row] = gem.Name;

                    byStaff[gem.Prefab] = sp;
                    ((IDictionary)fSsByProvider.GetValue(null))[prov] = sp;
                    mAltAdd.Invoke(null, new[] { prov });
                    newSpells.Add(sp);
                    newProviders.Add(prov);
                    msBySpell[sp] = gem;
                    msGemsMade++;
                });
            }
            if (newSpells.Count > 0)
            {
                Array a2 = Array.CreateInstance(tSpell, all.Length + newSpells.Count);
                Array.Copy(all, a2, all.Length);
                for (int i = 0; i < newSpells.Count; i++) a2.SetValue(newSpells[i], all.Length + i);
                fSsAll.SetValue(null, a2);
                Array p1 = (Array)fSsProviders.GetValue(null);
                Array p2 = Array.CreateInstance(tProvider, p1.Length + newProviders.Count);
                Array.Copy(p1, p2, p1.Length);
                for (int i = 0; i < newProviders.Count; i++) p2.SetValue(newProviders[i], p1.Length + i);
                fSsProviders.SetValue(null, p2);
            }

            // Vorlagen und Wirkungen
            MethodInfo mProjSetup = AccessTools.Method(typeof(Projectile), "Setup");
            MethodInfo mTrigger = AccessTools.Method(typeof(Attack), "OnAttackTrigger");
            MethodInfo mFire = AccessTools.Method(typeof(Attack), "FireProjectileBurst");
            MethodInfo mDamage = AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) });
            MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage");
            Try(failed, "StaffSpells.Make (Einzelschuss, Eissplitter)", delegate { harmony.Patch(mMake, prefix: Hm("MsMakePrefix")); });
            // 2.1.1: kein Eingriff mehr in die Projektilzahl (PoV zaehlt Zusatz-Projektile in Attack.Start dazu); nur Diagnose
            mAltOwnPrimary = AccessTools.Method(tAlt, "OwnPrimary");
            MethodInfo mStart = AccessTools.Method(typeof(Attack), "Start");
            if (mStart != null) Try(failed, "Attack.Start (MS-Diagnose)", delegate
                {
                    HarmonyMethod pre = Hm("MsDiagStartPrefix");
                    pre.priority = Priority.First;
                    HarmonyMethod hm = Hm("MsDiagStartPostfix");
                    hm.priority = Priority.Last; // nach PoVs ProjectileMods.Attack_Start (Zusatz-Projektile) und AltAttacks
                    harmony.Patch(mStart, prefix: pre, postfix: hm);
                });
            MethodInfo mTry = AccessTools.Method(typeof(Humanoid), "StartAttack", new[] { typeof(Character), typeof(bool) });
            if (mTry != null) Try(failed, "Humanoid.StartAttack (MS-Diagnose)", delegate
                {
                    HarmonyMethod hm = Hm("MsDiagTryPostfix");
                    hm.priority = Priority.Last;
                    harmony.Patch(mTry, postfix: hm);
                });
            // 2.1.1 (Nutzer): verliehene Zauber nur mit dem verleihenden Item - PoVs Hand-Rueckfall sperren
            MethodInfo mHandNode = AccessTools.Method(tSS, "HandNode", new[] { typeof(ItemDrop.ItemData) });
            if (mHandNode != null) Try(failed, "StaffSpells.HandNode (nur verleihendes Item)", delegate { harmony.Patch(mHandNode, transpiler: Hm("MsHandNodeTranspiler")); });
            if (mFire != null) Try(failed, "Attack.FireProjectileBurst (MS-Diagnose)", delegate
                {
                    HarmonyMethod pre = Hm("MsDiagFirePrefix");
                    pre.priority = Priority.Last;
                    HarmonyMethod post = Hm("MsDiagFirePostfix");
                    post.priority = Priority.Last;
                    harmony.Patch(mFire, prefix: pre, postfix: post);
                });
            // 2.1.1: PoV vergroessert jedes Aoe des Spielers samt Partikeln und Collidern; bei MS-Prefabs nur den Radius
            Type tBlasts = AccessTools.TypeByName("PassiveTree.Blasts");
            MethodInfo mGrow = tBlasts != null ? tBlasts.GetMethod("Grow", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                new[] { typeof(Aoe), typeof(float) }, null) : null;
            if (mGrow != null) Try(failed, "Blasts.Grow (MS-Flaechen nur Radius)", delegate { harmony.Patch(mGrow, prefix: Hm("MsGrowPrefix")); });
            else WarnOnce("ms-grow", "MS-Staebe: PoV Blasts.Grow nicht gefunden - MS-Flaechen wachsen wie bei PoV");
            if (mProjSetup != null)
                Try(failed, "Projectile.Setup (MS-Gems)", delegate
                {
                    HarmonyMethod hm = Hm("MsSetupPostfix");
                    hm.priority = Priority.Last; // nach PoVs Shot.Postfix, der die SpellMark setzt
                    harmony.Patch(mProjSetup, postfix: hm);
                });
            if (mTrigger != null) Try(failed, "Attack.OnAttackTrigger (MS-Gems)", delegate { harmony.Patch(mTrigger, postfix: Hm("MsTriggerPostfix")); });
            if (mDamage != null) Try(failed, "Character.Damage (MS-Gems)", delegate { harmony.Patch(mDamage, prefix: Hm("MsDamagePrefix")); });
            if (mRpcDamage != null) Try(failed, "Character.RPC_Damage (MS-Status)", delegate { harmony.Patch(mRpcDamage, prefix: Hm("MsTakenPrefix")); });
            foreach (MsGem g in MsGems)
            {
                iconKeys["gemhex:" + g.Id] = "hex_" + g.Id + ".png";
            }
            try { MsJotunn.AddEffects(); }
            catch (Exception e) { failed.Add("MS-Status-Effekte: " + e.Message); }
            return msState = "MS-Staebe: " + msJoined + "/" + MsJoins.Length + " an PoV-Zauber gehaengt, " + msGemsMade + "/" + MsGems.Length +
                             " eigene Gems (Zeilen 9101-9110), Status-Effekte " + MsJotunn.Made +
                             ", Zauber nur mit verleihendem Item: " + (msHandSites == 1 ? "an" : msHandSites == 2 ? "an (PoV selbst)" : "AUS") + ", Diagnose [MS-Diag] an";
        }

        static void SetDef(object def, string field, object v)
        {
            FieldInfo f = AccessTools.Field(tGemDef, field);
            if (f == null) throw new MissingFieldException("GemDef." + field);
            f.SetValue(def, v);
        }

        // Delegat fuer PoVs private Methoden, ohne PoV-Typen im Quelltext. mode 0: (a, b, c) => m(spell, a, b, c);
        // mode 1 (Provider.Applies): (it, st) => m(it, spell); mode 2 (Provider.Make): (it, own) => m(spell, own), wie PoVs Lambdas.
        // StaffSpells.Make: PoV 7.0.2 Make(Spell, Attack), 7.0.3 Make(Spell, ItemData, Attack)
        internal static MethodInfo MsMakeMethod()
        {
            if (tSS == null || tSpell == null) return null;
            foreach (MethodInfo mi in tSS.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                ParameterInfo[] ps = mi.GetParameters();
                if (mi.Name == "Make" && mi.ReturnType == typeof(Attack) && ps.Length >= 2 && ps[0].ParameterType == tSpell &&
                    ps[ps.Length - 1].ParameterType == typeof(Attack) && ps[ps.Length - 1].Name == "own") return mi;
            }
            return null;
        }

        // PoV 7.0.3: Provider.Variant (Func<ItemData, string>) setzt PoV fuer jeden Zauber auf StaffSpells.Variant; 7.0.2 hat es nicht
        static void MsSetVariant(object prov)
        {
            FieldInfo f = tProvider.GetField("Variant");
            if (f == null) return;
            MethodInfo v = AccessTools.Method(tSS, "Variant", new[] { typeof(ItemDrop.ItemData) });
            if (v == null) { WarnOnce("ms-variant", "MS-Staebe: Provider.Variant ohne StaffSpells.Variant - bleibt leer"); return; }
            f.SetValue(prov, Delegate.CreateDelegate(f.FieldType, v));
        }

        static Delegate Lambda(Type delegateType, MethodInfo target, object spell, int mode)
        {
            MethodInfo inv = delegateType.GetMethod("Invoke");
            ParameterInfo[] dp = inv.GetParameters();
            var ps = new ParameterExpression[dp.Length];
            for (int i = 0; i < dp.Length; i++) ps[i] = Expression.Parameter(dp[i].ParameterType, "p" + i);
            Expression sp = Expression.Constant(spell, tSpell);
            // Argumente nach Typ: Spell = unser Zauber, sonst der naechste freie Delegat-Parameter desselben Typs. So passt es zu
            // PoV 7.0.2 (Make(Spell, Attack)) und 7.0.3 (Make(Spell, ItemData, Attack)); mode bleibt nur als Erwartung im Aufruf.
            ParameterInfo[] tp = target.GetParameters();
            var args = new List<Expression>();
            var used = new bool[ps.Length];
            foreach (ParameterInfo t in tp)
            {
                if (t.ParameterType == tSpell) { args.Add(sp); continue; }
                int k = -1;
                for (int i = 0; i < ps.Length && k < 0; i++) if (!used[i] && t.ParameterType.IsAssignableFrom(ps[i].Type)) k = i;
                for (int i = 0; i < ps.Length && k < 0; i++) if (!used[i] && ps[i].Type.IsAssignableFrom(t.ParameterType)) k = i;
                if (k < 0) throw new InvalidOperationException(target.Name + ": kein Delegat-Parameter fuer " + t.ParameterType.Name + " (Modus " + mode + ")");
                used[k] = true;
                args.Add(ps[k].Type == t.ParameterType ? (Expression)ps[k] : Expression.Convert(ps[k], t.ParameterType));
            }
            Expression body = Expression.Call(target, args);
            if (inv.ReturnType != typeof(void) && body.Type != inv.ReturnType) body = Expression.Convert(body, inv.ReturnType);
            return Expression.Lambda(delegateType, body, ps).Compile();
        }

        static Delegate NameLambda(Type delegateType, MethodInfo catName, object spell)
        {
            Expression def = Expression.Field(Expression.Constant(spell, tSpell), fSpDef);
            return Expression.Lambda(delegateType, Expression.Call(catName, def)).Compile();
        }

        // ---------------------------------------------------------------- Vorlagen (Einzelschuss, Zieh-Salve)

        static GameObject msShards;

        static GameObject IceShards()
        {
            if (msShards != null || ObjectDB.instance == null) return msShards;
            GameObject p = ObjectDB.instance.GetItemPrefab("StaffIceShards");
            ItemDrop d = p != null ? p.GetComponent<ItemDrop>() : null;
            if (d != null && d.m_itemData.m_shared.m_attack != null) msShards = d.m_itemData.m_shared.m_attack.m_attackProjectile;
            return msShards;
        }

        static MethodInfo mAltOwnPrimary;

        // 2.1.1: Welche MS-Waffe gehoert zu diesem Original-Angriff? PoV baut die Zauber-Angriffe fuer das ganze Inventar
        // (AltAttacks.Refresh) und speichert sie; die Waffe in der Hand ist dabei oft eine andere (Fehler in 2.1.0).
        // m_shared ist je Prefab geteilt, AltAttacks.OwnPrimary(m_shared) liefert den Original-Angriff vor PoVs Ersatz.
        // 2.1.3 (Autopilot 05.12.): AltAttacks.OwnPrimary/SharedData stimmen im Spiel nicht mit dem Original-Angriff ueberein, den
        // PoV an Make gibt (Prime Monolith blieb Dauerfeuer). Darum zuerst ueber das Geschoss: die drei umgebauten Waffen haben
        // eigene MS-Geschosse (_DO), die beim Klonen gleich bleiben.
        static readonly string[] MsReworked = { "StaffStonecallerBurst_DO", "StaffStormcallerShocker_DO", "BowFrostcallerIce_DO" };
        static Dictionary<string, string> msByProjectile;

        internal static string MsPrefabOfProjectile(string projectile)
        {
            if (string.IsNullOrEmpty(projectile) || !projectile.EndsWith("_DO") || ObjectDB.instance == null) return null;
            if (msByProjectile == null || msByProjectile.Count < MsReworked.Length)
            {
                var map = new Dictionary<string, string>();
                foreach (string pf in MsReworked)
                {
                    GameObject go = ObjectDB.instance.GetItemPrefab(pf);
                    ItemDrop d = go != null ? go.GetComponent<ItemDrop>() : null;
                    if (d == null || d.m_itemData == null || d.m_itemData.m_shared == null) continue;
                    Attack orig = null;
                    try { if (mAltOwnPrimary != null) orig = mAltOwnPrimary.Invoke(null, new object[] { d.m_itemData.m_shared }) as Attack; } catch (Exception) { }
                    foreach (Attack a in new[] { orig, d.m_itemData.m_shared.m_attack })
                        if (a != null && a.m_attackProjectile != null && a.m_attackProjectile.name.EndsWith("_DO")) map[a.m_attackProjectile.name] = pf;
                }
                msByProjectile = map;
            }
            string prefab;
            return msByProjectile.TryGetValue(projectile, out prefab) ? prefab : null;
        }

        internal static string MsPrefabOfOwn(Attack own)
        {
            if (own == null || ObjectDB.instance == null) return null;
            string prefab;
            if (MsRt.ownPrefab.TryGetValue(own, out prefab)) return prefab;
            prefab = own.m_attackProjectile != null ? MsPrefabOfProjectile(own.m_attackProjectile.name) : null;
            if (prefab != null) { MsRt.ownPrefab[own] = prefab; return prefab; }
            if (MsRt.ownMapped == ObjectDB.instance.m_items.Count) return null; // schon vollstaendig gesucht
            MsRt.ownMapped = ObjectDB.instance.m_items.Count;
            foreach (string pf in MsAllPrefabs())
            {
                GameObject go = ObjectDB.instance.GetItemPrefab(pf);
                ItemDrop d = go != null ? go.GetComponent<ItemDrop>() : null;
                if (d == null || d.m_itemData == null || d.m_itemData.m_shared == null) continue;
                ItemDrop.ItemData.SharedData sh = d.m_itemData.m_shared;
                Attack orig = null;
                try { if (mAltOwnPrimary != null) orig = mAltOwnPrimary.Invoke(null, new object[] { sh }) as Attack; } catch (Exception) { }
                if (orig != null) MsRt.ownPrefab[orig] = pf;
                if (sh.m_attack != null && !MsRt.ownPrefab.ContainsKey(sh.m_attack)) MsRt.ownPrefab[sh.m_attack] = pf;
            }
            return MsRt.ownPrefab.TryGetValue(own, out prefab) ? prefab : null;
        }

        // alle 16 MS-Prefabs: (a) und (b)
        internal static List<string> MsAllPrefabs()
        {
            var l = new List<string>();
            foreach (string[] j in MsJoins) l.Add(j[0]);
            foreach (MsGem g in MsGems) l.Add(g.Prefab);
            return l;
        }

        // StaffSpells.Make(spell, [item,] own): Prime Monolith/Thundersurge Einzelschuss statt Dauerfeuer, Crystaldraw Eissplitter.
        // 2.1.1: Projektilzahl, Kosten und Streuung bleiben die der Waffe; PoV zaehlt Zusatz-Projektile (Supports, Level) beim
        // Angriffsstart dazu, so passt die Zahl zur Anzeige.
        static void MsMakePrefix(ref Attack own)
        {
            try
            {
                if (own == null) return;
                string prefab = MsPrefabOfOwn(own);
                if (prefab == null) return;
                string anim = MsSingleShot(prefab);
                if (anim != null)
                {
                    own = own.Clone();
                    own.m_attackAnimation = anim;
                    own.m_loopingAttack = false;
                    own.m_projectileBursts = 1;
                    own.m_burstInterval = 0f;
                    own.m_perBurstResourceUsage = false;
                    // Valheims Animator kennt staff_fireball nur als Kette (staff_fireball0/1, wie StaffFireball mit 2 Stufen);
                    // ohne Kette startet die Animation nicht und nichts wird geschossen (Autopilot 05.12., Prime Monolith links)
                    own.m_attackChainLevels = MsChainOf(anim, own.m_attackChainLevels);
                    MsDiag("Vorlage " + prefab + ": Einzelschuss (" + anim + ", Kette " + own.m_attackChainLevels + "), Projektile " + own.m_projectiles + ", Eitr " + own.m_attackEitr.ToString("0.#"));
                    return;
                }
                if (prefab == "BowFrostcallerIce_DO")
                {
                    GameObject shards = IceShards();
                    if (shards == null) { MsDiag("Vorlage Crystaldraw: Eissplitter-Geschoss fehlt, eigener Pfeil bleibt"); return; }
                    own = own.Clone();
                    own.m_attackProjectile = shards;
                    own.m_projectileAccuracy = Mathf.Max(own.m_projectileAccuracy, 4f);
                    MsDiag("Vorlage Crystaldraw: Eissplitter statt Pfeil, Projektile " + own.m_projectiles + " (PoV zaehlt Zusaetze dazu)");
                }
            }
            catch (Exception e) { WarnOnce("ms-make", "MS-Vorlage: " + e.Message); }
        }

        // ---------------------------------------------------------------- Nur mit dem verleihenden Item (2.1.1, Nutzer)

        // PoVs StaffSpells.HandNode(item): erst der eigene verliehene Zauber des Items (byStaff + NodeOf), sonst ein beliebiger
        // verliehener Zauber aus der Hand-Zelle eines anderen Items ("Stab ohne eigenen Gem zaubert den Gem eines anderen").
        // Nutzer 05.12.2026: ein verliehener Zauber nur mit dem Item, das ihn verleiht. Der Rueckfall beginnt mit dem einzigen
        // Aufruf GemPlayer.get_Scheme(); er wird durch null ersetzt, dann liefert HandNode dort null. Meta-Gem-Ausloesung
        // ("Beside a meta gem it is triggered instead, with any weapon") ist ein eigener, im Gem-Text beschriebener Weg und bleibt.
        // 1 = Rueckfall gesperrt (PoV 7.0.2), 2 = nicht noetig (PoV 7.0.3: HandNode = ItemGrants.NodeOf(scheme, item), an das Item
        // gebunden), 0 = nicht gesperrt (Muster unbekannt, PoV unveraendert)
        internal static int msHandSites;

        static IEnumerable<CodeInstruction> MsHandNodeTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            string why;
            List<CodeInstruction> list = MsHandRewrite(new List<CodeInstruction>(instructions), out why);
            if (why != null && msHandSites != 2) WarnOnce("ms-hand", "MS-Staebe: Hand-Rueckfall nicht gesperrt (" + why + "), PoV unveraendert");
            return list;
        }

        static bool MsIsCall(CodeInstruction ci, string type, string name, int args)
        {
            MethodInfo m = ci.operand as MethodInfo;
            return (ci.opcode == System.Reflection.Emit.OpCodes.Call || ci.opcode == System.Reflection.Emit.OpCodes.Callvirt) && m != null && m.Name == name &&
                   m.DeclaringType != null && m.DeclaringType.Name == type && m.GetParameters().Length == args;
        }

        // Nur PoVs 7.0.2-Aufbau: StaffSpells.NodeOf(item, spell) (eigener Zauber), danach genau ein GemPlayer.get_Scheme() (Rueckfall).
        internal static List<CodeInstruction> MsHandRewrite(List<CodeInstruction> list, out string why)
        {
            int at = -1, n = 0, own = -1, bound = -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (MsIsCall(list[i], "GemPlayer", "get_Scheme", 0)) { at = i; n++; }
                if (MsIsCall(list[i], "StaffSpells", "NodeOf", 2) && own < 0) own = i;
                if (MsIsCall(list[i], "ItemGrants", "NodeOf", 3)) bound = i;
            }
            if (own < 0 && bound >= 0) { msHandSites = 2; why = "nicht noetig, PoV bindet den Gem selbst an das Item"; return list; }
            if (n != 1 || own < 0 || at < own) { why = "Muster unbekannt (get_Scheme " + n + "x, eigener Zauber " + (own >= 0 ? "ja" : "nein") + ")"; return list; }
            var repl = new CodeInstruction(System.Reflection.Emit.OpCodes.Ldnull);
            repl.labels.AddRange(list[at].labels);
            repl.blocks.AddRange(list[at].blocks);
            list[at] = repl;
            msHandSites = 1;
            why = null;
            return list;
        }

        // ---------------------------------------------------------------- Diagnose (2.1.1, Wunsch Hauptchat/Nutzer)
        // Eine Zeile je Ausloesung mit einer MS-Waffe: Versuch (Humanoid.StartAttack), Start (Weg, Gem, Projektile, Kosten),
        // Schuss (Projektile laut Angriff und tatsaechlich erzeugt, Eitr-Abzug), Wirkungen (Flaeche, Glut, Rueckflug, Treffer).

        static readonly Dictionary<string, float> msDiagSeen = new Dictionary<string, float>();
        static int msDiagShots, msDiagBursts;
        static float msDiagEitr0, msDiagStam0;
        static MethodInfo mAltMadeBy;
        static FieldInfo fProvId;

        // gleiche Zeile hoechstens einmal je Sekunde (je Text, auch wenn sich zwei Zeilen abwechseln)
        internal static void MsDiag(string s)
        {
            try
            {
                float now = Time.time, last;
                if (msDiagSeen.TryGetValue(s, out last) && now - last < 1f) return;
                if (msDiagSeen.Count > 200) msDiagSeen.Clear();
                msDiagSeen[s] = now;
                if (log != null) log.LogInfo("[MS-Diag] " + s);
            }
            catch (Exception) { }
        }

        // ---- Gem-Wahl fuer die Waffe in der Hand (Nachtrag Hauptchat 05.12.: welchen Gem PoV waehlt und warum)
        // PoV 7.0.2: HandNode(item) = NodeOf(item, byStaff[Prefab]) = Knoten mit Gem.Iid == "i:" + UidOf(item) + ":" + Def.Id,
        // nur wenn ByHand (Zustand Working, Zauber mit Replaces, Eingang kein Meta-Gem). Verleihen nur Items in der obersten
        // Inventarreihe (ItemGrants.Sources: m_gridPos.y == 0); frische Gems liegen in ihrer Home-Zelle (home:<gem>@<uid>).
        // PoV 7.0.3: zusaetzlich Scheme.ItemHands[Iid] == UidOf(item).
        static bool msDgReady;
        static float msDgLastT = -10f;
        static MethodInfo mDgScheme, mDgUidItem, mDgUidGem, mDgTriggered, mDgByHand, mDgStaff;
        static FieldInfo fDgNodes, fDgItemHands, fDgNodeGem, fDgNodeCell, fDgNodeState, fDgNodeWhy, fDgCellId, fDgGemDef, fDgGemIid, fDgDefId;

        static void MsDiagHandInit()
        {
            if (msDgReady) return;
            msDgReady = true;
            Type tGP = AccessTools.TypeByName("PassiveTree.Gems.GemPlayer"), tIG = AccessTools.TypeByName("PassiveTree.Gems.ItemGrants"),
                 tSch = AccessTools.TypeByName("PassiveTree.Gems.Scheme"), tN = AccessTools.TypeByName("PassiveTree.Gems.Node"),
                 tGI = AccessTools.TypeByName("PassiveTree.Gems.GemInstance"), tCl = AccessTools.TypeByName("PassiveTree.Gems.Cell"),
                 tCast = AccessTools.TypeByName("PassiveTree.Gems.GemCast"), tTech = AccessTools.TypeByName("PassiveTree.Gems.GemTechniques"),
                 tSG = AccessTools.TypeByName("PassiveTree.Gems.SpellGems"), tDef = AccessTools.TypeByName("PassiveTree.Gems.GemDef");
            mDgScheme = tGP != null ? AccessTools.PropertyGetter(tGP, "Scheme") : null;
            mDgUidItem = tIG != null ? AccessTools.Method(tIG, "UidOf", new[] { typeof(ItemDrop.ItemData) }) : null;
            mDgUidGem = tIG != null && tGI != null ? AccessTools.Method(tIG, "UidOf", new[] { tGI }) : null;
            mDgTriggered = tCast != null && tN != null ? AccessTools.Method(tCast, "Triggered", new[] { tN }) : null;
            mDgByHand = tTech != null && tN != null ? AccessTools.Method(tTech, "ByHand", new[] { tN }) : null;
            mDgStaff = tSG != null ? AccessTools.Method(tSG, "Staff", new[] { typeof(ItemDrop.ItemData) }) : null;
            fDgNodes = tSch != null ? AccessTools.Field(tSch, "Nodes") : null;
            fDgItemHands = tSch != null ? AccessTools.Field(tSch, "ItemHands") : null; // nur PoV 7.0.3
            fDgNodeGem = tN != null ? AccessTools.Field(tN, "Gem") : null;
            fDgNodeCell = tN != null ? AccessTools.Field(tN, "Cell") : null;
            fDgNodeState = tN != null ? AccessTools.Field(tN, "State") : null;
            fDgNodeWhy = tN != null ? AccessTools.Field(tN, "Why") : null;
            fDgCellId = tCl != null ? AccessTools.Field(tCl, "Id") : null;
            fDgGemDef = tGI != null ? AccessTools.Field(tGI, "Def") : null;
            fDgGemIid = tGI != null ? AccessTools.Field(tGI, "Iid") : null;
            fDgDefId = tDef != null ? AccessTools.Field(tDef, "Id") : null;
        }

        // Gem nicht unter den aufgeloesten Board-Knoten: liegt er in der Ablage (BoardState.Cells, z. B. home:<gem>@<uid>)?
        static MethodInfo mDgState;
        static FieldInfo fDgStateCells;
        static string MsDiagStored(string uid, string ownId)
        {
            try
            {
                if (mDgState == null)
                {
                    Type tGP = AccessTools.TypeByName("PassiveTree.Gems.GemPlayer"), tBS = AccessTools.TypeByName("PassiveTree.Gems.BoardState");
                    mDgState = tGP != null ? AccessTools.PropertyGetter(tGP, "State") : null;
                    fDgStateCells = tBS != null ? AccessTools.Field(tBS, "Cells") : null;
                }
                IDictionary cells = MsGet(fDgStateCells, mDgState != null ? mDgState.Invoke(null, null) : null) as IDictionary;
                string iid = "i:" + uid + ":" + ownId;
                if (cells != null)
                    foreach (DictionaryEntry e in cells)
                        if (MsGet(fDgGemIid, e.Value) as string == iid)
                            return "; eigener Gem liegt in der Ablage (" + e.Key + "), nicht im Board: wirkt erst, wenn er in eine Board-Zelle gesetzt ist";
                return "; eigener Gem NICHT verliehen (weder Board noch Ablage)";
            }
            catch (Exception) { return "; eigener Gem NICHT auf dem Board"; }
        }

        static string MsShort(string uid) { return string.IsNullOrEmpty(uid) ? "-" : uid.Length > 8 ? uid.Substring(0, 8) : uid; }

        static object MsGet(FieldInfo f, object o) { return f != null && o != null ? f.GetValue(o) : null; }

        internal static bool MsDiagIsStaff(ItemDrop.ItemData w)
        {
            try { MsDiagHandInit(); return w != null && mDgStaff != null && (bool)mDgStaff.Invoke(null, new object[] { w }); }
            catch (Exception) { return false; }
        }

        static string MsDiagHand(ItemDrop.ItemData w)
        {
            MsDiagHandInit();
            var sb = new System.Text.StringBuilder();
            string pf = MsPrefabOf(w);
            object sp = null;
            IDictionary bs = fSsByStaff != null ? fSsByStaff.GetValue(null) as IDictionary : null;
            if (bs != null && pf != null && bs.Contains(pf)) sp = bs[pf];
            object spDef = sp != null && fSpDef != null ? fSpDef.GetValue(sp) : null;
            string ownId = MsGet(fDgDefId, spDef) as string;
            string uid = mDgUidItem != null ? mDgUidItem.Invoke(null, new object[] { w }) as string : null;
            bool staff = MsDiagIsStaff(w);
            sb.Append("Gem-Wahl ").Append(pf).Append(": Stab fuer PoV ").Append(staff ? "ja" : "NEIN")
              .Append(", eigener verliehener Gem ").Append(ownId ?? "keiner")
              .Append(", Item-UID ").Append(MsShort(uid))
              .Append(", oberste Inventarreihe ").Append(w.m_gridPos.y == 0 ? "ja" : "NEIN (Reihe " + (w.m_gridPos.y + 1) + ", verleiht dort nicht)");

            object scheme = mDgScheme != null ? mDgScheme.Invoke(null, null) : null;
            IDictionary nodes = MsGet(fDgNodes, scheme) as IDictionary;
            IDictionary hands = MsGet(fDgItemHands, scheme) as IDictionary;
            if (ownId != null)
            {
                int found = 0;
                if (nodes != null)
                    foreach (object n in nodes.Values)
                    {
                        object gi = MsGet(fDgNodeGem, n);
                        if (gi == null || MsGet(fDgDefId, MsGet(fDgGemDef, gi)) as string != ownId) continue;
                        if (++found > 3) { sb.Append("; weitere"); break; }
                        string iid = MsGet(fDgGemIid, gi) as string;
                        string guid = mDgUidGem != null ? mDgUidGem.Invoke(null, new[] { gi }) as string : null;
                        string cell = MsGet(fDgCellId, MsGet(fDgNodeCell, n)) as string;
                        object state = MsGet(fDgNodeState, n);
                        IList why = MsGet(fDgNodeWhy, n) as IList;
                        bool trig = mDgTriggered != null && (bool)mDgTriggered.Invoke(null, new[] { n });
                        bool byHand = mDgByHand != null && (bool)mDgByHand.Invoke(null, new[] { n });
                        sb.Append("; eigener Gem in ").Append(cell != null && cell.StartsWith("home:") ? "Home-Zelle" : "Zelle " + cell)
                          .Append(": UID ").Append(guid == uid ? "passt" : "FREMD " + MsShort(guid));
                        if (hands != null)
                        {
                            string bound = iid != null && hands.Contains(iid) ? hands[iid] as string : null;
                            sb.Append(", an Hand ").Append(bound == null ? "-" : bound == uid ? "dieses Item" : "FREMD " + MsShort(bound));
                        }
                        sb.Append(", Zustand ").Append(state);
                        if (why != null && why.Count > 0)
                        {
                            sb.Append(" (");
                            for (int i = 0; i < why.Count && i < 3; i++) sb.Append(i > 0 ? " / " : "").Append(why[i]);
                            sb.Append(")");
                        }
                        if (trig) sb.Append(", Eingang Meta-Gem: wird ausgeloest, kein Handzauber");
                        sb.Append(", Handzauber ").Append(byHand ? "ja" : "NEIN");
                    }
                if (found == 0) sb.Append(nodes == null ? "; Board unbekannt" : MsDiagStored(uid, ownId));
            }

            object hn = mSsHandNode != null ? mSsHandNode.Invoke(null, new object[] { w }) : null;
            if (hn == null) sb.Append("; PoV waehlt keinen Zauber (Angriff der Waffe)");
            else
            {
                object gi = MsGet(fDgNodeGem, hn);
                string id = MsGet(fDgDefId, MsGet(fDgGemDef, gi)) as string;
                string guid = gi != null && mDgUidGem != null ? mDgUidGem.Invoke(null, new[] { gi }) as string : null;
                bool mine = id != null && id == ownId && guid == uid;
                sb.Append("; PoV waehlt ").Append(id ?? "?").Append(mine ? " (eigener Gem gefunden)" : " (Rueckgriff: Gem eines anderen Items, UID " + MsShort(guid) + ")");
            }
            return sb.ToString();
        }

        static string MsPrefabOf(ItemDrop.ItemData it)
        {
            return it != null && it.m_dropPrefab != null ? it.m_dropPrefab.name : null;
        }

        static bool MsIsMsItem(ItemDrop.ItemData it)
        {
            string pf = MsPrefabOf(it);
            return pf != null && pf.EndsWith("_DO") && MsAllPrefabs().Contains(pf);
        }

        // Weg und Gem eines Angriffs: PoV-Provider (AltAttacks.MadeBy) und Zauber (StaffSpells.OfAttack)
        static string MsDiagPath(Attack a)
        {
            if (a == null) return "kein Angriff";
            string prov = null, spell = null;
            try
            {
                if (mAltMadeBy == null && tAlt != null) mAltMadeBy = AccessTools.Method(tAlt, "MadeBy", new[] { typeof(Attack) });
                object p = mAltMadeBy != null ? mAltMadeBy.Invoke(null, new object[] { a }) : null;
                if (p != null) { if (fProvId == null) fProvId = p.GetType().GetField("Id"); prov = fProvId != null ? (string)fProvId.GetValue(p) : "?"; }
                object sp = mSsOfAttack != null ? mSsOfAttack.Invoke(null, new object[] { a }) : null;
                if (sp != null) spell = (string)fSpId.GetValue(sp);
            }
            catch (Exception) { }
            return (prov != null ? "PoV-Ersatz " + prov : "eigener Angriff der Waffe") + (spell != null ? ", Zauber " + spell : "");
        }

        static string MsDiagAttack(Attack a)
        {
            return "Anim " + a.m_attackAnimation + ", Typ " + a.m_attackType + ", Geschoss " + (a.m_attackProjectile != null ? a.m_attackProjectile.name : "-") +
                   ", Projektile " + a.m_projectiles + ", Bursts " + a.m_projectileBursts + (a.m_loopingAttack ? " (Dauerfeuer)" : "") +
                   ", Eitr " + a.m_attackEitr.ToString("0.#") + ", Ausdauer " + a.m_attackStamina.ToString("0.#") + ", Schaden x" + a.m_damageMultiplier.ToString("0.##");
        }

        static void MsDiagTryPostfix(Humanoid __instance, bool secondaryAttack, bool __result)
        {
            try
            {
                if (__instance == null || __instance != Player.m_localPlayer) return;
                ItemDrop.ItemData w = __instance.GetCurrentWeapon();
                bool ms = MsIsMsItem(w);
                // Gem-Wahl bei jedem Linksklick mit einer MS-Waffe oder einem Stab (auch PoV-/Vanilla-Staebe: wer zaubert welchen Gem)
                if (!secondaryAttack && w != null && Time.time - msDgLastT >= 0.5f && (ms || MsDiagIsStaff(w)))
                {
                    msDgLastT = Time.time; // Dauerfeuer ruft StartAttack oft auf: hoechstens zweimal je Sekunde rechnen
                    try { MsDiag(MsDiagHand(w)); }
                    catch (Exception e) { WarnOnce("ms-diag-hand", "MS-Diagnose Gem-Wahl: " + e.Message); }
                }
                if (!ms) return;
                Attack a = secondaryAttack ? w.m_shared.m_secondaryAttack : w.m_shared.m_attack;
                MsDiag("Versuch " + MsPrefabOf(w) + (secondaryAttack ? " rechts" : " links") + ": " + (__result ? "gestartet" : "NICHT gestartet") + "; " +
                       MsDiagPath(a) + "; " + (a != null ? MsDiagAttack(a) : "") +
                       "; Eitr frei " + ((Player)__instance).GetEitr().ToString("0") + ", Ausdauer frei " + ((Player)__instance).GetStamina().ToString("0"));
            }
            catch (Exception e) { WarnOnce("ms-diag-try", "MS-Diagnose: " + e.Message); }
        }

        static void MsDiagStartPrefix(Humanoid character)
        {
            try
            {
                Player p = character as Player;
                if (p == null || p != Player.m_localPlayer) return;
                msDiagEitr0 = p.GetEitr(); msDiagStam0 = p.GetStamina();
            }
            catch (Exception) { }
        }

        static void MsDiagStartPostfix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon, bool __result)
        {
            try
            {
                Player p = character as Player;
                if (p == null || p != Player.m_localPlayer || !MsIsMsItem(weapon)) return;
                msDiagBursts = 0;
                MsDiag("Start " + MsPrefabOf(weapon) + ": " + (__result ? "ok" : "abgelehnt") + "; " + MsDiagPath(__instance) + "; " + MsDiagAttack(__instance) +
                       " (Projektile nach PoVs Zusatz-Projektilen); bezahlt Eitr " + (msDiagEitr0 - p.GetEitr()).ToString("0.#") +
                       ", Ausdauer " + (msDiagStam0 - p.GetStamina()).ToString("0.#"));
            }
            catch (Exception e) { WarnOnce("ms-diag-start", "MS-Diagnose: " + e.Message); }
        }

        static void MsDiagFirePrefix(Attack __instance, Humanoid ___m_character)
        {
            msDiagShots = 0;
            try
            {
                Player p = ___m_character as Player;
                if (p != null && p == Player.m_localPlayer) { msDiagEitr0 = p.GetEitr(); msDiagStam0 = p.GetStamina(); }
            }
            catch (Exception) { }
        }

        static void MsDiagFirePostfix(Attack __instance, Humanoid ___m_character, ItemDrop.ItemData ___m_weapon)
        {
            try
            {
                Player p = ___m_character as Player;
                if (p == null || p != Player.m_localPlayer || !MsIsMsItem(___m_weapon)) return;
                if (++msDiagBursts > 3) return; // Dauerfeuer: nur die ersten 3 Bursts je Angriff
                MsDiag("Schuss " + MsPrefabOf(___m_weapon) + " Burst " + msDiagBursts + ": Projektile laut Angriff " + __instance.m_projectiles + ", erzeugt " +
                       msDiagShots + " (" + (__instance.m_attackProjectile != null ? __instance.m_attackProjectile.name : "-") + "), Abzug Eitr " +
                       (msDiagEitr0 - p.GetEitr()).ToString("0.#") + ", Ausdauer " + (msDiagStam0 - p.GetStamina()).ToString("0.#"));
            }
            catch (Exception e) { WarnOnce("ms-diag-fire", "MS-Diagnose: " + e.Message); }
        }

        // PoV Blasts.Grow(aoe, factor): bei MS-Prefabs (_DO) nur den Radius vergroessern, nicht Partikel-Modelle und Collider
        // (Nutzer 05.12.2026, Prime Monolith rechts: Steinpfeiler riesig). Sonst PoV unveraendert.
        static bool MsGrowPrefix(Aoe __0, float __1)
        {
            try
            {
                if (__0 == null || __0.gameObject == null || !__0.gameObject.name.Contains("_DO")) return true;
                float f = Mathf.Max(0.1f, __1);
                if (Mathf.Approximately(f, 1f)) return true;
                __0.m_radius *= f;
                MsDiag("PoV-Flaeche " + __0.gameObject.name + ": Radius x" + f.ToString("0.##") + " auf " + __0.m_radius.ToString("0.#") + " m, Modell bleibt Originalgroesse");
                return false;
            }
            catch (Exception) { return true; }
        }

        // ---------------------------------------------------------------- Wirkungen

        // eigener Spell und Level aus PoVs Markierung
        static MsGem MsOfMark(object mark, out int level, out object spell)
        {
            level = 1; spell = null;
            if (mark == null) return null;
            spell = fMarkSpell.GetValue(mark);
            MsGem g;
            if (spell == null || !msBySpell.TryGetValue(spell, out g)) return null;
            level = (int)fMarkLevel.GetValue(mark);
            return g;
        }

        static float MsGrowOf(object spell, int level)
        {
            try { return Mathf.Max(0.1f, (float)mSsGrow.Invoke(null, new object[] { spell, level })); }
            catch (Exception) { return 1f; }
        }

        // Fläche/Dauer-Supports der Zelle der Waffe in der Hand (0, wenn unbekannt)
        static void MsMods(out float area, out float dur)
        {
            area = 0f; dur = 0f;
            try
            {
                Player me = Player.m_localPlayer;
                ItemDrop.ItemData w = me != null ? me.GetCurrentWeapon() : null;
                object node = w != null ? mSsHandNode.Invoke(null, new object[] { w }) : null;
                object mods = node != null && fMsNodeMods != null ? fMsNodeMods.GetValue(node) : null;
                if (mods == null) return;
                if (fModsArea != null) area = (float)fModsArea.GetValue(mods);
                if (fModsDur != null) dur = (float)fModsDur.GetValue(mods);
            }
            catch (Exception) { }
        }

        // Schaden der Waffe dieses Gems (in der Hand oder im Inventar), auf die Arten des Gems beschraenkt
        static HitData.DamageTypes MsWeaponDamage(MsGem g)
        {
            Player me = Player.m_localPlayer;
            ItemDrop.ItemData w = me != null ? me.GetCurrentWeapon() : null;
            if ((w == null || w.m_dropPrefab == null || w.m_dropPrefab.name != g.Prefab) && me != null)
            {
                w = null;
                foreach (ItemDrop.ItemData it in me.GetInventory().GetAllItems())
                    if (it != null && it.m_dropPrefab != null && it.m_dropPrefab.name == g.Prefab) { w = it; break; }
            }
            return w != null ? KeepTypes(w.GetDamage(), g.Takes) : new HitData.DamageTypes();
        }


        static void MsSetupPostfix(Projectile __instance, Character owner)
        {
            try
            {
                if (__instance != null && owner != null && owner == Player.m_localPlayer) msDiagShots++; // 2.1.1: Diagnose "erzeugt"
                if (__instance == null || owner == null || owner != Player.m_localPlayer || msBySpell.Count == 0) return;
                object mark = mSsMarkOf.Invoke(null, new object[] { __instance.gameObject });
                int level; object spell;
                MsGem g = MsOfMark(mark, out level, out spell);
                if (g == null) return;
                if (g.Kind == MsSpore || g.Kind == MsTotem || g.Kind == MsBoomerang || g.Kind == MsTorrent || g.Kind == MsJudging)
                    MsRt.msShots[__instance] = new object[] { g, level, spell, __instance.transform.position };
            }
            catch (Exception e) { WarnOnce("ms-setup", "MS-Geschoss: " + e.Message); }
        }

        static void MsTriggerPostfix(Attack __instance, Humanoid ___m_character)
        {
            try
            {
                if (__instance == null || ___m_character == null || ___m_character != Player.m_localPlayer || msBySpell.Count == 0) return;
                object spell = mSsOfAttack.Invoke(null, new object[] { __instance });
                MsGem g;
                if (spell == null || !msBySpell.TryGetValue(spell, out g)) return;
                int level = 1;
                try { level = (int)mSsLevelNow.Invoke(null, new[] { spell }); } catch (Exception) { }
                float grow = MsGrowOf(spell, level);
                Player me = Player.m_localPlayer;
                float area, dur;
                MsMods(out area, out dur);
                if (g.Kind == MsHalo) MsStartHalo(me, g, grow, MsScale(3f, area), MsScale(8f, dur));
                else if (g.Kind == MsMending) MsAddZone(MsMending, g, me.transform.position, MsScale(5f, area), MsScale(6f, dur), 1f, grow, true);
                else if (g.Kind == MsPetal) MsApplyAround(me.transform.position, MsScale(6f, area), MsJotunn.PetalHash, MsScale(10f, dur), true);
            }
            catch (Exception e) { WarnOnce("ms-trigger", "MS-Zauber: " + e.Message); }
        }

        // Treffer der eigenen Geschosse/Flaechen (PoVs "hitting"): Grave Rot markiert, Crimson Spiral heilt, Judging Light taumelt
        static void MsDamagePrefix(Character __instance, HitData hit)
        {
            try
            {
                if (hit == null || __instance == null || msBySpell.Count == 0 || Player.m_localPlayer == null) return;
                if (hit.GetAttacker() != Player.m_localPlayer || __instance == Player.m_localPlayer) return;
                int level; object spell;
                MsGem g = MsOfMark(fSsHitting.GetValue(null), out level, out spell);
                if (g == null) return;
                if (g.Kind == MsCrimson)
                {
                    float heal = hit.GetTotalDamage() * 0.05f;
                    if (heal > 0f) Player.m_localPlayer.Heal(heal, true);
                }
                else if (g.Kind == MsGrave && hit.m_damage.m_poison > 0f) MsMarkGrave(__instance, hit.m_damage.m_poison, g, MsGrowOf(spell, level));
                else if (g.Kind == MsJudging && MsUndead(__instance)) __instance.Stagger(hit.m_dir);
            }
            catch (Exception e) { WarnOnce("ms-damage", "MS-Treffer: " + e.Message); }
        }

        internal static bool MsUndeadName(string prefab, bool undeadFaction)
        {
            if (undeadFaction) return true;
            if (string.IsNullOrEmpty(prefab)) return false;
            string p = prefab.ToLowerInvariant();
            return p.Contains("ghost") || p.Contains("wraith") || p.Contains("draugr") || p.Contains("skeleton") || p.Contains("charred");
        }

        static bool MsUndead(Character c)
        {
            return c != null && MsUndeadName(Utils.GetPrefabName(c.gameObject), c.m_faction == Character.Faction.Undead);
        }

        // Schaden, den ein Ziel nimmt (beim Besitzer des Ziels): Spore Cap +15 % Gift, Rite Ward/Petal Shelter -10 %
        internal const float MsSporePoison = 1.15f, MsWardTaken = 0.9f;

        static void MsTakenPrefix(Character __instance, HitData hit)
        {
            try
            {
                if (hit == null || __instance == null || !MsJotunn.Ready) return;
                SEMan se = __instance.GetSEMan();
                if (se == null) return;
                if (se.HaveStatusEffect(MsJotunn.SporeHash)) hit.m_damage.m_poison *= MsSporePoison;
                if (se.HaveStatusEffect(MsJotunn.WardHash) || se.HaveStatusEffect(MsJotunn.PetalHash)) hit.m_damage.Modify(MsWardTaken);
            }
            catch (Exception e) { WarnOnce("ms-taken", "MS-Status: " + e.Message); }
        }

        // ---------------------------------------------------------------- Zonen, Kreisbahnen, Rueckflug, Marken (Takt in MsTick)

        sealed class MsZone
        {
            public int Kind;
            public MsGem Gem;
            public Vector3 Pos;
            public float Radius, Until, Period, Next, Grow;
            public bool FollowMe;
            public HitData.DamageTypes Dmg;
            public GameObject Fx;
        }

        sealed class MsOrbit
        {
            public MsGem Gem;
            public float Radius, Until, Start;
            public HitData.DamageTypes Dmg;
            public GameObject[] Fx;
            public int Hits;
            public readonly Dictionary<Character, float> Last = new Dictionary<Character, float>();
        }

        sealed class MsReturn
        {
            public MsGem Gem;
            public Vector3 From;
            public float T0, Dur;
            public HitData.DamageTypes Dmg;
            public readonly HashSet<Character> Hit = new HashSet<Character>();
            public GameObject Fx;
        }

        sealed class MsMark
        {
            public Character Who;
            public Vector3 Last;
            public float Until, Poison, Grow;
            public MsGem Gem;
        }

        internal static int msZonesMade, msOrbitsMade, msReturnsMade, msLanded;

        // 2.1.0: Laufzeit-Listen mit Valheim-Typen in eigener Klasse: der Plugin-cctor laedt so keine Valheim-Typen (Offline-Tests)
        static class MsRt
        {
            internal static readonly Dictionary<Projectile, object[]> msShots = new Dictionary<Projectile, object[]>(); // Geschoss -> {gem, level, spell, letzte Pos}
            internal static readonly List<MsZone> msZones = new List<MsZone>();
            internal static readonly List<MsOrbit> msOrbits = new List<MsOrbit>();
            internal static readonly List<MsReturn> msReturns = new List<MsReturn>();
            internal static readonly List<MsMark> msMarks = new List<MsMark>();
            internal static readonly List<Character> msTmp = new List<Character>();
            internal static readonly List<Projectile> msGone = new List<Projectile>();
            internal static readonly Dictionary<Attack, string> ownPrefab = new Dictionary<Attack, string>(); // Original-Angriff -> MS-Prefab
            internal static int ownMapped = -1;
            internal static readonly List<Character> msRaw = new List<Character>();
        }

        // Charaktere um einen Punkt (auch in der Luft), siehe MsNear
        static void MsCharsNear(Vector3 at, float radius, List<Character> into)
        {
            into.Clear();
            List<Character> raw = MsRt.msRaw;
            raw.Clear();
            Character.GetCharactersInRange(at, radius + 6f, raw);
            foreach (Character ch in raw)
            {
                if (ch == null) continue;
                Vector3 p = ch.transform.position;
                if (MsNear(p.x - at.x, p.z - at.z, at.y - p.y, radius, ch.GetRadius(), ch.GetHeight())) into.Add(ch);
            }
        }

        void MsTick()
        {
            if (msBySpell.Count == 0) return;
            Player me = Player.m_localPlayer;
            if (me == null)
            {
                if (MsRt.msZones.Count + MsRt.msOrbits.Count + MsRt.msReturns.Count + MsRt.msMarks.Count + MsRt.msShots.Count > 0) MsClear();
                return;
            }
            float now = Time.time;
            try
            {
                MsTickShots();
                for (int i = MsRt.msZones.Count - 1; i >= 0; i--) if (!MsTickZone(MsRt.msZones[i], me, now)) { MsKill(MsRt.msZones[i].Fx); MsRt.msZones.RemoveAt(i); }
                for (int i = MsRt.msOrbits.Count - 1; i >= 0; i--) if (!MsTickOrbit(MsRt.msOrbits[i], me, now)) { foreach (GameObject f in MsRt.msOrbits[i].Fx) MsKill(f); MsRt.msOrbits.RemoveAt(i); }
                for (int i = MsRt.msReturns.Count - 1; i >= 0; i--) if (!MsTickReturn(MsRt.msReturns[i], me, now)) { MsKill(MsRt.msReturns[i].Fx); MsRt.msReturns.RemoveAt(i); }
                for (int i = MsRt.msMarks.Count - 1; i >= 0; i--) if (!MsTickMark(MsRt.msMarks[i], now)) MsRt.msMarks.RemoveAt(i);
            }
            catch (Exception e) { WarnOnce("ms-tick", "MS-Takt: " + e.Message); }
        }

        static void MsClear()
        {
            foreach (MsZone z in MsRt.msZones) MsKill(z.Fx);
            foreach (MsOrbit o in MsRt.msOrbits) foreach (GameObject f in o.Fx) MsKill(f);
            foreach (MsReturn r in MsRt.msReturns) MsKill(r.Fx);
            MsRt.msZones.Clear(); MsRt.msOrbits.Clear(); MsRt.msReturns.Clear(); MsRt.msMarks.Clear(); MsRt.msShots.Clear();
        }

        // Geschosse verfolgen; wenn eins weg ist (Treffer oder Ende), wirkt der Gem an der letzten Stelle

        static void MsTickShots()
        {
            if (MsRt.msShots.Count == 0) return;
            MsRt.msGone.Clear();
            foreach (KeyValuePair<Projectile, object[]> kv in MsRt.msShots)
            {
                if (kv.Key != null) { kv.Value[3] = kv.Key.transform.position; continue; }
                MsRt.msGone.Add(kv.Key);
            }
            foreach (Projectile p in MsRt.msGone)
            {
                object[] v = MsRt.msShots[p];
                MsRt.msShots.Remove(p);
                MsLand((MsGem)v[0], (int)v[1], v[2], (Vector3)v[3]);
            }
        }

        static void MsLand(MsGem g, int level, object spell, Vector3 at)
        {
            Player me = Player.m_localPlayer;
            if (me == null) return;
            msLanded++;
            MsDiag(g.Name + " landet " + Vector3.Distance(at, me.transform.position).ToString("0.0") + " m vom Spieler (Level " + level + ")");
            float grow = MsGrowOf(spell, level);
            float area, dur;
            MsMods(out area, out dur);
            switch (g.Kind)
            {
                case MsSpore: MsAddZone(MsSpore, g, at, MsScale(4f, area), MsScale(8f, dur), 1f, grow, false); break;
                case MsTotem: MsAddZone(MsTotem, g, at, MsScale(5f, area), MsScale(12f, dur), 2f, grow, false); break;
                case MsBoomerang:
                    {
                        var r = new MsReturn { Gem = g, From = at, T0 = Time.time, Dur = Mathf.Clamp(Vector3.Distance(at, me.transform.position) / 25f, 0.3f, 1.2f) };
                        r.Dmg = MsWeaponDamage(g); r.Dmg.Modify(grow);
                        r.Fx = MsFx(MsFxNames.Spirit, at, 3f);
                        MsRt.msReturns.Add(r);
                        msReturnsMade++;
                        break;
                    }
                case MsTorrent:
                case MsJudging:
                    {
                        HitData.DamageTypes d = MsWeaponDamage(g);
                        d.Modify(grow);
                        if (g.Kind == MsTorrent) d.m_fire *= 1.2f;
                        MsLine(me, at, MsScale(1.5f, area), d, g.Kind == MsJudging);
                        break;
                    }
            }
        }

        static void MsAddZone(int kind, MsGem g, Vector3 at, float radius, float seconds, float period, float grow, bool followMe)
        {
            var z = new MsZone { Kind = kind, Gem = g, Pos = at, Radius = radius, Until = Time.time + seconds, Period = period, Next = Time.time, Grow = grow, FollowMe = followMe };
            if (kind == MsTotem) { z.Dmg = MsWeaponDamage(g); z.Dmg.Modify(0.6f * grow); }
            z.Fx = MsFx(kind == MsSpore ? MsFxNames.Spore : kind == MsTotem ? MsFxNames.Totem : kind == MsMending ? MsFxNames.Heal : MsFxNames.Poison, at, seconds);
            MsRt.msZones.Add(z);
            msZonesMade++;
            MsDiag(g.Name + ": Flaeche " + radius.ToString("0.#") + " m, " + seconds.ToString("0.#") + " s" + (kind == MsTotem ? ", Schaden je Puls " + z.Dmg.GetTotalDamage().ToString("0") : "") + (z.Fx == null ? ", ohne Sichteffekt" : ""));
        }

        static bool MsTickZone(MsZone z, Player me, float now)
        {
            if (now >= z.Until) return false;
            if (z.FollowMe) { z.Pos = me.transform.position; if (z.Fx != null) z.Fx.transform.position = z.Pos; }
            if (now < z.Next) return true;
            z.Next = now + z.Period;
            switch (z.Kind)
            {
                case MsSpore: MsApplyAround(z.Pos, z.Radius, MsJotunn.SporeHash, 2f, false); break;
                case MsTotem:
                    MsHitAround(me, z.Pos, z.Radius, z.Dmg, null);
                    MsApplyAround(z.Pos, z.Radius, MsJotunn.WardHash, 3f, true);
                    break;
                case MsMending:
                    foreach (Player p in Player.GetAllPlayers())
                        if (p != null && !p.IsDead() && Vector3.Distance(p.transform.position, z.Pos) <= z.Radius)
                            p.Heal(p.GetMaxHealth() * 0.02f * z.Grow, true);
                    break;
                case MsGrave: MsHitAround(me, z.Pos, z.Radius, z.Dmg, null); return false; // einmal
            }
            return true;
        }

        static void MsStartHalo(Player me, MsGem g, float grow, float radius, float seconds)
        {
            var o = new MsOrbit { Gem = g, Radius = radius, Start = Time.time, Until = Time.time + seconds };
            o.Dmg = MsWeaponDamage(g);
            o.Dmg.Modify(0.6f * grow);
            o.Fx = new[] { MsFx(MsFxNames.Ember, me.transform.position, seconds), MsFx(MsFxNames.Ember, me.transform.position, seconds) };
            MsRt.msOrbits.Add(o);
            msOrbitsMade++;
            MsDiag("Ember Halo: 2 Glutkugeln, " + radius.ToString("0.#") + " m, " + seconds.ToString("0.#") + " s, Schaden je Treffer " + o.Dmg.GetTotalDamage().ToString("0") + (o.Fx[0] == null ? ", ohne Sichteffekt" : ""));
        }

        static bool MsTickOrbit(MsOrbit o, Player me, float now)
        {
            if (now >= o.Until)
            {
                MsDiag("Ember Halo Ende: " + o.Hits + " Treffer, Schaden je Treffer " + o.Dmg.GetTotalDamage().ToString("0"));
                return false;
            }
            Vector3 c = me.transform.position + Vector3.up * 1.1f;
            for (int i = 0; i < 2; i++)
            {
                float ang = (now - o.Start) * Mathf.PI + i * Mathf.PI; // eine Runde je 2 s
                Vector3 pos = c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * o.Radius;
                if (o.Fx[i] != null) o.Fx[i].transform.position = pos;
                MsCharsNear(pos, 1.2f, MsRt.msTmp);
                foreach (Character ch in MsRt.msTmp)
                {
                    float last;
                    if (!MsEnemy(me, ch) || (o.Last.TryGetValue(ch, out last) && now - last < 1f)) continue;
                    o.Last[ch] = now;
                    MsHit(me, ch, o.Dmg, pos, 0f);
                    o.Hits++;
                }
            }
            return true;
        }

        static bool MsTickReturn(MsReturn r, Player me, float now)
        {
            float t = (now - r.T0) / r.Dur;
            Vector3 to = me.transform.position + Vector3.up * 1.2f;
            Vector3 pos = Vector3.Lerp(r.From, to, Mathf.Clamp01(t));
            if (r.Fx != null) r.Fx.transform.position = pos;
            MsCharsNear(pos, 1.5f, MsRt.msTmp);
            foreach (Character ch in MsRt.msTmp)
                if (MsEnemy(me, ch) && r.Hit.Add(ch)) MsHit(me, ch, r.Dmg, pos, 0f);
            if (t >= 1f) MsDiag("Spirit Boomerang Rueckflug Ende: " + r.Hit.Count + " Treffer, Schaden je Treffer " + r.Dmg.GetTotalDamage().ToString("0"));
            return t < 1f;
        }

        static void MsMarkGrave(Character c, float poison, MsGem g, float grow)
        {
            foreach (MsMark m in MsRt.msMarks) if (m.Who == c) { m.Until = Time.time + 6f; m.Poison = Mathf.Max(m.Poison, poison); return; }
            MsRt.msMarks.Add(new MsMark { Who = c, Last = c.transform.position, Until = Time.time + 6f, Poison = poison, Grow = grow, Gem = g });
        }

        static bool MsTickMark(MsMark m, float now)
        {
            bool dead = m.Who == null || m.Who.IsDead() || m.Who.GetHealth() <= 0f;
            if (!dead)
            {
                m.Last = m.Who.transform.position;
                return now < m.Until;
            }
            if (now > m.Until + 0.5f) return false;
            var z = new MsZone { Kind = MsGrave, Gem = m.Gem, Pos = m.Last, Radius = 4f, Until = now + 1f, Period = 1f, Next = now, Grow = m.Grow };
            z.Dmg = new HitData.DamageTypes { m_poison = m.Poison * 0.5f };
            z.Fx = MsFx(MsFxNames.Poison, m.Last, 3f);
            MsRt.msZones.Add(z);
            msZonesMade++;
            return false;
        }

        static void MsLine(Player me, Vector3 to, float radius, HitData.DamageTypes d, bool stagger)
        {
            Vector3 from = me.transform.position + Vector3.up * 1.2f;
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.5f) return;
            dir /= len;
            MsRt.msTmp.Clear();
            Character.GetCharactersInRange((from + to) * 0.5f, len * 0.5f + radius, MsRt.msTmp);
            Character nearest = null;
            float best = 2f;
            foreach (Character ch in MsRt.msTmp)
            {
                float dd = Vector3.Distance(ch.transform.position, to);
                if (MsEnemy(me, ch) && dd < best) { best = dd; nearest = ch; }
            }
            foreach (Character ch in MsRt.msTmp)
            {
                if (ch == nearest || !MsEnemy(me, ch)) continue; // das Ziel des Geschosses hat seinen Treffer schon
                Vector3 p = ch.transform.position + Vector3.up;
                float along = Vector3.Dot(p - from, dir);
                if (along < 0f || along > len) continue;
                if (Vector3.Distance(from + dir * along, p) > radius) continue;
                MsHit(me, ch, d, p, 0f);
                if (stagger && MsUndead(ch)) ch.Stagger(dir);
            }
        }

        static void MsHitAround(Player me, Vector3 at, float radius, HitData.DamageTypes d, string skip)
        {
            MsRt.msTmp.Clear();
            Character.GetCharactersInRange(at, radius, MsRt.msTmp);
            foreach (Character ch in MsRt.msTmp) if (MsEnemy(me, ch)) MsHit(me, ch, d, ch.transform.position + Vector3.up, 0f);
        }

        // Status-Effekt auf Verbuendete (Spieler) oder Gegner im Umkreis; bei fremden Charakteren schickt Valheim ein RPC
        static void MsApplyAround(Vector3 at, float radius, int hash, float seconds, bool allies)
        {
            if (hash == 0) return;
            Player me = Player.m_localPlayer;
            MsRt.msTmp.Clear();
            Character.GetCharactersInRange(at, radius, MsRt.msTmp);
            foreach (Character ch in MsRt.msTmp)
            {
                if (ch == null || ch.IsDead()) continue;
                bool ally = ch is Player;
                if (allies != ally || (!allies && !MsEnemy(me, ch))) continue;
                StatusEffect se = ch.GetSEMan().AddStatusEffect(hash, true);
                if (se != null && seconds > 0f) se.m_ttl = seconds;
            }
        }

        static bool MsEnemy(Player me, Character ch)
        {
            return ch != null && me != null && ch != me && !ch.IsDead() && !(ch is Player) && BaseAI.IsEnemy(me, ch);
        }

        static void MsHit(Player me, Character target, HitData.DamageTypes d, Vector3 point, float push)
        {
            if (d.GetTotalDamage() <= 0f) return;
            var hit = new HitData();
            hit.m_damage = d;
            hit.m_point = point;
            hit.m_dir = (target.transform.position - me.transform.position).normalized;
            hit.m_pushForce = push;
            hit.m_skill = Skills.SkillType.ElementalMagic;
            hit.m_hitType = HitData.HitType.PlayerHit; // 2.1.1: wie Spieler-Treffer (Zuordnung, Beute, PoV-Treffer)
            hit.SetAttacker(me);
            target.Damage(hit);
        }

        // ---------------------------------------------------------------- Sichteffekte (nur lokal, Vanilla-Prefabs)

        internal static class MsFxNames
        {
            // Kandidaten in Reihenfolge; der erste, den ZNetScene kennt, wird genommen. Nur Vanilla, alle ohne Aoe/Projectile
            // (Effekt-Liste server-pov7 05.12.2026 12:12, test\VfxDumpProbe.cs). Dauerhafte Effekte (ohne TimedDestruction) zuerst,
            // wo die Wirkung andauert: Spore (Gift-Status), Totem (Schamanen-Schild), Glut (Brennen), Heilung (Heiltrank).
            public static readonly string[] Spore = { "vfx_Poison", "vfx_blob_attack" };
            public static readonly string[] Totem = { "vfx_GoblinShield", "vfx_StaffShield" };
            public static readonly string[] Spirit = { "vfx_ghost_death", "vfx_Wraith_death" };
            public static readonly string[] Poison = { "vfx_BombBlob_explode_poison", "vfx_blob_death" };
            public static readonly string[] Ember = { "vfx_Burning", "vfx_FireballHit" };
            public static readonly string[] Heal = { "vfx_Potion_health_medium", "vfx_HealthUpgrade" };
        }

        static readonly Dictionary<string, GameObject> msFxCache = new Dictionary<string, GameObject>();

        internal static GameObject MsFxPrefab(string[] names)
        {
            string key = string.Join("|", names);
            GameObject p;
            if (msFxCache.TryGetValue(key, out p)) return p;
            p = null;
            if (ZNetScene.instance != null)
                foreach (string n in names) { p = ZNetScene.instance.GetPrefab(n); if (p != null) break; }
            msFxCache[key] = p;
            return p;
        }

        static GameObject MsFx(string[] names, Vector3 at, float seconds)
        {
            try
            {
                GameObject p = MsFxPrefab(names);
                if (p == null) return null;
                bool net = p.GetComponent<ZNetView>() != null;
                if (net) ZNetView.m_forceDisableInit = true;
                GameObject go;
                try { go = UnityEngine.Object.Instantiate(p, at, Quaternion.identity); }
                finally { if (net) ZNetView.m_forceDisableInit = false; }
                foreach (ZNetView v in go.GetComponentsInChildren<ZNetView>(true)) UnityEngine.Object.Destroy(v);
                foreach (TimedDestruction td in go.GetComponentsInChildren<TimedDestruction>(true)) UnityEngine.Object.Destroy(td);
                UnityEngine.Object.Destroy(go, Mathf.Max(0.5f, seconds + 0.5f));
                return go;
            }
            catch (Exception e) { WarnOnce("ms-fx", "MS-Effekt: " + e.Message); return null; }
        }

        static void MsKill(GameObject go) { if (go != null) UnityEngine.Object.Destroy(go); }

        // ---------------------------------------------------------------- Status-Effekte ueber Jotunn (eigene Klasse: Jotunn-Typen)

        internal static class MsJotunn
        {
            public static int SporeHash, WardHash, PetalHash, Made;
            public static bool Ready;

            public static void AddEffects()
            {
                SporeHash = Add("SenfSporeCap", "Spore Cap", "Slowed by spores; takes 15% more poison damage.", -0.3f, 2f, "hex_senf-granted-spore-cap.png");
                WardHash = Add("SenfRiteWard", "Rite Ward", "The rite totem wards you: 10% less damage taken.", 0f, 3f, "hex_senf-granted-rite-totem.png");
                PetalHash = Add("SenfPetalShelter", "Petal Shelter", "10% less damage taken, 10% faster.", 0.1f, 10f, "hex_senf-granted-petal-shelter.png");
                Ready = SporeHash != 0 && WardHash != 0 && PetalHash != 0;
            }

            static int Add(string id, string name, string tip, float speed, float ttl, string icon)
            {
                var se = ScriptableObject.CreateInstance<SE_Stats>();
                se.name = id;
                se.m_name = name;
                se.m_tooltip = tip;
                se.m_ttl = ttl;
                se.m_speedModifier = speed;
                se.m_icon = LoadIcon(icon);
                if (!Jotunn.Managers.ItemManager.Instance.AddStatusEffect(new Jotunn.Entities.CustomStatusEffect(se, false))) return 0;
                Made++;
                return id.GetStableHashCode();
            }
        }
    }
}

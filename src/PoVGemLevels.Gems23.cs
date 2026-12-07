// PoV Gem Extensions 2.3.0 (06.12.2026, Auftrag Hauptchat nach den Entscheidungen des Nutzers "Bitte die neuen ... Gems includieren"
// und "Wait for all 37 gems"): 37 Skill-Gems nach PoE-Vorbild in vier Stufen. Entwurf und Werte: Docs\SkillGems-2.3-Entwurf.md,
// Baustand und Abweichungen: Docs\SkillGems-2.3-Bau.md, IL-Befunde zu PoV 7.2.1: Tools\PoVGemLevels\il-2.3\.
// Stufe A (17 Gems, diese Datei):
// - Brands (Thrudheim, Niflheim): eigener Brand beim Werfer (Liste + Update), PoV nur als Bibliothek. PoVs Brands.Ids wird nie
//   gelesen, Is/Kind sind fest auf PoVs zwei Ids verdrahtet.
// - Marken (Loki, Ullr, Skadi, Thor): PoV-Flueche (GemCatalog.Curse). Krit und Projektil-Splitter rechnet der Angreifer
//   (Character.Damage, Prioritaet 300, nach PoVs Skalierung), Ullr-Mehrschaden, Aufbau und Tod laufen beim Besitzer des Ziels.
//   Eine Marke je Spieler und Ziel: Postfix auf Curses.Store streicht die anderen Marken desselben Werfers.
// - Rufe (Valkyrie's Cry, Forefathers' Cry, Joetunn's Bellow), Draugr's Kiss, Sword-Age: Effekte ueber RunOwn.
// - Rime Mantle: Zonen-Aura (ZoneKind.Mantle), Wirkung nur beim Traeger.
// - Supports (Splintering Blow, Twin Ravens, Thread-Cutter): eigene Treffer-Hooks, PoVs SupportMods kennt das nicht.
// - Trigger (Death-Song, Seidr Chant): Ereignisse 113 und 114.
// Je Ausloesung eine Zeile "[Gem-Diag]" im Log. Nachschlaege laufen ueber GemHits.DealCopy (Echo-Marke): keine Trigger, keine Ketten.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten

        internal const string ThrudId = "senf-brand-thrudheim", NiflId = "senf-brand-niflheim", MarkLoki = "senf-mark-loki",
                              MarkUllr = "senf-mark-ullr", MarkSkadi = "senf-mark-skadi", MarkThor = "senf-mark-thor",
                              ValkId = "senf-cry-valkyrie", ForeId = "senf-cry-forefathers", JotunnId = "senf-cry-jotunn",
                              KissId = "senf-draugr-kiss", SwordAgeId = "senf-sword-age", MantleId = "senf-rime-mantle",
                              SplinterId = "senf-splintering-blow", RavensId = "senf-twin-ravens", CutterId = "senf-thread-cutter",
                              DeathSongId = "senf-on-minion-death", ChantId = "senf-while-channelling";
        internal static readonly string[] MarkIds = { MarkLoki, MarkUllr, MarkSkadi, MarkThor };
        internal static readonly string[] TierA =
        {
            ThrudId, NiflId, MarkLoki, MarkUllr, MarkSkadi, MarkThor, ValkId, ForeId, JotunnId, KissId, SwordAgeId, MantleId,
            SplinterId, RavensId, CutterId, DeathSongId, ChantId
        };
        // Stufen B bis D: je eine eigene Zeile (Gems23B.cs, Gems23C.cs, Gems23D.cs fuellen sie)
        // >>> 2.3 Stufe B: Ids der Stufe
        internal static readonly string[] TierB =
        {
            SkaldThunderId, SkaldIceId, SkaldAshId, GolemBergId, GolemMuspelId, GolemHrimId, GolemEldingId, WightsId // Gems23B.cs
        };
        // <<< 2.3 Stufe B
        // >>> 2.3 Stufe C: Ids der Stufe
        internal static readonly string[] TierC = { ThunderId, HraesId, GungnirId, FylgjaId, RimeEdgeId, SurtrId, HrimId, JokullId, StarkadId };
        // <<< 2.3 Stufe C
        // >>> 2.3 Stufe D: Ids der Stufe
        internal static readonly string[] TierD = { GleipnirId, PoleId, RunestoneId };
        // <<< 2.3 Stufe D

        // PoV-Tags (PassiveTree.Gems.Tag, long)
        internal const long TagHit = 2L, TagArea = 4L, TagProjectile = 8L, TagMinion = 128L, TagCold = 4096L, TagChanneling = 33554432L,
                            TagConstruct = 2147483648L, TagMelee = 34359738368L;
        internal const float MarkJump = 8f, SkadiK = 0.25f, ThorK = 0.2f, UllrK = 1.25f, BurstCap = 0.25f, ExecuteBelow = 0.35f,
                             EliteCull = 0.7f, ForkAngle = 25f, AgeGap = 0.25f, AgeFall = 0.85f, LokiCritTime = 4f, LokiCritMult = 1.5f,
                             BellowTime = 30f, ChantStep = 0.5f, CryHealTime = 4f, KissTouch = 1.3f, MantleStep = 1.2f;
        const string CullRpc = "senfdeckel_GemCull", MarkRpc = "senfdeckel_GemMark", CurseKey = "pt.curse", BatOwnerKey = "pt.gem.owner",
                     PupOwnerKey = "senf.pup.owner", MinionKeeperKey = "pt_minion_keeper";
        const int EvMinionDeath = 113, EvChannel = 114; // Triggers.cs: 101 bis 112
        const int KindChill = 3, KindShock = 4;         // PoV AilmentGauges.Kind
        const int CueFrostWave = 36, CueSplinterLaunch = 85, CueSplinterHit = 86, CueBladeFrost = 68, CueBladePhysical = 66,
                  CueBladePoison = 70, CueCryRoar = 109, CueCryBurst = 118, CueExecute = 44, CueStormBolt = 104;

        static ConfigEntry<bool> cfgTierA, cfgTierB, cfgTierC, cfgTierD;
        static ConfigEntry<float> cfgUncutFactor;

        // ---------------------------------------------------------------- rein (offline getestet)

        // Stufe eines 2.3-Gems: 1 = A ... 4 = D, 0 = kein 2.3-Gem
        internal static int Tier23(string id)
        {
            if (id == null) return 0;
            if (Array.IndexOf(TierA, id) >= 0) return 1;
            if (Array.IndexOf(TierB, id) >= 0) return 2;
            if (Array.IndexOf(TierC, id) >= 0) return 3;
            if (Array.IndexOf(TierD, id) >= 0) return 4;
            return 0;
        }

        internal static bool TierOn(int tier, bool a, bool b, bool c, bool d)
        {
            return tier == 0 || (tier == 1 && a) || (tier == 2 && b) || (tier == 3 && c) || (tier == 4 && d);
        }

        // PoVs Fluch-Speicher "pt.curse": Id,Caster,Value,Until,Mode,Born je Eintrag, getrennt mit ';'. Eine Marke je Spieler und Ziel:
        // alle anderen Marken desselben Werfers fallen weg, fremde Eintraege und andere Flueche bleiben unveraendert.
        internal static string DropOtherMarks(string raw, long caster, string keepId)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            string[] parts = raw.Split(';');
            var keep = new List<string>(parts.Length);
            bool dropped = false;
            foreach (string p in parts)
            {
                string[] f = p.Split(',');
                long who;
                if (f.Length >= 2 && f[0] != keepId && Array.IndexOf(MarkIds, f[0]) >= 0 &&
                    long.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out who) && who == caster) { dropped = true; continue; }
                keep.Add(p);
            }
            return dropped ? string.Join(";", keep.ToArray()) : raw;
        }

        // Werfer (Spieler-Ids), deren Fluch id auf dem Ziel noch laeuft
        internal static List<long> MarkCasters(string raw, string id, double now)
        {
            var r = new List<long>();
            if (string.IsNullOrEmpty(raw) || id == null) return r;
            foreach (string p in raw.Split(';'))
            {
                string[] f = p.Split(',');
                long who; double until;
                if (f.Length < 4 || f[0] != id || !long.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out who)) continue;
                if (!double.TryParse(f[3], NumberStyles.Float, CultureInfo.InvariantCulture, out until) || until < now) continue;
                if (!r.Contains(who)) r.Add(who);
            }
            return r;
        }

        // Skadi's und Thor's Mark: Ausbruch je Gegner = Fluchwert x k des maximalen Lebens des Toten, hoechstens 25 % des eigenen
        internal static float MarkBurst(float deadMaxHp, float curse, float k, float victimMaxHp)
        {
            float b = Mathf.Max(0f, deadMaxHp) * Mathf.Max(0f, curse) * Mathf.Max(0f, k);
            return Mathf.Min(b, Mathf.Max(0f, victimMaxHp) * BurstCap);
        }

        // Thread-Cutter: Grenze der Hinrichtung (Anteil am maximalen Leben). Bosse nie, Gegner mit Modifikatoren 70 % davon.
        internal static float CullLine(bool boss, bool elite, float cull)
        {
            if (boss || !(cull > 0f)) return 0f;
            return elite ? cull * EliteCull : cull;
        }

        internal static bool CullNow(float health, float maxHealth, float line)
        {
            return line > 0f && maxHealth > 0f && health > 0f && health <= maxHealth * line;
        }

        internal static float ExecuteFactor(float healthPct, float more) { return healthPct < ExecuteBelow ? 1f + Mathf.Max(0f, more) : 1f; }

        // Twin Ravens: zwei Richtungen, +- Grad um die Hochachse
        internal static Vector3[] ForkDirs(Vector3 dir, float degrees)
        {
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();
            // Drehung um die Hochachse von Hand (Quaternion.AngleAxis ist nativ und offline nicht testbar)
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new[] { new Vector3(dir.x * c - dir.z * s, dir.y, dir.x * s + dir.z * c), new Vector3(dir.x * c + dir.z * s, dir.y, -dir.x * s + dir.z * c) };
        }

        // Sword-Age: Mittelpunkt der Welle i (0-basiert) auf der Linie und ihr Schadensfaktor
        internal static Vector3 AgePoint(Vector3 from, Vector3 dir, float length, int waves, int i)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();
            int n = Mathf.Max(1, waves);
            return from + dir * (Mathf.Max(0f, length) * (Mathf.Clamp(i, 0, n - 1) + 0.5f) / n);
        }

        internal static float AgeFactor(int i) { return Mathf.Pow(AgeFall, Mathf.Max(0, i)); }

        // Valkyrie's Cry: Heilanteil mit Gegnern im Umkreis (hoechstens 5 zaehlen)
        internal static float CryHeal(float heal, float per, int foes) { return Mathf.Max(0f, heal) + Mathf.Max(0f, per) * Mathf.Clamp(foes, 0, 5); }

        // Forefathers' Cry: Dauer mit Gegnern im Umkreis (je 1 s, hoechstens 10 s)
        internal static float CryExtend(float duration, int foes) { return Mathf.Min(10f, Mathf.Max(0f, duration) + Mathf.Max(0, foes)); }

        // Passregel der drei Supports (PoV prueft bei Supports ohne Zeilen nur Accepts): kind 0 Splintering Blow, 1 Twin Ravens, 2 Thread-Cutter
        internal static bool Fits23(int kind, long tags)
        {
            switch (kind)
            {
                case 0: return (tags & TagMelee) != 0 && (tags & TagHit) != 0 && (tags & (TagArea | TagMinion | TagConstruct)) == 0;
                case 1: return (tags & TagProjectile) != 0;
                case 2: return (tags & TagHit) != 0 && (tags & 1L) != 0;
            }
            return false;
        }

        // Uncut Gem: mehr Rohsteine im Verhaeltnis zum groesseren Pool (Pool neu / Pool alt), nie weniger
        internal static float UncutFactor(int poolNew, int poolOld)
        {
            if (poolOld <= 0 || poolNew <= poolOld) return 1f;
            return (float)poolNew / poolOld;
        }

        internal static bool ChannelTagged(long tags) { return (tags & TagChanneling) != 0; }

        // Loki's Mark, Bonus "naechster Treffer kritisch": 0 = bleibt stehen (kein direkter Treffer oder kein Bonus offen),
        // 1 = dieser Treffer wird kritisch gemacht, 2 = der Treffer war von selbst kritisch und verbraucht den Bonus
        internal static int LokiCrit(bool crit, bool direct, bool pending)
        {
            if (!direct || !pending) return 0;
            return crit ? 2 : 1;
        }

        // Starkad's Fury: an welchem Knoten haengt der arbeitende Support? 0 = Knoten der Technik (GemTechniques.NodeOfAttack),
        // 1 = Knoten des Treffers (CriticalHits.GemOf), -1 = an keinem
        internal static int StarkadNode(bool atTech, bool atHit) { return atTech ? 0 : (atHit ? 1 : -1); }

        // Rime Mantle: "stillstehen" heisst langsamer als 0,5 m/s
        internal static bool MantleStill(float speed) { return speed < 0.5f; }

        // ---------------------------------------------------------------- Config (server-synchron)

        static void BindGems23Config(ConfigFile cfg)
        {
            const string s = "12 - Skill-Gems 2.3";
            cfgTierA = cfg.Bind(s, "Tier A gems", true, Synced(
                "An: die 17 Gems der Stufe A (Brands, Marken, Rufe, Draugr's Kiss, Sword-Age, Rime Mantle, Splintering Blow, Twin Ravens, " +
                "Thread-Cutter, Death-Song, Seidr Chant) lassen sich schneiden und wirken. Aus: nicht schneidbar und ohne Wirkung.", null));
            cfgTierB = cfg.Bind(s, "Tier B gems", true, Synced("Stufe B (Herolde, Golems, Ember Wights). Aus: nicht schneidbar und ohne Wirkung.", null));
            cfgTierC = cfg.Bind(s, "Tier C gems", true, Synced("Stufe C (Waffen-Techniken). Aus: nicht schneidbar und ohne Wirkung.", null));
            cfgTierD = cfg.Bind(s, "Tier D gems", true, Synced("Stufe D (Falle, Neidstange, Runenstein). Aus: nicht schneidbar und ohne Wirkung.", null));
            cfgUncutFactor = cfg.Bind(s, "Uncut Gem factor", 0f, Synced(
                "Faktor auf das Gewicht des Uncut Gem im Loot. 0 = automatisch (Zahl der schneidbaren Gems mit 2.3 geteilt durch die " +
                "Zahl ohne 2.3, steht beim Start im Log). Ein Wert ueber 0 ersetzt die Rechnung.",
                new AcceptableValueRange<float>(0f, 5f)));
            EventHandler tiers = delegate { ApplyUnlocks(); ApplyUncutLoot(); };
            cfgTierA.SettingChanged += tiers; cfgTierB.SettingChanged += tiers; cfgTierC.SettingChanged += tiers; cfgTierD.SettingChanged += tiers;
            cfgUncutFactor.SettingChanged += delegate { ApplyUncutLoot(); };
        }

        static bool Tier23On(string id)
        {
            return TierOn(Tier23(id), cfgTierA == null || cfgTierA.Value, cfgTierB == null || cfgTierB.Value,
                          cfgTierC == null || cfgTierC.Value, cfgTierD == null || cfgTierD.Value);
        }

        // Faktor fuer ApplyUncutLoot: Config oder Pool neu / Pool alt aus PoVs Katalog (nur Gems, die der Uncut Gem oeffnet)
        static bool uncutFactorLogged;

        static float UncutFactorNow()
        {
            try
            {
                if (cfgUncutFactor != null && cfgUncutFactor.Value > 0f) return cfgUncutFactor.Value;
                var all = mCatAllGet != null ? mCatAllGet.Invoke(null, null) as IList : null;
                if (all == null || fDefRole == null) return 1f;
                int poolNew = 0, ours = 0;
                foreach (object d in all)
                {
                    if (d == null || !AllOpensRole(Convert.ToInt32(fDefRole.GetValue(d)))) continue;
                    if (fDefNotInDrops != null && (bool)fDefNotInDrops.GetValue(d)) continue;
                    poolNew++;
                    if (Tier23(defId(d)) > 0) ours++;
                }
                float f = UncutFactor(poolNew, poolNew - ours);
                if (!uncutFactorLogged && poolNew > 0)
                {
                    uncutFactorLogged = true;
                    log.LogInfo("Uncut Gem Faktor 2.3: " + poolNew + " schneidbare Gems, davon " + ours + " aus 2.3 -> Gewicht x" + f.ToString("0.###", Inv) + ".");
                }
                return f;
            }
            catch (Exception e) { Fail("Uncut Gem Faktor", e); return 1f; }
        }

        // ---------------------------------------------------------------- Zustand (Unity-Typen nur in G23Rt, siehe G22Rt)

        sealed class BrandState
        {
            public bool Frost; public Character Host; public Vector3 Pos; public float Until, Next, Every, Radius, Attach, Seek, Dealt;
            public int Targets, Stacks, MaxStacks, Pulses, Hits, Rank; public HitData.DamageTypes D; public object Node; public Player Me;
        }
        sealed class KissState
        {
            public Vector3 Pos, Dir; public float Left, Speed, Seconds, Leech, Until, Next, Puff, Dealt, Healed; public Character Host;
            public int Ticks, Rank; public HitData.DamageTypes D; public object Node; public Player Me;
        }
        sealed class AgeWave { public float At, Radius; public Vector3 Pos; public HitData.DamageTypes D; public object Node; public Player Me; public int Index, Of, Rank; }
        sealed class ForeState { public float Until, Share; public int Extra, Rank, Blows, Hits; public object Node; public float Dealt; }
        sealed class BellowState { public float Until, Share; public int Left, Rank, Done; }
        sealed class TrailSpot { public Vector3 Pos; public float Until; }

        static class G23Rt
        {
            internal static readonly List<BrandState> brands = new List<BrandState>();
            internal static readonly List<KissState> kisses = new List<KissState>();
            internal static readonly List<AgeWave> waves = new List<AgeWave>();
            internal static readonly List<TrailSpot> trail = new List<TrailSpot>();
            internal static readonly Dictionary<ZDOID, KeyValuePair<float, float>> culls = new Dictionary<ZDOID, KeyValuePair<float, float>>();
            internal static readonly Dictionary<Character, float> ullrAt = new Dictionary<Character, float>();
            internal static readonly HashSet<Projectile> forks = new HashSet<Projectile>();
            internal static readonly HashSet<Projectile> forked = new HashSet<Projectile>();
            internal static HealState cry;
            internal static ForeState fore;
            internal static BellowState bellow;
            internal static Vector3 trailLast;
            internal static int ageHits; internal static float ageDealt;
        }

        static MethodInfo mCritOf, mGemOfHit, mGemOfShot, mNodeOfCtx, mIsMeleeHit, mIsDirectHit, mDealCopy, mRarityOf, mAfterQueue, mAfterGrown,
                          mMinionIs, mSpinning, mBreathing, mRinging, mLinkChan, mStaffOfAttack, mMakeEthereal, mEtherealShare, mKeeperId, mMadeBy23, mHitCtx, mNoCrit, mEchoMark,
                          mEnemyFn, mReaches, mIsAttackHit, mTagsOf, mIsProjHit, mWeaponOfHit;
        static FieldInfo fProfCombat;
        static FieldInfo fGrowing, fSpellTags, fModForm, fProjVel, fProjOwner, fProjDidHit, fAttackHold, fSecondaryHold;
        static Type tMinionLife, tForm;
        static object statEndurance, statArmour, rpc23On;
        static bool marksOn, lokiOn, ullrOn, skadiOn, thorOn, splinterOn, cutterOn, ravensOn, foreOn, songOn, chantOn, mantleOn, inCopy23, noCrit23;
        static float lokiCritUntil = -10f, chantAt, chantHeld = -10f, mantleLess, mantleTrail, trailAt;
        static object mantleNode;

        // ---------------------------------------------------------------- Einbau (aus InitEffects)

        static string InitGems23(Harmony harmony, List<string> failed)
        {
            int before = failed.Count;
            Type tHitCtx = AccessTools.TypeByName("PassiveTree.HitContext");
            mHitCtx = tHitCtx != null ? AccessTools.PropertyGetter(tHitCtx, "Current") : null;
            if (mHitCtx != null && !mHitCtx.IsStatic) mHitCtx = null;
            Type tCritT = AccessTools.TypeByName("PassiveTree.CriticalHits");
            // feste Treffer (Ausbrueche, Kopien): PoVs zentraler Prefix auf Character.Damage (Prio 400) soll weder Krit wuerfeln noch Boni dazulegen
            mNoCrit = tCritT != null ? AccessTools.Method(tCritT, "NoCrit", new[] { typeof(HitData) }) : null;
            if (mNoCrit != null && !mNoCrit.IsStatic) mNoCrit = null;
            Type tEcho = AccessTools.TypeByName("PassiveTree.Combat+Echo");
            mEchoMark = tEcho != null ? AccessTools.Method(tEcho, "Mark", new[] { typeof(HitData) }) : null;
            if (mEchoMark != null && !mEchoMark.IsStatic) mEchoMark = null;
            // 2.3.1: Nachbarsuche mit eigener Sichtpruefung (FoesFrom): PoVs Feind-Regel und PoVs Sichtlinie einzeln
            Type tReach = AccessTools.TypeByName("PassiveTree.AreaReach");
            mReaches = tReach != null ? AccessTools.Method(tReach, "Reaches", new[] { typeof(Vector3), typeof(Character), typeof(Transform) }) : null;
            if (mReaches != null && (!mReaches.IsStatic || mReaches.ReturnType != typeof(bool))) mReaches = null;
            Type tRun23 = AccessTools.TypeByName("PassiveTree.Gems.GemRuntime");
            mEnemyFn = tRun23 != null ? AccessTools.Method(tRun23, "Enemy", new[] { typeof(Character), typeof(Player) }) : null;
            if (mEnemyFn != null && (!mEnemyFn.IsStatic || mEnemyFn.ReturnType != typeof(bool))) mEnemyFn = null;
            Type tScope = AccessTools.TypeByName("PassiveTree.Gems.GemScope");
            Type tKinds = AccessTools.TypeByName("PassiveTree.HitKinds");
            Type tHitsT = AccessTools.TypeByName("PassiveTree.Gems.GemHits");
            Type tTraits = AccessTools.TypeByName("PassiveTree.CreatureAilmentTraits");
            Type tCurses = AccessTools.TypeByName("PassiveTree.Gems.Curses");
            Type tRarity = AccessTools.TypeByName("PassiveTree.CreatureRarity");
            Type tAfter = AccessTools.TypeByName("PassiveTree.Aftershock");
            Type tMinions = AccessTools.TypeByName("PassiveTree.Minions");
            Type tMods = AccessTools.TypeByName("PassiveTree.Gems.SupportMods");
            Type tAlt = AccessTools.TypeByName("PassiveTree.AltAttacks");
            Type tStaff = AccessTools.TypeByName("PassiveTree.Gems.StaffSpells");
            Type tSpell = AccessTools.TypeByName("PassiveTree.Gems.StaffSpells+Spell");
            Type tApiProj = AccessTools.TypeByName("Valheiman.Api.Projectiles");
            tMinionLife = AccessTools.TypeByName("PassiveTree.MinionLife");
            tForm = AccessTools.TypeByName("PassiveTree.Form");
            if (tCritT != null)
            {
                mCritOf = AccessTools.Method(tCritT, "CritOf", new[] { typeof(HitData), typeof(float).MakeByRefType() });
                mGemOfHit = AccessTools.Method(tCritT, "GemOf", new[] { typeof(HitData) });
                mGemOfShot = AccessTools.Method(tCritT, "GemOfShot", new[] { typeof(Projectile) });
                // 2.3.3: Einzelteile von PoVs IsMeleeAttackHit fuer Starkad's Fury (eigene Regel und Grund in der Zeile, Gems23C.cs)
                mTagsOf = AccessTools.Method(tCritT, "TagsOf", new[] { typeof(HitData) });
                mIsProjHit = AccessTools.Method(tCritT, "IsProjectile", new[] { typeof(HitData) });
                mWeaponOfHit = AccessTools.Method(tCritT, "WeaponOf", new[] { typeof(HitData) });
                Type tProf = AccessTools.TypeByName("PassiveTree.WeaponProfile");
                fProfCombat = tProf != null ? AccessTools.Field(tProf, "Combat") : null;
            }
            if (tScope != null) mNodeOfCtx = AccessTools.Method(tScope, "NodeOf", new[] { typeof(int) });
            if (tKinds != null)
            {
                mIsMeleeHit = AccessTools.Method(tKinds, "IsMeleeAttackHit", new[] { typeof(HitData) });
                mIsDirectHit = AccessTools.Method(tKinds, "IsDirect", new[] { typeof(HitData) });
                mIsAttackHit = AccessTools.Method(tKinds, "IsAttackHit", new[] { typeof(HitData) }); // 2.3.3: Starkad's Fury (Gems23C.cs)
            }
            if (tHitsT != null && tMods != null && tNode != null)
                mDealCopy = AccessTools.Method(tHitsT, "DealCopy", new[] { typeof(Character), typeof(Player), typeof(HitData.DamageTypes), typeof(Vector3), tMods, tNode });
            if (tRarity != null) mRarityOf = AccessTools.Method(tRarity, "Of", new[] { typeof(Character) });
            if (tAfter != null)
            {
                mAfterQueue = AccessTools.Method(tAfter, "Queue", new[] { typeof(Attack), typeof(Vector3), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(bool) });
                mAfterGrown = AccessTools.Method(tAfter, "GrownRadius");
            }
            if (tMinions != null) mMinionIs = AccessTools.Method(tMinions, "Is", new[] { typeof(Component) });
            if (tMinionLife != null) mKeeperId = AccessTools.PropertyGetter(tMinionLife, "KeeperId");
            mSpinning = Getter("PassiveTree.Cyclone", "Spinning");
            mBreathing = Getter("PassiveTree.Gems.TorchBreath", "Breathing");
            mRinging = Getter("PassiveTree.Gems.ResonatingShield", "Ringing");
            mLinkChan = Getter("PassiveTree.LinkStaves", "Channeling");
            Type tDrop = AccessTools.TypeByName("PassiveTree.Gems.DropSpells");
            if (tDrop != null) fGrowing = AccessTools.Field(tDrop, "growing");
            if (tStaff != null) mStaffOfAttack = AccessTools.Method(tStaff, "OfAttack", new[] { typeof(Attack) });
            if (tSpell != null) fSpellTags = AccessTools.Field(tSpell, "Tags");
            if (tAlt != null) mMadeBy23 = AccessTools.Method(tAlt, "MadeBy", new[] { typeof(Attack) });
            if (tApiProj != null)
            {
                mMakeEthereal = AccessTools.Method(tApiProj, "MakeEthereal", new[] { typeof(Projectile) });
                mEtherealShare = AccessTools.PropertyGetter(tApiProj, "EtherealShare");
            }
            if (tMod != null) fModForm = AccessTools.Field(tMod, "Form");
            fProjVel = AccessTools.Field(typeof(Projectile), "m_vel");
            fProjOwner = AccessTools.Field(typeof(Projectile), "m_owner");
            fProjDidHit = AccessTools.Field(typeof(Projectile), "m_didHit");
            fAttackHold = AccessTools.Field(typeof(Character), "m_attackHold");
            fSecondaryHold = AccessTools.Field(typeof(Character), "m_secondaryAttackHold");
            try { statEndurance = ParseStat("SteadfastReductionPct"); } catch (Exception) { statEndurance = null; }
            try { statArmour = ParseStat("ArmorPct"); } catch (Exception) { statArmour = null; }

            lokiOn = ullrOn = skadiOn = thorOn = false;
            foreach (KeyValuePair<object, CurseSpec> kv in curseByDef)
            {
                if (kv.Value.Id == MarkLoki) lokiOn = true;
                if (kv.Value.Id == MarkUllr) ullrOn = true;
                if (kv.Value.Id == MarkSkadi) skadiOn = true;
                if (kv.Value.Id == MarkThor) thorOn = true;
            }
            marksOn = lokiOn || ullrOn || skadiOn || thorOn;
            splinterOn = supportById.ContainsKey(SplinterId);
            cutterOn = supportById.ContainsKey(CutterId);
            ravensOn = supportById.ContainsKey(RavensId);
            foreOn = false;
            foreach (KeyValuePair<object, EffectSpec> kv in effectByDef) if (kv.Value.Kind == EffectKind.ForefathersCry) foreOn = true;
            songOn = chantOn = false;
            foreach (KeyValuePair<object, TriggerSpec> kv in triggerByDef)
            {
                if (kv.Value.Id == DeathSongId) songOn = true;
                if (kv.Value.Id == ChantId) chantOn = true;
            }
            mantleOn = auraById.ContainsKey(MantleId);

            // Angreifer: nach PoVs Skalierung (PoV patcht Character.Damage mit Prioritaet 400 und tauscht den Treffer gegen eine Kopie)
            MethodInfo mDamage = AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) });
            if (mDamage != null && (mNoCrit != null || mEchoMark != null))
            {
                var seal = Hm("Seal23Prefix");
                seal.priority = 500; // vor PoVs Prefix (400)
                Try(failed, "Character.Damage (2.3, feste Treffer)", delegate { harmony.Patch(mDamage, seal); });
            }
            if (lokiOn || ullrOn || splinterOn || cutterOn || foreOn)
            {
                if (mDamage == null) failed.Add("Character.Damage fehlt (Loki's Mark, Ullr-Splitter, Splintering Blow, Thread-Cutter, Forefathers' Cry ohne Wirkung)");
                else
                {
                    var late = Hm("Hit23Prefix");
                    late.priority = 300;
                    Try(failed, "Character.Damage (2.3)", delegate { harmony.Patch(mDamage, late); });
                }
                if (lokiOn && mCritOf == null) failed.Add("PoV CriticalHits.CritOf fehlt (Loki's Mark ohne Krit-Mehrschaden)");
                if ((splinterOn || foreOn) && (mIsMeleeHit == null || mDealCopy == null))
                    failed.Add("PoV HitKinds.IsMeleeAttackHit/GemHits.DealCopy fehlt (Splintering Blow, Forefathers' Cry ohne Nachbar-Treffer)");
                if ((splinterOn || cutterOn) && (mGemOfHit == null || mNodeOfCtx == null))
                    failed.Add("PoV CriticalHits.GemOf/GemScope.NodeOf fehlt (Splintering Blow, Thread-Cutter finden ihren Knoten nicht)");
                if (ullrOn && mDealCopy == null) failed.Add("PoV GemHits.DealCopy fehlt (Ullr's Mark ohne Splitter)");
            }
            // Besitzer des Ziels
            MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage", new[] { typeof(long), typeof(HitData) });
            if (ullrOn || cutterOn || mantleOn)
            {
                if (mRpcDamage == null) failed.Add("Character.RPC_Damage fehlt (Ullr's Mark, Thread-Cutter, Rime Mantle ohne Wirkung)");
                else
                {
                    var first = Hm("Rpc23Prefix");
                    first.priority = Priority.First;
                    Try(failed, "Character.RPC_Damage (2.3)", delegate { harmony.Patch(mRpcDamage, first, Hm("Rpc23Postfix")); });
                }
            }
            MethodInfo mOnDeath = AccessTools.Method(typeof(Character), "OnDeath");
            if (lokiOn || skadiOn || thorOn || songOn)
            {
                if (mOnDeath == null) failed.Add("Character.OnDeath fehlt (Marken ohne Tod-Wirkung, Death-Song ohne Ereignis)");
                else Try(failed, "Character.OnDeath (2.3)", delegate { harmony.Patch(mOnDeath, Hm("Death23Prefix")); });
                if (songOn && mMinionIs == null) failed.Add("PoV Minions.Is fehlt (Death-Song erkennt keine Minions)");
            }
            if (skadiOn || thorOn)
            {
                MethodInfo mBuildUp = tTraits != null ? AccessTools.Method(tTraits, "BuildUp") : null;
                if (mBuildUp == null || mBuildUp.ReturnType != typeof(float)) failed.Add("PoV CreatureAilmentTraits.BuildUp fehlt (Skadi's und Thor's Mark ohne Aufbau)");
                else Try(failed, "CreatureAilmentTraits.BuildUp", delegate { harmony.Patch(mBuildUp, null, Hm("BuildUp23Postfix")); });
            }
            if (marksOn)
            {
                MethodInfo mStore = tCurses != null ? AccessTools.Method(tCurses, "Store") : null;
                if (mStore == null) failed.Add("PoV Curses.Store fehlt (eine neue Marke loest die alte nicht)");
                else Try(failed, "Curses.Store", delegate { harmony.Patch(mStore, null, Hm("Store23Postfix")); });
            }
            if (ravensOn)
            {
                MethodInfo mOnHit = AccessTools.Method(typeof(Projectile), "OnHit", new[] { typeof(Collider), typeof(Vector3), typeof(bool), typeof(Vector3) });
                if (mOnHit == null || fProjVel == null || fProjOwner == null || mShootFx == null || mCastCopy == null || mGemOfShot == null || mNodeOfCtx == null)
                    failed.Add("Projectile.OnHit/PoV Shoot/GemOfShot fehlt (Twin Ravens ohne Wirkung)");
                else Try(failed, "Projectile.OnHit (Twin Ravens)", delegate { harmony.Patch(mOnHit, Hm("RavenHitPrefix"), Hm("RavenHitPostfix")); });
            }
            bool bellowOn = false;
            foreach (KeyValuePair<object, EffectSpec> kv in effectByDef) if (kv.Value.Kind == EffectKind.JotunnBellow) bellowOn = true;
            if (bellowOn)
            {
                MethodInfo mRoll = tAfter != null ? AccessTools.Method(tAfter, "Roll") : null;
                if (mRoll == null || mAfterQueue == null) failed.Add("PoV Aftershock.Roll/Queue fehlt (Joetunn's Bellow ohne Nachbeben)");
                else Try(failed, "Aftershock.Roll", delegate { harmony.Patch(mRoll, null, Hm("Bellow23Postfix")); });
            }
            if (chantOn && mSpinning == null && mBreathing == null && mStaffOfAttack == null)
                failed.Add("PoVs Kanal-Schalter fehlen (Seidr Chant erkennt keinen gehaltenen Angriff)");
            return "Skill-Gems 2.3 Stufe A: Marken " + (marksOn ? "an" : "AUS") + ", Supports " + ((splinterOn ? 1 : 0) + (cutterOn ? 1 : 0) + (ravensOn ? 1 : 0)) +
                   "/3, Death-Song " + (songOn ? "an" : "AUS") + ", Seidr Chant " + (chantOn ? "an" : "AUS") + ", Rime Mantle " + (mantleOn ? "an" : "AUS") +
                   (failed.Count > before ? " (teilweise)" : "");
        }

        static MethodInfo Getter(string type, string prop)
        {
            Type t = AccessTools.TypeByName(type);
            MethodInfo m = t != null ? AccessTools.PropertyGetter(t, prop) : null;
            return m != null && m.IsStatic && m.ReturnType == typeof(bool) ? m : null;
        }

        static bool Flag(MethodInfo m)
        {
            if (m == null) return false;
            try { return (bool)m.Invoke(null, null); }
            catch (Exception) { return false; }
        }

        // ---------------------------------------------------------------- Hilfen

        // Knoten eines Treffers beim Angreifer (Gem-Treffer, Technik, Projektil); Waffentreffer ohne Technik-Gem haben keinen
        static object NodeOfHit(HitData hit)
        {
            if (mGemOfHit == null || mNodeOfCtx == null || hit == null) return null;
            try { return mNodeOfCtx.Invoke(null, new object[] { Convert.ToInt32(mGemOfHit.Invoke(null, new object[] { hit })) }); }
            catch (Exception) { return null; }
        }

        // Arbeitender Support id an einem Knoten: sein Def und Rang, sonst false
        static bool SupportAt(object node, string id, out object def, out int rank)
        {
            def = null; rank = 0;
            if (node == null || fNodeSupports == null) return false;
            var sups = fNodeSupports.GetValue(node) as IList;
            if (sups == null) return false;
            foreach (object sn in sups)
            {
                if (sn == null || Convert.ToInt32(fNodeState.GetValue(sn)) != StateWorking) continue;
                object gi = nodeGem(sn);
                object d = gi != null ? giDef(gi) : null;
                if (d == null || defId(d) != id) continue;
                def = d; rank = EffRank(gi);
                return true;
            }
            return false;
        }

        // 2.3.1: PoVs EnemiesNear prueft die Sicht nur vom Suchpunkt (und 0,4 m darueber), in beide Richtungen. Vom Fuss eines Ziels
        // oder des Spielers aus verdeckt schon leicht ansteigender Boden kleine Gegner (Sammellauf 06.12.2026: Splintering Blow und
        // Forefathers' Cry fanden den Greyling hinter dem Troll nicht, der Ruf zaehlte nur 1 Gegner; Skadi's Mark ohne Sichtpruefung
        // traf ihn). Darum: Abstand wie bisher vom Suchpunkt (Fuss zu Fuss), Sicht vom Suchpunkt ODER von einem Augpunkt darueber.
        internal const float SightLift = 1.2f;

        // Hoehe des Augpunkts: Koerpermitte des Ziels, mindestens SightLift ueber dem Fuss
        internal static float EyeHeight(float footY, float midY) { return Mathf.Max(midY, footY + SightLift); }

        static List<Character> FoesNear(Vector3 pos, float r, Player me, Character except)
        {
            return FoesFrom(pos, pos + Vector3.up * SightLift, r, me, except, null);
        }

        // Nachbarn eines getroffenen Ziels: Abstand vom Fuss des Ziels, Sicht vom Fuss oder von seiner Koerpermitte; das Ziel selbst
        // zaehlt nicht mit und verdeckt nichts
        static List<Character> FoesAround(Character target, float r, Player me)
        {
            if (target == null) return new List<Character>();
            Vector3 foot = target.transform.position, eye = target.GetCenterPoint();
            eye.y = EyeHeight(foot.y, eye.y);
            return FoesFrom(foot, eye, r, me, target, target.transform);
        }

        // 2.3.3 (zweiter Kurzlauf 06.12.2026: Ullr's Mark und Splintering Blow mit "Treffer 0"):
        // 1. Zuerst PoVs eigene Suche, wie bis 2.3.0. Was 2.3.0 fand, findet diese Fassung damit immer (nicht nur laut IL-Vergleich).
        // 2. Dazu Gegner im Radius mit Sicht vom Augpunkt ODER vom Auge des Spielers (wen der Spieler sieht, den erreicht die Wirkung),
        //    bei Nachbarn eines getroffenen Ziels auch ohne Sichtlinie, wenn die Koerper sich beruehren (BodiesTouch).
        // foesHidden: Gegner im Radius, die an der Sichtlinie scheiterten (fuer die Diagnosezeile des Aufrufers, gleich danach lesen).
        internal const float TouchSlack = 0.5f;
        static int foesHidden;

        // Koerper zweier Kreaturen beruehren sich: Abstand der Fuesse minus beide Radien hoechstens TouchSlack
        internal static bool BodiesTouch(float footDist, float radiusA, float radiusB)
        {
            return footDist - Mathf.Max(0f, radiusA) - Mathf.Max(0f, radiusB) <= TouchSlack;
        }

        internal static string HiddenNote(int hidden) { return hidden > 0 ? ", " + hidden + " im Radius ohne Sichtlinie" : ""; }

        static List<Character> FoesFrom(Vector3 pos, Vector3 eye, float r, Player me, Character except, Transform self)
        {
            var list = new List<Character>();
            foesHidden = 0;
            var near = mEnemiesNear != null ? mEnemiesNear.Invoke(null, new object[] { pos, r, me }) as IList : null;
            if (near != null)
                foreach (object o in near)
                {
                    var c = o as Character;
                    if (c != null && !c.IsDead() && !ReferenceEquals(c, except)) list.Add(c);
                }
            if (mEnemyFn == null || mReaches == null) return list; // ohne die zwei Bindungen wie bis 2.3.0
            var all = new List<Character>();
            Character.GetCharactersInRange(pos, r, all);
            bool hasMine = me != null;
            Vector3 mine = hasMine ? me.GetEyePoint() : eye;
            Character body = self != null ? except : null; // nur bei FoesAround: das getroffene Ziel
            foreach (Character c in all)
            {
                if (c == null || ReferenceEquals(c, except) || c.IsDead() || list.Contains(c)) continue;
                if (!(bool)mEnemyFn.Invoke(null, new object[] { c, me })) continue;
                bool ok = (bool)mReaches.Invoke(null, new object[] { eye, c, self }) || (hasMine && (bool)mReaches.Invoke(null, new object[] { mine, c, self }));
                if (!ok && body != null)
                {
                    Vector3 a = body.transform.position, b = c.transform.position;
                    float dx = a.x - b.x, dz = a.z - b.z;
                    ok = BodiesTouch(Mathf.Sqrt(dx * dx + dz * dz), body.GetRadius(), c.GetRadius());
                }
                if (ok) list.Add(c); else foesHidden++;
            }
            return list;
        }

        // Abstand eines Punkts zum Koerper einer Kreatur: waagrecht bis zum Rand (Radius), senkrecht zwischen Fuss und Kopf 0.
        // PoVs EnemiesNear misst zum Fuss; ein Punkt in Brusthoehe erreichte grosse Gegner (Troll) sonst nie.
        internal static float TouchGap(Vector3 pos, Vector3 foot, float radius, float height)
        {
            float dx = pos.x - foot.x, dz = pos.z - foot.z;
            float flat = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dz * dz) - Mathf.Max(0f, radius));
            float top = foot.y + Mathf.Max(0f, height);
            float dy = pos.y < foot.y ? foot.y - pos.y : (pos.y > top ? pos.y - top : 0f);
            return Mathf.Sqrt(flat * flat + dy * dy);
        }

        static List<Character> FoesTouching(Vector3 pos, float r, Player me)
        {
            var list = new List<Character>();
            foreach (Character c in FoesNear(pos, r + 6f, me, null))
                if (TouchGap(pos, c.transform.position, c.GetRadius(), c.GetHeight()) <= r) list.Add(c);
            return list;
        }

        static Character TouchingFoe(Vector3 pos, float r, Player me)
        {
            Character best = null;
            float bestGap = float.MaxValue;
            foreach (Character c in FoesNear(pos, r + 6f, me, null))
            {
                float gap = TouchGap(pos, c.transform.position, c.GetRadius(), c.GetHeight());
                if (gap <= r && gap < bestGap) { bestGap = gap; best = c; }
            }
            return best;
        }

        static List<Character> Nearest(List<Character> cands, Vector3 at, int count)
        {
            var pts = new List<Vector3>(cands.Count);
            foreach (Character c in cands) pts.Add(c.transform.position);
            var r = new List<Character>();
            foreach (int i in NearestIdx(pts, at, count)) r.Add(cands[i]);
            return r;
        }

        // Nachschlag: Schaden wie gegeben, Echo-Marke (PoV loest daraus nichts aus), im naechsten Update (kein Damage im Damage)
        static void CopyLater(Character c, Player me, HitData.DamageTypes d, Vector3 origin, object node, int cue)
        {
            gems22Pending.Add(delegate
            {
                if (c == null || c.IsDead() || me == null || mDealCopy == null) return;
                inCopy23 = true;
                try { mDealCopy.Invoke(null, new object[] { c, me, d, origin, node != null ? fNodeMods.GetValue(node) : null, node }); }
                finally { inCopy23 = false; }
                if (cue >= 0) Wave(cue, c.GetCenterPoint(), 0.6f, false);
            });
        }

        static void Periodic23(Character c, Player me, HitData.DamageTypes d, HitData.HitType kind, object node)
        {
            if (mDealPeriodic == null || c == null || c.IsDead()) return;
            int n = mDealPeriodic.GetParameters().Length;
            mDealPeriodic.Invoke(null, PadArgs(mDealPeriodic, n >= 5 ? new object[] { c, me, d, kind, node } : new object[] { c, me, d, kind }));
        }

        static Player PlayerOf(long id)
        {
            if (id == 0L) return null;
            foreach (Player p in Player.GetAllPlayers()) if (p != null && p.GetPlayerID() == id) return p;
            return null;
        }

        // Fester Treffer: kein Krit-Wurf, keine Boni aus PoVs zentralem Prefix (wie PoVs eigene Kopien: NoCrit + Echo-Marke)
        static void Seal23(HitData hit)
        {
            if (hit == null) return;
            if (mNoCrit != null) { try { mNoCrit.Invoke(null, new object[] { hit }); } catch (Exception) { } }
            if (mEchoMark != null) { try { mEchoMark.Invoke(null, new object[] { hit }); } catch (Exception) { } }
        }

        // Alles, was im Kopie-Fenster ueber Character.Damage laeuft (DealCopy, Ausbrueche, Rime Skald), ist ein fester Treffer
        static void Seal23Prefix(HitData hit)
        {
            if (inCopy23) Seal23(hit);
            else if (noCrit23 && hit != null && mNoCrit != null) { try { mNoCrit.Invoke(null, new object[] { hit }); } catch (Exception) { } } // nur kein Krit (Ember Skald)
        }

        // Ausbruch (Skadi's/Thor's Mark, Doom, Damnation): fester Treffer; Loki, Splintering Blow, Thread-Cutter, Herolde und Techniken greifen nicht zu
        static void Burst23(Character c, HitData hit)
        {
            if (c == null || hit == null) return;
            Seal23(hit);
            bool was = inCopy23;
            inCopy23 = true;
            try { c.Damage(hit); }
            finally { inCopy23 = was; }
        }

        static void EnsureRpc23()
        {
            ZRoutedRpc r = ZRoutedRpc.instance;
            if (r == null || ReferenceEquals(r, rpc23On)) return;
            r.Register<ZDOID, float>(CullRpc, OnCull);
            r.Register<int, Vector3, float>(MarkRpc, OnMark);
            rpc23On = r;
        }

        // An den Spieler mit dieser Id: kind 1 = Loki's Mark (Ziel starb markiert), 2 = Death-Song (Minion gestorben)
        static void SendMark(long playerId, int kind, Vector3 pos, float value)
        {
            Player p = PlayerOf(playerId);
            if (p == null) return;
            if (ReferenceEquals(p, Player.m_localPlayer)) { OnMark(0L, kind, pos, value); return; }
            ZDO zdo = zoneZdo != null ? zoneZdo(p) : null;
            EnsureRpc23();
            if (zdo == null || ZRoutedRpc.instance == null) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), MarkRpc, new object[] { kind, pos, value });
        }

        static void OnMark(long sender, int kind, Vector3 pos, float value)
        {
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead()) return;
            try
            {
                if (kind == 1)
                {
                    if (!Tier23On(MarkLoki)) return;
                    object def = mCatFind.Invoke(null, new object[] { MarkLoki });
                    float eitr = def != null ? P(def, "refund") : 0f;
                    if (eitr > 0f) me.AddEitr(eitr);
                    lokiCritUntil = Time.time + LokiCritTime;
                    Wave(CueGemCurse, me.GetCenterPoint(), 0.6f, false);
                    log.LogInfo("[Gem-Diag] Loki's Mark: Weg Tod des markierten Ziels, Eitr zurueck " + eitr.ToString("0.#", Inv) +
                                ", naechster Treffer in " + LokiCritTime.ToString("0", Inv) + " s kritisch, Kosten – (Fluch)");
                }
                else if (kind == 2)
                {
                    if (!TriggersOn || !songOn || !Tier23On(DeathSongId)) return;
                    object ev = NewEvent(EvMinionDeath, me);
                    fEvPos.SetValue(ev, pos);
                    if (fEvDeathMaxHp != null) fEvDeathMaxHp.SetValue(ev, value);
                    fEvAction.SetValue(ev, Time.frameCount);
                    log.LogInfo("[Gem-Diag] Death-Song: Weg Tod eines Minions (max. Leben " + value.ToString("0", Inv) + "), Energie an PoV (GemRuntime.Fire), Kosten - (Trigger)");
                    FireEvent(ev);
                }
            }
            catch (Exception e) { Fail("Marken/Death-Song", e); }
        }

        // ---------------------------------------------------------------- Angreifer: Character.Damage (Prefix, Prioritaet 300)

        static void Hit23Prefix(Character __instance, HitData hit)
        {
            if (inCopy23 || __instance == null || hit == null || __instance is Player) return;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead()) return;
            try
            {
                if (hit.m_attacker != me.GetZDOID() || !BaseAI.IsEnemy(me, __instance)) return;
                bool direct = !GemHit(hit) || (mIsDirectHit != null && (bool)mIsDirectHit.Invoke(null, new object[] { hit }));
                // Loki's Mark: mehr Schaden aus kritischen Treffern; nach dem Tod eines markierten Ziels ist der naechste Treffer kritisch
                if (lokiOn && Tier23On(MarkLoki))
                {
                    bool crit = false;
                    if (mCritOf != null)
                    {
                        var args = new object[] { hit, 0f };
                        crit = (bool)mCritOf.Invoke(null, args);
                    }
                    bool forced = false, spent = false;
                    int bonus = LokiCrit(crit, direct, Time.time < lokiCritUntil);
                    if (bonus == 1)
                    {
                        lokiCritUntil = -10f;
                        hit.m_damage.Modify(LokiCritMult);
                        if (mMarkCrit != null) { try { mMarkCrit.Invoke(null, new object[] { __instance }); } catch (Exception) { } }
                        crit = forced = true;
                    }
                    else if (bonus == 2) { lokiCritUntil = -10f; spent = true; } // 2.3.1: eigene Zeile, sonst ist der Verbrauch nicht zu sehen
                    float v = crit ? CurseOf(__instance, MarkLoki) : 0f;
                    if (v > 0f) hit.m_damage.Modify(1f + v);
                    if (v > 0f || forced || spent)
                        log.LogInfo("[Gem-Diag] Loki's Mark (Fluch " + Pct(v) + "): Weg kritischer Treffer" + (forced ? " (erzwungen x" + LokiCritMult.ToString("0.#", Inv) + ")" :
                                    spent ? " (von selbst kritisch, der Bonus nach dem Tod des markierten Ziels ist damit verbraucht)" : "") +
                                    " gegen " + Utils.GetPrefabName(__instance.gameObject) + ", Treffer 1, Schaden " + hit.GetTotalDamage().ToString("0.#", Inv) + ", Kosten – (Fluch)");
                }
                object node = splinterOn || cutterOn ? NodeOfHit(hit) : null;
                object sd; int rank;
                // Thread-Cutter: mehr Schaden unter 35 % Leben, Hinrichtung beim Besitzer des Ziels
                if (cutterOn && node != null && direct && Tier23On(CutterId) && SupportAt(node, CutterId, out sd, out rank))
                {
                    float more = SupportValue(sd, "more", rank), pct = __instance.GetHealthPercentage();
                    float k = ExecuteFactor(pct, more);
                    if (k != 1f) hit.m_damage.Modify(k);
                    bool elite = false;
                    if (mRarityOf != null) { try { elite = Convert.ToInt32(mRarityOf.Invoke(null, new object[] { __instance })) > 0; } catch (Exception) { } }
                    float line = CullLine(__instance.IsBoss(), elite, P(sd, "cull"));
                    if (line > 0f) SendCull(__instance, line);
                    log.LogInfo("[Gem-Diag] Thread-Cutter L" + rank + ": Weg Treffer gegen " + Utils.GetPrefabName(__instance.gameObject) + " (Leben " + Pct(pct) +
                                "), Treffer 1, Schaden " + hit.GetTotalDamage().ToString("0.#", Inv) + (k != 1f ? " (x" + k.ToString("0.##", Inv) + " unter 35 %)" : "") +
                                ", Hinrichtung ab " + (line > 0f ? (line * 100f).ToString("0.#", Inv) + " %" : "– (Boss)") + ", Kosten – (Support)");
                }
                bool melee = (splinterOn || foreOn) && mIsMeleeHit != null && (bool)mIsMeleeHit.Invoke(null, new object[] { hit });
                if (melee && mDealCopy != null)
                {
                    HitData.DamageTypes full = hit.m_damage.Clone();
                    Vector3 at = __instance.transform.position, origin = hit.m_point;
                    // Forefathers' Cry: extra weitere Gegner um das Ziel
                    ForeState f = G23Rt.fore;
                    if (f != null && Time.time < f.Until && Tier23On(ForeId))
                    {
                        List<Character> more = Nearest(FoesAround(__instance, 4f, me), at, f.Extra);
                        HitData.DamageTypes d = full.Clone();
                        d.Modify(f.Share);
                        foreach (Character c in more) CopyLater(c, me, d, origin, f.Node, CueBladePhysical);
                        f.Blows++; f.Hits += more.Count; f.Dealt += d.GetTotalDamage() * more.Count;
                    }
                    // Splintering Blow: alle Gegner im Radius um das Ziel, der Haupttreffer macht weniger
                    if (splinterOn && node != null && Tier23On(SplinterId) && SupportAt(node, SplinterId, out sd, out rank))
                    {
                        float share = SupportValue(sd, "share", rank), less = SupportValue(sd, "less", rank), r = P(sd, "radius");
                        List<Character> near = FoesAround(__instance, r, me);
                        int hid = foesHidden;
                        HitData.DamageTypes d = full.Clone();
                        d.Modify(share);
                        foreach (Character c in near) CopyLater(c, me, d, origin, node, CueSplinterHit);
                        hit.m_damage.Modify(Mathf.Clamp01(1f - less));
                        log.LogInfo("[Gem-Diag] Splintering Blow L" + rank + ": Weg Nahkampftreffer gegen " + Utils.GetPrefabName(__instance.gameObject) + ", Treffer " +
                                    near.Count + ", Schaden " + (d.GetTotalDamage() * near.Count).ToString("0.#", Inv) + ", je Nachbar " + d.GetTotalDamage().ToString("0.#", Inv) +
                                    " (" + Pct(share) + "), Haupttreffer " + hit.GetTotalDamage().ToString("0.#", Inv) + " (" + Pct(less) + " weniger), Radius " +
                                    r.ToString("0.#", Inv) + " m, Kosten – (Support)" + HiddenNote(hid));
                    }
                }
                // Ullr's Mark: Projektiltreffer am markierten Ziel schicken Splitter auf Nachbarn
                if (ullrOn && hit.m_ranged && mDealCopy != null && Tier23On(MarkUllr))
                {
                    float v = CurseOf(__instance, MarkUllr), last;
                    if (v > 0f && (!G23Rt.ullrAt.TryGetValue(__instance, out last) || Time.time - last >= 0.1f))
                    {
                        if (G23Rt.ullrAt.Count > 64) G23Rt.ullrAt.Clear();
                        G23Rt.ullrAt[__instance] = Time.time;
                        object def = mCatFind.Invoke(null, new object[] { MarkUllr });
                        int n = def != null ? Mathf.Clamp(Mathf.RoundToInt(P(def, "splinters")), 1, 6) : 2;
                        Vector3 at = __instance.transform.position;
                        List<Character> to = Nearest(FoesNear(at, MarkJump, me, __instance), at, n);
                        int hidU = foesHidden;
                        HitData.DamageTypes d = hit.m_damage.Clone();
                        d.Modify(v * UllrK);
                        foreach (Character c in to) CopyLater(c, me, d, __instance.GetCenterPoint(), null, CueSplinterHit);
                        if (to.Count > 0) Wave(CueSplinterLaunch, __instance.GetCenterPoint(), 0.8f, false);
                        log.LogInfo("[Gem-Diag] Ullr's Mark (Fluch " + Pct(v) + "): Weg Projektiltreffer gegen " + Utils.GetPrefabName(__instance.gameObject) +
                                    ", Treffer " + to.Count + ", Schaden " + (d.GetTotalDamage() * to.Count).ToString("0.#", Inv) + ", je Splitter " +
                                    d.GetTotalDamage().ToString("0.#", Inv) + " (" + Pct(v * UllrK) + " des Treffers), Umkreis " + MarkJump + " m, Kosten – (Fluch)" + HiddenNote(hidU));
                    }
                }
            }
            catch (Exception e) { Fail("Treffer 2.3", e); }
        }

        static void SendCull(Character target, float line)
        {
            ZDO zdo = zoneZdo != null ? zoneZdo(target) : null;
            if (zdo == null) return;
            ZDOID id = target.GetZDOID();
            if (zdo.IsOwner()) { OnCull(0L, id, line); return; }
            EnsureRpc23();
            if (ZRoutedRpc.instance != null) ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), CullRpc, new object[] { id, line });
        }

        // Besitzer des Ziels: Grenze merken, der naechste Treffer (RPC_Damage, kommt direkt danach) prueft sie. Kurz halten, sonst
        // koennte ein fremder Treffer in dieser Zeit hinrichten.
        internal const float CullHold = 0.3f;
        static void OnCull(long sender, ZDOID target, float line)
        {
            if (target.IsNone() || !(line > 0f)) return;
            if (G23Rt.culls.Count > 64) G23Rt.culls.Clear();
            G23Rt.culls[target] = new KeyValuePair<float, float>(Mathf.Min(line, 0.5f), Time.time + CullHold);
        }

        // ---------------------------------------------------------------- Besitzer des Ziels

        // Character.RPC_Damage (Prefix): Ullr's Mark (mehr Schaden von Projektilen), Rime Mantle (weniger Schaden im Stand)
        static void Rpc23Prefix(Character __instance, HitData hit)
        {
            if (__instance == null || hit == null) return;
            try
            {
                if (ullrOn && hit.m_ranged)
                {
                    float v = CurseOf(__instance, MarkUllr);
                    if (v > 0f) hit.m_damage.Modify(1f + v);
                }
                if (mantleOn && mantleLess > 0f && ReferenceEquals(__instance, Player.m_localPlayer) &&
                    (hit.m_hitType == HitData.HitType.EnemyHit || hit.m_hitType == HitData.HitType.PlayerHit || hit.m_hitType == HitData.HitType.Turret) &&
                    MantleStill(__instance.GetVelocity().magnitude))
                {
                    float k = Mathf.Clamp01(1f - mantleLess), before = hit.m_damage.m_fire + hit.m_damage.m_blunt + hit.m_damage.m_slash + hit.m_damage.m_pierce;
                    hit.m_damage.m_fire *= k; hit.m_damage.m_blunt *= k; hit.m_damage.m_slash *= k; hit.m_damage.m_pierce *= k;
                    if (before > 0f)
                        log.LogInfo("[Gem-Diag] Rime Mantle: Weg Treffer im Stand, Treffer 1, Schaden " + (before * k).ToString("0.#", Inv) + " statt " +
                                    before.ToString("0.#", Inv) + " (Feuer und koerperlich, " + Pct(mantleLess) + " weniger), Kosten Reserve");
                }
            }
            catch (Exception e) { Fail("Ullr's Mark/Rime Mantle", e); }
        }

        // Character.RPC_Damage (Postfix): Hinrichtung von Thread-Cutter
        static void Rpc23Postfix(Character __instance, HitData hit)
        {
            if (!cutterOn || __instance == null || G23Rt.culls.Count == 0) return;
            try
            {
                ZDOID id = __instance.GetZDOID();
                KeyValuePair<float, float> c;
                if (!G23Rt.culls.TryGetValue(id, out c)) return;
                G23Rt.culls.Remove(id);
                if (Time.time > c.Value || __instance.IsDead() || __instance.IsBoss() || __instance is Player || __instance.IsTamed()) return;
                float hp = __instance.GetHealth(), max = __instance.GetMaxHealth();
                if (!CullNow(hp, max, c.Key)) return;
                __instance.SetHealth(0f);
                Wave(CueExecute, __instance.GetCenterPoint(), 0.8f, false);
                log.LogInfo("[Gem-Diag] Thread-Cutter: Weg Hinrichtung von " + Utils.GetPrefabName(__instance.gameObject) + " (Leben " + hp.ToString("0.#", Inv) + " von " +
                            max.ToString("0", Inv) + ", Grenze " + (c.Key * 100f).ToString("0.#", Inv) + " %), Treffer 1, Schaden " + hp.ToString("0.#", Inv) + ", Kosten – (Support)");
            }
            catch (Exception e) { Fail("Thread-Cutter", e); }
        }

        // PoV CreatureAilmentTraits.BuildUp (Postfix): Skadi's Mark mehr Kaelte, Thor's Mark mehr Schock
        // Parameter ueber __args: kind ist ein PoV-Enum (Werttyp), den das Plugin nicht kennt
        static void BuildUp23Postfix(object[] __args, ref float __result)
        {
            if (__args == null || __args.Length < 2 || !(skadiOn || thorOn)) return;
            try
            {
                var c = __args[0] as Character;
                if (c == null || __args[1] == null) return;
                int k = Convert.ToInt32(__args[1]);
                if (k != KindChill && k != KindShock) return;
                float v = CurseOf(c, k == KindChill ? MarkSkadi : MarkThor);
                if (v > 0f) __result *= 1f + v;
            }
            catch (Exception e) { Fail("Skadi's/Thor's Mark Aufbau", e); }
        }

        // PoV Curses.Store (Postfix, Besitzer des Ziels): eine neue Marke loest die anderen Marken desselben Werfers
        static void Store23Postfix(ZNetView view, long caster, string id)
        {
            if (view == null || id == null || Array.IndexOf(MarkIds, id) < 0) return;
            try
            {
                ZDO zdo = view.GetZDO();
                if (zdo == null || !zdo.IsOwner()) return;
                string raw = zdo.GetString(CurseKey, "");
                string kept = DropOtherMarks(raw, caster, id);
                if (!ReferenceEquals(kept, raw) && kept != raw)
                {
                    zdo.Set(CurseKey, kept);
                    log.LogInfo("[Gem-Diag] Marke " + id + ": Weg neue Marke, die alte Marke dieses Spielers am Ziel ist geloest, Kosten – (Fluch)");
                }
            }
            catch (Exception e) { Fail("Marken (eine je Ziel)", e); }
        }

        // Character.OnDeath (Prefix, Besitzer): Marken am Toten, Tod eines Minions
        static void Death23Prefix(Character __instance)
        {
            if (__instance == null || zoneZdo == null) return;
            try
            {
                ZDO zdo = zoneZdo(__instance);
                if (zdo == null || !zdo.IsOwner()) return;
                Vector3 at = __instance.GetCenterPoint(), foot = __instance.transform.position;
                float maxHp = __instance.GetMaxHealth();
                if (songOn && mMinionIs != null && (bool)mMinionIs.Invoke(null, new object[] { __instance }))
                {
                    long keeper = KeeperOf(__instance, zdo);
                    if (keeper != 0L) SendMark(keeper, 2, foot, maxHp);
                    return;
                }
                if (!marksOn || !IsPlayerFoe(__instance) || (mCurseAny != null && !(bool)mCurseAny.Invoke(null, new object[] { __instance }))) return;
                if (lokiOn)
                {
                    double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : 0.0;
                    foreach (long who in MarkCasters(zdo.GetString(CurseKey, ""), MarkLoki, now)) SendMark(who, 1, foot, maxHp);
                }
                ZDOID by = ZDOID.None;
                var last = fLastHit != null ? fLastHit.GetValue(__instance) as HitData : null;
                if (last != null && last.GetAttacker() is Player) by = last.m_attacker;
                Character dead = __instance;
                float skadi = skadiOn ? CurseOf(__instance, MarkSkadi) : 0f, thor = thorOn ? CurseOf(__instance, MarkThor) : 0f;
                if (skadi > 0f) gems22Pending.Add(delegate { MarkBurstNow(dead, at, foot, maxHp, skadi, by, true); });
                if (thor > 0f) gems22Pending.Add(delegate { MarkBurstNow(dead, at, foot, maxHp, thor, by, false); });
            }
            catch (Exception e) { Fail("Tod 2.3", e); }
        }

        static long KeeperOf(Character c, ZDO zdo)
        {
            long k = 0L;
            if (tMinionLife != null && mKeeperId != null)
            {
                Component ml = c.GetComponent(tMinionLife);
                if (ml != null) { try { k = Convert.ToInt64(mKeeperId.Invoke(ml, null)); } catch (Exception) { k = 0L; } }
            }
            if (k == 0L) k = zdo.GetLong(MinionKeeperKey, 0L);
            if (k == 0L) k = zdo.GetLong(BatOwnerKey, 0L);
            if (k == 0L) k = zdo.GetLong(PupOwnerKey, 0L);
            return k;
        }

        // Skadi's Mark: Frost an alle Gegner im Radius 4 m. Thor's Mark: Blitz auf bis zu 3 Gegner im Umkreis von 8 m. Suche vom Fuss (wie 2.2.5).
        static void MarkBurstNow(Character dead, Vector3 at, Vector3 foot, float maxHp, float v, ZDOID by, bool frost)
        {
            object def = mCatFind.Invoke(null, new object[] { frost ? MarkSkadi : MarkThor });
            float radius = frost ? (def != null ? Mathf.Max(1f, P(def, "radius")) : 4f) : MarkJump;
            int most = frost ? 99 : (def != null ? Mathf.Clamp(Mathf.RoundToInt(P(def, "targets")), 1, 8) : 3);
            var list = new List<Character>();
            Character.GetCharactersInRange(foot, radius, list);
            var cands = new List<Character>();
            foreach (Character c in list) if (c != null && !c.IsDead() && !ReferenceEquals(c, dead) && IsPlayerFoe(c)) cands.Add(c);
            if (!frost) cands = Nearest(cands, foot, most);
            int hits = 0;
            float sum = 0f;
            foreach (Character c in cands)
            {
                float dmg = MarkBurst(maxHp, v, frost ? SkadiK : ThorK, c.GetMaxHealth());
                if (!(dmg > 0f)) continue;
                var hit = new HitData();
                if (frost) hit.m_damage.m_frost = dmg; else hit.m_damage.m_lightning = dmg;
                hit.m_point = c.GetCenterPoint();
                Vector3 dir = c.transform.position - at; dir.y = 0f;
                hit.m_dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
                hit.m_attacker = by;
                hit.m_skill = Skills.SkillType.None;
                hit.m_hitType = HitData.HitType.PlayerHit;
                if (!frost && mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { at, hit.m_point }); } catch (Exception) { } }
                Burst23(c, hit);
                hits++; sum += dmg;
            }
            if (frost) Wave(CueFrostWave, at, radius, true); else Wave(CueStormBolt, at, 1f, false);
            log.LogInfo("[Gem-Diag] " + (frost ? "Skadi's Mark" : "Thor's Mark") + " (Fluch " + Pct(v) + "): Weg Tod von " +
                        (dead != null ? Utils.GetPrefabName(dead.gameObject) : "?") + " (max. Leben " + maxHp.ToString("0", Inv) + "), Treffer " + hits + ", Schaden " +
                        sum.ToString("0.#", Inv) + (frost ? " Frost, Radius " : " Blitz, Umkreis ") + radius.ToString("0.#", Inv) + " m, je Ziel hoechstens " + Pct(BurstCap) +
                        " seines Lebens, Kosten – (Fluch)");
        }

        // ---------------------------------------------------------------- Brands (aus RunOwn)

        static void Brand23(object e, object ev, Player me, object def, object mods, int rank, List<float> self, bool frost)
        {
            float attach = Mathf.Max(1f, P(def, "attach"));
            Vector3 pos = EvPos(ev);
            Character host = fEvTarget != null ? fEvTarget.GetValue(ev) as Character : null;
            if (host == null || host.IsDead() || !Foe(me, host)) host = NearestFoe(pos, attach, me);
            int limit = Mathf.Clamp(Mathf.RoundToInt(P(def, "limit")), 1, 6), have = 0;
            BrandState oldest = null;
            foreach (BrandState b in G23Rt.brands)
                if (b.Frost == frost && ReferenceEquals(b.Me, me)) { have++; if (oldest == null) oldest = b; }
            if (have >= limit && oldest != null) EndBrand(oldest, "ersetzt");
            var d = new HitData.DamageTypes();
            float amount = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            if (frost) d.m_frost = amount; else d.m_lightning = amount;
            Heart(ref d, mods, me, self);
            var s = new BrandState
            {
                Frost = frost, Host = host, Pos = host != null ? host.transform.position : pos, Until = Time.time + Mathf.Clamp(P(def, "duration"), 1f, 20f),
                Every = frost ? 1f : Mathf.Max(0.3f, P(def, "every")), Radius = frost ? 0f : Radius(e, P(def, "radius")), Attach = attach,
                Targets = frost ? 1 : Mathf.Clamp(Mathf.RoundToInt(P(def, "targets")), 1, 8),
                MaxStacks = frost ? Mathf.Clamp(Mathf.RoundToInt(P(def, "stacks")), 1, 20) : 1, D = d, Node = e, Me = me, Rank = rank
            };
            s.Next = Time.time + s.Every;
            G23Rt.brands.Add(s);
            Wave(CueGemCurse, s.Pos + Vector3.up * 0.5f, 1f, false);
            log.LogInfo("[Gem-Diag] " + (frost ? "Niflheim Brand" : "Thrudheim Brand") + " L" + rank + ": " +
                        (host != null ? "am Ziel " + Utils.GetPrefabName(host.gameObject) : "am Boden (kein Gegner in " + attach.ToString("0.#", Inv) + " m)") + ", " +
                        (s.Until - Time.time).ToString("0.#", Inv) + " s, " + (frost ? "Frost je Stapel und Sekunde " : "Blitz je Ziel ") + d.GetTotalDamage().ToString("0.#", Inv) +
                        (frost ? ", bis " + s.MaxStacks + " Stapel" : ", bis " + s.Targets + " Ziele in " + s.Radius.ToString("0.#", Inv) + " m alle " + s.Every.ToString("0.#", Inv) + " s") +
                        ", " + EffectCost(e));
        }

        static void EndBrand(BrandState b, string why)
        {
            G23Rt.brands.Remove(b);
            GemDiag(b.Frost ? "Niflheim Brand" : "Thrudheim Brand", b.Rank, "Zauber ueber Trigger (" + why + ", " + b.Pulses + " Pulse" +
                    (b.Frost ? ", zuletzt " + b.Stacks + " Stapel" : "") + ")", b.Hits, b.Dealt, null);
        }

        static void BrandTick()
        {
            float now = Time.time;
            for (int i = G23Rt.brands.Count - 1; i >= 0; i--)
            {
                BrandState b = G23Rt.brands[i];
                if (b.Me == null || b.Me.IsDead() || !ReferenceEquals(b.Me, Player.m_localPlayer) || now > b.Until || !Tier23On(b.Frost ? NiflId : ThrudId))
                { EndBrand(b, "Ende"); continue; }
                // Unity zerstoert den Toten am Ende des Frames: ein zerstoerter Traeger (== null, aber kein C#-null) zaehlt als tot
                if (!ReferenceEquals(b.Host, null) && (b.Host == null || b.Host.IsDead()))
                {
                    // Traeger tot: Niflheim springt mit den Stapeln weiter, Thrudheim faellt zu Boden
                    Character next = b.Frost ? NearestFoe(b.Pos, MarkJump, b.Me) : null;
                    if (next != null)
                    {
                        Wave(CueFrostWave, next.GetCenterPoint(), 1.5f, false);
                        log.LogInfo("[Gem-Diag] Niflheim Brand L" + b.Rank + ": Weg Tod des Traegers, Sprung mit " + b.Stacks + " Stapeln auf " + Utils.GetPrefabName(next.gameObject));
                    }
                    b.Host = next;
                }
                if (b.Host == null)
                {
                    if (now < b.Seek) continue;
                    b.Seek = now + 0.2f;
                    b.Host = NearestFoe(b.Pos, b.Attach, b.Me);
                    if (b.Host == null) continue;
                    b.Next = now + b.Every;
                }
                b.Pos = b.Host.transform.position;
                if (now < b.Next) continue;
                b.Next = now + b.Every;
                b.Pulses++;
                if (b.Frost)
                {
                    b.Stacks = Mathf.Min(b.MaxStacks, b.Stacks + 1);
                    HitData.DamageTypes d = b.D.Clone();
                    d.Modify(b.Stacks);
                    Periodic23(b.Host, b.Me, d, HitData.HitType.Freezing, b.Node);
                    b.Hits++; b.Dealt += d.GetTotalDamage();
                    Wave(CueBladeFrost, b.Host.GetCenterPoint(), 0.6f, false);
                }
                else
                {
                    Vector3 from = b.Host.GetCenterPoint();
                    var cands = FoesNear(b.Pos, b.Radius, b.Me, null);
                    if (!cands.Contains(b.Host)) cands.Add(b.Host);
                    foreach (Character c in Nearest(cands, b.Pos, b.Targets))
                    {
                        Vector3 at = c.GetCenterPoint();
                        if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { ReferenceEquals(c, b.Host) ? from + Vector3.up * 6f : from, at }); } catch (Exception) { } }
                        mDeal.Invoke(null, new object[] { c, b.Me, b.D, from, b.Node, 0f, false });
                        b.Hits++; b.Dealt += b.D.GetTotalDamage();
                    }
                    Wave(CueStormBolt, from, 0.7f, false);
                }
            }
        }

        // ---------------------------------------------------------------- Rufe (aus RunOwn)

        static void ValkyrieCry(object e, Player me, object def, object mods, int rank, object gi)
        {
            if (Resting(gi, def, mods)) return;
            float r = Radius(e, P(def, "radius")), dur = Mathf.Clamp(P(def, "duration"), 1f, 20f);
            int foes = FoesNear(me.transform.position, r, me, null).Count;
            float heal = CryHeal(FxHealSent(def, rank, mods, e), FxNow(def, "per", rank, mods, e, null), foes);
            float endurance = FxNow(def, "endurance", rank, mods, e, null);
            G23Rt.cry = new HealState { Until = Time.time + CryHealTime, Next = Time.time, Share = heal, Seconds = CryHealTime, Radius = r, Me = me, Rank = rank };
            bool buffed = false;
            if (statEndurance != null && mBuff != null && cMod != null && fModForm != null && tForm != null)
            {
                object mod = cMod.Invoke(new object[] { statEndurance, endurance, false });
                fModForm.SetValue(mod, Enum.ToObject(tForm, 2)); // Form.Inc: "increased endurance" wie PoVs Steadfast Circle
                Array m = Array.CreateInstance(tMod, 1);
                m.SetValue(mod, 0);
                mBuff.Invoke(null, new object[] { me, e, r, dur, m });
                buffed = true;
            }
            OwnStatus(def, dur);
            Wave(CueCryRoar, me.GetCenterPoint(), 1f, false);
            Wave(CueHeal, me.transform.position, r, true);
            log.LogInfo("[Gem-Diag] Valkyrie's Cry L" + rank + ": Weg Zauber ueber Trigger, Heilung " + Pct(heal) + " des max. Lebens ueber " + CryHealTime.ToString("0", Inv) +
                        " s (" + foes + " Gegner im Radius " + r.ToString("0.#", Inv) + " m), Endurance +" + Pct(endurance) + (buffed ? "" : " (PoV-Stat fehlt, wirkt nicht)") +
                        " fuer " + dur.ToString("0.#", Inv) + " s, " + EffectCost(e));
        }

        static void CryHealTick()
        {
            HealState f = G23Rt.cry;
            if (f == null) return;
            if (f.Me == null || f.Me.IsDead() || Time.time > f.Until + 0.05f)
            {
                GemDiag("Valkyrie's Cry", f.Rank, "Zauber ueber Trigger (Ende, " + f.Ticks + " Heilstoesse)", f.Ticks, 0f, "geheilt " + f.Healed.ToString("0.#", Inv));
                G23Rt.cry = null;
                return;
            }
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

        static void ForefathersCry(object e, Player me, object def, object mods, int rank, object gi)
        {
            if (Resting(gi, def, mods)) return;
            float r = Radius(e, P(def, "radius"));
            int foes = FoesNear(me.transform.position, r, me, null).Count;
            float dur = CryExtend(Mathf.Clamp(P(def, "duration"), 1f, 10f), foes);
            float share = FxNow(def, "share", rank, mods, e, null), armour = FxNow(def, "armour", rank, mods, e, null);
            if (G23Rt.fore != null) ForeDiag("neu ausgeloest");
            G23Rt.fore = new ForeState { Until = Time.time + dur, Share = share, Extra = Mathf.Clamp(Mathf.RoundToInt(P(def, "extra")), 1, 6), Rank = rank, Node = e };
            bool buffed = false;
            if (statArmour != null && mReceived != null && mEncode != null && cMod != null)
            {
                Array m = Array.CreateInstance(tMod, 1);
                m.SetValue(cMod.Invoke(new object[] { statArmour, armour, false }), 0);
                mReceived.Invoke(null, new object[] { me.GetPlayerID(), defId(def), (string)mEncode.Invoke(null, new object[] { m }), dur });
                buffed = true;
            }
            OwnStatus(def, dur);
            Wave(CueCryRoar, me.GetCenterPoint(), 1f, false);
            Wave(CueCryBurst, me.transform.position, r, true);
            log.LogInfo("[Gem-Diag] Forefathers' Cry L" + rank + ": Weg Zauber ueber Trigger, " + dur.ToString("0.#", Inv) + " s (" + foes + " Gegner im Radius " +
                        r.ToString("0.#", Inv) + " m), Nahkampftreffer treffen " + G23Rt.fore.Extra + " weitere mit " + Pct(share) + ", Ruestung +" + Pct(armour) +
                        (buffed ? "" : " (PoV-Stat fehlt, wirkt nicht)") + ", " + EffectCost(e));
        }

        static void ForeDiag(string why)
        {
            ForeState f = G23Rt.fore;
            if (f == null) return;
            GemDiag("Forefathers' Cry", f.Rank, "Nahkampftreffer waehrend des Rufs (" + why + ", " + f.Blows + " Schlaege)", f.Hits, f.Dealt, null);
        }

        static void JotunnBellow(object e, Player me, object def, object mods, int rank, object gi)
        {
            if (Resting(gi, def, mods)) return;
            float r = Radius(e, P(def, "radius"));
            int staggered = 0;
            foreach (Character c in FoesNear(me.transform.position, r, me, null))
            {
                if (c.IsBoss()) continue;
                Vector3 dir = c.transform.position - me.transform.position; dir.y = 0f;
                c.Stagger(dir.sqrMagnitude > 0.0001f ? dir.normalized : me.transform.forward);
                staggered++;
            }
            G23Rt.bellow = new BellowState
            {
                Until = Time.time + BellowTime, Share = FxNow(def, "share", rank, mods, e, null),
                Left = Mathf.Clamp(Mathf.RoundToInt(P(def, "slams")), 1, 10), Rank = rank
            };
            OwnStatus(def, BellowTime);
            Wave(CueCryRoar, me.GetCenterPoint(), 1.2f, false);
            Wave(CueSlamImpact, me.transform.position, r, true);
            log.LogInfo("[Gem-Diag] Jötunn's Bellow L" + rank + ": Weg Zauber ueber Trigger, Treffer " + staggered + " (taumeln, Radius " + r.ToString("0.#", Inv) +
                        " m), Schaden 0, naechste " + G23Rt.bellow.Left + " Slams in " + BellowTime.ToString("0", Inv) + " s mit Nachbeben " + Pct(G23Rt.bellow.Share) +
                        ", " + EffectCost(e));
        }

        // PoV Aftershock.Roll (Postfix, einmal je Slam des lokalen Spielers): Nachbeben aus dem Ruf
        static void Bellow23Postfix(Attack a, object s, Vector3 at)
        {
            BellowState b = G23Rt.bellow;
            if (b == null || a == null || mAfterQueue == null) return;
            try
            {
                if (Time.time > b.Until || b.Left <= 0 || !Tier23On(JotunnId)) { G23Rt.bellow = null; return; }
                // PoV wuerfelt nicht, wenn der Slam selbst ein Nachbeben oder eine Wiederholung ist (HitTag Aftershock 2 | Repeated 256)
                if (mHitCtx != null && (Convert.ToInt32(mHitCtx.Invoke(null, null)) & 258) != 0) return;
                float delay = mTunOf != null ? Convert.ToSingle(mTunOf.Invoke(null, new object[] { "aftershock.delay" })) : 0.5f;
                float radius = a.m_attackRayWidth;
                if (mAfterGrown != null && s != null) { try { radius = Convert.ToSingle(mAfterGrown.Invoke(null, new object[] { a, s, a.m_attackRayWidth })); } catch (Exception) { } }
                mAfterQueue.Invoke(null, new object[] { a, at, Mathf.Max(0.05f, delay), Mathf.Max(1f, radius), b.Share, false, false });
                b.Left--; b.Done++;
                log.LogInfo("[Gem-Diag] Jötunn's Bellow L" + b.Rank + ": Weg Slam (" + a.m_attackAnimation + "), Nachbeben " + Pct(b.Share) + " des Slams, Radius " +
                            radius.ToString("0.#", Inv) + " m, noch " + b.Left + " Slams, Kosten wie der Slam");
                if (b.Left <= 0) G23Rt.bellow = null;
            }
            catch (Exception e) { Fail("Jötunn's Bellow", e); }
        }

        // ---------------------------------------------------------------- Draugr's Kiss, Sword-Age (aus RunOwn)

        static void DraugrKiss(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            Vector3 from = me.GetCenterPoint(), to = EvPos(ev) + Vector3.up * 0.8f, dir = to - from;
            if (dir.sqrMagnitude < 1f) dir = me.GetLookDir();
            var d = new HitData.DamageTypes();
            float amount = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            d.m_poison = amount * 0.5f; d.m_spirit = amount * 0.5f;
            Heart(ref d, mods, me, self);
            G23Rt.kisses.Add(new KissState
            {
                Pos = from, Dir = dir.normalized, Left = Mathf.Clamp(P(def, "range"), 2f, 60f), Speed = Mathf.Clamp(P(def, "speed"), 4f, 40f),
                Seconds = Mathf.Clamp(P(def, "duration"), 1f, 20f), Leech = Mathf.Clamp01(FxNow(def, "leech", rank, mods, e, null)), D = d, Node = e, Me = me, Rank = rank
            });
            Wave(CueSporeBorn, from, 0.6f, false);
            log.LogInfo("[Gem-Diag] Draugr's Kiss L" + rank + ": Geschoss unterwegs (" + G23Rt.kisses[G23Rt.kisses.Count - 1].Left.ToString("0", Inv) + " m, Tempo " +
                        G23Rt.kisses[G23Rt.kisses.Count - 1].Speed.ToString("0", Inv) + "), Gift und Geist je Sekunde " + d.GetTotalDamage().ToString("0.#", Inv) + ", " + EffectCost(e));
        }

        static void KissTick()
        {
            float now = Time.time, dt = Time.deltaTime;
            for (int i = G23Rt.kisses.Count - 1; i >= 0; i--)
            {
                KissState k = G23Rt.kisses[i];
                if (k.Me == null || k.Me.IsDead() || !ReferenceEquals(k.Me, Player.m_localPlayer)) { G23Rt.kisses.RemoveAt(i); continue; }
                if (ReferenceEquals(k.Host, null))
                {
                    float step = k.Speed * dt;
                    k.Pos += k.Dir * step; k.Left -= step;
                    if (now >= k.Puff) { k.Puff = now + 0.12f; Wave(CueBladePoison, k.Pos, 0.35f, false); }
                    Character c = TouchingFoe(k.Pos, KissTouch, k.Me);
                    if (c != null)
                    {
                        k.Host = c; k.Until = now + k.Seconds; k.Next = now;
                        Wave(CueSporeBurst, c.GetCenterPoint(), 0.8f, false);
                    }
                    else if (k.Left <= 0f)
                    {
                        G23Rt.kisses.RemoveAt(i);
                        GemDiag("Draugr's Kiss", k.Rank, "Zauber ueber Trigger (verfehlt)", 0, 0f, null);
                    }
                    continue;
                }
                if (k.Host == null || k.Host.IsDead() || now > k.Until + 0.05f)
                {
                    G23Rt.kisses.RemoveAt(i);
                    GemDiag("Draugr's Kiss", k.Rank, "Zauber ueber Trigger (Ende, " + k.Ticks + " Sekunden)", k.Ticks, k.Dealt, "geheilt " + k.Healed.ToString("0.#", Inv) +
                            " (" + Pct(k.Leech) + ")");
                    continue;
                }
                if (now < k.Next) continue;
                k.Next = now + 1f;
                k.Ticks++;
                Periodic23(k.Host, k.Me, k.D, HitData.HitType.Poisoned, k.Node);
                float dealt = k.D.GetTotalDamage(), heal = dealt * k.Leech;
                k.Dealt += dealt;
                if (heal > 0f) { k.Me.Heal(heal, true); k.Healed += heal; }
            }
        }

        static void SwordAge(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            Vector3 from = me.transform.position, dir = EvPos(ev) - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1f) dir = me.transform.forward;
            int waves = Mathf.Clamp(Mathf.RoundToInt(P(def, "waves")), 1, 12);
            float length = Mathf.Clamp(P(def, "length"), 2f, 30f), r = Radius(e, P(def, "radius"));
            var d = new HitData.DamageTypes();
            float amount = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            d.m_slash = amount * 0.5f; d.m_pierce = amount * 0.5f;
            Heart(ref d, mods, me, self);
            G23Rt.ageHits = 0; G23Rt.ageDealt = 0f;
            for (int i = 0; i < waves; i++)
            {
                HitData.DamageTypes di = d.Clone();
                di.Modify(AgeFactor(i));
                G23Rt.waves.Add(new AgeWave { At = Time.time + i * AgeGap, Radius = r, Pos = AgePoint(from, dir, length, waves, i), D = di, Node = e, Me = me, Index = i, Of = waves, Rank = rank });
            }
            log.LogInfo("[Gem-Diag] Sword-Age L" + rank + ": " + waves + " Wellen auf " + length.ToString("0.#", Inv) + " m, Radius " + r.ToString("0.#", Inv) +
                        " m, erste Welle " + d.GetTotalDamage().ToString("0.#", Inv) + " Hieb und Stich, jede weitere 15 % weniger, " + EffectCost(e));
        }

        static void AgeTick()
        {
            float now = Time.time;
            for (int i = 0; i < G23Rt.waves.Count; i++)
            {
                AgeWave w = G23Rt.waves[i];
                if (now < w.At) continue;
                G23Rt.waves.RemoveAt(i--);
                if (w.Me == null || w.Me.IsDead() || !ReferenceEquals(w.Me, Player.m_localPlayer)) continue;
                List<Character> near = FoesNear(w.Pos, w.Radius, w.Me, null);
                foreach (Character c in near) mDeal.Invoke(null, new object[] { c, w.Me, w.D, w.Pos + Vector3.up * 3f, w.Node, 0f, true });
                G23Rt.ageHits += near.Count; G23Rt.ageDealt += w.D.GetTotalDamage() * near.Count;
                Wave(CueBladePhysical, w.Pos + Vector3.up * 0.4f, w.Radius, false);
                if (w.Index == w.Of - 1) GemDiag("Sword-Age", w.Rank, "Zauber ueber Trigger (" + w.Of + " Wellen)", G23Rt.ageHits, G23Rt.ageDealt, null);
            }
        }

        // ---------------------------------------------------------------- Rime Mantle (Zonen-Aura, nur Traeger)

        // Aus dem Aura-Puls (ZonePulse): Wert und Knoten merken; ohne Puls laeuft der Wert nach 3 s aus
        static float mantleSeen = -10f;

        static void MantlePulse(object node, object def, float less)
        {
            mantleNode = node;
            mantleLess = Mathf.Clamp(less, 0f, 0.5f);
            mantleTrail = def != null ? Mathf.Clamp(P(def, "trail"), 0.5f, 10f) : 2f;
            mantleSeen = Time.time;
        }

        static void MantleTick()
        {
            Player me = Player.m_localPlayer;
            if (mantleLess > 0f && (Time.time - mantleSeen > 3f || !Tier23On(MantleId))) { mantleLess = 0f; mantleNode = null; }
            float now = Time.time;
            for (int i = G23Rt.trail.Count - 1; i >= 0; i--) if (now > G23Rt.trail[i].Until) G23Rt.trail.RemoveAt(i);
            if (me == null || me.IsDead()) return;
            if (mantleLess > 0f && !MantleStill(me.GetVelocity().magnitude) && (me.transform.position - G23Rt.trailLast).sqrMagnitude >= MantleStep * MantleStep)
            {
                G23Rt.trailLast = me.transform.position;
                G23Rt.trail.Add(new TrailSpot { Pos = me.transform.position, Until = now + mantleTrail });
                Wave(CueBladeFrost, me.transform.position + Vector3.up * 0.1f, 0.5f, false);
            }
            if (G23Rt.trail.Count == 0 || now < trailAt) return;
            trailAt = now + 0.5f;
            // kalter Boden: ein kleiner Frost-DoT je halbe Sekunde. Frostschaden bremst (Valheims Frost-Status) und baut bei PoV Kaelte auf.
            var seen = new HashSet<Character>();
            var d = new HitData.DamageTypes();
            d.m_frost = Mathf.Max(1f, me.GetMaxHealth() * 0.01f);
            foreach (TrailSpot t in G23Rt.trail)
                foreach (Character c in FoesTouching(t.Pos, 1.6f, me))
                    if (seen.Add(c)) Periodic23(c, me, d, HitData.HitType.Freezing, mantleNode);
            if (seen.Count > 0)
                log.LogInfo("[Gem-Diag] Rime Mantle: Weg kalter Boden (" + G23Rt.trail.Count + " Stellen, " + mantleTrail.ToString("0.#", Inv) + " s), Treffer " + seen.Count +
                            ", Schaden " + (d.m_frost * seen.Count).ToString("0.#", Inv) + " Frost (bremst und baut Kaelte auf), Kosten Reserve");
        }

        // ---------------------------------------------------------------- Twin Ravens (Projectile.OnHit beim Schuetzen)

        static void RavenHitPrefix(Projectile __instance, out Vector3 __state)
        {
            __state = Vector3.zero;
            if (!ravensOn || __instance == null || fProjVel == null || G23Rt.forks.Contains(__instance) || G23Rt.forked.Contains(__instance)) return;
            try
            {
                if (!ReferenceEquals(fProjOwner.GetValue(__instance) as Character, Player.m_localPlayer) || Player.m_localPlayer == null) return;
                __state = (Vector3)fProjVel.GetValue(__instance);
            }
            catch (Exception) { __state = Vector3.zero; }
        }

        static void RavenHitPostfix(Projectile __instance, Collider collider, Vector3 hitPoint, bool water, Vector3 __state)
        {
            if (!ravensOn || __instance == null || collider == null || water || __state.sqrMagnitude < 1f) return;
            try
            {
                Player me = Player.m_localPlayer;
                if (me == null || !Tier23On(RavensId)) return;
                if (fProjDidHit != null && !(bool)fProjDidHit.GetValue(__instance)) return;
                Character c = collider.GetComponentInParent<Character>();
                if (c == null || c.IsDead() || !Foe(me, c)) return;
                object node = mNodeOfCtx.Invoke(null, new object[] { Convert.ToInt32(mGemOfShot.Invoke(null, new object[] { __instance })) });
                object sd; int rank;
                if (node == null || !SupportAt(node, RavensId, out sd, out rank)) return;
                GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(Utils.GetPrefabName(__instance.gameObject)) : null;
                if (prefab == null || prefab.GetComponent<Projectile>() == null) return;
                G23Rt.forked.Add(__instance);
                if (G23Rt.forked.Count > 128) G23Rt.forked.RemoveWhere(delegate (Projectile p) { return p == null; });
                if (G23Rt.forks.Count > 128) G23Rt.forks.RemoveWhere(delegate (Projectile p) { return p == null; });
                float less = Mathf.Clamp01(SupportValue(sd, "less", rank)), share = 1f;
                bool ethereal = mMakeEthereal != null && mEtherealShare != null; // ohne bekannten Anteil nicht aetherisch (der Schaden stimmte sonst nicht)
                if (ethereal) { try { share = Mathf.Max(0.05f, Convert.ToSingle(mEtherealShare.Invoke(null, null))); } catch (Exception) { share = 1f; ethereal = false; } }
                HitData.DamageTypes d = __instance.m_damage.Clone();
                d.Modify((1f - less) / share); // MakeEthereal nimmt den Schaden mit EtherealShare mal
                float speed = __state.magnitude;
                int made = 0;
                foreach (Vector3 dir in ForkDirs(__state, ForkAngle))
                {
                    Vector3 origin = hitPoint + dir * 0.4f;
                    var h = mCastCopy.Invoke(null, new object[] { node, me, d, origin, dir, true }) as HitData;
                    if (h == null) continue;
                    var p = mShootFx.Invoke(null, new object[] { prefab, me, origin, dir, speed, h, node, c.gameObject }) as Projectile;
                    if (p == null) continue;
                    G23Rt.forks.Add(p);
                    NoItem(p); // Teile legen nie etwas auf den Boden
                    if (ethereal) { try { mMakeEthereal.Invoke(null, new object[] { p }); } catch (Exception) { } }
                    made++;
                }
                log.LogInfo("[Gem-Diag] Twin Ravens L" + rank + ": Weg erster Treffer eines Projektils (" + prefab.name + ") an " + Utils.GetPrefabName(c.gameObject) +
                            ", Treffer 0, Schaden 0, " + made + " Teile mit je " + (__instance.m_damage.GetTotalDamage() * (1f - less)).ToString("0.#", Inv) + " (" + Pct(less) +
                            " weniger), +-" + ForkAngle.ToString("0", Inv) + " Grad, Kosten 0 (Teile kosten nichts)");
            }
            catch (Exception e) { Fail("Twin Ravens", e); }
        }

        // ---------------------------------------------------------------- Seidr Chant (Trigger, lokal)

        // Haelt der lokale Spieler gerade einen Kanal? PoV hat keinen gemeinsamen Zustand: eigene Schalter je Technik, sonst ein
        // gehaltener Angriff, dessen Gem das Tag Channeling traegt.
        static bool Channelling(Player me)
        {
            if (Flag(mSpinning) || Flag(mBreathing) || Flag(mRinging) || Flag(mLinkChan)) return true;
            if (fGrowing != null) { try { if ((bool)fGrowing.GetValue(null)) return true; } catch (Exception) { } }
            Attack a = fCurAttack != null ? fCurAttack.GetValue(me) as Attack : null;
            if (a == null || !me.InAttack()) return false;
            bool held = (fAttackHold != null && (bool)fAttackHold.GetValue(me)) || (fSecondaryHold != null && (bool)fSecondaryHold.GetValue(me));
            if (!held) return false;
            try
            {
                object spell = mStaffOfAttack != null ? mStaffOfAttack.Invoke(null, new object[] { a }) : null;
                if (spell != null && fSpellTags != null) return ChannelTagged(Convert.ToInt64(fSpellTags.GetValue(spell)));
                if (mNodeOfAttack != null && fDefTags != null)
                {
                    object prov = mMadeBy23 != null ? mMadeBy23.Invoke(null, new object[] { a }) : null;
                    object node = mNodeOfAttack.Invoke(null, new object[] { a, prov, me.GetCurrentWeapon() });
                    object gi = node != null ? nodeGem(node) : null;
                    object def = gi != null ? giDef(gi) : null;
                    if (def != null) return ChannelTagged(Convert.ToInt64(fDefTags.GetValue(def)));
                }
            }
            catch (Exception) { }
            return false;
        }

        static void ChantTick()
        {
            if (!chantOn || !TriggersOn || Time.time < chantAt) return;
            chantAt = Time.time + 0.1f;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead() || !Tier23On(ChantId)) return;
            // Rapid Thrusts ist eine Kette einzelner Angriffe: 0,4 s Nachlauf, damit der Kanal zwischen den Stoessen nicht abreisst
            bool now = Channelling(me);
            if (now) chantHeld = Time.time;
            if (!now && Time.time - chantHeld > 0.4f) { chantBeat = Time.time + ChantStep; return; }
            if (Time.time < chantBeat) return;
            chantBeat = Time.time + ChantStep;
            Vector3 eye = me.GetEyePoint(), dir = me.GetLookDir(), at = eye + dir * 12f;
            Character aimed = null;
            RaycastHit rh;
            if (Physics.Raycast(eye + dir * 1.5f, dir, out rh, 30f, castMask))
            {
                at = rh.point;
                aimed = rh.collider != null ? rh.collider.GetComponentInParent<Character>() : null;
            }
            object ev = NewEvent(EvChannel, me);
            fEvPos.SetValue(ev, at);
            if (Foe(me, aimed) && !aimed.IsDead()) fEvTarget.SetValue(ev, aimed);
            fEvAction.SetValue(ev, Time.frameCount);
            log.LogInfo("[Gem-Diag] Seiðr Chant: Weg gehaltener Angriff oder Zauber (" + ChantStep.ToString("0.#", Inv) + " s gehalten), Energie an PoV (GemRuntime.Fire), Kosten - (Trigger)");
            FireEvent(ev);
        }

        static float chantBeat;

        // ---------------------------------------------------------------- Update (aus dem Plugin-Update, nach Gems22Tick)

        static void Gems23Tick()
        {
            try
            {
                EnsureRpc23(); // auch wer nie sendet, muss CullRpc/MarkRpc empfangen
                if (G23Rt.brands.Count > 0) BrandTick();
                if (G23Rt.kisses.Count > 0) KissTick();
                if (G23Rt.waves.Count > 0) AgeTick();
                CryHealTick();
                ForeState f = G23Rt.fore;
                if (f != null && Time.time > f.Until) { ForeDiag("Ende"); G23Rt.fore = null; }
                BellowState b = G23Rt.bellow;
                if (b != null && Time.time > b.Until) G23Rt.bellow = null;
                if (mantleOn) MantleTick();
                ChantTick();
                // >>> 2.3 Stufe B: Tick-Aufruf (z. B. Gems23BTick();) (nur zwischen diesen zwei Zeilen einfuegen)
                Gems23BTick(); // Herolde, Golems, Ember Wights
                // <<< 2.3 Stufe B
                // >>> 2.3 Stufe C: Tick-Aufruf (z. B. Gems23BTick();) (nur zwischen diesen zwei Zeilen einfuegen)
                Gems23CTick(); // Wiederholungen, Splitter, Magmakugeln, Fylgja Blade, Ausloeser Hraesvelg's Arrow
                // <<< 2.3 Stufe C
                // >>> 2.3 Stufe D: Tick-Aufruf (z. B. Gems23BTick();) (nur zwischen diesen zwei Zeilen einfuegen)
                Gems23DTick(); // Fallen, Neidstange, Runenstein
                // <<< 2.3 Stufe D
            }
            catch (Exception e) { Fail("Skill-Gems 2.3 Update", e); }
        }
    }
}

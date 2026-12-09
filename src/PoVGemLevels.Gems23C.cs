// PoV Gem Extensions 2.3 Stufe C (06.12.2026, Entwurf Docs\SkillGems-2.3-Entwurf.md, Tabelle "Stufe C"): acht Waffen-Techniken und
// der Support Starkad's Fury. Gebaut wie Mjoelnir/Ironfist (Gems22.cs): GemDef ueber HandSkills.Gem, Angriff ueber einen
// AltAttacks.Provider. Neu sind Techniken auf dem Platz "Angriff": der Provider liefert eine Kopie des eigenen Erstangriffs der Waffe
// (wie PoVs Barrage und Viper Fang), die Wirkung haengt am Treffer. So bleiben die Angriffe der Waffe, wie sie sind.
// - Thunder Shaft (Boegen, Angriff): der Schuss bleibt; trifft er, springt ein Blitz auf Nachbarn (Kopien ueber GemHits.DealCopy).
// - Hraesvelg's Arrow (Boegen, Alternativangriff): Schnellschuss ohne Spannen (wie PoVs Spore Arrow); am Einschlag echte aetherische
//   Pfeile im Kreis (PoVs Shoot). Boegen haben in Valheim keinen Alternativangriff auf der Taste: eigener Ausloeser im Update.
// - Gungnir's Flight (Speere, Alternativangriff): der eigene Wurf der Waffe, aber ohne den Speer zu verbrauchen und ohne Gegenstand
//   am Einschlag (wie PoVs Javelin Burst), aetherisch; am Einschlag Blitze ueber GemHits.Deal.
// - Fylgja Blade (Schwerter, Alternativangriff): gerechnete Bahn hin und zurueck (Update), Treffer ueber GemHits.Deal, Optik das
//   vernetzte Geisterschwert der Einherjar Blades.
// - Rime Edge, Surtr's Strike (Angriff): gerechnete Eissplitter bzw. Magmakugeln je Hieb, Schaden als Kopie des Treffers.
// - Hrimthurs Maul (Keulen, Angriff): wandelt vor PoVs Skalierung physisch in Frost (Prioritaet 900), letzter Hieb sprengt Frost.
// - Joekull's Fall (Zweihand-Keulen, Alternativangriff): Bodenschlag (PoV-Slam), Stufe und Radius beim Start des Angriffs.
// - Starkad's Fury (Support): Wiederholungen als Kopien im Update, Tempo ueber AltAttacks.AnimSpeedOf.
// Nachschlaege loesen nichts aus (DealCopy mit Echo-Marke, nie Damage im Damage). Je Ausloesung eine Zeile "[Gem-Diag]".
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten

        internal const string ThunderId = "senf-tech-thunder-shaft", HraesId = "senf-tech-hraesvelg", GungnirId = "senf-tech-gungnir",
                              FylgjaId = "senf-tech-fylgja", RimeEdgeId = "senf-tech-rime-edge", SurtrId = "senf-tech-surtr",
                              HrimId = "senf-tech-hrimthurs", JokullId = "senf-tech-jokull", StarkadId = "senf-starkad";
        internal static readonly string[] TechCIds = { ThunderId, HraesId, GungnirId, FylgjaId, RimeEdgeId, SurtrId, HrimId, JokullId };
        internal const int SlotAttack = 1; // PoV ActionSlot.Attack
        // PoV Subject: Griff, Waffenart, Platz (PoV nimmt fuer Techniken auf dem Angriff PrimaryAttack 187, fuer den Alternativangriff 12)
        internal const int SubOneHanded = 18, SubTwoHanded = 19, SubSwords = 24, SubKnives = 25, SubSpears = 28, SubAxes = 29, SubBows = 30, SubPrimary = 187;
        internal const long TagLightning = 1024L, TagFire = 2048L, TagPhysical = 8192L, TagAttack = 1048576L,
                            TagStrike = 134217728L, TagSlam = 268435456L;
        // Starkad's Fury: weitere Werte fuer den Text (SupportSpec kennt nur einen Extra-Wert); beide stehen in PoVs rankFree
        internal static readonly string[] StarkadMoreNames = { "interval", "speed" };
        internal static readonly float[] StarkadMoreValues = { 0.15f, 0.1f };
        internal static readonly bool[] StarkadMorePcts = { false, true };
        internal const float ShardSpeed = 30f, ShardTouch = 0.9f, ShardFan = 12f, BallDelay = 0.45f, BallGap = 0.08f, BallArc = 3f,
                             FylgjaFast = 28f, FylgjaSlow = 7f, FylgjaTouch = 1.1f, FylgjaCatch = 1.2f, FylgjaMaxAge = 6f, FylgjaFan = 14f,
                             HraesSpeed = 24f, HraesFlight = 0.55f, HraesStamina = 10f, ThunderGap = 0.1f,
                             ThunderBypassWindow = 6f; // 2.4.5: Umgehung nur bis 6 s nach dem Abschuss
        const int CueCrystalShatter = 10, CueEmberTrail = 29, CueThrow = 35, CueGemFireBurst = 37, CueRecallCatch = 57, CueBladeLaunch = 59,
                  CueBladeLaunchFire = 60, CueBladeLaunchFrost = 61, CueBladeEndFrost = 75, CueFanLaunch = 88;

        // ---------------------------------------------------------------- rein (offline getestet)

        internal static bool IsTechC(string id) { return id != null && Array.IndexOf(TechCIds, id) >= 0; }
        // Twin Ravens gabelt nur echte Projectile-Objekte: Fylgja Blade, Rime Edge und Surtr's Strike fliegen gerechnet, dort passt es nicht
        internal static bool NoForkId(string id) { return id == FylgjaId || id == RimeEdgeId || id == SurtrId; }
        static bool NoFork23(object def) { TechSpec t; return def != null && techByDef.TryGetValue(def, out t) && NoForkId(t.Id); }

        // Waffenregel je Technik: Valheims Skills.SkillType der Waffe und ihr Griff (TwoHandedWeapon, TwoHandedWeaponLeft)
        internal static bool WeaponFitsC(string id, int skill, bool twoHanded)
        {
            switch (id)
            {
                case ThunderId: case HraesId: return skill == (int)Skills.SkillType.Bows;
                case GungnirId: return skill == (int)Skills.SkillType.Spears;
                case FylgjaId: return skill == (int)Skills.SkillType.Swords;
                case RimeEdgeId: return skill == (int)Skills.SkillType.Swords || skill == (int)Skills.SkillType.Knives;
                case SurtrId:
                    return !twoHanded && (skill == (int)Skills.SkillType.Swords || skill == (int)Skills.SkillType.Axes || skill == (int)Skills.SkillType.Clubs);
                case HrimId: return skill == (int)Skills.SkillType.Clubs;
                case JokullId: return twoHanded && skill == (int)Skills.SkillType.Clubs;
            }
            return false;
        }

        // Starkad's Fury passt an Nahkampf mit Treffer. Nicht an Flaeche (PoV zaehlt solche Hiebe nicht als Nahkampftreffer, der
        // Support passte und taete nichts), nicht an Minions und Konstrukte (deren Treffer sind nicht die des Spielers).
        internal static bool FitsStarkad(long tags)
        {
            return (tags & TagMelee) != 0 && (tags & TagHit) != 0 && (tags & (TagArea | TagMinion | TagConstruct)) == 0;
        }

        // Kampfschaden eines Treffers ohne Holz- und Erzschaden (den ignorieren Kreaturen; "Anteil des Treffers" zaehlt ihn nicht mit)
        internal static float CombatTotal(HitData.DamageTypes d)
        {
            return d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
        }

        // Hrimthurs Maul: Anteil conv des physischen Schadens wird Frost
        internal static HitData.DamageTypes ToFrost(HitData.DamageTypes d, float conv)
        {
            float k = Mathf.Clamp01(conv);
            float moved = (d.m_blunt + d.m_slash + d.m_pierce) * k;
            d.m_blunt *= 1f - k; d.m_slash *= 1f - k; d.m_pierce *= 1f - k;
            d.m_frost += moved;
            return d;
        }

        // Joekull's Fall: der ganze Kampfschaden als Frost, mal dem Faktor der Stufe. Ein Treffer aus reinem Frost bleibt, wie er ist:
        // das ist die Kopie eines schon umgewandelten Treffers (Keulen haben immer stumpfen Schaden), sonst wirkte der Faktor zweimal.
        internal static HitData.DamageTypes AllToFrost(HitData.DamageTypes d, float factor)
        {
            float other = d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_lightning + d.m_poison + d.m_spirit;
            if (other <= 0f) return d;
            float total = (other + d.m_frost) * Mathf.Max(0f, factor);
            d.m_blunt = d.m_slash = d.m_pierce = d.m_fire = d.m_lightning = d.m_poison = d.m_spirit = 0f;
            d.m_frost = total;
            return d;
        }

        // Joekull's Fall: naechste Stufe, wenn der vorige Angriff derselbe Schlag war und der Druck im Zeitfenster kam; sonst Stufe 1
        internal static int JokullStage(bool chained, int prev, float since, int stages, float window)
        {
            return chained && since <= window && prev >= 1 && prev < stages ? prev + 1 : 1;
        }

        internal static float JokullRadius(float radius, int stage, float grow) { return Mathf.Max(0.5f, radius) + Mathf.Max(0f, grow) * (Mathf.Clamp(stage, 1, 5) - 1); }

        // 100 / 80 / 60 % bei fall = 20 %
        internal static float JokullFactor(int stage, float fall) { return Mathf.Max(0.1f, 1f - Mathf.Clamp01(fall) * (Mathf.Clamp(stage, 1, 5) - 1)); }

        // Letzter Hieb einer Kombo wie PoVs ChainFinisher.IsLast; Angriffe ohne Kette (Vorschlaghammer) sind ihr eigener letzter Hieb
        internal static bool LastBlow(int levels, int current) { return levels <= 1 || current >= levels - 1; }

        // count Richtungen im Kreis um die Hochachse (von Hand: Quaternion.AngleAxis ist nativ und offline nicht testbar)
        internal static Vector3[] RingDirs(int count)
        {
            int n = Mathf.Clamp(count, 1, 24);
            var dirs = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = 2f * Mathf.PI * i / n;
                dirs[i] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
            return dirs;
        }

        // Richtung i von n in einem Faecher um dir (Schritt in Grad um die Hochachse, Mitte = dir)
        internal static Vector3 FanDir(Vector3 dir, int i, int n, float stepDeg)
        {
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();
            float a = (n <= 1 ? 0f : (i - (n - 1) * 0.5f) * stepDeg) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(dir.x * c + dir.z * s, dir.y, -dir.x * s + dir.z * c);
        }

        // Surtr's Strike: Einschlagpunkt gleichverteilt in der Kreisscheibe (u, v aus [0, 1])
        internal static Vector3 BallPoint(Vector3 centre, float radius, float u, float v)
        {
            float r = Mathf.Max(0f, radius) * Mathf.Sqrt(Mathf.Clamp01(u)), a = 2f * Mathf.PI * v;
            return new Vector3(centre.x + r * Mathf.Sin(a), centre.y, centre.z + r * Mathf.Cos(a));
        }

        // Fylgja Blade: Tempo auf dem Hinweg, wird zum Ende der Reichweite langsamer
        internal static float FylgjaSpeed(float gone, float range)
        {
            float t = Mathf.Clamp01(gone / Mathf.Max(0.1f, range));
            return FylgjaFast + (FylgjaSlow - FylgjaFast) * t * t;
        }

        // Anzahl Splitter, Kugeln, Pfeile: Wert des Gems plus zusaetzliche Projektile aus Supports (PoVs GemCast.Projectiles)
        internal static int ShardCount(int count, int extra) { return Mathf.Clamp(Math.Max(1, count) + Math.Max(0, extra), 1, 12); }

        internal static float RepeatDelay(int i, float interval) { return Math.Max(1, i) * Mathf.Max(0.05f, interval); }

        // ---------------------------------------------------------------- Zustand

        sealed class ShotInfo
        {
            public string Id, Cost; public object Node; public int Rank; public bool Done;
            public float At;                                                     // 2.4.5: Zeit des Abschusses (Fenster der Umgehung)
            public readonly HashSet<Character> Leaped = new HashSet<Character>(); // 2.4.5: Thunder Shaft hoechstens ein Blitz je Schuss und Ziel
        }
        sealed class VolleyState
        {
            public Player Me; public object Node; public int Rank, Live, Hits, Count; public float Dealt, Blow, Share, Reach; public string Cost, Target;
            public HitData.DamageTypes D; public readonly HashSet<Character> Seen = new HashSet<Character>();
        }
        sealed class ShardState { public Vector3 Pos, Dir; public float Left, Puff; public VolleyState Volley; }
        sealed class BallState { public Vector3 From, At; public float Born, Due, Puff, Blast; public VolleyState Volley; }
        sealed class FlightState { public int Rank, Live, Hits, Count; public float Dealt, Each, Range; public string Cost, Anim; }
        sealed class FylgjaState
        {
            public Player Me; public object Node; public HitData.DamageTypes D; public Vector3 Pos, Dir; public float Gone, Range, Age, BackTime, Spin, Puff;
            public bool Back; public GameObject Vis; public FlightState Flight; public readonly HashSet<Character> Seen = new HashSet<Character>();
        }
        sealed class RepeatJob { public Character Target; public Player Me; public HitData.DamageTypes D; public object Node; public float At; public Vector3 Origin; }

        static class G23CRt
        {
            internal static readonly Dictionary<Projectile, ShotInfo> shots = new Dictionary<Projectile, ShotInfo>();
            internal static readonly List<ShardState> shards = new List<ShardState>();
            internal static readonly List<BallState> balls = new List<BallState>();
            internal static readonly List<FylgjaState> blades = new List<FylgjaState>();
            internal static readonly List<RepeatJob> repeats = new List<RepeatJob>();
            internal static readonly Dictionary<Character, float> thunderAt = new Dictionary<Character, float>();
            internal static ShotInfo firing, flying;
            internal static bool thunderBypassOn; // 2.4.5: Projectile.OnHit-Postfix gebunden (Startzeile)
            internal static Attack volleyAttack, jokullAttack, speedAttack, repeatAttack;
            internal static readonly HashSet<Character> repeatSeen = new HashSet<Character>();
            internal static int solidMask;
        }

        static MethodInfo mOwnPrimary, mAnimSpeedOf, mHasStatus;
        static FieldInfo fChainNow, fAttackWeapon, fAttackChar, fDrawTime, fZanim, fQueuedSecond, fSecondaryNow, fRandomSpawn;
        static bool techCOn, preOn, starkadOn, hraesOn, hraesHeld, spawning23C;
        static int jokullStage, slamHits;
        static float jokullFactor = 1f, slamDealt, speedFactor = 1f;

        // ---------------------------------------------------------------- Defs (aus MakeSupportDef) und Provider (aus InitGems22)

        static void StarkadNums(object d)
        {
            for (int i = 0; i < StarkadMoreNames.Length; i++) mDefNum.Invoke(d, new object[] { StarkadMoreNames[i], StarkadMoreValues[i], StarkadMorePcts[i] });
        }

        static bool TechWeaponC(string id, ItemDrop.ItemData it)
        {
            if (it == null || it.m_shared == null || !Tier23On(id)) return false;
            ItemDrop.ItemData.ItemType kind = it.m_shared.m_itemType;
            return WeaponFitsC(id, (int)it.m_shared.m_skillType, kind == ItemDrop.ItemData.ItemType.TwoHandedWeapon || kind == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft);
        }

        // Eigener Erstangriff der Waffe (PoV merkt sich das Original, wenn eine Technik auf dem Angriff liegt)
        static Attack PrimaryOf(ItemDrop.ItemData it)
        {
            Attack a = null;
            if (mOwnPrimary != null) { try { a = mOwnPrimary.Invoke(null, new object[] { it.m_shared }) as Attack; } catch (Exception) { a = null; } }
            return a ?? it.m_shared.m_attack;
        }

        // Angriff je Technik. own ist bei Techniken auf dem Angriff der eigene Erstangriff, sonst der eigene Alternativangriff
        // (kann leer sein). PoV multipliziert m_damageMultiplier danach mit dem Waffenschaden des Gems (AltAttacks.Get).
        static Attack TechMakeC(TechSpec t, ItemDrop.ItemData it, Attack own)
        {
            if (own == null || it == null || it.m_shared == null) return null;
            switch (t.Id)
            {
                case ThunderId: case RimeEdgeId: case SurtrId: case HrimId:
                    // Der Angriff bleibt: Kopie des eigenen Erstangriffs (wie PoVs Barrage und Viper Fang), die Kette laeuft wie immer
                    return string.IsNullOrEmpty(own.m_attackAnimation) ? null : own.Clone();
                case HraesId:
                {
                    // Schnellschuss ohne Spannen wie PoVs BowSkills.Quick (Spore Arrow): voller Schuss, feste Ausdauer
                    Attack p = PrimaryOf(it);
                    if (p == null) return null;
                    Attack a = p.Clone();
                    a.m_bowDraw = false; a.m_drawDurationMin = 0f; a.m_drawAnimationState = ""; a.m_attackAnimation = "bow_fire";
                    a.m_attackChainLevels = 0;
                    a.m_projectileVel = Mathf.Max(5f, a.m_projectileVel);
                    a.m_attackStamina = HraesStamina;
                    return a;
                }
                case GungnirId:
                {
                    // Der eigene Wurf des Speers, der Speer bleibt in der Hand (wie PoVs Javelin Burst); ohne Wurf kein Angriff
                    if (own.m_attackProjectile == null) return null;
                    Attack a = own.Clone();
                    a.m_consumeItem = false;
                    return a;
                }
                case FylgjaId:
                {
                    // Wurfbewegung ohne eigenen Treffer; die Klinge startet am Ausloesepunkt der Animation (Trigger23CPostfix)
                    Attack a = null;
                    if (mHandPlain != null) { try { a = mHandPlain.Invoke(null, new object[] { own }) as Attack; } catch (Exception) { a = null; } }
                    if (a == null) { a = own.Clone(); a.m_attackProjectile = null; a.m_consumeItem = false; }
                    a.m_attackAnimation = "throw_bomb"; a.m_attackChainLevels = 0; a.m_attackRandomAnimations = 0;
                    a.m_attackType = Attack.AttackType.None;
                    a.m_damageMultiplier = 1f; // danach = Waffenschaden des Gems: der Anteil fuer die Klinge
                    if (a.m_attackStamina <= 0f) { Attack p = PrimaryOf(it); a.m_attackStamina = p != null ? p.m_attackStamina * 1.5f : 12f; }
                    return a;
                }
                case JokullId:
                {
                    // Bodenschlag wie PoVs Slams.GroundSlam: fuer PoV ein Slam (Attack-Art Area, Animation swing_sledge)
                    Attack p = PrimaryOf(it);
                    if (p == null || string.IsNullOrEmpty(p.m_attackAnimation)) return null;
                    Attack a = p.Clone();
                    bool area = a.m_attackType == Attack.AttackType.Area;
                    a.m_attackAnimation = "swing_sledge"; a.m_attackChainLevels = 0; a.m_attackRandomAnimations = 0;
                    a.m_attackType = Attack.AttackType.Area;
                    if (!area) { a.m_attackRange = Mathf.Max(1.5f, a.m_attackRange * 0.75f); a.m_attackHeight = 0f; a.m_hitTerrain = true; }
                    a.m_attackRayWidth = JokullRadius(3f, 1, 1f); // der Radius der Stufe kommt beim Start (Start23CPostfix)
                    return a;
                }
            }
            return null;
        }

        // ---------------------------------------------------------------- Einbau (aus InitEffects, nach InitGems22 und InitGems23)

        static void InitGems23C(Harmony harmony, List<string> failed)
        {
            int before = failed.Count, techs = 0;
            foreach (string id in TechCIds) if (techDefById.ContainsKey(id)) techs++;
            techCOn = techs > 0;
            starkadOn = supportById.ContainsKey(StarkadId);
            hraesOn = techDefById.ContainsKey(HraesId);
            preOn = techDefById.ContainsKey(HrimId) || techDefById.ContainsKey(JokullId);
            if (!techCOn && !starkadOn) { log.LogInfo("Skill-Gems 2.3 Stufe C: keine Gems im Katalog."); return; }
            Type tAlt = AccessTools.TypeByName("PassiveTree.AltAttacks");
            Type tNet = AccessTools.TypeByName("PassiveTree.DamageNet");
            if (tAlt != null)
            {
                mOwnPrimary = AccessTools.Method(tAlt, "OwnPrimary", new[] { typeof(ItemDrop.ItemData.SharedData) });
                mAnimSpeedOf = AccessTools.Method(tAlt, "AnimSpeedOf", new[] { typeof(Attack) });
            }
            if (mOwnPrimary != null && mOwnPrimary.ReturnType != typeof(Attack)) mOwnPrimary = null;
            if (mAnimSpeedOf != null && (!mAnimSpeedOf.IsStatic || mAnimSpeedOf.ReturnType != typeof(float))) mAnimSpeedOf = null;
            if (tNet != null) mHasStatus = AccessTools.Method(tNet, "Has", new[] { typeof(Character), typeof(int) });
            if (mHasStatus != null && (!mHasStatus.IsStatic || mHasStatus.ReturnType != typeof(bool))) mHasStatus = null;
            fChainNow = PovField(typeof(Attack), "m_currentAttackCainLevel");
            if (fChainNow != null && fChainNow.FieldType != typeof(int)) fChainNow = null;
            fAttackWeapon = PovField(typeof(Attack), "m_weapon");
            fAttackChar = PovField(typeof(Attack), "m_character");
            fDrawTime = PovField(typeof(Humanoid), "m_attackDrawTime");
            if (fDrawTime != null && fDrawTime.FieldType != typeof(float)) fDrawTime = null;
            fZanim = PovField(typeof(Character), "m_zanim");
            fQueuedSecond = PovField(typeof(Player), "m_queuedSecondAttackTimer");
            if (fQueuedSecond != null && fQueuedSecond.FieldType != typeof(float)) fQueuedSecond = null;
            fSecondaryNow = PovField(typeof(Character), "m_secondaryAttack");
            if (fSecondaryNow != null && fSecondaryNow.FieldType != typeof(bool)) fSecondaryNow = null;
            fRandomSpawn = PovField(typeof(Projectile), "m_randomSpawnOnHit");
            G23CRt.solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

            if (techCOn)
            {
                // Welche Waffe: PoV fragt sonst nur die Waffenart aus den Chips (Keule), nicht den Griff (Zweihand, Einhand)
                Type tGemDef = AccessTools.TypeByName("PassiveTree.Gems.GemDef");
                FieldInfo fApplies = tGemDef != null ? PovField(tGemDef, "TechApplies") : null;
                if (fApplies != null && fApplies.FieldType == typeof(Func<Player, ItemDrop.ItemData, bool>))
                    foreach (string id in TechCIds)
                    {
                        object def;
                        if (!techDefById.TryGetValue(id, out def)) continue;
                        string tid = id;
                        fApplies.SetValue(def, (Func<Player, ItemDrop.ItemData, bool>)delegate (Player p, ItemDrop.ItemData it) { return TechWeaponC(tid, it); });
                    }
                if (fCurAttack == null || mAltMadeBy == null || fProvId == null || fAttackChar == null)
                    failed.Add("Humanoid.m_currentAttack/Attack.m_character/AltAttacks.MadeBy fehlt (Techniken der Stufe C ohne Sonderwirkung)");
                if (mDealCopy == null) failed.Add("PoV GemHits.DealCopy fehlt (Thunder Shaft, Rime Edge, Surtr's Strike, Hrimthurs Maul ohne Nachschlaege)");
                if (mDeal == null || mNodeOfAttack == null) failed.Add("PoV GemHits.Deal/GemTechniques.NodeOfAttack fehlt (Gungnir's Flight ohne Blitz, Fylgja Blade ohne Treffer)");
                if (hraesOn && (mShootFx == null || (mCastBuild == null && mCastCopy == null))) failed.Add("PoV GemRuntime.Shoot/GemCast.Build fehlt (Hraesvelg's Arrow ohne Pfeilkreis)");
                if (hraesOn && fSecondaryHold == null) failed.Add("Character.m_secondaryAttackHold fehlt (Hraesvelg's Arrow ohne Ausloeser)");
                if (mOwnPrimary == null) failed.Add("PoV AltAttacks.OwnPrimary fehlt (Hraesvelg's Arrow und Joekull's Fall nehmen den Angriff, der gerade auf der Waffe liegt)");
                if (techDefById.ContainsKey(HrimId) && fChainNow == null) failed.Add("Attack.m_currentAttackCainLevel fehlt (Hrimthurs Maul: jeder Hieb zaehlt als letzter)");
            }
            if (starkadOn && mDealCopy == null) failed.Add("PoV GemHits.DealCopy fehlt (Starkad's Fury ohne Wiederholungen)");

            MethodInfo mDamage = AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) });
            if (mDamage == null) failed.Add("Character.Damage fehlt (Stufe C ohne Treffer-Wirkung)");
            else
            {
                // PoV skaliert mit Prioritaet 400 und tauscht den Treffer gegen eine Kopie; seine fruehen Patches laufen mit 600 bis 800.
                // 900 sieht das Original vor allem anderen (Umwandlung in Frost: PoV rechnet danach Durchdringung, Frost-Boni und Kaelte
                // fuer einen Frost-Treffer), 300 den fertigen Treffer ("Anteil des Treffers")
                if (preOn)
                {
                    var early = Hm("Pre23CPrefix");
                    early.priority = 900;
                    Try(failed, "Character.Damage (2.3 C, vor PoV)", delegate { harmony.Patch(mDamage, early); });
                }
                var late = Hm("Hit23CPrefix");
                late.priority = 300;
                Try(failed, "Character.Damage (2.3 C)", delegate { harmony.Patch(mDamage, late); });
            }
            if (techCOn)
            {
                MethodInfo mStart = AccessTools.Method(typeof(Attack), "Start");
                MethodInfo mTrigger = AccessTools.Method(typeof(Attack), "OnAttackTrigger");
                MethodInfo mFire = AccessTools.Method(typeof(Attack), "FireProjectileBurst");
                MethodInfo mSetup = AccessTools.Method(typeof(Projectile), "Setup");
                MethodInfo mOnHit = AccessTools.Method(typeof(Projectile), "OnHit", new[] { typeof(Collider), typeof(Vector3), typeof(bool), typeof(Vector3) });
                if (mStart == null) failed.Add("Attack.Start fehlt (Joekull's Fall ohne Stufen)");
                else Try(failed, "Attack.Start (Joekull's Fall)", delegate { harmony.Patch(mStart, null, Hm("Start23CPostfix")); });
                if (mTrigger == null) failed.Add("Attack.OnAttackTrigger fehlt (Fylgja Blade wirft nichts)");
                else Try(failed, "Attack.OnAttackTrigger (Fylgja Blade, Joekull's Fall)", delegate { harmony.Patch(mTrigger, null, Hm("Trigger23CPostfix")); });
                if (mFire == null || mSetup == null || mOnHit == null)
                    failed.Add("Attack.FireProjectileBurst/Projectile.Setup/OnHit fehlt (Thunder Shaft, Hraesvelg's Arrow, Gungnir's Flight ohne Wirkung)");
                else
                {
                    Try(failed, "Attack.FireProjectileBurst (2.3 C)", delegate { harmony.Patch(mFire, prefix: Hm("Fire23CPrefix"), finalizer: Hm("Fire23CFinalizer")); });
                    Try(failed, "Projectile.Setup (2.3 C)", delegate { harmony.Patch(mSetup, null, Hm("Setup23CPostfix")); });
                    var first = Hm("Shot23CHitPrefix");
                    first.priority = Priority.First; // das Geschoss ist bekannt, bevor irgendein Patch daraus trifft
                    Try(failed, "Projectile.OnHit (2.3 C)", delegate { harmony.Patch(mOnHit, prefix: first, postfix: Hm("Shot23CHitPostfix"), finalizer: Hm("Shot23CHitFinalizer")); G23CRt.thunderBypassOn = true; });
                }
            }
            if (starkadOn)
            {
                // Passregel: SupportsPostfix kennt die Art nicht (Fits23 sagt nein); dieser Postfix laeuft danach (Prioritaet Last)
                if (mSupportsFn == null) failed.Add("GemBoard.Supports fehlt (Starkad's Fury passt an nichts)");
                else
                {
                    var last = Hm("Starkad23CSupportsPostfix");
                    last.priority = Priority.Last;
                    Try(failed, "GemBoard.Supports (Starkad's Fury)", delegate { harmony.Patch(mSupportsFn, null, last); });
                }
                if (mAnimSpeedOf == null || fAttackChar == null) failed.Add("PoV AltAttacks.AnimSpeedOf fehlt (Starkad's Fury ohne Angriffstempo)");
                else Try(failed, "AltAttacks.AnimSpeedOf (Starkad's Fury)", delegate { harmony.Patch(mAnimSpeedOf, null, Hm("Speed23CPostfix")); });
            }
            log.LogInfo("Skill-Gems 2.3 Stufe C: Techniken " + techs + "/" + TechCIds.Length + ", Starkad's Fury " + (starkadOn ? "an" : "AUS") +
                        (mHasStatus == null ? ", gefroren ueber Valheims Status" : "") + (failed.Count > before ? " (teilweise)" : ""));
        }

        // ---------------------------------------------------------------- Hilfen

        static bool Mine(Attack a, Player me)
        {
            return a != null && me != null && fAttackChar != null && ReferenceEquals(fAttackChar.GetValue(a) as Humanoid, me);
        }

        static object NodeOfTech(Attack a, object prov, ItemDrop.ItemData w)
        {
            if (mNodeOfAttack == null || a == null) return null;
            try { return mNodeOfAttack.Invoke(null, new object[] { a, prov, w }); }
            catch (Exception) { return null; }
        }

        static int RankOfNode(object node)
        {
            object gi = node != null ? nodeGem(node) : null;
            return gi != null ? EffRank(gi) : 1;
        }

        // Kopie sofort (nur aus dem Update, nie aus Character.Damage): Schaden wie gegeben, Echo-Marke
        static void CopyNow(Character c, Player me, HitData.DamageTypes d, Vector3 origin, object node, int cue)
        {
            if (c == null || c.IsDead() || me == null || mDealCopy == null) return;
            inCopy23 = true;
            try { mDealCopy.Invoke(null, new object[] { c, me, d, origin, node != null ? fNodeMods.GetValue(node) : null, node }); }
            finally { inCopy23 = false; }
            if (cue >= 0) Wave(cue, c.GetCenterPoint(), 0.6f, false);
        }

        // PoVs "gefroren" (Subject VsFrozen): Valheims Frost-Status, bei fremden Besitzern aus dem ZDO (DamageNet.Has)
        static bool IsFrozen(Character c)
        {
            if (c == null) return false;
            try
            {
                if (mHasStatus != null) return (bool)mHasStatus.Invoke(null, new object[] { c, SEMan.s_statusEffectFrost });
                SEMan se = c.GetSEMan();
                return se != null && se.HaveStatusEffect(SEMan.s_statusEffectFrost);
            }
            catch (Exception) { return false; }
        }

        // ---------------------------------------------------------------- Angreifer: Character.Damage

        // Prioritaet 900, vor allen Patches von PoV: Hrimthurs Maul und Joekull's Fall aendern die Schadensart des Hiebs
        static void Pre23CPrefix(Character __instance, HitData hit)
        {
            if (!preOn || inCopy23 || __instance == null || hit == null || __instance is Player || fCurAttack == null) return;
            Player me = Player.m_localPlayer;
            if (me == null) return;
            try
            {
                if (hit.m_attacker != me.GetZDOID() || hit.m_ranged || GemHit(hit)) return;
                Attack a = fCurAttack.GetValue(me) as Attack;
                object prov;
                TechSpec t = TechOfAttack(a, out prov);
                if (t == null || !Tier23On(t.Id)) return;
                if (t.Id == HrimId)
                {
                    object def;
                    if (!techDefById.TryGetValue(HrimId, out def)) return;
                    object node = NodeOfTech(a, prov, me.GetCurrentWeapon());
                    hit.m_damage = ToFrost(hit.m_damage, FxNow(def, "conv", RankOfNode(node), null, node, null));
                }
                else if (t.Id == JokullId) hit.m_damage = AllToFrost(hit.m_damage, ReferenceEquals(a, G23CRt.jokullAttack) ? jokullFactor : 1f);
            }
            catch (Exception e) { Fail("Umwandlung 2.3 C", e); }
        }

        // Prioritaet 300, nach PoVs Skalierung: Nachschlaege als Anteil des fertigen Treffers
        static void Hit23CPrefix(Character __instance, HitData hit)
        {
            if (inCopy23 || __instance == null || hit == null || __instance is Player || (!techCOn && !starkadOn)) return;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead()) return;
            try
            {
                if (hit.m_attacker != me.GetZDOID() || GemHit(hit) || !BaseAI.IsEnemy(me, __instance)) return;
                ShotInfo fly = G23CRt.flying;
                if (fly != null)
                {
                    if (fly.Id == ThunderId && hit.m_ranged) ThunderLeap(me, __instance, CombatTotal(hit.m_damage), fly, false);
                    return;
                }
                if (hit.m_ranged) return;
                Attack a = fCurAttack != null ? fCurAttack.GetValue(me) as Attack : null;
                object prov;
                TechSpec t = TechOfAttack(a, out prov);
                ItemDrop.ItemData w = me.GetCurrentWeapon();
                object techNode = t != null ? NodeOfTech(a, prov, w) : null;
                object hitNode = NodeOfHit(hit);
                object node = techNode ?? hitNode;
                if (t != null && Tier23On(t.Id))
                {
                    if (t.Id == RimeEdgeId) RimeShards(me, __instance, hit, a, node, w);
                    else if (t.Id == SurtrId) SurtrBalls(me, __instance, hit, a, node, w);
                    else if (t.Id == HrimId) HrimBlow(me, __instance, hit, a, node, w);
                    else if (t.Id == JokullId) { slamHits++; slamDealt += CombatTotal(hit.m_damage); }
                }
                // 2.3.1: Support am Knoten der Technik ODER am Knoten des Treffers suchen (Sammellauf 06.12.2026: an Bjoern's Ironfist
                // kam keine Wiederholung, Splintering Blow fand denselben Schlag ueber den Knoten des Treffers)
                if (starkadOn && Tier23On(StarkadId)) StarkadHit(me, __instance, hit, techNode, hitNode);
            }
            catch (Exception e) { Fail("Treffer 2.3 C", e); }
        }

        // ---------------------------------------------------------------- Thunder Shaft

        // 2.4.5: shot = Schaden des Schusses (alter Weg: fertiger Treffer nach PoVs Skalierung; Umgehung: Schaden des Geschosses vor
        // PoVs Skalierung). bypass nur fuer die Diag-Zeile. Beide Wege teilen ShotInfo.Leaped: hoechstens ein Blitz je Schuss und Ziel,
        // also kein doppelter Blitz, falls PoV spaeter wieder Character.Damage im OnHit liefert (dann kommt der alte Weg zuerst).
        static void ThunderLeap(Player me, Character target, float shot, ShotInfo fly, bool bypass)
        {
            object def;
            if (!techDefById.TryGetValue(ThunderId, out def) || mDealCopy == null || target == null || fly == null) return;
            if (fly.Leaped.Contains(target)) return; // 2.4.5: dieser Schuss hat dieses Ziel schon
            float lastAt;
            if (G23CRt.thunderAt.TryGetValue(target, out lastAt) && Time.time - lastAt < ThunderGap) return; // ein Blitz je Pfeil und Ziel
            if (G23CRt.thunderAt.Count > 64) G23CRt.thunderAt.Clear();
            G23CRt.thunderAt[target] = Time.time;
            fly.Leaped.Add(target);
            int targets = Mathf.Clamp(Mathf.RoundToInt(P(def, "targets")), 1, 12);
            // Ohne Radius(...): Thunder Shaft traegt kein Tag Area, PoV 7.2 liesse den Umkreis ohnehin, wie er ist
            float r = Mathf.Clamp(P(def, "radius"), 1f, 30f), share = FxNow(def, "share", fly.Rank, null, fly.Node, null);
            var d = new HitData.DamageTypes();
            d.m_lightning = shot * share;
            Vector3 from = target.GetCenterPoint(), foot = target.transform.position;
            List<Character> to = Nearest(FoesNear(foot, r, me, target), foot, targets);
            int hid = foesHidden;
            foreach (Character c in to)
            {
                Character next = c;
                if (mBoltShow != null) gems22Pending.Add(delegate { if (next != null) { try { mBoltShow.Invoke(null, new object[] { from, next.GetCenterPoint() }); } catch (Exception) { } } });
                CopyLater(next, me, d, from, fly.Node, -1);
            }
            GemDiag("Thunder Shaft", fly.Rank, "Bogenschuss trifft " + Utils.GetPrefabName(target.gameObject) + (bypass ? " (Umgehung)" : ""), to.Count, d.m_lightning * to.Count,
                    fly.Cost + ", Schuss " + shot.ToString("0.#", Inv) + ", Blitz je Ziel " + d.m_lightning.ToString("0.#", Inv) + " (" + Pct(share) + "), bis zu " + targets +
                    " Ziele, Umkreis " + r.ToString("0.#", Inv) + " m" + HiddenNote(hid));
        }

        // 2.4.5 (PoV 7.5.x, Entscheidung des Nutzers 09.12.2026 "Jetzt blind reparieren"): Unter PoV 7.5.0 kam fuer den Thunder-Shaft-Pfeil
        // kein Character.Damage mehr, waehrend G23CRt.flying gesetzt war (Autopilot 09.12.2026 12:21: 27 Schuesse, Troll verlor Leben,
        // keine Zeile). Umgehung im Projectile.OnHit-Postfix: der Pfeil selbst (nicht G23CRt.flying, das ein anderes OnHit dazwischen
        // geleert haben kann) wird in G23CRt.shots nachgeschlagen. Nur Pfeile des Thunder-Shaft-Angriffs (Fire23CPrefix), nur der
        // Collider eines lebenden Gegners (kein Spieler, BaseAI.IsEnemy), kein Wasser, hoechstens ein Blitz je Schuss und Ziel
        // (ShotInfo.Leaped, gemeinsam mit dem alten Weg), nur bis ThunderBypassWindow nach dem Abschuss. Hraesvelg, Gungnir und
        // gewoehnliche Boegen sind nie in G23CRt.shots mit ThunderId und loesen nie aus.
        internal static bool ThunderBypassOk(string id, bool enemy, bool water, bool alreadyLeaped, float age)
        {
            return id == ThunderId && enemy && !water && !alreadyLeaped && age >= 0f && age <= ThunderBypassWindow;
        }

        static void ThunderBypass(Projectile p, Collider collider, bool water)
        {
            if (p == null || collider == null || G23CRt.shots.Count == 0) return;
            ShotInfo t;
            if (!G23CRt.shots.TryGetValue(p, out t) || t == null || t.Id != ThunderId) return;
            try
            {
                Player me = Player.m_localPlayer;
                if (me == null || me.IsDead() || !Tier23On(ThunderId)) return;
                Character c = collider.GetComponentInParent<Character>();
                bool enemy = c != null && !(c is Player) && !c.IsDead() && BaseAI.IsEnemy(me, c);
                if (!ThunderBypassOk(t.Id, enemy, water, enemy && t.Leaped.Contains(c), Time.time - t.At)) return;
                ThunderLeap(me, c, CombatTotal(p.m_damage), t, true);
            }
            catch (Exception e) { Fail("Thunder Shaft (Umgehung)", e); }
        }

        internal static string ThunderBypassInfo()
        {
            return G23CRt.thunderBypassOn
                ? "Thunder Shaft 2.4.5: Umgehung fuer PoV 7.5 an (Projectile.OnHit-Postfix)"
                : "Thunder Shaft 2.4.5: Umgehung aus (Projectile.OnHit nicht gepatcht)";
        }

        // ---------------------------------------------------------------- Geschosse der Techniken: Abschuss, Einschlag

        // Nur Geschosse, die der Angriff der Technik selbst abfeuert, gehoeren ihr (nicht Gabelungen oder Kopien spaeter im Flug)
        static void Fire23CPrefix(Attack __instance)
        {
            G23CRt.firing = null;
            if (!techCOn || __instance == null) return;
            try
            {
                Player me = Player.m_localPlayer;
                if (!Mine(__instance, me)) return;
                object prov;
                TechSpec t = TechOfAttack(__instance, out prov);
                if (t == null || (t.Id != ThunderId && t.Id != HraesId && t.Id != GungnirId) || !Tier23On(t.Id)) return;
                ItemDrop.ItemData w = me.GetCurrentWeapon();
                object node = NodeOfTech(__instance, prov, w);
                G23CRt.firing = new ShotInfo { Id = t.Id, Node = node, Rank = RankOfNode(node), Cost = AttackCost(__instance, w), At = Time.time };
            }
            catch (Exception e) { Fail("Schuss 2.3 C", e); }
        }

        static void Fire23CFinalizer() { G23CRt.firing = null; }

        static void Setup23CPostfix(Projectile __instance, Character owner)
        {
            ShotInfo s = G23CRt.firing;
            if (s == null || spawning23C || __instance == null || !ReferenceEquals(owner, Player.m_localPlayer)) return;
            try
            {
                if (G23CRt.shots.Count > 96)
                {
                    var gone = new List<Projectile>();
                    foreach (Projectile p in G23CRt.shots.Keys) if (p == null) gone.Add(p);
                    foreach (Projectile p in gone) G23CRt.shots.Remove(p);
                    if (G23CRt.shots.Count > 96) G23CRt.shots.Clear();
                }
                G23CRt.shots[__instance] = s;
                if (s.Id != GungnirId) return;
                // Aetherische Kopie des Speers: nie ein Gegenstand am Einschlag, voller Schaden (EtherealShot nimmt PoVs Kuerzung zurueck)
                NoItem(__instance);
                EtherealShot(__instance);
            }
            catch (Exception e) { Fail("Geschoss 2.3 C", e); }
        }

        // Wie PoVs ThrownWeapons.DropNoItem: der Wurf legt nichts auf den Boden
        static void NoItem(Projectile p)
        {
            p.m_spawnItem = null;
            p.m_respawnItemOnHit = false;
            if (p.m_spawnOnHit != null && p.m_spawnOnHit.GetComponent<ItemDrop>() != null) p.m_spawnOnHit = null;
            var list = fRandomSpawn != null ? fRandomSpawn.GetValue(p) as List<GameObject> : null;
            if (list != null && list.Exists(delegate (GameObject g) { return g != null && g.GetComponent<ItemDrop>() != null; }))
                fRandomSpawn.SetValue(p, list.FindAll(delegate (GameObject g) { return g == null || g.GetComponent<ItemDrop>() == null; }));
        }

        static void Shot23CHitPrefix(Projectile __instance)
        {
            G23CRt.flying = null;
            ShotInfo s;
            if (G23CRt.shots.Count > 0 && __instance != null && G23CRt.shots.TryGetValue(__instance, out s)) G23CRt.flying = s;
        }

        static void Shot23CHitFinalizer() { G23CRt.flying = null; }

        static void Shot23CHitPostfix(Projectile __instance, Collider collider, Vector3 hitPoint, bool water)
        {
            ShotInfo s = G23CRt.flying;
            G23CRt.flying = null;
            ThunderBypass(__instance, collider, water); // 2.4.5: vor allem anderen, unabhaengig von G23CRt.flying und m_didHit
            if (s == null || __instance == null) return;
            try
            {
                if (fProjDidHit != null && !(bool)fProjDidHit.GetValue(__instance)) return; // uebergangener Collider: das Geschoss fliegt weiter
                G23CRt.shots.Remove(__instance);
                Player me = Player.m_localPlayer;
                if (me == null || !Tier23On(s.Id) || G23Rt.forks.Contains(__instance)) return;
                // Ein Einschlag je Angriff: schiessen Supports weitere Geschosse mit, zaehlt das erste, das ankommt
                if (s.Id != ThunderId) { if (s.Done) return; s.Done = true; }
                Character struck = collider != null ? collider.GetComponentInParent<Character>() : null;
                if (s.Id == HraesId) HraesvelgBurst(me, s, __instance, hitPoint, struck, water);
                else if (s.Id == GungnirId) GungnirImpact(me, s, __instance, hitPoint, water);
            }
            catch (Exception e) { Fail("Einschlag 2.3 C", e); }
        }

        // Hraesvelg's Arrow: echte aetherische Pfeile im Kreis (PoVs Shoot wie Phantom Bows, Schaden mit Baum-Werten ueber GemCast.Build)
        static void HraesvelgBurst(Player me, ShotInfo s, Projectile shot, Vector3 at, Character struck, bool water)
        {
            object def;
            if (!techDefById.TryGetValue(HraesId, out def) || s.Node == null) return;
            if (mShootFx == null || (mCastBuild == null && mCastCopy == null)) { WarnOnce("hraes-shoot", "Hraesvelg's Arrow: PoVs Shoot fehlt, kein Pfeilkreis."); return; }
            GameObject prefab = ghostsOk && arrowPrefab != null ? arrowPrefab
                              : ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(Utils.GetPrefabName(shot.gameObject)) : null;
            if (prefab == null || prefab.GetComponent<Projectile>() == null) { WarnOnce("hraes-prefab", "Hraesvelg's Arrow: kein Pfeil-Prefab, kein Pfeilkreis."); return; }
            int n = ShardCount(Mathf.RoundToInt(P(def, "count")), ExtraProjectiles(s.Node));
            // Reichweite des Kreises waechst mit Flaeche (Tag Area: PoVs GemCast.Radius)
            float share = FxNow(def, "share", s.Rank, null, s.Node, null), reach = Mathf.Clamp(Radius(s.Node, HraesSpeed * HraesFlight), 4f, 40f);
            HitData.DamageTypes d = shot.m_damage.Clone();
            d.m_chop = d.m_pickaxe = 0f;
            d.Modify(share);
            // Hoehe: Koerpermitte des getroffenen Gegners, sonst knapp ueber dem Boden (waagrechte Pfeile sollen Koerper treffen)
            Vector3 origin = struck != null ? new Vector3(at.x, struck.GetCenterPoint().y, at.z) : at + Vector3.up * 0.6f;
            int made = 0;
            spawning23C = true;
            try
            {
                foreach (Vector3 dir in RingDirs(n))
                {
                    var h = ShotHit(s.Node, me, d, origin, dir);
                    if (h == null) continue;
                    var p = Shoot(prefab, me, origin, dir, HraesSpeed, h, s.Node, struck != null ? struck.gameObject : null);
                    if (p == null) continue;
                    EtherealShot(p);
                    NoItem(p); // auch beim Rueckfall auf das echte Pfeil-Prefab: nichts auf den Boden
                    p.m_ttl = Mathf.Min(p.m_ttl, reach / HraesSpeed); // ein Kreis um den Einschlag, kein Pfeilregen bis zum Horizont
                    G23Rt.forks.Add(p); // Twin Ravens gabelt die Teile nicht
                    made++;
                }
            }
            finally { spawning23C = false; }
            if (G23Rt.forks.Count > 128) G23Rt.forks.RemoveWhere(delegate (Projectile x) { return x == null; });
            Wave(CueFanLaunch, origin, 1f, false);
            GemDiag("Hraesvelg's Arrow", s.Rank, "Alternativangriff Bogen, Pfeil schlaegt ein" + (struck != null ? " (" + Utils.GetPrefabName(struck.gameObject) + ")" : water ? " (Wasser)" : " (Boden)"),
                    0, 0f, s.Cost + ", " + made + " aetherische Pfeile im Kreis mit je " + CombatTotal(d).ToString("0.#", Inv) + " (" + Pct(share) +
                    " des Schusses, vor PoVs Skalierung), Reichweite " + reach.ToString("0.#", Inv) + " m, Pfeile kosten nichts");
        }

        // Gungnir's Flight: Blitze am Einschlag, im naechsten Update (nicht im Treffer des Geschosses)
        static void GungnirImpact(Player me, ShotInfo s, Projectile shot, Vector3 at, bool water)
        {
            object def;
            if (!techDefById.TryGetValue(GungnirId, out def) || s.Node == null || mDeal == null) return;
            int targets = Mathf.Clamp(Mathf.RoundToInt(P(def, "targets")), 1, 12), rank = s.Rank;
            float r = Radius(s.Node, P(def, "radius")), share = FxNow(def, "share", s.Rank, null, s.Node, null), thrown = CombatTotal(shot.m_damage);
            var d = new HitData.DamageTypes();
            d.m_lightning = thrown * share;
            object node = s.Node;
            string cost = s.Cost, where = water ? "Wasser" : "Einschlag";
            gems22Pending.Add(delegate
            {
                List<Character> to = Nearest(FoesNear(at, r, me, null), at, targets);
                foreach (Character c in to)
                {
                    Vector3 mid = c.GetCenterPoint();
                    if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { at + new Vector3(0.4f, 14f, 0.3f), mid }); } catch (Exception) { } }
                    mDeal.Invoke(null, new object[] { c, me, d, at, node, 0f, true });
                }
                Wave(CueStormBolt, at, 1f, false);
                GemDiag("Gungnir's Flight", rank, "Alternativangriff Speer, " + where, to.Count, d.m_lightning * to.Count,
                        cost + ", Wurf " + thrown.ToString("0.#", Inv) + ", Blitz je Ziel " + d.m_lightning.ToString("0.#", Inv) + " (" + Pct(share) +
                        ", vor PoVs Skalierung), bis zu " + targets + " Ziele, Radius " + r.ToString("0.#", Inv) + " m, Speer bleibt in der Hand");
            });
        }

        // ---------------------------------------------------------------- Rime Edge, Surtr's Strike (eine Salve je Hieb)

        static VolleyState NewVolley(Player me, Character target, HitData hit, Attack a, object node, ItemDrop.ItemData w, object def)
        {
            var v = new VolleyState { Me = me, Node = node, Rank = RankOfNode(node), Cost = AttackCost(a, w), Target = Utils.GetPrefabName(target.gameObject) };
            v.Count = ShardCount(Mathf.RoundToInt(P(def, "count")), node != null ? ExtraProjectiles(node) : 0);
            v.Share = FxNow(def, "share", v.Rank, null, node, null);
            v.Blow = CombatTotal(hit.m_damage);
            v.Live = v.Count;
            return v;
        }

        // Flughoehe der Splitter: Brusthoehe des Spielers, aber innerhalb des Ziels. Aus der Koerpermitte eines Trolls floegen sie sonst
        // ueber alle normalen Gegner dahinter hinweg.
        internal static float ShardHeight(float meMid, float foot, float mid) { return Mathf.Clamp(meMid, Mathf.Min(foot + 0.3f, mid), mid); }

        static void RimeShards(Player me, Character target, HitData hit, Attack a, object node, ItemDrop.ItemData w)
        {
            if (ReferenceEquals(a, G23CRt.volleyAttack)) return; // der Hieb hat seine Splitter schon (trifft er mehrere, zaehlt der erste)
            object def;
            if (!techDefById.TryGetValue(RimeEdgeId, out def) || mDealCopy == null) return;
            G23CRt.volleyAttack = a;
            VolleyState v = NewVolley(me, target, hit, a, node, w, def);
            v.Reach = Mathf.Clamp(P(def, "range"), 2f, 40f);
            v.D.m_frost = v.Blow * v.Share;
            v.Seen.Add(target); // die Splitter fliegen vom getroffenen Gegner weiter
            Vector3 dir = target.transform.position - me.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = me.transform.forward;
            Vector3 from = target.GetCenterPoint();
            from.y = ShardHeight(me.GetCenterPoint().y, target.transform.position.y, from.y);
            for (int i = 0; i < v.Count; i++) G23CRt.shards.Add(new ShardState { Pos = from, Dir = FanDir(dir, i, v.Count, ShardFan), Left = v.Reach, Volley = v });
            Wave(CueBladeLaunchFrost, from, 0.8f, false);
        }

        static void ShardTick()
        {
            float now = Time.time, dt = Time.deltaTime;
            for (int i = G23CRt.shards.Count - 1; i >= 0; i--)
            {
                ShardState s = G23CRt.shards[i];
                VolleyState v = s.Volley;
                bool end = v.Me == null || v.Me.IsDead() || !ReferenceEquals(v.Me, Player.m_localPlayer);
                if (!end)
                {
                    float step = Mathf.Min(ShardSpeed * dt, s.Left);
                    s.Pos += s.Dir * step; s.Left -= step;
                    if (now >= s.Puff) { s.Puff = now + 0.08f; Wave(CueBladeFrost, s.Pos, 0.3f, false); }
                    // Durchschlag: jeder Gegner am Weg, aber von einer Salve nur einmal
                    foreach (Character c in FoesTouching(s.Pos, ShardTouch, v.Me))
                        if (v.Seen.Add(c)) { CopyNow(c, v.Me, v.D, s.Pos, v.Node, CueBladeFrost); v.Hits++; v.Dealt += v.D.m_frost; }
                    end = s.Left <= 0f;
                    if (end) Wave(CueBladeEndFrost, s.Pos, 0.4f, false);
                }
                if (!end) continue;
                G23CRt.shards.RemoveAt(i);
                if (--v.Live > 0) continue;
                GemDiag("Rime Edge", v.Rank, "Hieb trifft " + v.Target + ", " + v.Count + " Eissplitter", v.Hits, v.Dealt,
                        v.Cost + ", Hieb " + v.Blow.ToString("0.#", Inv) + ", Frost je Treffer " + v.D.m_frost.ToString("0.#", Inv) + " (" + Pct(v.Share) + "), Reichweite " +
                        v.Reach.ToString("0.#", Inv) + " m, durchschlagend");
            }
        }

        static void SurtrBalls(Player me, Character target, HitData hit, Attack a, object node, ItemDrop.ItemData w)
        {
            if (ReferenceEquals(a, G23CRt.volleyAttack)) return;
            object def;
            if (!techDefById.TryGetValue(SurtrId, out def) || mDealCopy == null) return;
            G23CRt.volleyAttack = a;
            VolleyState v = NewVolley(me, target, hit, a, node, w, def);
            // Ohne Radius(...): Surtr's Strike traegt kein Tag Area (sonst zaehlten seine Hiebe bei PoV nicht mehr als Nahkampf)
            v.Reach = Mathf.Clamp(P(def, "radius"), 1f, 20f);
            v.D.m_fire = v.Blow * v.Share;
            float blast = Mathf.Clamp(P(def, "size"), 0.5f, 6f);
            Vector3 centre = target.transform.position, from = target.GetCenterPoint();
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 at = BallPoint(centre, v.Reach, UnityEngine.Random.value, UnityEngine.Random.value);
                // Hoehe des Bodens am Einschlag; in Hoehlen und Gebaeuden (Boden weit weg) die Hoehe des Ziels
                float ground = ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(at) : centre.y;
                if (Mathf.Abs(ground - centre.y) <= 3f) at.y = ground;
                G23CRt.balls.Add(new BallState { From = from, At = at, Born = Time.time, Due = Time.time + BallDelay + BallGap * i, Blast = blast, Volley = v });
            }
            Wave(CueBladeLaunchFire, from, 0.8f, false);
        }

        static void BallTick()
        {
            float now = Time.time;
            for (int i = G23CRt.balls.Count - 1; i >= 0; i--)
            {
                BallState b = G23CRt.balls[i];
                VolleyState v = b.Volley;
                bool end = v.Me == null || v.Me.IsDead() || !ReferenceEquals(v.Me, Player.m_localPlayer);
                if (!end && now < b.Due)
                {
                    // Flugbahn im Bogen, nur Optik
                    if (now >= b.Puff)
                    {
                        b.Puff = now + 0.07f;
                        float t = Mathf.Clamp01((now - b.Born) / Mathf.Max(0.05f, b.Due - b.Born));
                        Wave(CueEmberTrail, b.From + (b.At - b.From) * t + Vector3.up * (BallArc * 4f * t * (1f - t)), 0.3f, false);
                    }
                    continue;
                }
                if (!end)
                {
                    Wave(CueGemFireBurst, b.At + Vector3.up * 0.2f, b.Blast, true);
                    foreach (Character c in FoesTouching(b.At + Vector3.up * 0.3f, b.Blast, v.Me)) { CopyNow(c, v.Me, v.D, b.At, v.Node, -1); v.Hits++; v.Dealt += v.D.m_fire; }
                }
                G23CRt.balls.RemoveAt(i);
                if (--v.Live > 0) continue;
                GemDiag("Surtr's Strike", v.Rank, "Hieb trifft " + v.Target + ", " + v.Count + " Magmakugeln", v.Hits, v.Dealt,
                        v.Cost + ", Hieb " + v.Blow.ToString("0.#", Inv) + ", Feuer je Treffer " + v.D.m_fire.ToString("0.#", Inv) + " (" + Pct(v.Share) + "), Einschlaege im Umkreis " +
                        v.Reach.ToString("0.#", Inv) + " m, je " + b.Blast.ToString("0.#", Inv) + " m");
            }
        }

        // ---------------------------------------------------------------- Hrimthurs Maul (der Frost-Anteil kommt aus Pre23CPrefix)

        static void HrimBlow(Player me, Character target, HitData hit, Attack a, object node, ItemDrop.ItemData w)
        {
            object def;
            if (!techDefById.TryGetValue(HrimId, out def)) return;
            int rank = RankOfNode(node), level = fChainNow != null ? (int)fChainNow.GetValue(a) : 0;
            float conv = Mathf.Clamp01(FxNow(def, "conv", rank, null, node, null)), blow = CombatTotal(hit.m_damage), burst = 0f;
            bool last = fChainNow == null || LastBlow(a.m_attackChainLevels, level), frozen = last && IsFrozen(target);
            if (frozen && mDealCopy != null)
            {
                burst = blow * FxNow(def, "share", rank, null, node, null);
                var d = new HitData.DamageTypes();
                d.m_frost = burst;
                CopyLater(target, me, d, hit.m_point, node, CueCrystalShatter);
            }
            GemDiag("Hrimthurs Maul", rank, "Keulenhieb " + (a.m_attackChainLevels > 1 ? (level + 1) + " von " + a.m_attackChainLevels : "ohne Kette") + " gegen " +
                    Utils.GetPrefabName(target.gameObject), burst > 0f ? 2 : 1, blow + burst,
                    AttackCost(a, w) + ", Hieb " + blow.ToString("0.#", Inv) + ", davon Frost " + hit.m_damage.m_frost.ToString("0.#", Inv) + " (" + Pct(conv) +
                    " des physischen Schadens umgewandelt)" + (!last ? "" : frozen ? ", letzter Hieb: Ziel gefroren, zerspringt mit " + burst.ToString("0.#", Inv) + " Frost"
                                                                              : ", letzter Hieb: Ziel nicht gefroren"));
        }

        // ---------------------------------------------------------------- Joekull's Fall, Fylgja Blade: Start und Ausloesepunkt des Angriffs

        static void Start23CPostfix(Attack __instance, bool __result, Attack previousAttack, float timeSinceLastAttack)
        {
            if (!__result || !techCOn || __instance == null) return;
            try
            {
                Player me = Player.m_localPlayer;
                if (!Mine(__instance, me)) return;
                object prov, def;
                TechSpec t = TechOfAttack(__instance, out prov);
                if (t == null || t.Id != JokullId || !Tier23On(JokullId) || !techDefById.TryGetValue(JokullId, out def)) return;
                int stages = Mathf.Clamp(Mathf.RoundToInt(P(def, "stages")), 1, 5);
                bool chained = previousAttack != null && ReferenceEquals(previousAttack, G23CRt.jokullAttack);
                jokullStage = JokullStage(chained, jokullStage, timeSinceLastAttack, stages, P(def, "delay"));
                jokullFactor = JokullFactor(jokullStage, P(def, "fall"));
                G23CRt.jokullAttack = __instance;
                // Radius ohne eigene Flaechen-Rechnung: PoV vergroessert Flaechen-Angriffe selbst (AttackOps/Area)
                __instance.m_attackRayWidth = JokullRadius(P(def, "radius"), jokullStage, P(def, "grow"));
                slamHits = 0; slamDealt = 0f;
            }
            catch (Exception e) { Fail("Joekull's Fall", e); }
        }

        static void Trigger23CPostfix(Attack __instance)
        {
            if (!techCOn || __instance == null) return;
            try
            {
                Player me = Player.m_localPlayer;
                if (!Mine(__instance, me)) return;
                object prov;
                TechSpec t = TechOfAttack(__instance, out prov);
                if (t == null || !Tier23On(t.Id)) return;
                if (t.Id == FylgjaId) FylgjaThrow(me, __instance, prov);
                else if (t.Id == JokullId) JokullSlam(me, __instance, prov);
            }
            catch (Exception e) { Fail("Ausloesung 2.3 C", e); }
        }

        // Die Treffer des Schlags sind hier schon durch (DoAreaAttack lief in OnAttackTrigger): Optik und die Diagnosezeile
        static void JokullSlam(Player me, Attack a, object prov)
        {
            object def;
            if (!techDefById.TryGetValue(JokullId, out def)) return;
            ItemDrop.ItemData w = me.GetCurrentWeapon();
            int stage = ReferenceEquals(a, G23CRt.jokullAttack) ? jokullStage : 1, stages = Mathf.Clamp(Mathf.RoundToInt(P(def, "stages")), 1, 5);
            Vector3 at = me.transform.position + me.transform.forward * a.m_attackRange;
            Wave(CueFrostWave, at + Vector3.up * 0.2f, a.m_attackRayWidth, true);
            GemDiag("Jökull's Fall", RankOfNode(NodeOfTech(a, prov, w)), "Alternativangriff Zweihand-Keule, Stufe " + stage + " von " + stages, slamHits, slamDealt,
                    AttackCost(a, w) + ", Radius " + a.m_attackRayWidth.ToString("0.#", Inv) + " m (vor PoVs Flaeche), Waffenschaden x" +
                    (stage == jokullStage ? jokullFactor : 1f).ToString("0.##", Inv) + " als Frost");
            slamHits = 0; slamDealt = 0f;
        }

        static void FylgjaThrow(Player me, Attack a, object prov)
        {
            object def;
            if (!techDefById.TryGetValue(FylgjaId, out def)) return;
            ItemDrop.ItemData w = me.GetCurrentWeapon();
            object node = NodeOfTech(a, prov, w);
            if (w == null || node == null || mDeal == null || mWeaponBase == null) { WarnOnce("fylgja-bind", "Fylgja Blade: Knoten oder PoVs Deal/WeaponBase fehlt, die Klinge fliegt nicht."); return; }
            // Anteil = Waffenschaden des Gems (PoV hat ihn in den Angriff multipliziert, mit dem Level des Gems)
            float each = Convert.ToSingle(mWeaponBase.Invoke(null, new object[] { me, w })) * Mathf.Max(0.05f, a.m_damageMultiplier);
            HitData.DamageTypes d = TypedLike(w.GetDamage(), each);
            float range = Mathf.Clamp(P(def, "range"), 3f, 60f);
            Vector3 dir = me.GetLookDir();
            dir.y = Mathf.Clamp(dir.y, -0.25f, 0.35f);
            int n = 1 + Mathf.Min(2, ExtraProjectiles(node)); // zusaetzliche Projektile aus Supports: weitere Klingen im Faecher
            var flight = new FlightState { Rank = RankOfNode(node), Live = n, Count = n, Each = each, Range = range, Cost = AttackCost(a, w), Anim = a.m_attackAnimation };
            Vector3 origin = me.GetCenterPoint() + Vector3.up * 0.2f;
            for (int i = 0; i < n; i++)
            {
                Vector3 to = FanDir(dir, i, n, FylgjaFan);
                var b = new FylgjaState { Me = me, Node = node, D = d, Pos = origin + to * 0.8f, Dir = to, Range = range, Flight = flight };
                b.Vis = SpawnBlade(b.Pos);
                G23CRt.blades.Add(b);
            }
            Wave(CueThrow, origin, 0.8f, false);
        }

        // Optik: das vernetzte Geisterschwert der Einherjar Blades, ohne sein Kreisen (die Bahn rechnet FylgjaTick)
        static GameObject SpawnBlade(Vector3 at)
        {
            if (!ghostsOk || bladePrefab == null) return null;
            try
            {
                GameObject go = SpawnGhost(bladePrefab, at);
                var w = go != null ? go.GetComponent<SenfGhostWeapon>() : null;
                if (w != null) w.enabled = false;
                return go;
            }
            catch (Exception) { return null; }
        }

        static void DropBlade(FylgjaState b)
        {
            GameObject go = b.Vis;
            b.Vis = null;
            if (go == null) return;
            ZNetView nv = go.GetComponent<ZNetView>();
            if (nv != null && nv.IsValid()) nv.Destroy(); else UnityEngine.Object.Destroy(go);
        }

        static void FylgjaTick()
        {
            float now = Time.time, dt = Time.deltaTime;
            for (int i = G23CRt.blades.Count - 1; i >= 0; i--)
            {
                FylgjaState b = G23CRt.blades[i];
                bool end = b.Me == null || b.Me.IsDead() || !ReferenceEquals(b.Me, Player.m_localPlayer);
                if (!end)
                {
                    b.Age += dt;
                    if (!b.Back)
                    {
                        // Hinweg: wird langsamer, kehrt am Ende der Reichweite oder an einer Wand um
                        float step = Mathf.Min(FylgjaSpeed(b.Gone, b.Range) * dt, b.Range - b.Gone);
                        bool wall = Physics.Raycast(b.Pos, b.Dir, step + 0.3f, G23CRt.solidMask);
                        if (!wall) { b.Pos += b.Dir * step; b.Gone += step; }
                        if (wall || b.Gone >= b.Range - 0.01f) { b.Back = true; b.Seen.Clear(); }
                    }
                    else
                    {
                        // Rueckweg zum Spieler (wo er jetzt steht): trifft jeden Gegner noch einmal
                        Vector3 to = b.Me.GetCenterPoint() - b.Pos;
                        float dist = to.magnitude;
                        b.BackTime += dt;
                        float speed = Mathf.Min(FylgjaFast, FylgjaSlow + 60f * b.BackTime);
                        if (dist <= Mathf.Max(FylgjaCatch, speed * dt) || b.Age > FylgjaMaxAge) end = true;
                        else b.Pos += to / dist * (speed * dt);
                    }
                }
                if (!end)
                {
                    foreach (Character c in FoesTouching(b.Pos, FylgjaTouch, b.Me))
                    {
                        if (!b.Seen.Add(c)) continue;
                        mDeal.Invoke(null, new object[] { c, b.Me, b.D, b.Pos, b.Node, 0f, false });
                        b.Flight.Hits++; b.Flight.Dealt += b.Flight.Each;
                        Wave(CueBladePhysical, c.GetCenterPoint(), 0.5f, false);
                    }
                    if (b.Vis != null)
                    {
                        b.Spin += 1080f * dt;
                        b.Vis.transform.position = b.Pos;
                        b.Vis.transform.rotation = Quaternion.AngleAxis(b.Spin, Vector3.up) * Quaternion.FromToRotation(Vector3.up, Vector3.forward);
                    }
                    else if (now >= b.Puff) { b.Puff = now + 0.08f; Wave(CueBladeLaunch, b.Pos, 0.35f, false); }
                    continue;
                }
                DropBlade(b);
                G23CRt.blades.RemoveAt(i);
                if (b.Me != null) Wave(CueRecallCatch, b.Me.GetCenterPoint(), 0.6f, false);
                FlightState f = b.Flight;
                if (--f.Live > 0) continue;
                GemDiag("Fylgja Blade", f.Rank, "Alternativangriff Schwert (" + f.Anim + "), Hin- und Rueckflug", f.Hits, f.Dealt,
                        f.Cost + ", je Treffer " + f.Each.ToString("0.#", Inv) + " (vor PoVs Skalierung), Reichweite " + f.Range.ToString("0.#", Inv) + " m, " + f.Count +
                        (f.Count == 1 ? " Klinge" : " Klingen") + ", Schwert bleibt in der Hand");
            }
        }

        // ---------------------------------------------------------------- Starkad's Fury

        static void Starkad23CSupportsPostfix(object __0, object __1, ref bool __result)
        {
            if (!starkadOn || __0 == null || __1 == null) return;
            try
            {
                SupportSpec s;
                if (!supportByDef.TryGetValue(__0, out s) || s.Kind != SupportKind.StarkadsFury) return;
                __result = fDefTags != null && fDefRole != null && Convert.ToInt32(fDefRole.GetValue(__1)) != RoleAura &&
                           FitsStarkad(Convert.ToInt64(fDefTags.GetValue(__1)));
            }
            catch (Exception e) { Fail("Support-Regel Starkad's Fury", e); }
        }

        static float starkadWhyAt = -10f;

        static string NodeNote(object node)
        {
            if (node == null) return "keiner";
            object gi = nodeGem(node);
            object d = gi != null ? giDef(gi) : null;
            string s = (d != null ? defId(d) : "?") + " (Zustand " + (fNodeState != null ? fNodeState.GetValue(node) : "?") + ")";
            var sups = fNodeSupports != null ? fNodeSupports.GetValue(node) as System.Collections.IList : null;
            if (sups == null || sups.Count == 0) return s + " ohne Supports";
            var names = new List<string>();
            foreach (object sn in sups)
            {
                object sg = sn != null ? nodeGem(sn) : null;
                object sdef = sg != null ? giDef(sg) : null;
                names.Add((sdef != null ? defId(sdef) : "?") + " Zustand " + (sn != null && fNodeState != null ? fNodeState.GetValue(sn) : "?"));
            }
            return s + " mit " + string.Join(", ", names.ToArray());
        }

        // 2.3.1: Starkad's Fury liegt am Board, der Nahkampftreffer bekommt aber keine Wiederholung: hoechstens alle 2 s nachsehen
        // und den Grund in eine Zeile schreiben (Zustand des Supports laut PoV, beide Knoten)
        static void StarkadWhy(object techNode, object hitNode, Character target, string reason)
        {
            if (Time.time - starkadWhyAt < 2f) return;
            starkadWhyAt = Time.time;
            try
            {
                object scheme = mSchemeGet != null ? mSchemeGet.Invoke(null, null) : null;
                var nodes = scheme != null && fSchemeNodes != null ? fSchemeNodes.GetValue(scheme) as System.Collections.IDictionary : null;
                if (nodes == null) return;
                string board = null;
                foreach (System.Collections.DictionaryEntry kv in nodes)
                {
                    object gi = kv.Value != null ? nodeGem(kv.Value) : null;
                    object d = gi != null ? giDef(gi) : null;
                    if (d == null || defId(d) != StarkadId) continue;
                    var why = fNodeWhy != null ? fNodeWhy.GetValue(kv.Value) as System.Collections.IList : null;
                    var words = new List<string>();
                    if (why != null) foreach (object o in why) words.Add(Convert.ToString(o));
                    board = "Zelle " + kv.Key + ", Zustand " + (fNodeState != null ? fNodeState.GetValue(kv.Value) : "?") +
                            (words.Count > 0 ? " (" + string.Join(" / ", words.ToArray()) + ")" : "");
                    break;
                }
                if (board == null) return; // nicht gesockelt: nichts zu melden
                log.LogInfo("[Gem-Diag] Starkad's Fury: Weg Nahkampftreffer gegen " + Utils.GetPrefabName(target.gameObject) + " ohne Wiederholung (" + reason +
                            "; Support am Board: " + board + "; Knoten der Technik: " + NodeNote(techNode) + "; Knoten des Treffers: " + NodeNote(hitNode) +
                            "), Treffer 0, Schaden 0, Kosten – (Support)");
            }
            catch (Exception) { }
        }

        static void StarkadHit(Player me, Character target, HitData hit, object techNode, object hitNode)
        {
            object sd; int rank;
            if (mDealCopy == null || (techNode == null && hitNode == null)) return; // Waffentreffer ohne Gem: nichts zu tun, nichts zu melden
            bool atTech = SupportAt(techNode, StarkadId, out sd, out rank);
            bool atHit = !atTech && !ReferenceEquals(hitNode, techNode) && SupportAt(hitNode, StarkadId, out sd, out rank);
            int pick = StarkadNode(atTech, atHit);
            if (pick < 0) { StarkadWhy(techNode, hitNode, target, "kein arbeitender Support an den Knoten des Schlags"); return; }
            object node = pick == 0 ? techNode : hitNode;
            bool melee = mIsMeleeHit != null ? (bool)mIsMeleeHit.Invoke(null, new object[] { hit }) : !hit.m_ranged;
            // 2.3.3 (zwei Laeufe am 06.12.2026: an Bjoern's Ironfist kam nie eine Wiederholung, im zweiten mit dem Grund "PoV zaehlt den
            // Treffer nicht als Nahkampftreffer"): eigene Regel fuer den Schlag einer gestuetzten Nahkampf-Technik. Der Support haengt
            // nur an Techniken mit Melee und Hit ohne Area (FitsStarkad); fuer deren direkten Angriffstreffer zaehlt PoVs Waffenprofil
            // nicht. Alles andere aus PoVs Regel bleibt (StarkadOwnRule).
            string how = null;
            if (!melee)
            {
                int tags; bool attackHit, proj; string parts = StarkadParts(hit, out attackHit, out proj, out tags);
                if (StarkadOwnRule(pick == 0, attackHit, hit.m_ranged, proj, tags)) { melee = true; how = "eigene Regel, PoV: " + parts; }
                else { StarkadWhy(techNode, hitNode, target, "PoV zaehlt den Treffer nicht als Nahkampftreffer: " + parts); return; }
            }
            // je Angriff und Ziel nur ein Satz Wiederholungen (ein Schwung erreicht StarkadHit sonst mit jedem Teiltreffer neu)
            Attack cur = fCurAttack != null ? fCurAttack.GetValue(me) as Attack : null;
            if (cur != null)
            {
                if (!ReferenceEquals(cur, G23CRt.repeatAttack)) { G23CRt.repeatAttack = cur; G23CRt.repeatSeen.Clear(); }
                if (!G23CRt.repeatSeen.Add(target)) return;
            }
            int repeats = Mathf.Clamp(Mathf.RoundToInt(P(sd, "repeats")), 0, 6);
            float share = SupportValue(sd, "share", rank), interval = Mathf.Clamp(P(sd, "interval"), 0.05f, 2f);
            HitData.DamageTypes d = hit.m_damage.Clone();
            d.m_chop = d.m_pickaxe = 0f;
            d.Modify(share);
            if (G23CRt.repeats.Count > 96) repeats = 0; // Notbremse (viele Ziele je Hieb, sehr schnelle Hiebe)
            for (int i = 1; i <= repeats; i++)
                G23CRt.repeats.Add(new RepeatJob { Target = target, Me = me, D = d, Node = node, At = Time.time + RepeatDelay(i, interval), Origin = hit.m_point });
            GemDiag("Starkad's Fury", rank, "Nahkampftreffer gegen " + Utils.GetPrefabName(target.gameObject), repeats, CombatTotal(d) * repeats,
                    "je Wiederholung " + CombatTotal(d).ToString("0.#", Inv) + " (" + Pct(share) + " des Treffers), Abstand " + interval.ToString("0.##", Inv) +
                    " s, Angriffstempo +" + Pct(P(sd, "speed")) + ", Kosten – (Support)" + (how != null ? " (" + how + ")" : ""));
        }

        // Tags, mit denen PoV einen Treffer nicht als Nahkampftreffer zaehlt (HitTag Area 16 | Blast 1024, wie in HitKinds.IsMeleeAttackHit)
        internal const int StarkadNoTags = 16 | 1024;

        // Eigene Regel: nur am Knoten der Technik des laufenden Angriffs, nur fuer Angriffstreffer nach PoV (IsAttackHit: direkt,
        // Quelle Angriff, kein Echo, Phantom, Dornen, Uebertrag, Rueckstoss, keine Welle), nicht aus der Ferne, kein Geschoss, keine Flaeche
        internal static bool StarkadOwnRule(bool atTech, bool attackHit, bool ranged, bool projectile, int tags)
        {
            return atTech && attackHit && !ranged && !projectile && (tags & StarkadNoTags) == 0;
        }

        // Einzelteile von PoVs IsMeleeAttackHit fuer diesen Treffer (fuer die Regel und als Text fuer die Zeile)
        static string StarkadParts(HitData hit, out bool attackHit, out bool proj, out int tags)
        {
            attackHit = false; proj = false; tags = 0;
            string combat = "?";
            bool known = mIsAttackHit != null && mTagsOf != null && mIsProjHit != null;
            try
            {
                if (mIsAttackHit != null) attackHit = (bool)mIsAttackHit.Invoke(null, new object[] { hit });
                if (mIsProjHit != null) proj = (bool)mIsProjHit.Invoke(null, new object[] { hit });
                if (mTagsOf != null) tags = Convert.ToInt32(mTagsOf.Invoke(null, new object[] { hit }));
                if (mHitCtx != null) tags |= Convert.ToInt32(mHitCtx.Invoke(null, null));
                object prof = mWeaponOfHit != null ? mWeaponOfHit.Invoke(null, new object[] { hit }) : null;
                if (prof != null && fProfCombat != null) combat = Convert.ToString(fProfCombat.GetValue(prof));
            }
            catch (Exception) { known = false; }
            if (!known) { attackHit = false; return "Einzelteile nicht lesbar"; } // ohne die Bindungen keine eigene Regel
            return "Angriffstreffer " + (attackHit ? "ja" : "nein") + ", Waffenprofil " + combat + ", Geschoss " + (proj ? "ja" : "nein") + ", Fernkampf " +
                   (hit.m_ranged ? "ja" : "nein") + ", Tags " + tags + ", Fertigkeit " + hit.m_skill;
        }

        static void RepeatTick()
        {
            float now = Time.time;
            for (int i = 0; i < G23CRt.repeats.Count; i++)
            {
                RepeatJob j = G23CRt.repeats[i];
                if (now < j.At) continue;
                G23CRt.repeats.RemoveAt(i--);
                if (j.Me == null || !ReferenceEquals(j.Me, Player.m_localPlayer) || j.Me.IsDead()) continue;
                CopyNow(j.Target, j.Me, j.D, j.Origin, j.Node, CueBladePhysical);
            }
        }

        // PoV fragt das Tempo der Angriffs-Animation in jedem FixedUpdate fuer den laufenden Angriff des Spielers: je Angriff einmal rechnen
        static void Speed23CPostfix(Attack __0, ref float __result)
        {
            if (!starkadOn || __0 == null) return;
            try
            {
                if (!ReferenceEquals(__0, G23CRt.speedAttack)) { G23CRt.speedAttack = __0; speedFactor = 1f; speedFactor = StarkadSpeed(__0); }
                if (speedFactor != 1f) __result *= speedFactor;
            }
            catch (Exception e) { Fail("Starkad's Fury (Tempo)", e); }
        }

        static float StarkadSpeed(Attack a)
        {
            Player me = Player.m_localPlayer;
            if (!Mine(a, me) || !Tier23On(StarkadId) || a.m_attackType == Attack.AttackType.Projectile || a.m_attackType == Attack.AttackType.Area) return 1f;
            object prov = mAltMadeBy != null ? mAltMadeBy.Invoke(null, new object[] { a }) : null;
            object node = NodeOfTech(a, prov, (fAttackWeapon != null ? fAttackWeapon.GetValue(a) as ItemDrop.ItemData : null) ?? me.GetCurrentWeapon());
            object sd; int rank;
            return node != null && SupportAt(node, StarkadId, out sd, out rank) ? 1f + Mathf.Clamp(P(sd, "speed"), 0f, 1f) : 1f;
        }

        // ---------------------------------------------------------------- Hraesvelg's Arrow: Ausloeser

        // Valheim hoert bei Boegen nicht auf die Taste fuer den Alternativangriff (PlayerAttackInput spannt nur). Wie PoVs BowSkills
        // (Spore Arrow): steigende Flanke der Taste, ein laufendes Spannen abbrechen, den Alternativangriff starten.
        static void HraesvelgInput()
        {
            Player me = Player.m_localPlayer;
            if (me == null || fSecondaryHold == null || mAltMadeBy == null || fProvId == null) return;
            bool held = (bool)fSecondaryHold.GetValue(me) || (fSecondaryNow != null && (bool)fSecondaryNow.GetValue(me));
            bool edge = held && !hraesHeld;
            hraesHeld = held;
            if (!edge || me.IsDead() || me.InPlaceMode() || !Tier23On(HraesId)) return;
            ItemDrop.ItemData w = me.GetCurrentWeapon();
            if (w == null || w.m_shared == null || w.m_shared.m_secondaryAttack == null) return;
            object prov = mAltMadeBy.Invoke(null, new object[] { w.m_shared.m_secondaryAttack });
            if (prov == null || fProvId.GetValue(prov) as string != HraesId) return;
            if (me.InAttack() || me.InDodge() || me.IsBlocking() || me.IsSwimming() || me.IsStaggering()) return;
            if (fDrawTime != null && (float)fDrawTime.GetValue(me) > 0f)
            {
                fDrawTime.SetValue(me, 0f);
                string draw = w.m_shared.m_attack != null ? w.m_shared.m_attack.m_drawAnimationState : null;
                var zanim = fZanim != null ? fZanim.GetValue(me) as ZSyncAnimation : null;
                if (!string.IsNullOrEmpty(draw) && zanim != null) zanim.SetBool(draw, false);
            }
            if (me.StartAttack(null, true) && fQueuedSecond != null) fQueuedSecond.SetValue(me, 0f);
        }

        // ---------------------------------------------------------------- Update (aus Gems23Tick)

        static void Gems23CTick()
        {
            if (!techCOn && !starkadOn) return;
            if (G23CRt.repeats.Count > 0) RepeatTick();
            if (G23CRt.shards.Count > 0) ShardTick();
            if (G23CRt.balls.Count > 0) BallTick();
            if (G23CRt.blades.Count > 0) FylgjaTick();
            if (hraesOn) HraesvelgInput();
        }
    }
}

// PoV Gem Extensions 2.3.0, Stufe D (Auftrag der GE-Sitzung 06.12.2026, Docs\SkillGems-2.3-Entwurf.md): Fallen und Totems.
// - Gleipnir Snare (Zauber ueber Trigger): legt eine Falle an den Zielpunkt. Kommt ein Gegner auf "trigger" m heran, schnappt
//   sie zu: Stichschaden (GemHits.Deal), Blutung ueber PoVs Combat.OpenWound, Festhalten ueber PoVs Immobilize.Apply. Bosse
//   haelt PoV sonst einmal fest; laut Entwurf werden sie nur verlangsamt, darum fuer Bosse ein eigener Tempo-Faktor beim
//   Besitzer des Gegners (RPC "senfdeckel_GemSnare", Postfix an SEMan.ApplyStatusEffectSpeedMods wie PoVs Curses/Slow).
// - Nithing Pole (Zauber ueber Trigger): eine Neidstange mit eigenem Leben ("life" x maximales Leben des Werfers). Sie ist
//   kein Character (PoVs Provoke.Taunt braucht einen), sondern ein IDestructible mit Valheims StaticTarget: ein Prefix an
//   MonsterAI.UpdateTarget setzt sie bei jedem Besitzer eines Gegners als Ziel (Felder wie PoVs Provoke/Target), Valheims KI
//   greift statische Ziele von selbst an. Bosse sind nicht ausgenommen, PoVs Infernal Cry nimmt sie auch nicht aus.
// - Runestone (Trigger, Ereignis 115): der erste eigene Treffer stellt den Stein neben das Ziel, wenn keiner steht. Alle
//   "every" s feuert er das Ereignis mit dem naechsten Gegner als Ziel an PoVs GemRuntime.Fire; PoV loest daraus den naechsten
//   Zauber neben dem Gem aus, reihum (Energie 100 je Puls). "Von seinem Platz aus": PoVs ausgeloeste Zauber starten am
//   Mittelpunkt des Spielers (SpellGems.Run, NewSpells.Run, DropSpells.Run: triggered -> me.GetCenterPoint()), das Ereignis hat
//   kein Feld fuer den Ursprung. Darum liefert ein Postfix an Character.GetCenterPoint fuer den eigenen Spieler die Spitze des
//   Steins, nur waehrend dieses einen Fire-Aufrufs und nur im selben Frame. "less": ein Prefix an GemRuntime.Run merkt die
//   Gems, die der Stein ausgeloest hat; ihr Schaden wird am Treffer gekuerzt (Character.Damage, Prioritaet 300, nach PoVs
//   Skalierung) und fuer Schaden ueber Zeit an GemHits.DealPeriodic (ab 7.2, dort gibt es den Knoten).
// Alle drei sind vernetzte Objekte (eigene Prefabs mit ZNetView wie die Geisterwaffen, nicht persistent): Mitspieler sehen
// sie, die Wirkung rechnet der Werfer. Die Optik ist eine Kopie der Meshes und Materialien eines Valheim-Prefabs (kein Bauteil,
// kein Loot, nichts am Boden). Lebenszeit steht im ZDO; das Objekt baut sich selbst ab, wenn sie vorbei ist, und Valheim loescht
// nicht persistente ZDOs, wenn ihr Besitzer geht (ZDOMan.RemoveOrphanNonPersistentZDOS) oder das Gebiet verlaesst.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    // Falle (0), Neidstange (1), Runenstein (2). Kennt nur die eigene Lebenszeit und nimmt als Neidstange Treffer an.
    public class SenfTotem : MonoBehaviour, IDestructible
    {
        public int Kind;        // am Prefab gesetzt
        internal bool Mine;     // in dieser Sitzung vom eigenen Spieler gestellt
        internal bool Dressed;  // Optik haengt dran
        internal float Radius;  // Neidstange: Umkreis, bei allen aus dem ZDO
        internal StaticTarget Target;
        ZNetView nview;
        bool ready;
        float next, dressAt;

        void Awake() { Init(); }

        // Wie Valheims Bauteile: erst arbeiten, wenn das ZNetView seinen ZDO hat (auf dem Regal laeuft Awake gar nicht)
        void Init()
        {
            if (ready) return;
            nview = GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid()) return;
            ready = true;
            Target = GetComponent<StaticTarget>();
            if (Kind == 1) nview.Register<float>(PoVGemLevelsPlugin.TotemHitRpc, RPC_Hit);
            PoVGemLevelsPlugin.TotemAwake(this);
        }

        void Update()
        {
            float now = Time.time;
            if (now < next) return;
            next = now + 0.25f;
            if (!ready) { Init(); if (!ready) return; }
            if (nview == null || !nview.IsValid() || ZNet.instance == null) return;
            try
            {
                ZDO zdo = nview.GetZDO();
                if (Kind == 1) Radius = zdo.GetFloat(PoVGemLevelsPlugin.TotemRadiusKey, Radius);
                if (!Dressed && now >= dressAt) { dressAt = now + 5f; PoVGemLevelsPlugin.TotemDress(this); }
                int fate = PoVGemLevelsPlugin.TotemFate((long)(ZNet.instance.GetTimeSeconds() * 1000.0), zdo.GetLong(PoVGemLevelsPlugin.TotemUntilKey, 0L),
                                                        nview.IsOwner(), Mine);
                if (fate == 0) return;
                if (fate == 2) nview.ClaimOwnership();
                nview.Destroy();
            }
            catch (Exception e) { PoVGemLevelsPlugin.TotemFail(e); }
        }

        // Laeuft beim Besitzer des Angreifers (Nahkampf, Projektil, Flaeche): nur Gegner zaehlen, der Schaden geht an den Besitzer
        public void Damage(HitData hit)
        {
            if (Kind != 1 || hit == null || nview == null || !nview.IsValid()) return;
            try
            {
                Character a = hit.GetAttacker();
                if (a == null || a.IsPlayer() || a.IsTamed()) return;
                HitData.DamageTypes d = hit.m_damage;
                float dmg = PoVGemLevelsPlugin.PoleDamage(d.m_damage, d.m_blunt, d.m_slash, d.m_pierce, d.m_fire, d.m_frost, d.m_lightning, d.m_poison, d.m_spirit);
                if (dmg > 0f) nview.InvokeRPC(PoVGemLevelsPlugin.TotemHitRpc, new object[] { dmg });
            }
            catch (Exception e) { PoVGemLevelsPlugin.TotemFail(e); }
        }

        public DestructibleType GetDestructibleType() { return DestructibleType.Default; }

        void RPC_Hit(long sender, float dmg)
        {
            if (Kind != 1 || nview == null || !nview.IsValid() || !nview.IsOwner()) return;
            PoVGemLevelsPlugin.PoleHit(this, dmg);
        }

        void OnDestroy() { PoVGemLevelsPlugin.TotemGone(this); }
    }

    // Name und Leben der Neidstange beim Hinsehen. Eigene Klasse: aendert Valheim die Schnittstelle Hoverable, faellt nur das aus.
    public class SenfTotemHover : MonoBehaviour, Hoverable
    {
        public string GetHoverText() { return PoVGemLevelsPlugin.TotemHoverText(GetComponent<SenfTotem>()); }
        public string GetHoverName() { return PoVGemLevelsPlugin.PoleName; }
        public float GetHoverOffset() { return 0f; }
    }

    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten

        internal const string GleipnirId = "senf-gleipnir", PoleId = "senf-nithing-pole", RunestoneId = "senf-runestone";
        internal const string SnareName = "Gleipnir Snare", PoleName = "Nithing Pole", StoneName = "Runestone";
        internal const string TotemHitRpc = "SenfTotemHit", TotemUntilKey = "senf.totem.until", TotemOwnerKey = "senf.totem.owner",
                              TotemRadiusKey = "senf.totem.radius", TotemLifeKey = "senf.totem.life", TotemMaxKey = "senf.totem.max";
        const string SlowRpc = "senfdeckel_GemSnare";
        internal const int EvRunestone = 115; // Triggers.cs: 101 bis 112, Gems23.cs: 113 und 114
        // SnareBossSlow: Bosse laufen in der Falle halb so schnell. SnareRootSlow: Ersatz, falls PoVs Immobilize fehlt.
        internal const float SnareBossSlow = 0.5f, SnareRootSlow = 0.05f, SnareStep = 0.1f, SnareWidth = 1.3f, PoleHeight = 3.2f, PoleWidth = 0.35f,
                             StoneHeight = 2.2f, StoneGemQuiet = 2f, RuneMarkTime = 15f;
        // TotemSlackMs: das Objekt lebt etwas laenger als die Wirkung, damit der Werfer es mit seiner Diagnosezeile abbaut.
        // TotemGraceMs: danach raeumt jeder Client ab, der es sieht.
        internal const long TotemSlackMs = 1000L, TotemGraceMs = 5000L;
        internal static readonly string[] TotemPrefabs = { "Senf_GleipnirSnare", "Senf_NithingPole", "Senf_Runestone" };
        static readonly string[] TotemNames = { SnareName, PoleName, StoneName };
        // Vorlagen der Optik, die erste vorhandene gilt. PT_BlueRunestone ist PoVs Kopie des Runensteins aus dem Schwarzwald
        // (BlueStonePrefabs.RegisterRunestone); Valheims eigene Runensteine sind keine ZNetScene-Prefabs.
        internal static readonly string[][] TotemLooks =
        {
            new[] { "piece_trap_troll", "piece_sharpstakes" }, new[] { "goblin_totempole", "guard_stone" }, new[] { "PT_BlueRunestone", "guard_stone" }
        };
        static readonly float[] TotemSizes = { SnareWidth, PoleHeight, StoneHeight };

        // ---------------------------------------------------------------- rein (offline getestet)

        // Was ein Objekt mit sich selbst macht (SenfTotem.Update, bei jedem Client): 0 bleiben, 1 als Besitzer abbauen, 2 Besitz
        // nehmen und abbauen. Der Besitzer baut ab, wenn er es nicht selbst gestellt hat oder die Zeit vorbei ist; alle anderen
        // erst nach einer Karenz (der Werfer ist weg oder haengt). untilMs 0 = die Zeit ist noch nicht angekommen.
        internal static int TotemFate(long nowMs, long untilMs, bool owner, bool mine)
        {
            if (owner && !mine) return 1;
            if (untilMs <= 0L || nowMs <= untilMs) return 0;
            if (owner) return 1;
            return nowMs > untilMs + TotemGraceMs ? 2 : 0;
        }

        // Schaden eines Treffers an der Neidstange: alle Kampf-Schadensarten, ohne Holz- und Spitzhacken-Schaden (Trolle)
        internal static float PoleDamage(float generic, float blunt, float slash, float pierce, float fire, float frost, float lightning, float poison, float spirit)
        {
            float sum = 0f;
            foreach (float v in new[] { generic, blunt, slash, pierce, fire, frost, lightning, poison, spirit }) if (v > 0f) sum += v;
            return sum;
        }

        internal static float PoleLife(float share, float maxHealth) { return Mathf.Max(1f, Mathf.Max(0f, share) * Mathf.Max(0f, maxHealth)); }

        // Festhalten: 0 = PoVs Immobilize, sonst der eigene Tempo-Faktor (Bosse immer nur verlangsamt)
        internal static float SnareSlow(bool boss, bool canRoot) { return boss ? SnareBossSlow : (canRoot ? 0f : SnareRootSlow); }

        internal static float RuneFactor(float less) { return 1f - Mathf.Clamp(less, 0f, 0.95f); }

        // Massstab der kopierten Optik: Hoehe (Stange, Stein) oder groesste Breite (Falle) auf das Zielmass
        internal static float FitScale(float sizeX, float sizeY, float sizeZ, float target, bool byHeight)
        {
            float size = byHeight ? sizeY : Mathf.Max(sizeX, sizeZ);
            if (!(size > 0.0001f) || !(target > 0f)) return 1f;
            return Mathf.Clamp(target / size, 0.02f, 50f);
        }

        // Ein Stueck vom Ziel zum Werfer hin (nicht im Gegner stehen), hoechstens den halben Weg
        internal static void StepToward(float fromX, float fromZ, float toX, float toZ, float step, out float x, out float z)
        {
            float dx = toX - fromX, dz = toZ - fromZ, len = Mathf.Sqrt(dx * dx + dz * dz);
            x = fromX; z = fromZ;
            if (len < 0.001f) return;
            float go = Mathf.Min(Mathf.Max(0f, step), len * 0.5f);
            x = fromX + dx / len * go;
            z = fromZ + dz / len * go;
        }

        // Drehung um die Hochachse in Grad, Blick von (fromX, fromZ) nach (toX, toZ); 0 = +z wie bei Unity
        internal static float YawTo(float fromX, float fromZ, float toX, float toZ)
        {
            float dx = toX - fromX, dz = toZ - fromZ;
            if (dx * dx + dz * dz < 0.000001f) return 0f;
            return Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- Zustand (Unity-Typen nur in G23DRt, siehe G23Rt)

        sealed class SnareState
        {
            public SenfTotem Obj; public Vector3 Pos; public float Until, Next, Reach, Hold; public bool Shut; public int Rank;
            public HitData.DamageTypes D; public object Node; public Player Me;
        }
        sealed class PoleState { public SenfTotem Obj; public Vector3 Pos; public float Until, Life, Taken; public int Rank, Hits; public Player Me; }
        sealed class StoneState
        {
            public SenfTotem Obj; public Vector3 Pos, Top; public float Until, Next, Every, Radius, Less, Cut; public int Rank, Pulses, Casts; public bool Idle;
            public Player Me;
        }
        sealed class SlowState { public float Until, Factor; }

        static class G23DRt
        {
            internal static readonly GameObject[] prefabs = new GameObject[3];
            internal static readonly GameObject[] looks = new GameObject[3];
            internal static readonly List<SnareState> snares = new List<SnareState>();
            internal static readonly List<SenfTotem> poles = new List<SenfTotem>(); // alle Neidstangen in Sicht, bei jedem Client
            internal static readonly HashSet<Character> drawn = new HashSet<Character>(); // von der eigenen Stange umgelenkt (Diagnose)
            internal static readonly Dictionary<Character, SlowState> slows = new Dictionary<Character, SlowState>();
            internal static PoleState pole;
            internal static StoneState stone;
            internal static Vector3 origin;
            internal static Player originFor;
            internal static int groundMask;
        }

        static MethodInfo mImmobilize, mOpenWound, mSetAlerted, mCenterPoint;
        static Harmony d23Harmony;
        static object rpc23DOn;
        static bool d23Ok, snareOn, poleOn, stoneOn, runeCasting, runePlacing, inRunePeriodic, originPatched;
        static int slowCount, poleCount, originFrame = -1, runeRuns;
        static float runeCastLess, runeNextTry, runeGemQuiet, runeMarksUntil, slowSweep;
        // Gems (Iid), die der Runenstein zuletzt ausgeloest hat, mit ihrem Abzug; ein anderer Ausloeser nimmt die Marke wieder weg
        static readonly Dictionary<string, float> runeLess = new Dictionary<string, float>();

        // ---------------------------------------------------------------- Einbau (aus InitEffects)

        // Der Aufruf steht mitten in InitEffects: ein Fehler hier darf den Einbau der uebrigen Effekte nicht abbrechen
        static string InitGems23D(Harmony harmony, List<string> failed)
        {
            try { return BindGems23D(harmony, failed); }
            catch (Exception e)
            {
                snareOn = poleOn = stoneOn = false;
                failed.Add("Skill-Gems 2.3 Stufe D (" + e.GetType().Name + ": " + e.Message + ")");
                return "Skill-Gems 2.3 Stufe D: AUS (Fehler beim Einbau)";
            }
        }

        static string BindGems23D(Harmony harmony, List<string> failed)
        {
            int before = failed.Count;
            snareOn = poleOn = stoneOn = d23Ok = false;
            foreach (KeyValuePair<object, EffectSpec> kv in effectByDef)
            {
                if (kv.Value.Kind == EffectKind.Gleipnir) snareOn = true;
                if (kv.Value.Kind == EffectKind.NithingPole) poleOn = true;
            }
            object runeDef = null;
            foreach (KeyValuePair<object, TriggerSpec> kv in triggerByDef) if (kv.Value.Id == RunestoneId) { stoneOn = true; runeDef = kv.Key; }
            if (!snareOn && !poleOn && !stoneOn) return "Skill-Gems 2.3 Stufe D: AUS (Gems nicht im Katalog)";

            // Objekte: eigene Prefabs ueber PoVs Content.Prefab, wie die Geisterwaffen
            MethodInfo mSceneAwake = AccessTools.Method(typeof(ZNetScene), "Awake");
            if (mContentPrefab == null || mSceneAwake == null)
            {
                failed.Add("PoV Content.Prefab oder ZNetScene.Awake fehlt (Gleipnir Snare, Nithing Pole, Runestone ohne Wirkung)");
                snareOn = poleOn = stoneOn = false;
                return "Skill-Gems 2.3 Stufe D: AUS (keine Prefabs)";
            }
            Try(failed, "ZNetScene.Awake (Fallen und Totems)", delegate { harmony.Patch(mSceneAwake, null, Hm("TotemScenePostfix")); d23Ok = true; });
            if (!d23Ok) { snareOn = poleOn = stoneOn = false; return "Skill-Gems 2.3 Stufe D: AUS (keine Prefabs)"; }
            if (ZNetScene.instance != null) TotemScenePostfix(ZNetScene.instance);

            if (snareOn)
            {
                Type tImmob = AccessTools.TypeByName("PassiveTree.Immobilize");
                Type tCombat = AccessTools.TypeByName("PassiveTree.Combat");
                if (tImmob != null) mImmobilize = AccessTools.Method(tImmob, "Apply", new[] { typeof(Character), typeof(Player), typeof(float) });
                if (tCombat != null) mOpenWound = AccessTools.Method(tCombat, "OpenWound", new[] { typeof(Character), typeof(float), typeof(Player) });
                if (mImmobilize != null && !mImmobilize.IsStatic) mImmobilize = null;
                if (mOpenWound != null && !mOpenWound.IsStatic) mOpenWound = null;
                if (mDeal == null || mWeaponBase == null || mEnemiesNear == null)
                {
                    failed.Add("GemHits.Deal/GemRuntime.WeaponBase/EnemiesNear fehlt (Gleipnir Snare ohne Wirkung)");
                    snareOn = false;
                }
                else
                {
                    if (mImmobilize == null) failed.Add("PoV Immobilize.Apply fehlt (Gleipnir Snare haelt nicht fest, sie verlangsamt nur)");
                    if (mOpenWound == null) failed.Add("PoV Combat.OpenWound fehlt (Gleipnir Snare ohne Blutung)");
                    MethodInfo mSpeed = AccessTools.Method(typeof(SEMan), "ApplyStatusEffectSpeedMods");
                    if (mSpeed == null || PovField(typeof(SEMan), "m_character") == null)
                        failed.Add("SEMan.ApplyStatusEffectSpeedMods fehlt (Gleipnir Snare verlangsamt Bosse nicht)");
                    else Try(failed, "SEMan.ApplyStatusEffectSpeedMods (Gleipnir Snare)", delegate { harmony.Patch(mSpeed, null, Hm("SnareSlowPostfix")); });
                }
            }
            if (poleOn)
            {
                MethodInfo mUpdTarget = AccessTools.Method(typeof(MonsterAI), "UpdateTarget");
                mSetAlerted = AccessTools.Method(typeof(MonsterAI), "SetAlerted", new[] { typeof(bool) });
                if (mUpdTarget == null || PovField(typeof(MonsterAI), "m_targetCreature") == null || PovField(typeof(MonsterAI), "m_targetStatic") == null ||
                    PovField(typeof(MonsterAI), "m_updateTargetTimer") == null || PovField(typeof(BaseAI), "m_character") == null)
                    failed.Add("MonsterAI.UpdateTarget/m_targetStatic fehlt (Nithing Pole zieht keine Gegner auf sich)");
                else Try(failed, "MonsterAI.UpdateTarget (Nithing Pole)", delegate { harmony.Patch(mUpdTarget, Hm("PoleTargetPrefix")); });
                if (mEnemiesNear == null) failed.Add("GemRuntime.EnemiesNear fehlt (Nithing Pole zaehlt keine Gegner)");
            }
            if (stoneOn)
            {
                MethodInfo mDamage = AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) });
                // InitTriggers laeuft erst nach InitEffects: mFire und die Felder des Ereignisses sind hier noch leer, darum nur
                // nachsehen, ob es sie gibt. Zur Laufzeit gilt TriggersOn.
                Type tEv = AccessTools.TypeByName("PassiveTree.Gems.GemEvent"), tRt = AccessTools.TypeByName("PassiveTree.Gems.GemRuntime");
                bool fire = tEv != null && tRt != null && AccessTools.Method(tRt, "Fire", new[] { tEv }) != null;
                foreach (string n in new[] { "Kind", "Custom", "Target", "Pos", "Weapon", "Boss", "Action" }) if (fire && PovField(tEv, n) == null) fire = false;
                if (!fire || mSchemeGet == null || fSchemeNodes == null || fNodeState == null || mEnemiesNear == null || mDamage == null)
                {
                    failed.Add("GemRuntime.Fire/GemEvent/GemScheme oder Character.Damage fehlt (Runestone ohne Wirkung)");
                    stoneOn = false;
                }
                else
                {
                    var late = Hm("Rune23Prefix");
                    late.priority = 300; // nach PoVs Skalierung (Prioritaet 400), wie Hit23Prefix
                    Try(failed, "Character.Damage (Runestone)", delegate { harmony.Patch(mDamage, late); });
                    if (mRun == null) failed.Add("GemRuntime.Run fehlt (Runestone: Zauber ohne Abzug)");
                    else
                    {
                        var first = Hm("RuneRunPrefix");
                        first.priority = Priority.First; // vor RunPrefix, der fuer eigene Effekte PoVs Run auslaesst
                        Try(failed, "GemRuntime.Run (Runestone)", delegate { harmony.Patch(mRun, first); });
                    }
                    Type tSpells = AccessTools.TypeByName("PassiveTree.Gems.SpellGems");
                    MethodInfo mSpellRun = tSpells != null && tNode != null ? AccessTools.Method(tSpells, "Run", new[] { tNode, tEv, typeof(Player), typeof(bool) }) : null;
                    if (mSpellRun == null) failed.Add("SpellGems.Run fehlt (Runestone: derselbe Zauber von Hand bleibt gekuerzt, solange die Marke des Steins gilt)");
                    else Try(failed, "SpellGems.Run (Runestone)", delegate { harmony.Patch(mSpellRun, Hm("RuneHandPrefix")); });
                    // Der Postfix an Character.GetCenterPoint kommt erst mit dem ersten eigenen Stein (EnsureOriginPatch): die Funktion
                    // ruft Valheim staendig, wer das Gem nicht nutzt, soll sie unveraendert behalten.
                    mCenterPoint = AccessTools.Method(typeof(Character), "GetCenterPoint", Type.EmptyTypes);
                    d23Harmony = harmony;
                    if (mCenterPoint == null || mCenterPoint.ReturnType != typeof(Vector3)) { mCenterPoint = null; failed.Add("Character.GetCenterPoint fehlt (Runestone: Zauber starten beim Spieler)"); }
                    // Schaden ueber Zeit traegt erst ab PoV 7.2 den Knoten (Parameter e)
                    // 2.4.0: an der innersten Form (PoV 7.4.0: sieben Parameter; GemHits.DealPatch und GemAuras.Retort rufen sie direkt)
                    MethodInfo runePer = mDealPeriodicPatch ?? mDealPeriodic;
                    ParameterInfo[] pp = runePer != null ? runePer.GetParameters() : null;
                    if (pp != null && pp.Length >= 5 && pp[2].Name == "d" && pp[4].Name == "e")
                        Try(failed, "GemHits.DealPeriodic (Runestone)", delegate { harmony.Patch(runePer, prefix: Hm("RunePeriodicPrefix"), finalizer: Hm("RunePeriodicFinalizer")); });
                    else failed.Add("GemHits.DealPeriodic ohne Knoten (Runestone: Schaden ueber Zeit ohne Abzug)");
                    SoftenLess(runeDef, failed);
                }
            }
            return "Skill-Gems 2.3 Stufe D: Gleipnir Snare " + (snareOn ? "an" : "AUS") + ", Nithing Pole " + (poleOn ? "an" : "AUS") + ", Runestone " +
                   (stoneOn ? "an" : "AUS") + (failed.Count > before ? " (teilweise)" : "");
        }

        // "less" ist ein Nachteil: PoV macht Nachteile mit dem Rang kleiner (GemDef.Drawbacks, Rang 5 = 80 %), statt sie wachsen zu lassen
        static void SoftenLess(object def, List<string> failed)
        {
            try
            {
                FieldInfo fDraw = PovField(tGemDef, "Drawbacks"), fFixed = PovField(tGemDef, "Fixed");
                if (fDraw != null && fDraw.FieldType == typeof(HashSet<string>))
                {
                    var draw = fDraw.GetValue(def) as HashSet<string>;
                    if (draw == null) { draw = new HashSet<string>(); fDraw.SetValue(def, draw); }
                    draw.Add("less");
                    return;
                }
                var fix = fFixed != null ? fFixed.GetValue(def) as HashSet<string> : null;
                if (fix != null) { fix.Add("less"); failed.Add("PoV GemDef.Drawbacks fehlt (Runestone: {less} bleibt mit dem Rang gleich)"); }
                else failed.Add("PoV GemDef.Drawbacks/Fixed fehlt (Runestone: {less} waechst mit dem Rang)");
            }
            catch (Exception e) { Fail("Runestone (less)", e); }
        }

        // ---------------------------------------------------------------- Prefabs (ZNetScene.Awake), Optik

        static void TotemScenePostfix(ZNetScene __instance)
        {
            if (__instance == null || mContentPrefab == null) return;
            try
            {
                if (summonShelf == null)
                {
                    summonShelf = new GameObject("Senf_SummonShelf");
                    summonShelf.SetActive(false);
                    UnityEngine.Object.DontDestroyOnLoad(summonShelf);
                }
                var made = new List<string>();
                // je ZNetScene neu pruefen (Relog: neue Szene ohne unsere Prefabs), wie die Geisterwaffen
                for (int k = 0; k < TotemPrefabs.Length; k++)
                    G23DRt.prefabs[k] = __instance.GetPrefab(TotemPrefabs[k]) ?? MakeTotemPrefab(TotemPrefabs[k], k, made);
                if (made.Count > 0) log.LogInfo("Fallen und Totems: Prefabs " + string.Join(", ", made.ToArray()) + ".");
            }
            catch (Exception e) { Fail("Fallen-und-Totem-Prefabs", e); }
        }

        // Leeres vernetztes Objekt: nicht persistent, steht still (kein ZSyncTransform). Nur die Neidstange hat einen Koerper
        // (Schicht "piece": Nahkampf, Projektile und der Sichttest der KI treffen sie) und ist ein statisches Ziel, das Valheims
        // KI von sich aus nie waehlt (weder Vorrang- noch Zufallsziel).
        static GameObject MakeTotemPrefab(string name, int kind, List<string> made)
        {
            var go = new GameObject(name);
            go.transform.SetParent(summonShelf.transform, false);
            ZNetView nv = go.AddComponent<ZNetView>();
            nv.m_persistent = false;
            nv.m_distant = false;
            nv.m_type = ZDO.ObjectType.Default;
            if (kind == 1)
            {
                int layer = LayerMask.NameToLayer("piece");
                if (layer >= 0) go.layer = layer;
                CapsuleCollider col = go.AddComponent<CapsuleCollider>();
                col.radius = PoleWidth;
                col.height = PoleHeight;
                col.center = new Vector3(0f, PoleHeight * 0.5f, 0f);
                StaticTarget st = go.AddComponent<StaticTarget>();
                st.m_primaryTarget = false;
                st.m_randomTarget = false;
            }
            go.AddComponent<SenfTotem>().Kind = kind;
            if (kind == 1)
            {
                try { AddTotemHover(go); }
                catch (Exception e) { WarnOnce("totem-hover", PoleName + ": Hinweistext beim Hinsehen faellt aus (" + e.GetType().Name + ")."); }
            }
            mContentPrefab.Invoke(null, new object[] { go });
            made.Add(name);
            return go;
        }

        // Eigene Funktion, damit ein Ladefehler der Klasse (geaenderte Schnittstelle) nur hier auftritt
        static void AddTotemHover(GameObject go) { go.AddComponent<SenfTotemHover>(); }

        internal static void TotemFail(Exception e) { Fail("Fallen und Totems", e); }

        internal static void TotemAwake(SenfTotem t)
        {
            try
            {
                if (t.Kind == 1 && !G23DRt.poles.Contains(t)) { G23DRt.poles.Add(t); poleCount = G23DRt.poles.Count; }
                TotemDress(t);
            }
            catch (Exception e) { Fail("Fallen und Totems (Start)", e); }
        }

        internal static void TotemGone(SenfTotem t)
        {
            if (poleCount == 0) return;
            G23DRt.poles.Remove(t);
            poleCount = G23DRt.poles.Count;
        }

        // Optik anhaengen; fehlt die Vorlage noch (PoV legt seinen Runenstein erst nach dem Start an), versucht es das Objekt wieder
        internal static void TotemDress(SenfTotem t)
        {
            if (t == null || t.Dressed) return;
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { t.Dressed = true; return; }
            try
            {
                GameObject look = TotemLook(t.Kind);
                if (look == null) return;
                UnityEngine.Object.Instantiate(look, t.transform, false);
                t.Dressed = true;
            }
            catch (Exception e) { t.Dressed = true; Fail("Fallen und Totems (Optik)", e); }
        }

        static GameObject TotemLook(int kind)
        {
            if (kind < 0 || kind >= G23DRt.looks.Length) return null;
            if (G23DRt.looks[kind] != null) return G23DRt.looks[kind];
            ZNetScene scene = ZNetScene.instance;
            if (scene == null || summonShelf == null) return null;
            foreach (string name in TotemLooks[kind])
            {
                GameObject src = scene.GetPrefab(name);
                if (src == null) continue;
                int parts;
                GameObject made = CopyLook(src, "Senf_TotemLook_" + kind, TotemSizes[kind], kind != 0, out parts);
                if (made == null) continue;
                G23DRt.looks[kind] = made;
                log.LogInfo("Fallen und Totems: Optik " + TotemNames[kind] + " aus " + name + " (" + parts + " Teile).");
                return made;
            }
            WarnOnce("totem-look-" + kind, TotemNames[kind] + ": keine Vorlage fuer die Optik (" + string.Join(", ", TotemLooks[kind]) +
                     "); das Objekt bleibt unsichtbar, die Wirkung bleibt.");
            return null;
        }

        // Nur die Optik: Meshes und Materialien der Vorlage in ein leeres Objekt (keine Bauteil-, Fallen- oder Loot-Komponente),
        // nur die feinste LOD-Stufe, ohne die Fassungen "abgenutzt/kaputt/nass" und ohne die zugeschnappte Falle. Auf das
        // Zielmass gebracht, Unterkante mittig auf dem Ursprung.
        static GameObject CopyLook(GameObject src, string name, float target, bool byHeight, out int parts)
        {
            parts = 0;
            var skip = new List<Transform>();
            var forced = new List<Transform>(); // im Prefab ausgeschaltet, aber die heile bzw. gespannte Fassung
            WearNTear wear = src.GetComponent<WearNTear>();
            if (wear != null) { AddT(skip, wear.m_worn); AddT(skip, wear.m_broken); AddT(skip, wear.m_wet); AddT(forced, wear.m_new); }
            Trap trap = src.GetComponent<Trap>();
            if (trap != null) { AddT(skip, trap.m_visualUnarmed); AddT(forced, trap.m_visualArmed); }
            var coarse = new HashSet<Renderer>();
            foreach (LODGroup g in src.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = g.GetLODs();
                var fine = new HashSet<Renderer>();
                if (lods.Length > 0 && lods[0].renderers != null) foreach (Renderer r in lods[0].renderers) if (r != null) fine.Add(r);
                for (int i = 1; i < lods.Length; i++)
                    if (lods[i].renderers != null) foreach (Renderer r in lods[i].renderers) if (r != null && !fine.Contains(r)) coarse.Add(r);
            }
            var root = new GameObject(name);
            root.transform.SetParent(summonShelf.transform, false);
            var pivot = new GameObject("pivot");
            pivot.transform.SetParent(root.transform, false);
            Matrix4x4 inv = src.transform.worldToLocalMatrix;
            Vector3 min = Vector3.zero, max = Vector3.zero;
            // zweiter Durchgang auch mit ausgeschalteten Teilen, falls die Vorlage sonst nichts zeigt
            for (int pass = 0; pass < 2 && parts == 0; pass++)
                foreach (MeshFilter mf in src.GetComponentsInChildren<MeshFilter>(true))
                {
                    MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                    Mesh mesh = mf.sharedMesh;
                    if (mr == null || mesh == null || coarse.Contains(mr) || UnderAny(mf.transform, skip)) continue;
                    if (pass == 0 && (!mr.enabled || !ShownIn(mf.transform, src.transform, forced))) continue;
                    Matrix4x4 rel = inv * mf.transform.localToWorldMatrix;
                    var part = new GameObject(mf.name);
                    part.transform.SetParent(pivot.transform, false);
                    part.transform.localPosition = rel.GetColumn(3);
                    part.transform.localRotation = rel.rotation;
                    part.transform.localScale = rel.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
                    Bounds b = mesh.bounds;
                    for (int c = 0; c < 8; c++)
                    {
                        Vector3 p = rel.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z));
                        if (parts == 0 && c == 0) { min = p; max = p; }
                        else { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                    }
                    parts++;
                }
            if (parts == 0) { UnityEngine.Object.Destroy(root); return null; }
            float s = FitScale(max.x - min.x, max.y - min.y, max.z - min.z, target, byHeight);
            pivot.transform.localScale = new Vector3(s, s, s);
            pivot.transform.localPosition = new Vector3(-(min.x + max.x) * 0.5f * s, -min.y * s, -(min.z + max.z) * 0.5f * s);
            return root;
        }

        static void AddT(List<Transform> list, GameObject go) { if (go != null) list.Add(go.transform); }

        static bool UnderAny(Transform t, List<Transform> tops)
        {
            if (tops.Count == 0) return false;
            for (Transform x = t; x != null; x = x.parent) if (tops.Contains(x)) return true;
            return false;
        }

        static bool ShownIn(Transform t, Transform root, List<Transform> forced)
        {
            for (Transform x = t; x != null && x != root; x = x.parent)
                if (!x.gameObject.activeSelf && !forced.Contains(x)) return false;
            return true;
        }

        // ---------------------------------------------------------------- Objekte stellen und abbauen (beim Werfer)

        static long TotemClock() { return (long)(ZNet.instance.GetTimeSeconds() * 1000.0); }

        static SenfTotem SpawnTotem(int kind, Vector3 at, Player me, float seconds)
        {
            GameObject prefab = G23DRt.prefabs[kind];
            if (prefab == null || ZNet.instance == null) return null;
            Vector3 mine = me.transform.position;
            GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.Euler(0f, YawTo(at.x, at.z, mine.x, mine.z), 0f));
            SenfTotem t = go.GetComponent<SenfTotem>();
            ZNetView nv = go.GetComponent<ZNetView>();
            if (t == null || nv == null || !nv.IsValid()) { UnityEngine.Object.Destroy(go); return null; }
            t.Mine = true;
            ZDO zdo = nv.GetZDO();
            zdo.Set(TotemOwnerKey, me.GetPlayerID());
            zdo.Set(TotemUntilKey, TotemClock() + (long)(seconds * 1000f) + TotemSlackMs);
            return t;
        }

        static void SetTotemUntil(SenfTotem t, float seconds)
        {
            ZNetView nv = t != null ? t.GetComponent<ZNetView>() : null;
            if (nv == null || !nv.IsValid() || !nv.IsOwner() || ZNet.instance == null) return;
            nv.GetZDO().Set(TotemUntilKey, TotemClock() + (long)(seconds * 1000f) + TotemSlackMs);
        }

        static void DestroyTotem(SenfTotem t)
        {
            if (t == null) return;
            try
            {
                ZNetView nv = t.GetComponent<ZNetView>();
                if (nv != null && nv.IsValid())
                {
                    if (!nv.IsOwner()) nv.ClaimOwnership();
                    nv.Destroy();
                }
                else UnityEngine.Object.Destroy(t.gameObject);
            }
            catch (Exception e) { Fail("Fallen und Totems (Abbau)", e); }
        }

        // Boden unter einem Punkt: Strahl von knapp darueber nach unten (nicht von weit oben, sonst stuende das Objekt in Hoehlen
        // und Dungeons auf dem Dach); eigene Objekte zaehlen nicht.
        static Vector3 GroundAt(Vector3 p)
        {
            try
            {
                if (G23DRt.groundMask == 0) G23DRt.groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
                float best = float.MaxValue;
                Vector3 at = p;
                foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up, Vector3.down, 30f, G23DRt.groundMask))
                {
                    if (h.collider == null || h.collider.isTrigger || h.distance >= best) continue;
                    if (h.collider.GetComponentInParent<SenfTotem>() != null) continue;
                    best = h.distance;
                    at = h.point;
                }
                return at;
            }
            catch (Exception) { return p; }
        }

        // Platz neben einem Ziel, zum Werfer hin
        static Vector3 Beside(Vector3 target, Vector3 caster, float step)
        {
            float x, z;
            StepToward(target.x, target.z, caster.x, caster.z, step, out x, out z);
            return new Vector3(x, target.y, z);
        }

        static string M1(float v) { return v.ToString("0.#", Inv); }

        // ---------------------------------------------------------------- Gleipnir Snare (aus RunOwn)

        static void Gleipnir(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            if (!snareOn || G23DRt.prefabs[0] == null) { WarnOnce("snare-off", SnareName + ": Prefab oder PoV-Bindung fehlt, der Effekt legt nichts."); return; }
            Vector3 pos = GroundAt(EvPos(ev));
            int limit = Mathf.Clamp(Mathf.RoundToInt(P(def, "limit")), 1, 8);
            var mineNow = new List<SnareState>();
            foreach (SnareState o in G23DRt.snares) if (ReferenceEquals(o.Me, me)) mineNow.Add(o);
            for (int i = 0; mineNow.Count - i >= limit; i++) EndSnare(mineNow[i], "ersetzt");
            var d = new HitData.DamageTypes();
            d.m_pierce = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            Heart(ref d, mods, me, self);
            float seconds = Mathf.Clamp(P(def, "duration"), 1f, 120f);
            SenfTotem obj = SpawnTotem(0, pos, me, seconds);
            if (obj == null) { WarnOnce("snare-spawn", SnareName + ": das Objekt liess sich nicht anlegen."); return; }
            var s = new SnareState
            {
                Obj = obj, Pos = pos, Until = Time.time + seconds, Reach = Mathf.Max(0.3f, P(def, "trigger")), Hold = Mathf.Clamp(P(def, "hold"), 0.5f, 10f),
                D = d, Node = e, Me = me, Rank = rank
            };
            G23DRt.snares.Add(s);
            int have = 0;
            foreach (SnareState o in G23DRt.snares) if (ReferenceEquals(o.Me, me)) have++;
            Wave(CueSporeBorn, pos + Vector3.up * 0.3f, 0.8f, false);
            log.LogInfo("[Gem-Diag] " + SnareName + " L" + rank + ": Weg Zauber ueber Trigger (Falle gelegt, " + have + " von " + limit + "), wartet " + M1(seconds) +
                        " s, schnappt ab " + M1(s.Reach) + " m, Treffer 0, Schaden " + M1(d.GetTotalDamage()) + " Stich beim Zuschnappen, haelt " + M1(s.Hold) + " s, " + EffectCost(e));
        }

        static void SnareTick()
        {
            float now = Time.time;
            for (int i = G23DRt.snares.Count - 1; i >= 0; i--)
            {
                SnareState s = G23DRt.snares[i];
                if (s.Obj == null) { G23DRt.snares.RemoveAt(i); SnareEndDiag(s, "Objekt weg"); continue; }
                if (s.Me == null || s.Me.IsDead() || !ReferenceEquals(s.Me, Player.m_localPlayer) || now > s.Until || !Tier23On(GleipnirId))
                { EndSnare(s, s.Shut ? "losgelassen" : "abgelaufen"); continue; }
                if (s.Shut || now < s.Next) continue;
                s.Next = now + SnareStep;
                Character c = TouchingFoe(s.Pos + Vector3.up * 0.2f, s.Reach, s.Me);
                if (c != null) Snap(s, c);
            }
        }

        static void Snap(SnareState s, Character c)
        {
            s.Shut = true;
            s.Until = Time.time + s.Hold; // die Falle bleibt zu, solange sie haelt
            SetTotemUntil(s.Obj, s.Hold);
            bool boss = c.IsBoss();
            float slow = SnareSlow(boss, mImmobilize != null);
            // jeder Teil fuer sich: scheitert der Treffer bei PoV, haelt die Falle trotzdem
            try { mDeal.Invoke(null, new object[] { c, s.Me, s.D, s.Pos, s.Node, 0f, false }); }
            catch (Exception e) { Fail(SnareName + " (Treffer)", e); }
            bool bled = false;
            if (mOpenWound != null && s.D.m_pierce > 0f)
            {
                try { mOpenWound.Invoke(null, new object[] { c, s.D.m_pierce, s.Me }); bled = true; }
                catch (Exception e) { Fail(SnareName + " (Blutung)", e); }
            }
            string held;
            if (slow <= 0f)
            {
                mImmobilize.Invoke(null, new object[] { c, s.Me, s.Hold });
                held = "festgehalten " + M1(s.Hold) + " s (PoV Immobilize)";
            }
            else
            {
                SendSlow(c, s.Hold, slow);
                held = (boss ? "Boss nur verlangsamt" : "verlangsamt (PoV Immobilize fehlt)") + " auf " + Pct(slow) + " Tempo fuer " + M1(s.Hold) + " s";
            }
            Wave(CueSlamImpact, s.Pos + Vector3.up * 0.3f, 1f, false);
            GemDiag(SnareName, s.Rank, "Falle schnappt zu (" + Utils.GetPrefabName(c.gameObject) + " auf " + M1(s.Reach) + " m, " + held + ", Blutung " +
                    (bled ? "ueber PoV Combat.OpenWound" : "AUS") + ")", 1, s.D.GetTotalDamage(), "Kosten beim Legen bezahlt");
        }

        static void EndSnare(SnareState s, string why)
        {
            G23DRt.snares.Remove(s);
            DestroyTotem(s.Obj);
            SnareEndDiag(s, why);
        }

        static void SnareEndDiag(SnareState s, string why)
        {
            if (!s.Shut) GemDiag(SnareName, s.Rank, "Ende ohne Zuschnappen (" + why + ")", 0, 0f, null);
        }

        // Tempo-Faktor beim Besitzer des Gegners
        static void SendSlow(Character c, float seconds, float factor)
        {
            if (c == null) return;
            if (c.IsOwner()) { SetSlow(c, seconds, factor); return; }
            ZDO zdo = zoneZdo != null ? zoneZdo(c) : null;
            EnsureRpc23D();
            if (zdo == null || ZRoutedRpc.instance == null) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), SlowRpc, new object[] { c.GetZDOID(), seconds, factor });
        }

        static void SetSlow(Character c, float seconds, float factor)
        {
            G23DRt.slows[c] = new SlowState { Until = Time.time + Mathf.Clamp(seconds, 0f, 10f), Factor = Mathf.Clamp(factor, SnareRootSlow, 1f) };
            slowCount = G23DRt.slows.Count;
        }

        // Empfaenger: nur Gegner (nie Spieler oder Zahme), nur beim Besitzer
        static void OnSnareSlow(long sender, ZDOID id, float seconds, float factor)
        {
            try
            {
                if (id.IsNone()) return;
                Character t = null;
                foreach (Character c in Character.GetAllCharacters()) // ZNetScene.FindInstance zieht SoftReferenceableAssets nach sich
                    if (c != null && c.GetZDOID() == id) { t = c; break; }
                if (t == null || t.IsDead() || !IsPlayerFoe(t) || !t.IsOwner()) return;
                SetSlow(t, seconds, factor);
            }
            catch (Exception e) { Fail(SnareName + " (RPC)", e); }
        }

        // Bei jedem Client anmelden (Empfaenger), nicht erst beim ersten Senden
        static void EnsureRpc23D()
        {
            ZRoutedRpc r = ZRoutedRpc.instance;
            if (r == null || ReferenceEquals(r, rpc23DOn)) return;
            r.Register<ZDOID, float, float>(SlowRpc, OnSnareSlow);
            rpc23DOn = r;
        }

        // Postfix an SEMan.ApplyStatusEffectSpeedMods (laeuft beim Besitzer des Gegners), wie PoVs Curses/Slow
        static void SnareSlowPostfix(Character ___m_character, ref float speed)
        {
            if (slowCount == 0 || ___m_character == null) return;
            SlowState s;
            if (!G23DRt.slows.TryGetValue(___m_character, out s)) return;
            if (Time.time > s.Until) { G23DRt.slows.Remove(___m_character); slowCount = G23DRt.slows.Count; return; }
            speed *= s.Factor;
        }

        static void SlowSweep()
        {
            if (slowCount == 0 || Time.time < slowSweep) return;
            slowSweep = Time.time + 5f;
            var gone = new List<Character>();
            foreach (KeyValuePair<Character, SlowState> kv in G23DRt.slows) if (kv.Key == null || Time.time > kv.Value.Until) gone.Add(kv.Key);
            foreach (Character c in gone) G23DRt.slows.Remove(c);
            slowCount = G23DRt.slows.Count;
        }

        // ---------------------------------------------------------------- Nithing Pole (aus RunOwn)

        static void NithingPole(object e, object ev, Player me, object def, object mods, int rank)
        {
            if (!poleOn || G23DRt.prefabs[1] == null) { WarnOnce("pole-off", PoleName + ": Prefab fehlt, der Effekt stellt nichts."); return; }
            if (G23DRt.pole != null) EndPole(G23DRt.pole, "ersetzt"); // eine zur Zeit
            Vector3 pos = EvPos(ev);
            Character t = fEvTarget != null ? fEvTarget.GetValue(ev) as Character : null;
            if (t != null && !t.IsDead()) pos = Beside(pos, me.transform.position, t.GetRadius() + 1f);
            pos = GroundAt(pos);
            float seconds = Mathf.Clamp(P(def, "duration"), 1f, 60f), radius = Radius(e, P(def, "radius"));
            float share = FxNow(def, "life", rank, mods, e, null), life = PoleLife(share, me.GetMaxHealth());
            SenfTotem obj = SpawnTotem(1, pos, me, seconds);
            if (obj == null) { WarnOnce("pole-spawn", PoleName + ": das Objekt liess sich nicht anlegen."); return; }
            ZDO zdo = obj.GetComponent<ZNetView>().GetZDO();
            zdo.Set(TotemRadiusKey, radius);
            zdo.Set(TotemMaxKey, life);
            zdo.Set(TotemLifeKey, life);
            obj.Radius = radius;
            G23DRt.drawn.Clear();
            G23DRt.pole = new PoleState { Obj = obj, Pos = pos, Until = Time.time + seconds, Life = life, Rank = rank, Me = me };
            int foes = mEnemiesNear != null ? FoesNear(pos, radius, me, null).Count : 0;
            Wave(CueCryRoar, pos + Vector3.up * 2f, 1.2f, false);
            log.LogInfo("[Gem-Diag] " + PoleName + " L" + rank + ": Weg Zauber ueber Trigger (Neidstange gestellt), " + foes + " Gegner im Umkreis von " + M1(radius) +
                        " m, Treffer 0, Schaden 0, haelt " + M1(life) + " aus (" + Pct(share) + " von " + M1(me.GetMaxHealth()) + " Leben), " + M1(seconds) + " s, " + EffectCost(e));
        }

        static void PoleTick()
        {
            PoleState p = G23DRt.pole;
            if (p == null) return;
            if (p.Obj == null) { G23DRt.pole = null; PoleEndDiag(p, "Objekt weg"); return; }
            if (p.Me == null || p.Me.IsDead() || !ReferenceEquals(p.Me, Player.m_localPlayer) || Time.time > p.Until || !Tier23On(PoleId)) EndPole(p, "abgelaufen");
        }

        // Beim Besitzer der Stange (dem Werfer): Treffer eines Gegners abziehen
        internal static void PoleHit(SenfTotem t, float dmg)
        {
            try
            {
                PoleState p = G23DRt.pole;
                if (p == null || !ReferenceEquals(p.Obj, t) || !(dmg > 0f)) return;
                p.Taken += Mathf.Min(dmg, 100000f);
                p.Hits++;
                ZNetView nv = t.GetComponent<ZNetView>();
                if (nv != null && nv.IsValid()) nv.GetZDO().Set(TotemLifeKey, Mathf.Max(0f, p.Life - p.Taken));
                if (p.Taken >= p.Life) EndPole(p, "zerstoert");
            }
            catch (Exception e) { Fail(PoleName + " (Treffer)", e); }
        }

        static void EndPole(PoleState p, string why)
        {
            if (ReferenceEquals(G23DRt.pole, p)) G23DRt.pole = null;
            Vector3 at = p.Pos + Vector3.up * 1.5f;
            DestroyTotem(p.Obj);
            Wave(CueGemEcho, at, 0.9f, false);
            PoleEndDiag(p, why);
        }

        static void PoleEndDiag(PoleState p, string why)
        {
            log.LogInfo("[Gem-Diag] " + PoleName + " L" + p.Rank + ": Weg Ende (" + why + "), Treffer " + p.Hits + " eingesteckt, Schaden " + M1(p.Taken) + " von " +
                        M1(p.Life) + " ausgehalten, " + G23DRt.drawn.Count + " Gegner bei diesem Spieler umgelenkt, Kosten beim Stellen bezahlt");
            G23DRt.drawn.Clear();
        }

        internal static string TotemHoverText(SenfTotem t)
        {
            try
            {
                ZNetView nv = t != null ? t.GetComponent<ZNetView>() : null;
                if (nv == null || !nv.IsValid()) return PoleName;
                ZDO zdo = nv.GetZDO();
                float max = zdo.GetFloat(TotemMaxKey, 0f), life = zdo.GetFloat(TotemLifeKey, 0f);
                return max > 0f ? PoleName + "\n" + Mathf.CeilToInt(life) + " / " + Mathf.CeilToInt(max) : PoleName;
            }
            catch (Exception) { return PoleName; }
        }

        // Naechste Neidstange, in deren Umkreis der Punkt liegt
        static SenfTotem PoleNear(Vector3 pos)
        {
            SenfTotem best = null;
            float bestSq = float.MaxValue;
            foreach (SenfTotem t in G23DRt.poles)
            {
                if (t == null || t.Target == null || !(t.Radius > 0f)) continue;
                float sq = (t.transform.position - pos).sqrMagnitude;
                if (sq <= t.Radius * t.Radius && sq < bestSq) { bestSq = sq; best = t; }
            }
            return best;
        }

        // Prefix an MonsterAI.UpdateTarget (laeuft beim Besitzer des Gegners): steht eine Neidstange in Reichweite, ist sie das
        // Ziel. Dieselben Felder wie PoVs Provoke/Target, nur mit dem statischen Ziel statt eines Characters; der Timer haelt
        // Valheims eigene Zielsuche an, solange die Stange steht. Zahme, Spieler und friedliche Kreaturen bleiben unberuehrt.
        static void PoleTargetPrefix(MonsterAI __instance, Character ___m_character, ref Character ___m_targetCreature, ref StaticTarget ___m_targetStatic,
                                     ref float ___m_updateTargetTimer)
        {
            if (poleCount == 0 || __instance == null || ___m_character == null) return; // ohne Stange nichts anfassen (laeuft je Gegner und Frame)
            try
            {
                Player me = Player.m_localPlayer;
                if (me == null || ___m_character.IsDead() || !Foe(me, ___m_character)) return;
                SenfTotem pole = PoleNear(___m_character.transform.position);
                if (pole == null) return;
                ___m_targetStatic = pole.Target;
                ___m_targetCreature = null;
                if (___m_updateTargetTimer < 0.5f) ___m_updateTargetTimer = 0.5f;
                if (mSetAlerted != null && !__instance.IsAlerted()) mSetAlerted.Invoke(__instance, new object[] { true });
                PoleState p = G23DRt.pole;
                if (p != null && ReferenceEquals(p.Obj, pole)) G23DRt.drawn.Add(___m_character);
            }
            catch (Exception e) { Fail(PoleName + " (Ziel)", e); }
        }

        // ---------------------------------------------------------------- Runestone (Trigger, Ereignis 115)

        // Arbeitender Runestone-Knoten des eigenen Spielers mit mindestens einem Zauber daneben (der hoechste Rang gilt)
        static object FindRuneNode(out object def, out int rank)
        {
            def = null; rank = 0;
            object scheme = mSchemeGet.Invoke(null, null);
            var nodes = scheme != null ? fSchemeNodes.GetValue(scheme) as IDictionary : null;
            if (nodes == null) return null;
            if (mOverCap != null && (bool)mOverCap.Invoke(scheme, null)) return null;
            object best = null;
            foreach (object n in nodes.Values)
            {
                if (n == null || Convert.ToInt32(fNodeState.GetValue(n)) != StateWorking) continue;
                object gi = nodeGem(n);
                object d = gi != null ? giDef(gi) : null;
                if (d == null || defId(d) != RunestoneId) continue;
                var effects = fNodeEffects != null ? fNodeEffects.GetValue(n) as IList : null;
                if (fNodeEffects != null && (effects == null || effects.Count == 0)) continue;
                int r = EffRank(gi);
                if (best == null || r > rank) { best = n; def = d; rank = r; }
            }
            return best;
        }

        // Eigener direkter Treffer: Waffentreffer oder direkter Gem-Treffer, kein Nachschlag und kein Schaden ueber Zeit
        static bool OwnDirectHit(HitData hit)
        {
            if (mEchoIs != null && (bool)mEchoIs.Invoke(null, new object[] { hit })) return false;
            if (hit.m_skill != Skills.SkillType.None) return true;
            if (Time.time < runeGemQuiet) return false; // Nachzuegler der Zauber des alten Steins stellen keinen neuen
            return mIsDirectHit != null && (bool)mIsDirectHit.Invoke(null, new object[] { hit });
        }

        // Abzug fuer einen Treffer, der aus einem vom Stein ausgeloesten Zauber stammt (0 = keiner)
        static float RuneLessOf(HitData hit)
        {
            if (inRunePeriodic) return 0f; // schon an DealPeriodic gekuerzt
            object node = NodeOfHit(hit);
            if (node != null)
            {
                object gi = nodeGem(node);
                string iid = gi != null ? giIid(gi) : null;
                float less;
                return iid != null && runeLess.TryGetValue(iid, out less) ? less : 0f;
            }
            // ohne Knoten am Treffer: nur, waehrend der Stein gerade ausloest, und nur Gem-Treffer
            return runeCasting && hit.m_skill == Skills.SkillType.None ? runeCastLess : 0f;
        }

        // Prefix an Character.Damage (Prioritaet 300, beim Angreifer): Abzug fuer Zauber des Steins; sonst stellt der erste
        // eigene Treffer den Stein, wenn keiner steht (im naechsten Update, nicht im Treffer).
        static void Rune23Prefix(Character __instance, HitData hit)
        {
            if (!stoneOn || !TriggersOn || inCopy23 || __instance == null || hit == null || __instance is Player) return;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead()) return;
            try
            {
                if (hit.m_attacker != me.GetZDOID()) return;
                if (runeCasting || runeLess.Count > 0)
                {
                    float less = RuneLessOf(hit);
                    if (less > 0f)
                    {
                        float before = hit.m_damage.GetTotalDamage();
                        hit.m_damage.Modify(RuneFactor(less));
                        StoneState st = G23DRt.stone;
                        if (st != null) st.Cut += before - hit.m_damage.GetTotalDamage();
                        return;
                    }
                }
                if (runePlacing || G23DRt.stone != null || Time.time < runeNextTry || !Tier23On(RunestoneId)) return;
                if (!BaseAI.IsEnemy(me, __instance) || !OwnDirectHit(hit)) return;
                runePlacing = true;
                Character target = __instance;
                Vector3 at = __instance.transform.position;
                float body = __instance.GetRadius();
                gems22Pending.Add(delegate { runePlacing = false; PlaceStone(me, target, at, body); });
            }
            catch (Exception e) { Fail(StoneName + " (Treffer)", e); }
        }

        // Einmal, beim ersten eigenen Stein: ab dann kann der Mittelpunkt des eigenen Spielers fuer einen Fire-Aufruf am Stein liegen.
        // Spaet einhaengen geht, weil Mono die Funktion nicht in ihre Aufrufer einbettet (20 Byte IL, die Grenze ist "unter 20").
        static void EnsureOriginPatch()
        {
            if (originPatched || d23Harmony == null || mCenterPoint == null) return;
            originPatched = true;
            try { d23Harmony.Patch(mCenterPoint, null, Hm("StoneOriginPostfix")); }
            catch (Exception e) { WarnOnce("stone-origin", StoneName + ": Zauber starten beim Spieler statt am Stein (" + e.GetType().Name + ": " + e.Message + ")."); }
        }

        static void PlaceStone(Player me, Character target, Vector3 at, float body)
        {
            try
            {
                if (G23DRt.stone != null || me == null || me.IsDead() || !ReferenceEquals(me, Player.m_localPlayer)) return;
                runeNextTry = Time.time + 1f; // ohne Gem oder Prefab nicht bei jedem Treffer wieder suchen
                if (G23DRt.prefabs[2] == null) { WarnOnce("stone-off", StoneName + ": Prefab fehlt, der Trigger stellt nichts."); return; }
                object def; int rank;
                object node = FindRuneNode(out def, out rank);
                if (node == null) return;
                EnsureOriginPatch();
                Vector3 pos = GroundAt(Beside(at, me.transform.position, body + 0.6f));
                float seconds = Mathf.Clamp(P(def, "duration"), 1f, 120f);
                SenfTotem obj = SpawnTotem(2, pos, me, seconds);
                if (obj == null) { WarnOnce("stone-spawn", StoneName + ": das Objekt liess sich nicht anlegen."); return; }
                var s = new StoneState { Obj = obj, Pos = pos, Top = pos + Vector3.up * (StoneHeight * 0.85f), Until = Time.time + seconds, Me = me, Rank = rank };
                ReadStone(s, def, rank, node);
                s.Next = Time.time + s.Every;
                G23DRt.stone = s;
                Wave(CueGemCurse, s.Top, 1f, false);
                log.LogInfo("[Gem-Diag] " + StoneName + " L" + rank + ": Weg erster eigener Treffer (" + (target != null ? Utils.GetPrefabName(target.gameObject) : "?") +
                            "), Stein gestellt fuer " + M1(seconds) + " s, alle " + M1(s.Every) + " s ein Zauber auf den naechsten Gegner in " + M1(s.Radius) +
                            " m, Treffer 0, Schaden 0, Zauber mit " + Pct(s.Less) + " weniger Schaden, Kosten je Zauber bei PoV");
            }
            catch (Exception e) { Fail(StoneName + " (Stellen)", e); }
        }

        static void ReadStone(StoneState s, object def, int rank, object node)
        {
            s.Rank = rank;
            s.Every = Mathf.Clamp(P(def, "every"), 0.3f, 10f);
            s.Radius = Mathf.Max(1f, P(def, "radius"));
            s.Less = Mathf.Clamp(FxNow(def, "less", rank, null, node, null), 0f, 0.95f);
        }

        static void StoneTick()
        {
            StoneState s = G23DRt.stone;
            float now = Time.time;
            if (s == null)
            {
                if (runeLess.Count > 0 && now > runeMarksUntil) runeLess.Clear();
                return;
            }
            if (s.Obj == null) { G23DRt.stone = null; StoneEnd(s, "Objekt weg"); return; }
            if (s.Me == null || s.Me.IsDead() || !ReferenceEquals(s.Me, Player.m_localPlayer) || now > s.Until || !Tier23On(RunestoneId)) { EndStone(s, "abgelaufen"); return; }
            if (now < s.Next) return;
            object def; int rank;
            object node = FindRuneNode(out def, out rank);
            if (node == null) { EndStone(s, "Gem nicht mehr auf dem Board"); return; }
            ReadStone(s, def, rank, node);
            s.Next = now + s.Every;
            s.Pulses++;
            Character c = NearestFoe(s.Pos, s.Radius, s.Me);
            if (c == null)
            {
                if (!s.Idle) log.LogInfo("[Gem-Diag] " + StoneName + " L" + s.Rank + ": Weg Puls " + s.Pulses + ", kein Gegner in " + M1(s.Radius) + " m, Treffer 0, Schaden 0, Kosten -");
                s.Idle = true;
                return;
            }
            s.Idle = false;
            object ev = NewEvent(EvRunestone, s.Me);
            fEvTarget.SetValue(ev, c);
            fEvPos.SetValue(ev, c.transform.position);
            fEvBoss.SetValue(ev, c.IsBoss());
            fEvAction.SetValue(ev, Time.frameCount);
            float dist = Vector3.Distance(s.Pos, c.transform.position), cutBefore = s.Cut;
            // nur fuer diesen einen Aufruf: Zauber starten an der Spitze des Steins (StoneOriginPostfix), ihr Schaden ist gekuerzt
            runeRuns = 0;
            runeCastLess = s.Less;
            G23DRt.origin = s.Top;
            G23DRt.originFor = s.Me;
            originFrame = Time.frameCount;
            runeCasting = true;
            try { mFire.Invoke(null, new[] { ev }); }
            catch (Exception e) { Fail(StoneName, e); }
            finally { runeCasting = false; G23DRt.originFor = null; originFrame = -1; }
            s.Casts += runeRuns;
            if (runeRuns > 0) Wave(CueGemEcho, s.Top, 0.7f, false);
            log.LogInfo("[Gem-Diag] " + StoneName + " L" + s.Rank + ": Weg Puls " + s.Pulses + " (alle " + M1(s.Every) + " s), Ziel " + Utils.GetPrefabName(c.gameObject) +
                        " in " + M1(dist) + " m, " + (runeRuns > 0 ? runeRuns + " Zauber vom Stein ausgeloest" : "kein Zauber (PoV: Kosten, Ruhezeit oder kein Zauber daneben)") +
                        ", Treffer sofort gekuerzt um " + M1(s.Cut - cutBefore) + " Schaden (" + Pct(s.Less) + " weniger), Kosten je Zauber bei PoV");
        }

        static void EndStone(StoneState s, string why)
        {
            if (ReferenceEquals(G23DRt.stone, s)) G23DRt.stone = null;
            DestroyTotem(s.Obj);
            StoneEnd(s, why);
        }

        static void StoneEnd(StoneState s, string why)
        {
            runeMarksUntil = Time.time + RuneMarkTime; // Geschosse und Flaechen der letzten Zauber bleiben noch gekuerzt
            runeGemQuiet = Time.time + StoneGemQuiet;
            log.LogInfo("[Gem-Diag] " + StoneName + " L" + s.Rank + ": Weg Ende (" + why + "), " + s.Pulses + " Pulse, " + s.Casts + " Zauber ausgeloest, Treffer -, Schaden der Zauber um " +
                        M1(s.Cut) + " gekuerzt (" + Pct(s.Less) + " weniger), Kosten je Zauber bei PoV");
        }

        // Prefix an GemRuntime.Run (vor allen anderen): merkt das Gem, das der Stein ausloest. Loest etwas anderes dasselbe Gem aus
        // (anderer Trigger), faellt die Marke weg. Twin Echo wiederholt den Lauf mit demselben Ereignis und bleibt gekuerzt.
        static void RuneRunPrefix(object e, object ev)
        {
            if (!runeCasting && runeLess.Count == 0) return;
            try
            {
                if (e == null || ev == null || fEvCustom == null) return;
                object gi = nodeGem(e);
                string iid = gi != null ? giIid(gi) : null;
                if (iid == null) return;
                if (fEvCustom.GetValue(ev) as string == RunestoneId)
                {
                    runeLess[iid] = runeCastLess;
                    if (runeCasting) runeRuns++;
                }
                else runeLess.Remove(iid);
            }
            catch (Exception ex) { Fail(StoneName + " (Run)", ex); }
        }

        // Prefix an SpellGems.Run: PoVs Zauber von Hand laufen nicht ueber GemRuntime.Run (SpellGems/Cast ruft Run mit
        // triggered = false). Wirkt der Spieler dasselbe Gem selbst, faellt die Marke des Steins weg: sein Zauber trifft voll.
        static void RuneHandPrefix(object e, bool triggered)
        {
            if (triggered || runeLess.Count == 0 || e == null) return;
            try
            {
                object gi = nodeGem(e);
                string iid = gi != null ? giIid(gi) : null;
                if (iid != null) runeLess.Remove(iid);
            }
            catch (Exception ex) { Fail(StoneName + " (Handzauber)", ex); }
        }

        // Postfix an Character.GetCenterPoint: waehrend der Stein ausloest, ist der Mittelpunkt des eigenen Spielers die Spitze
        // des Steins. PoVs ausgeloeste Zauber nehmen ihn als Ursprung. Der Frame-Vergleich schliesst aus, dass die Marke haengen bleibt.
        static void StoneOriginPostfix(Character __instance, ref Vector3 __result)
        {
            if (!runeCasting) return;
            if (originFrame != Time.frameCount || !ReferenceEquals(__instance, G23DRt.originFor)) return;
            __result = G23DRt.origin;
        }

        // Prefix/Finalizer an GemHits.DealPeriodic (ab PoV 7.2 mit Knoten): Schaden ueber Zeit der Zauber des Steins
        static void RunePeriodicPrefix(ref HitData.DamageTypes d, object e)
        {
            if (runeLess.Count == 0 || e == null) return;
            try
            {
                object gi = nodeGem(e);
                string iid = gi != null ? giIid(gi) : null;
                float less;
                if (iid == null || !runeLess.TryGetValue(iid, out less) || !(less > 0f)) return;
                float before = d.GetTotalDamage();
                d.Modify(RuneFactor(less));
                inRunePeriodic = true;
                StoneState st = G23DRt.stone;
                if (st != null) st.Cut += before - d.GetTotalDamage();
            }
            catch (Exception ex) { Fail(StoneName + " (Schaden ueber Zeit)", ex); }
        }

        static void RunePeriodicFinalizer() { inRunePeriodic = false; }

        // ---------------------------------------------------------------- Update (aus Gems23Tick)

        static void Gems23DTick()
        {
            if (!d23Ok) return;
            try
            {
                EnsureRpc23D();
                SlowSweep();
                if (Player.m_localPlayer == null)
                {
                    // abgemeldet oder tot: was noch steht, abbauen (nach dem Abmelden ist es mit der Szene schon weg), Zustand leeren
                    if (G23DRt.snares.Count == 0 && G23DRt.pole == null && G23DRt.stone == null) return;
                    foreach (SnareState s in G23DRt.snares) DestroyTotem(s.Obj);
                    if (G23DRt.pole != null) DestroyTotem(G23DRt.pole.Obj);
                    if (G23DRt.stone != null) DestroyTotem(G23DRt.stone.Obj);
                    G23DRt.snares.Clear(); G23DRt.pole = null; G23DRt.stone = null; G23DRt.drawn.Clear(); runeLess.Clear(); runePlacing = false;
                    log.LogInfo("[Gem-Diag] Fallen und Totems: Weg Ende (Spieler weg oder tot), alle eigenen Objekte abgebaut, Treffer 0, Schaden 0, Kosten -");
                    return;
                }
                if (G23DRt.snares.Count > 0) SnareTick();
                PoleTick();
                StoneTick();
            }
            catch (Exception e) { Fail("Skill-Gems 2.3 Stufe D Update", e); }
        }
    }
}

// PoV Gem Extensions 1.6.0, Stufe 5 (Wuensche des Nutzers 03.12.2026): Geisterwaffen.
// - E3 Einherjar Blades: Geisterschwerter kreisen um den Traeger und stossen auf Gegner zu (Schaden ueber GemHits.Deal, seit
//   2.0.1/1.6.1 mit den Schadensarten der Waffe wie Sterne und Pfeile; bis 2.0.0/1.6.0 reiner Geistschaden, gegen die in
//   PoV 6.0.16 geist-immunen Gegner also 0; Fehlermeldung des Nutzers 04.12.2026).
// - Wraith Stars: Geister-Wurfsterne als Valheim-Projektile ueber PoVs GemRuntime.Shoot (Supports, Branching, Pierce wie PoV).
// - Phantom Bows: Geisterboegen neben dem Traeger schiessen Geisterpfeile ueber GemRuntime.Shoot.
// - Supports Thousand Edges (mehr Sterne) und Phantom Host (mehr Boegen und Pfeile), beide mit weniger Schaden je Geschoss.
// Modelle aus model\src\GhostDesigns.cs (dieselbe Quelle wie die Vorschau), hier als Unity-Mesh gebaut (x gespiegelt,
// Wicklung nach der Normalen). Material: Kopie eines deckenden Vanilla-Materials (Regel wie Recycler 1.2.0: kein Schnee-,
// Transparent- oder Partikel-Shader, nie blind der erste Renderer) mit blaeulichem Leuchten.
// Mehrspieler: Schwerter und Boegen sind vernetzte Objekte (ZNetView + ZSyncTransform) des Werfers; Bewegung und Schaden
// rechnet nur der Besitzer, die anderen sehen die synchronisierte Lage. Sterne und Pfeile sind vernetzt wie jeder Pfeil.
// 2.0.0 (PoV 7): Sterne und Pfeile sind aetherische Projektile ueber Valheiman.Api.Projectiles.MakeEthereal (Schaden bleibt
// wie in 1.6, siehe EtherealShot); Schwerter und Boegen bekommen PoVs aetherische Optik (EtherealLook), die Gems den Tag Ethereal.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public class SenfGhostWeapon : MonoBehaviour
    {
        public int Kind; // 0 Schwert, 1 Bogen
        internal Player Me;
        internal object Node;
        internal HitData.DamageTypes D;
        internal float Until, Radius, Next, Angle, Scale = 1f, LungeUntil, Scan;
        internal int Slot, Arrows, Phase;
        internal bool Echo;
        internal Character Target;
        ZNetView nview;

        void Awake() { nview = GetComponent<ZNetView>(); Angle = UnityEngine.Random.value * 360f; }

        void Update()
        {
            if (nview == null || !nview.IsValid() || !nview.IsOwner()) return;
            if (Me == null || Me.IsDead() || !ReferenceEquals(Me, Player.m_localPlayer) || Time.time > Until)
            {
                PoVGemLevelsPlugin.GhostGone(this);
                nview.Destroy();
                return;
            }
            try { if (Kind == 0) PoVGemLevelsPlugin.BladeTick(this); else PoVGemLevelsPlugin.BowTick(this); }
            catch (Exception e) { PoVGemLevelsPlugin.GhostFail(e); Until = 0f; }
        }

        void OnDestroy() { PoVGemLevelsPlugin.GhostGone(this); }
    }

    public class SenfGhostSpin : MonoBehaviour
    {
        public float Speed = 900f;
        void Update() { transform.Rotate(0f, Speed * Time.deltaTime, 0f, Space.Self); }
    }

    public partial class PoVGemLevelsPlugin
    {
        const string BladesId = "senf-einherjar-blades", StarsId = "senf-wraith-stars", BowsId = "senf-phantom-bows";
        const string BladePrefab = "Senf_GhostBlade", BowPrefab = "Senf_GhostBow", StarPrefab = "Senf_WraithStar", ArrowPrefab = "Senf_GhostArrow";
        const float StarSpeed = 28f, ArrowSpeed = 50f, BladeOrbit = 1.2f;
        // 2.0.2 (Wunsch des Nutzers 04.12.2026, "die brauchen zu lange um einen Gegner anzugreifen"). Vorher: erster Stoss
        // 0,4 s + 0,3 s je weiteres Schwert, 1,2 s zwischen zwei Stoessen und erst zurueck auf die Kreisbahn, Zielsuche 2x je
        // Sekunde, Stoss 16 m/s, Rueckweg 12 m/s. Jetzt: 0,1 s + 0,1 s, 0,5 s, Stoss direkt aus dem Rueckweg, 4x je Sekunde,
        // 24 m/s und 18 m/s.
        const float BladeFirst = 0.1f, BladeStagger = 0.1f, BladeEvery = 0.5f, BladeIdleScan = 0.25f, BladeLunge = 24f, BladeReturn = 18f;
        const int MaxStars = 8, MaxArrows = 3;
        static GameObject bladePrefab, bowPrefab, starPrefab, arrowPrefab;
        static Material ghostMat, ghostCoreMat;
        static Mesh[] ghostMeshes; // je Modell einmal (Relog baut nur die Prefabs neu); Unity-Typ, erst bei Bedarf anlegen
        static List<SenfGhostWeapon> liveBlades, liveBows; // Unity-Typen: erst in InitGhosts anlegen (offline nicht ladbar)
        static string ghostShader = "?";
        static bool ghostsOk;

        internal static void GhostFail(Exception e) { Fail("Geisterwaffen", e); }

        internal static void GhostGone(SenfGhostWeapon w)
        {
            if (liveBlades != null) { if (liveBlades.Remove(w)) Renumber(liveBlades); }
            if (liveBows != null) { if (liveBows.Remove(w)) Renumber(liveBows); }
        }

        static void Renumber(List<SenfGhostWeapon> live) { for (int i = 0; i < live.Count; i++) if (live[i] != null) live[i].Slot = i; }

        // ---------------------------------------------------------------- Effekte (aus RunOwn)

        // Schaden mit den Schadensarten der getragenen Waffe, zusammen = Anteil x Waffen-Grundschaden (wie PoVs WeaponBase)
        static HitData.DamageTypes WeaponTyped(Player me, object ev, float amount)
        {
            var w = fEvWeapon != null ? fEvWeapon.GetValue(ev) as ItemDrop.ItemData : null;
            if (w == null) w = me.GetCurrentWeapon();
            return TypedLike(w != null ? w.GetDamage() : new HitData.DamageTypes(), amount);
        }

        // Rein (offline getestet, GhostDamageTest): amount auf die Kampf-Schadensarten von weapon verteilt; ohne Kampfschaden stumpf
        internal static HitData.DamageTypes TypedLike(HitData.DamageTypes weapon, float amount)
        {
            var d = weapon;
            d.m_chop = d.m_pickaxe = 0f; // nur Kampfschaden
            float total = d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
            if (total > 0f) { d.Modify(amount / total); d.m_chop = d.m_pickaxe = 0f; return d; }
            d = new HitData.DamageTypes();
            d.m_blunt = amount;
            return d;
        }

        static List<Character> FoesByDistance(Vector3 at, float range, Player me)
        {
            var list = new List<Character>();
            var near = mEnemiesNear.Invoke(null, new object[] { at, range, me }) as IList;
            if (near != null) foreach (object o in near) { var c = o as Character; if (IsFoe(c) && BaseAI.IsEnemy(me, c)) list.Add(c); }
            list.Sort(delegate(Character a, Character b) { return (a.transform.position - at).sqrMagnitude.CompareTo((b.transform.position - at).sqrMagnitude); });
            return list;
        }

        static int CountRank(SupportKind k) { return Mathf.RoundToInt(runSup[(int)k]); } // Rang/Level des Anzahl-Supports, 0 = keiner

        // Anzahlen (rein, offline getestet). Thousand Edges an Wraith Stars: +2, ab Rang 3 +3, ab Rang 5 +4 (Rang 1 -> 5 wie gewuenscht);
        // Deckel 8 Sterne mit Branching. An Einherjar Blades: +1 Schwert, ab Rang 5 +2 (Hoechstzahl steigt mit).
        static int EdgesStars(int edges) { return edges <= 0 ? 0 : edges >= MaxRank ? 4 : edges >= 3 ? 3 : 2; }
        static int EdgesBlades(int edges) { return edges <= 0 ? 0 : edges >= MaxRank ? 2 : 1; }
        static int StarCount(int baseCount, int extra, int edges)
        {
            int n = Math.Max(1, baseCount) + Math.Max(0, extra) + EdgesStars(edges);
            return Math.Min(n, MaxStars);
        }

        // Phantom Host: +1 Bogen (ab Rang 5 +2) und +1 Pfeil je Salve; Host und Branching zusammen hoechstens 3 Pfeile
        static int BowCount(int host) { return 1 + (host > 0 ? (host >= MaxRank ? 2 : 1) : 0); }
        static int ArrowCount(int host, int extra) { return Math.Min(MaxArrows, 1 + (host > 0 ? 1 : 0) + Math.Max(0, extra)); }

        // 2.0.2 Nachlegen (Wunsch des Nutzers 04.12.2026): Jede Ausloesung, waehrend Schwerter bzw. Boegen aktiv sind, bringt die
        // normale Anzahl dazu (Schwerter 2, Boegen 1, mit Thousand Edges bzw. Phantom Host mehr), ohne Ruhezeit, bis zur
        // Obergrenze "limit" (Config). Jede Waffe behaelt ihre eigene Dauer ab ihrem Ruf: so laeuft ein grosser Schwarm nach dem
        // Kampf stufenweise aus statt endlos. An der Obergrenze bekommen die aeltesten wieder volle Dauer (und den neuen
        // Schaden), statt vernetzte Objekte abzureissen und neu anzulegen. Rein (offline getestet): wie viele neu entstehen.
        internal static int StackNew(int live, int want, int limit)
        {
            if (want <= 0) return 0;
            return Math.Max(0, Math.Min(want, limit - Math.Max(0, live)));
        }

        // Kreisbahn waechst ab 5 Schwertern mit, damit sie nicht ineinander stecken (rein, offline getestet)
        internal static float OrbitRadius(int n) { return n <= 4 ? BladeOrbit : BladeOrbit + 0.08f * (n - 4); }

        // Plaetze der Boegen: 0 rechts, 1 links (Schulterhoehe), 2 mittig ueber dem Kopf (wie bis 2.0.1), ab 3 abwechselnd
        // rechts/links weiter aussen und hoeher (rein, offline getestet)
        internal static float BowSide(int slot)
        {
            if (slot == 0) return 0.95f;
            if (slot == 1) return -0.95f;
            if (slot == 2) return 0f;
            return ((slot - 3) % 2 == 0 ? 1f : -1f) * 1.6f;
        }

        internal static float BowHeight(int slot) { return slot < 2 ? 1.6f : slot == 2 ? 2.5f : 2.15f + 0.5f * ((slot - 3) / 2); }

        // Lebende Waffen (abgelaufene und zerstoerte raus) und Kappen auf die Obergrenze (z. B. nach kleinerer Config)
        static int Alive(List<SenfGhostWeapon> live, int limit)
        {
            float now = Time.time;
            live.RemoveAll(delegate(SenfGhostWeapon w) { return w == null || w.Until <= now; });
            while (live.Count > Math.Max(1, limit)) { live[0].Until = 0f; live.RemoveAt(0); }
            return live.Count;
        }

        // Die n aeltesten bekommen volle Dauer und ruecken ans Ende (beim naechsten Mal die naechstaeltesten)
        static List<SenfGhostWeapon> Renew(List<SenfGhostWeapon> live, int n, float until)
        {
            n = Math.Max(0, Math.Min(n, live.Count));
            List<SenfGhostWeapon> moved = live.GetRange(0, n);
            live.RemoveRange(0, n);
            foreach (SenfGhostWeapon w in moved) { w.Until = until; live.Add(w); }
            return moved;
        }

        static GameObject SpawnGhost(GameObject prefab, Vector3 at)
        {
            return UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
        }

        static void SummonBlades(object e, object ev, Player me, object def, object mods, int rank, object gi, List<float> self)
        {
            if (!ghostsOk || bladePrefab == null) { WarnGhost("blade", "Einherjar Blades: Prefab fehlt, der Effekt ruft nichts."); return; }
            int edges = EdgesBlades(CountRank(SupportKind.ThousandEdges));
            int count = Mathf.Max(1, Mathf.RoundToInt(P(def, "count"))) + edges, limit = Mathf.Max(1, Mathf.RoundToInt(P(def, "limit"))) + edges;
            if (Alive(liveBlades, limit) == 0 && Resting(gi, def, mods)) return; // 2.0.2: Nachlegen ohne Ruhezeit
            var d = WeaponTyped(me, ev, WeaponBase(me, ev) * V(def, "share", rank) * More(fDamageMore, mods)); // 2.0.1: nicht mehr nur Geist
            Heart(ref d, mods, me, self);
            float until = Time.time + P(def, "duration"), r = Radius(e, P(def, "radius"));
            int fresh = StackNew(liveBlades.Count, count, limit);
            foreach (SenfGhostWeapon w in Renew(liveBlades, count - fresh, until))
            { w.Node = e; w.D = d; w.Radius = r; w.Echo = inEcho; w.Scale = inEcho ? echoScale : 1f; }
            for (int i = 0; i < fresh; i++)
            {
                GameObject go = SpawnGhost(bladePrefab, me.transform.position + Vector3.up * 1.3f);
                var w = go.GetComponent<SenfGhostWeapon>();
                if (w == null) continue;
                w.Me = me; w.Node = e; w.D = d; w.Until = until; w.Radius = r; w.Echo = inEcho; w.Scale = inEcho ? echoScale : 1f;
                w.Next = Time.time + BladeFirst + BladeStagger * i;
                liveBlades.Add(w);
            }
            Renumber(liveBlades);
            Wave(CueGemEcho, me.GetCenterPoint() + Vector3.up * 0.5f, 0.8f, false);
        }

        static void ThrowStars(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            if (!ghostsOk || starPrefab == null || mShootFx == null || mCastCopy == null) { WarnGhost("star", "Wraith Stars: Prefab oder PoVs Shoot fehlt, der Effekt wirft nichts."); return; }
            int n = StarCount(Mathf.RoundToInt(P(def, "count")), ExtraProjectiles(e), CountRank(SupportKind.ThousandEdges));
            var d = WeaponTyped(me, ev, WeaponBase(me, ev) * V(def, "share", rank) * More(fDamageMore, mods));
            Heart(ref d, mods, me, self);
            Vector3 origin = me.GetCenterPoint() + Vector3.up * 0.3f;
            List<Character> foes = FoesByDistance(origin, P(def, "range"), me);
            for (int i = 0; i < n; i++)
            {
                Vector3 dir;
                if (foes.Count > 0)
                {
                    Character c = foes[i % foes.Count];
                    dir = (c.GetCenterPoint() - origin).normalized;
                    int round = i / foes.Count; // weitere Sterne aufs gleiche Ziel leicht gefaechert
                    if (round > 0) dir = Quaternion.AngleAxis((round % 2 == 0 ? 1f : -1f) * 4f * ((round + 1) / 2), Vector3.up) * dir;
                }
                else dir = Quaternion.AngleAxis(-24f + 48f * (n > 1 ? i / (float)(n - 1) : 0.5f), Vector3.up) * me.transform.forward;
                var h = ShotHit(e, me, d, origin, dir);
                if (h != null) EtherealShot(mShootFx.Invoke(null, new object[] { starPrefab, me, origin + dir * 0.4f, dir, StarSpeed, h, e, null }));
            }
        }

        // 2.0.0 (PoV 7): Sterne und Geisterpfeile sind aetherische Projektile ueber PoVs Mod-API (Optik, Kennung "pt.ethereal",
        // PoVs Regeln fuer aetherische Geschosse). PoV kuerzt dabei den Schaden auf seinen Anteil fuer zusaetzliche Geschosse
        // (Tunable ethereal.damage, 40 %); unsere Gems rechnen ihren Anteil schon selbst ("share" wie PoVs Fan of Knives),
        // darum wird die Kuerzung zurueckgenommen. Ohne API oder bei Anteil 0 bleibt der Schuss wie in 1.6.
        static MethodInfo mApiMakeEthereal, mApiEtherealLook, mApiEtherealShare;
        static FieldInfo fProjOriginalHit;

        // 2.0.3 (Wunsch des Nutzers 04.12.2026): Treffer fuer Sterne und Geisterpfeile wie PoVs eigene Geschosse ueber
        // GemCast.Build(projectile: true). Damit wirken Baum-Schaden (DamagePct mit Projektil, Schadensarten, "triggered") und
        // Baum-Krit. Bis 2.0.2 ging es ueber GemCast.Copy, das PoV nur fuer Kopien fertiger Treffer nutzt (keine Baum-Werte).
        // Ohne Build wie bis 2.0.2.
        static MethodInfo mCastBuild;

        static HitData ShotHit(object e, Player me, HitData.DamageTypes d, Vector3 origin, Vector3 dir)
        {
            if (mCastBuild != null) return mCastBuild.Invoke(null, new object[] { e, me, null, d, origin, dir, 0f, true, false }) as HitData;
            return mCastCopy.Invoke(null, new object[] { e, me, d, origin, dir, true }) as HitData;
        }

        static void EtherealShot(object shot)
        {
            var p = shot as Projectile;
            if (p == null || mApiMakeEthereal == null || mApiEtherealShare == null) return;
            try
            {
                float share = (float)mApiEtherealShare.Invoke(null, null);
                if (share < 0.05f) return;
                if (!(bool)mApiMakeEthereal.Invoke(null, new object[] { p })) return;
                float back = 1f / share;
                p.m_damage.Modify(back);
                var hit = fProjOriginalHit != null ? fProjOriginalHit.GetValue(p) as HitData : null;
                if (hit != null) hit.m_damage.Modify(back);
            }
            catch (Exception e) { WarnOnce("ethereal-shot", "Geisterwaffen: aetherischer Schuss fehlgeschlagen (" + e.GetType().Name + ": " + e.Message + ")."); }
        }

        static void SummonBows(object e, object ev, Player me, object def, object mods, int rank, object gi, List<float> self)
        {
            if (!ghostsOk || bowPrefab == null || arrowPrefab == null || mShootFx == null || mCastCopy == null)
            { WarnGhost("bow", "Phantom Bows: Prefab oder PoVs Shoot fehlt, der Effekt ruft nichts."); return; }
            int host = CountRank(SupportKind.PhantomHost);
            int count = BowCount(host), limit = Mathf.Max(1, Mathf.RoundToInt(P(def, "limit")));
            if (Alive(liveBows, limit) == 0 && Resting(gi, def, mods)) return; // 2.0.2: Nachlegen ohne Ruhezeit
            int arrows = ArrowCount(host, ExtraProjectiles(e));
            var d = WeaponTyped(me, ev, WeaponBase(me, ev) * V(def, "share", rank) * More(fDamageMore, mods));
            Heart(ref d, mods, me, self);
            float until = Time.time + P(def, "duration"), range = P(def, "range");
            int fresh = StackNew(liveBows.Count, count, limit);
            foreach (SenfGhostWeapon w in Renew(liveBows, count - fresh, until))
            { w.Node = e; w.D = d; w.Radius = range; w.Arrows = arrows; w.Echo = inEcho; w.Scale = inEcho ? echoScale : 1f; }
            for (int i = 0; i < fresh; i++)
            {
                GameObject go = SpawnGhost(bowPrefab, me.transform.position + Vector3.up * 1.6f);
                var w = go.GetComponent<SenfGhostWeapon>();
                if (w == null) continue;
                w.Me = me; w.Node = e; w.D = d; w.Until = until; w.Radius = range; w.Arrows = arrows; w.Echo = inEcho;
                w.Scale = inEcho ? echoScale : 1f; w.Next = Time.time + 0.5f + 0.2f * i;
                liveBows.Add(w);
            }
            Renumber(liveBows);
            Wave(CueGemEcho, me.GetCenterPoint() + Vector3.up * 0.8f, 0.8f, false);
        }

        static void WarnGhost(string key, string text) { if (warnedFx.Add(key)) log.LogWarning(text); }

        // ---------------------------------------------------------------- Verhalten (nur beim Besitzer, aus SenfGhostWeapon.Update)

        internal static void BladeTick(SenfGhostWeapon w)
        {
            Transform t = w.transform;
            float dt = Time.deltaTime;
            Vector3 centre = w.Me.transform.position + Vector3.up * 1.3f;
            w.Angle += 140f * dt;
            int n = Mathf.Max(1, liveBlades != null ? liveBlades.Count : 1);
            Vector3 radial = Quaternion.Euler(0f, w.Angle + w.Slot * 360f / n, 0f) * Vector3.forward;
            Vector3 orbit = centre + radial * OrbitRadius(n) + Vector3.up * (0.15f * Mathf.Sin(Time.time * 2f + w.Slot));
            if (w.Phase == 1 && (w.Target == null || w.Target.IsDead() || Time.time > w.LungeUntil)) w.Phase = 2;
            if (w.Phase != 1 && Time.time >= w.Next) BladeSeek(w, centre); // 2.0.2: auch aus dem Rueckweg, nicht erst auf der Bahn
            if (w.Phase == 0)
            {
                t.position = Vector3.Lerp(t.position, orbit, 1f - Mathf.Exp(-10f * dt));
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                t.rotation = Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(0f, 0f, 20f); // Spitze nach oben, leicht geneigt
            }
            else if (w.Phase == 1)
            {
                Vector3 aim = w.Target.GetCenterPoint();
                Vector3 dir = aim - t.position;
                t.position = Vector3.MoveTowards(t.position, aim, BladeLunge * dt);
                if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                if ((aim - t.position).sqrMagnitude < 0.36f)
                {
                    BladeStrike(w, w.Target, t.position);
                    w.Phase = 2;
                    w.Next = Time.time + BladeEvery;
                }
            }
            else
            {
                t.position = Vector3.MoveTowards(t.position, orbit, BladeReturn * dt);
                if ((orbit - t.position).sqrMagnitude < 0.09f) w.Phase = 0;
            }
        }

        // Ziel suchen (hoechstens 4x je Sekunde je Schwert): gefunden -> Stoss, sonst in BladeIdleScan Sekunden wieder
        static void BladeSeek(SenfGhostWeapon w, Vector3 centre)
        {
            List<Character> foes = FoesByDistance(centre, w.Radius, w.Me);
            if (foes.Count > 0)
            {
                w.Target = foes[w.Slot % foes.Count];
                w.Phase = 1;
                w.LungeUntil = Time.time + 1f;
            }
            else w.Next = Time.time + BladeIdleScan;
        }

        static void BladeStrike(SenfGhostWeapon w, Character c, Vector3 at)
        {
            SetupRun(w.Node);
            inEcho = w.Echo;
            echoScale = w.Scale;
            try
            {
                mDeal.Invoke(null, new object[] { c, w.Me, w.D, at, w.Node, 3f, false });
                Wave(CueGemEcho, at, 0.5f, false);
            }
            catch (Exception e) { Fail("Einherjar Blades", e); }
            finally { curRunNode = null; curRunAny = false; inEcho = false; echoScale = 1f; }
        }

        internal static void BowTick(SenfGhostWeapon w)
        {
            Transform t = w.transform, me = w.Me.transform;
            float dt = Time.deltaTime;
            Vector3 anchor = me.position + me.right * BowSide(w.Slot) + Vector3.up * BowHeight(w.Slot) - me.forward * 0.3f; // 2.0.2: Plaetze fuer mehr als 3
            t.position = Vector3.Lerp(t.position, anchor, 1f - Mathf.Exp(-8f * dt));
            if (Time.time >= w.Scan || w.Target == null || w.Target.IsDead())
            {
                List<Character> foes = FoesByDistance(t.position, w.Radius, w.Me); // Zielsuche 4x je Sekunde, nicht je Bild
                w.Target = foes.Count > 0 ? foes[0] : null;
                w.Scan = Time.time + 0.25f;
            }
            bool aim = w.Target != null && !w.Target.IsDead();
            Vector3 dir = aim ? w.Target.GetCenterPoint() - t.position : me.forward;
            if (dir.sqrMagnitude < 0.0001f) dir = me.forward;
            dir.Normalize();
            t.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 0f); // Modell-Pfeil +x, nach Spiegelung -x; +90 Grad um y dreht -x nach vorn (+z)
            if (!aim || Time.time < w.Next) return;
            w.Next = Time.time + 1f;
            Vector3 origin = t.position + dir * 0.5f;
            SetupRun(w.Node);
            inEcho = w.Echo;
            echoScale = w.Scale;
            try
            {
                for (int i = 0; i < w.Arrows; i++)
                {
                    float spread = w.Arrows > 1 ? -4f + 8f * i / (w.Arrows - 1) : 0f;
                    Vector3 d2 = Quaternion.AngleAxis(spread, Vector3.up) * dir;
                    var h = ShotHit(w.Node, w.Me, w.D, origin, d2);
                    if (h != null) EtherealShot(mShootFx.Invoke(null, new object[] { arrowPrefab, w.Me, origin, d2, ArrowSpeed, h, w.Node, null }));
                }
            }
            catch (Exception e) { Fail("Phantom Bows", e); }
            finally { curRunNode = null; curRunAny = false; inEcho = false; echoScale = 1f; }
        }

        // ---------------------------------------------------------------- Prefabs (ZNetScene.Awake)

        static void GhostScenePostfix(ZNetScene __instance)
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
                bool gfx = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
                if (gfx && ghostMat == null) MakeGhostMaterials(__instance);
                var made = new List<string>();
                // je ZNetScene neu pruefen (Relog: neue Szene ohne unsere Prefabs), wie Fenrir's Pup
                bladePrefab = __instance.GetPrefab(BladePrefab) ?? MakeGhostObject(BladePrefab, 0, gfx, made);
                bowPrefab = __instance.GetPrefab(BowPrefab) ?? MakeGhostObject(BowPrefab, 1, gfx, made);
                starPrefab = __instance.GetPrefab(StarPrefab) ?? MakeGhostShot(__instance, StarPrefab, "staff_iceshard_projectile", 2, gfx, made);
                arrowPrefab = __instance.GetPrefab(ArrowPrefab) ?? MakeGhostShot(__instance, ArrowPrefab, "bow_projectile", 3, gfx, made);
                if (made.Count > 0)
                    log.LogInfo("Geisterwaffen: Prefabs " + string.Join(", ", made.ToArray()) + (gfx ? " (Material aus " + ghostShader + ")" : " (ohne Grafik)") + ".");
            }
            catch (Exception e) { Fail("Geisterwaffen-Prefabs", e); }
        }

        static GameObject MakeGhostObject(string name, int kind, bool gfx, List<string> made)
        {
            var go = new GameObject(name);
            go.transform.SetParent(summonShelf.transform, false);
            ZNetView nv = go.AddComponent<ZNetView>();
            nv.m_persistent = false;
            nv.m_distant = false;
            nv.m_type = ZDO.ObjectType.Default;
            ZSyncTransform st = go.AddComponent<ZSyncTransform>();
            st.m_syncPosition = true;
            st.m_syncRotation = true;
            go.AddComponent<SenfGhostWeapon>().Kind = kind;
            if (gfx)
            {
                GameObject vis = AddGhostVisual(go.transform, kind, kind == 0);
                // 2.0.0: Schwerter und Boegen in PoVs aetherischer Optik (einmal am Prefab, alle Kopien teilen das Material)
                if (vis != null && mApiEtherealLook != null)
                {
                    try { mApiEtherealLook.Invoke(null, new object[] { vis }); }
                    catch (Exception e) { WarnOnce("ethereal-look", "Geisterwaffen: aetherische Optik fehlgeschlagen (" + e.GetType().Name + ")."); }
                }
            }
            mContentPrefab.Invoke(null, new object[] { go });
            made.Add(name);
            return go;
        }

        // Projektil-Klon (Treffer, Flug, Netz wie das Original), Original-Optik aus, eigenes Modell an
        static GameObject MakeGhostShot(ZNetScene scene, string name, string source, int kind, bool gfx, List<string> made)
        {
            GameObject src = scene.GetPrefab(source) ?? scene.GetPrefab("staff_iceshard_projectile");
            if (src == null || src.GetComponent<Projectile>() == null) { log.LogWarning("Geisterwaffen: Projektil-Vorlage " + source + " fehlt."); return null; }
            GameObject go = UnityEngine.Object.Instantiate(src, summonShelf.transform);
            go.name = name;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (Light l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            Projectile p = go.GetComponent<Projectile>();
            p.m_hitEffects = new EffectList();
            p.m_hitWaterEffects = new EffectList();
            p.m_spawnOnHit = null;
            p.m_gravity = 0f;
            if (gfx)
            {
                GameObject vis = AddGhostVisual(go.transform, kind, false);
                if (vis != null) p.m_visual = vis;
            }
            mContentPrefab.Invoke(null, new object[] { go });
            made.Add(name + " (aus " + src.name + ")");
            return go;
        }

        static GameObject AddGhostVisual(Transform parent, int kind, bool light)
        {
            if (ghostMat == null || ghostCoreMat == null) return null;
            if (ghostMeshes == null) ghostMeshes = new Mesh[4];
            if (ghostMeshes[kind] == null)
            {
                var m = new PoVGemModel.Model();
                if (kind == 0) PoVGemModel.GhostDesigns.BuildSword(m, PoVGemModel.Xf.At(0, 0, 0));
                else if (kind == 1) PoVGemModel.GhostDesigns.BuildBow(m, PoVGemModel.Xf.At(0, 0, 0));
                else if (kind == 2) PoVGemModel.GhostDesigns.BuildStar(m, PoVGemModel.Xf.At(0, 0, 0));
                else PoVGemModel.GhostDesigns.BuildArrow(m, PoVGemModel.Xf.Make(new PoVGemModel.V3(0, 0, 0), 90, 0, 0)); // Spitze nach +z
                ghostMeshes[kind] = GhostMesh(m, "senf_ghost_" + kind);
            }
            var vis = new GameObject("senf_ghost_visual");
            vis.transform.SetParent(parent, false);
            vis.AddComponent<MeshFilter>().sharedMesh = ghostMeshes[kind];
            var mr = vis.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { ghostMat, ghostCoreMat };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (kind == 2) vis.AddComponent<SenfGhostSpin>();
            if (light)
            {
                Light l = vis.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.45f, 0.7f, 1f);
                l.range = 2f;
                l.intensity = 0.8f;
                l.shadows = LightShadows.None;
            }
            return vis;
        }

        // Modell -> Mesh: x spiegeln (rechtshaendig -> Unity), Wicklung je Dreieck nach der Normalen, Untermesh 0 Geist, 1 Kern
        static Mesh GhostMesh(PoVGemModel.Model m, string name)
        {
            var pos = new List<Vector3>();
            var nrm = new List<Vector3>();
            var sub0 = new List<int>();
            var sub1 = new List<int>();
            foreach (PoVGemModel.Tri t in m.Tris)
            {
                if (t.Mat != PoVGemModel.M.Ghost && t.Mat != PoVGemModel.M.GhostCore) continue;
                Vector3 a = Mir(t.A), b = Mir(t.B), c = Mir(t.C), na = Mir(t.NA), nb = Mir(t.NB), nc = Mir(t.NC);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) < 0f) { Vector3 x = b; b = c; c = x; Vector3 y = nb; nb = nc; nc = y; }
                List<int> sub = t.Mat == PoVGemModel.M.GhostCore ? sub1 : sub0;
                int i0 = pos.Count;
                pos.Add(a); pos.Add(b); pos.Add(c);
                nrm.Add(na.normalized); nrm.Add(nb.normalized); nrm.Add(nc.normalized);
                sub.Add(i0); sub.Add(i0 + 1); sub.Add(i0 + 2);
            }
            var mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(pos);
            mesh.SetNormals(nrm);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(sub0, 0);
            mesh.SetTriangles(sub1, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Mir(PoVGemModel.V3 v) { return new Vector3(-v.X, v.Y, v.Z); }

        // Vorlage: deckendes Material eines Vanilla-Schwerts (Regel wie Recycler 1.2.0), alle Kandidaten ins Log
        static void MakeGhostMaterials(ZNetScene scene)
        {
            Material best = null;
            int bestScore = 0;
            var cand = new StringBuilder();
            foreach (string src in new[] { "SwordIron", "SwordBronze", "AxeIron" })
            {
                GameObject go = scene.GetPrefab(src);
                if (go == null) continue;
                foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (Material mt in r.sharedMaterials)
                    {
                        if (mt == null || mt.shader == null) continue;
                        string sh = mt.shader.name, l = sh.ToLowerInvariant();
                        // Regel wie Recycler 1.2.0 (MaterialRule): 0 unbrauchbar, 1 Alpha-Test (Queue 2450..2999), 2 deckend; dazu +1 mit Emission
                        int rule = l.Contains("snow") || l.Contains("transparent") || l.Contains("particle") || l.Contains("fade") || l.Contains("hidden/") ||
                                   mt.renderQueue >= 3000 ? 0 : mt.renderQueue >= 2450 ? 1 : 2;
                        int score = rule == 0 ? 0 : rule * 2 + (mt.HasProperty("_EmissionColor") ? 1 : 0);
                        cand.Append(' ').Append(src).Append('/').Append(r.name).Append('=').Append(sh).Append('/').Append(mt.renderQueue).Append(score > bestScore ? "*" : "");
                        if (score > bestScore) { best = mt; bestScore = score; }
                    }
                if (bestScore >= 5) break; // deckend mit Emission: nicht weiter suchen
            }
            if (best == null) { log.LogWarning("Geisterwaffen: kein deckendes Vorlagen-Material gefunden; Modelle bleiben unsichtbar. Kandidaten:" + cand); return; }
            ghostShader = best.shader.name;
            ghostMat = GhostMaterial(best, "senf_ghost", new Color(0.36f, 0.58f, 0.92f), 0.30f); // 2. Fassung: Koerper schwach, Form und Licht sichtbar
            ghostCoreMat = GhostMaterial(best, "senf_ghost_core", new Color(0.70f, 0.92f, 1f), 2.0f); // Schneiden, Runen, Einlagen kraeftig
            log.LogInfo("Geisterwaffen: Material " + ghostShader + "; Kandidaten:" + cand);
        }

        static Material GhostMaterial(Material template, string name, Color col, float glow)
        {
            var m = new Material(template);
            m.name = name;
            foreach (string p in m.GetTexturePropertyNames()) m.SetTexture(p, null);
            foreach (string k in new[] { "_NORMALMAP", "_METALLICGLOSSMAP", "_SPECGLOSSMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_EMISSION" }) m.DisableKeyword(k);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.2f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.8f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.SetColor("_EmissionColor", col * glow);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        // ---------------------------------------------------------------- Config (synchron, Werte auf Rang 1; Rang und Level skalieren wie PoV)

        static ConfigEntry<float> cfgBladeShare, cfgBladeRadius, cfgStarShare, cfgBowShare, cfgEdgesLess, cfgHostLess, cfgBladeLimit, cfgBowLimit;

        static void BindGhostConfig(ConfigFile cfg)
        {
            const string s = "8 - Geisterwaffen 1.6.0";
            cfgBladeShare = cfg.Bind(s, "Einherjar Blades damage", 0.20f, Synced(
                "Einherjar Blades: Schaden je Treffer (mit den Schadensarten der Waffe) als Anteil am Waffen-Grundschaden auf Rang 1 (0.20 = 20 %, Rang 5: 28 %).",
                new AcceptableValueRange<float>(0f, 2f)));
            cfgBladeRadius = cfg.Bind(s, "Einherjar Blades radius", 10f, Synced(
                "Einherjar Blades: Umkreis in Metern, in dem die Schwerter auf Gegner zustossen.", new AcceptableValueRange<float>(2f, 20f)));
            cfgStarShare = cfg.Bind(s, "Wraith Stars damage", 0.25f, Synced(
                "Wraith Stars: Schaden je Stern als Anteil am Waffen-Grundschaden auf Rang 1 (0.25 = 25 %, Rang 5: 35 %).",
                new AcceptableValueRange<float>(0f, 2f)));
            cfgBowShare = cfg.Bind(s, "Phantom Bows damage", 0.30f, Synced(
                "Phantom Bows: Schaden je Pfeil als Anteil am Waffen-Grundschaden auf Rang 1 (0.30 = 30 %, Rang 5: 42 %).",
                new AcceptableValueRange<float>(0f, 2f)));
            cfgEdgesLess = cfg.Bind(s, "Thousand Edges less damage", 0.15f, Synced(
                "Thousand Edges: so viel weniger Schaden je Stern oder Schwert auf Rang 1 (0.15 = 15 %, Rang 5: 11 %).",
                new AcceptableValueRange<float>(0f, 0.9f)));
            cfgHostLess = cfg.Bind(s, "Phantom Host less damage", 0.20f, Synced(
                "Phantom Host: so viel weniger Schaden je Pfeil auf Rang 1 (0.20 = 20 %, Rang 5: 14 %).",
                new AcceptableValueRange<float>(0f, 0.9f)));
            // 2.0.2: Obergrenzen fuers Nachlegen. Jedes Schwert und jeder Bogen ist ein vernetztes Objekt des Werfers, jeder Bogen
            // schiesst jede Sekunde bis zu 3 Pfeile: darum Schwerter 10 (+2 mit Thousand Edges), Boegen 5 je Spieler.
            cfgBladeLimit = cfg.Bind(s, "Einherjar Blades limit", 10f, Synced(
                "Einherjar Blades: hoechstens so viele Schwerter gleichzeitig je Spieler (Thousand Edges +1, ab Rang 5 +2). Jede weitere " +
                "Ausloesung, waehrend Schwerter aktiv sind, bringt neue dazu; an der Grenze werden die aeltesten erneuert.",
                new AcceptableValueRange<float>(2f, 20f)));
            cfgBowLimit = cfg.Bind(s, "Phantom Bows limit", 5f, Synced(
                "Phantom Bows: hoechstens so viele Boegen gleichzeitig je Spieler. Jede weitere Ausloesung, waehrend Boegen aktiv sind, " +
                "bringt neue dazu; an der Grenze werden die aeltesten erneuert.", new AcceptableValueRange<float>(1f, 10f)));
            foreach (ConfigEntry<float> c in new[] { cfgBladeShare, cfgBladeRadius, cfgStarShare, cfgBowShare, cfgEdgesLess, cfgHostLess, cfgBladeLimit, cfgBowLimit })
                c.SettingChanged += delegate { ApplyGhostKnobs(); };
        }

        // Wie Quiet Mind: GemDef.P(x) liest PoVs Tunable "gem.<id>.<x>", der Tooltip zeigt damit den synchronisierten Wert.
        static void ApplyGhostKnobs()
        {
            if (cfgBladeShare == null) return;
            GhostKnob(BladesId, "share", cfgBladeShare.Value);
            GhostKnob(BladesId, "radius", cfgBladeRadius.Value);
            GhostKnob(BladesId, "limit", Mathf.Round(cfgBladeLimit.Value));
            GhostKnob(BowsId, "limit", Mathf.Round(cfgBowLimit.Value));
            GhostKnob(StarsId, "share", cfgStarShare.Value);
            GhostKnob(BowsId, "share", cfgBowShare.Value);
            GhostKnob("senf-thousand-edges", "less", cfgEdgesLess.Value);
            GhostKnob("senf-phantom-host", "less", cfgHostLess.Value);
        }

        static void GhostKnob(string id, string param, float v)
        {
            if (fTunById == null || fKnobBase == null) return;
            var table = fTunById.GetValue(null) as IDictionary;
            if (table == null || table.Count == 0) return; // PoV hat die Tabelle noch nicht gebaut
            if (!table.Contains("gem." + id + "." + param)) { WarnOnce("knob-" + id + param, "Geisterwaffen: Wert gem." + id + "." + param + " fehlt in PoVs Tabelle (Config wirkt nicht)."); return; }
            SetKnob("gem." + id + "." + param, v);
        }

        // ---------------------------------------------------------------- Einbau (aus InitEffects)

        static string InitGhosts(Harmony harmony, List<string> failed)
        {
            liveBlades = new List<SenfGhostWeapon>();
            liveBows = new List<SenfGhostWeapon>();
            bool any = false;
            foreach (EffectSpec fx in effectByDef.Values) if (fx.Kind == EffectKind.Blades || fx.Kind == EffectKind.Stars || fx.Kind == EffectKind.Bows) any = true;
            if (!any) return "Geisterwaffen 0";
            if (mContentPrefab == null) { failed.Add("PoV Content.Prefab fehlt (Geisterwaffen ohne Wirkung)"); return "Geisterwaffen AUS"; }
            if (mShootFx == null || mCastCopy == null) failed.Add("GemRuntime.Shoot/GemCast.Copy fehlt (Wraith Stars und Phantom Bows ohne Wirkung)");
            // 2.0.0: aetherische Geschosse ueber PoVs oeffentliche Mod-API (Valheiman.Api.Projectiles, ab API 1.10)
            Type tApiProj = AccessTools.TypeByName("Valheiman.Api.Projectiles");
            if (tApiProj != null)
            {
                mApiMakeEthereal = AccessTools.Method(tApiProj, "MakeEthereal", new[] { typeof(Projectile) });
                mApiEtherealLook = AccessTools.Method(tApiProj, "EtherealLook", new[] { typeof(GameObject) });
                mApiEtherealShare = AccessTools.PropertyGetter(tApiProj, "EtherealShare");
                if (mApiMakeEthereal != null && mApiMakeEthereal.ReturnType != typeof(bool)) mApiMakeEthereal = null;
                if (mApiEtherealShare != null && mApiEtherealShare.ReturnType != typeof(float)) mApiEtherealShare = null;
            }
            fProjOriginalHit = AccessTools.Field(typeof(Projectile), "m_originalHitData");
            if (fProjOriginalHit != null && fProjOriginalHit.FieldType != typeof(HitData)) fProjOriginalHit = null;
            bool ethereal = mApiMakeEthereal != null && mApiEtherealShare != null && mApiEtherealLook != null && fProjOriginalHit != null;
            if (!ethereal) { failed.Add("Valheiman.Api.Projectiles (MakeEthereal/EtherealLook/EtherealShare) oder Projectile.m_originalHitData fehlt (Geisterwaffen nicht aetherisch)"); mApiMakeEthereal = null; mApiEtherealLook = null; }
            MethodInfo mSceneAwake = AccessTools.Method(typeof(ZNetScene), "Awake");
            if (mSceneAwake != null) Try(failed, "ZNetScene.Awake (Geisterwaffen)", delegate { harmony.Patch(mSceneAwake, null, Hm("GhostScenePostfix")); });
            ghostsOk = true;
            if (ZNetScene.instance != null) GhostScenePostfix(ZNetScene.instance);
            return "Geisterwaffen an (Einherjar Blades, Wraith Stars, Phantom Bows" + (ethereal ? ", aetherisch ueber PoV-API" : ", NICHT aetherisch") +
                   (mCastBuild != null ? ", Geschosse mit Baum-Schaden)" : ", Geschosse OHNE Baum-Schaden: GemCast.Build fehlt)");
        }
    }
}

// PoV Gem Extensions 1.6.0, Stufe 4 (Auftrag des Hauptchats 03.12.2026): Ymir's Rift (E9) und Hail of Shafts (E10).
// Beide laufen wie die Effekte aus Stufe 2 ueber RunOwn (Prefix auf GemRuntime.Run). Hail of Shafts nutzt PoVs eigenen
// Schuss-Pfad (GemCast.Copy + GemRuntime.Shoot) wie dessen Bowstring Echo: Kopien des ausloesenden Schusses, ohne Munition.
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
        sealed class Shaft
        {
            public float At, Radius, Scale;
            public GameObject Prefab;
            public HitData.DamageTypes D;
            public object Node;
            public Player Me;
            public Character Target;
            public Vector3 Pos;
            public bool Echo;
        }

        static List<Shaft> shafts; // enthaelt HitData.DamageTypes: erst in InitEffects anlegen (offline nicht ladbar)
        static MethodInfo mShootFx, mCastCopy, mCastProjectiles;
        static FieldInfo fEvShotPrefab;
        const float ShaftHeight = 14f, ShaftSpeed = 45f, ShaftSpan = 0.9f;
        const int CueSlamImpact = 4, CueAftershock = 5, CueGemEcho = 41;

        // Ymir's Rift: gerader Riss vom Traeger Richtung Ziel, Wuchtschaden entlang des Risses, Gegner ausser Bossen taumeln.
        // Flaechen-Supports (GemCast.Radius) machen den Riss breiter und im gleichen Verhaeltnis laenger.
        static void Rift(object e, object ev, Player me, object def, object mods, int rank, List<float> self)
        {
            float baseW = Mathf.Max(0.1f, P(def, "radius"));
            float w = Radius(e, baseW);
            float len = P(def, "length") * (w / baseW);
            Vector3 from = me.transform.position;
            Vector3 dir = EvPos(ev) - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f) { dir = me.transform.forward; dir.y = 0f; }
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 start = from + dir * 0.8f;
            var d = new HitData.DamageTypes();
            d.m_blunt = WeaponBase(me, ev) * FxNow(def, "share", rank, mods, e, null);
            Heart(ref d, mods, me, self);
            int steps = Mathf.Clamp(Mathf.CeilToInt(len / 2f), 2, 6);
            for (int i = 1; i <= steps; i++)
                Wave(i == steps ? CueAftershock : CueSlamImpact, start + dir * (len * i / steps), i == steps ? 1f : 0.6f, false);
            var near = mEnemiesNear.Invoke(null, new object[] { start + dir * (len * 0.5f), len * 0.5f + w + 1f, me }) as IList;
            if (near == null) return;
            float push = P(def, "push");
            foreach (object o in near)
            {
                var c = o as Character;
                if (c == null || c.IsDead()) continue;
                Vector3 rel = c.transform.position - start;
                rel.y = 0f;
                float along = Mathf.Clamp(Vector3.Dot(rel, dir), 0f, len);
                if ((rel - dir * along).magnitude > w + c.GetRadius()) continue;
                mDeal.Invoke(null, new object[] { c, me, d, start + dir * along, e, push, true });
                if (!c.IsBoss() && !c.IsDead()) c.Stagger(dir);
            }
        }

        // Hail of Shafts: {count} Kopien des ausloesenden Schusses fallen ueber 0,9 s verteilt aus 14 m Hoehe auf den Zielbereich.
        static void HailOfShafts(object e, object ev, Player me, object def, object mods, int rank)
        {
            if (shafts == null || mShootFx == null || mCastCopy == null || fEvShotPrefab == null || fEvHitDamage == null) return;
            if (RainSeen(rainEvs, ev, inRainHit, Time.time)) return; // 2.0.4: keine Kopien aus PoVs Arrow Rain
            string shot = fEvShotPrefab.GetValue(ev) as string;
            if (string.IsNullOrEmpty(shot) || ZNetScene.instance == null) return; // nur aus einem Schuss (wie Bowstring Echo)
            GameObject prefab = ZNetScene.instance.GetPrefab(shot);
            if (prefab == null || prefab.GetComponent<Projectile>() == null) return;
            var d = (HitData.DamageTypes)fEvHitDamage.GetValue(ev);
            d.Modify(FxNow(def, "share", rank, mods, e, null));
            int n = Mathf.Max(1, Mathf.RoundToInt(P(def, "count"))) + ExtraProjectiles(e);
            float r = Radius(e, P(def, "radius"));
            var t = fEvTarget.GetValue(ev) as Character;
            Vector3 pos = EvPos(ev);
            float now = Time.time;
            for (int i = 0; i < n; i++)
                shafts.Add(new Shaft { At = now + 0.1f + i * (ShaftSpan / n), Prefab = prefab, D = d, Node = e, Me = me, Target = t, Pos = pos,
                                       Radius = r, Echo = inEcho, Scale = inEcho ? echoScale : 1f });
            Wave(CueGemEcho, me.GetCenterPoint() + Vector3.up * 0.8f, 0.7f, false);
        }

        // 2.0.4 (Entscheidung des Nutzers 04.12.2026): Pfeile aus PoVs Arrow Rain (Marksman) loesen kein Hail of Shafts aus, damit
        // sich die beiden Pfeilregen nicht aufschaukeln. PoV haengt an jeden Regenpfeil die Komponente Marksman.Rain.RainFall.
        // Der Trigger laeuft synchron im Treffer (Projectile.OnHit -> Character.Damage -> GemRuntime.Fire -> MetaEnergy.Feed ->
        // GemRuntime.Run); der Prefix setzt die Marke, der Finalizer loescht sie. Twin Echo wiederholt den Lauf 0,5 s spaeter mit
        // demselben GemEvent (Klasse): solche Ereignisse merkt sich rainEvs 3 s lang.
        static Type tRainFall;
        static bool inRainHit;
        static readonly List<KeyValuePair<object, float>> rainEvs = new List<KeyValuePair<object, float>>();

        static void RainHitPrefix(Projectile __instance)
        {
            inRainHit = tRainFall != null && __instance != null && __instance.GetComponent(tRainFall) != null;
        }

        static void RainHitFinalizer() { inRainHit = false; }

        // Rein (offline getestet): true, wenn das Ereignis aus einem Regenpfeil stammt (jetzt oder in den letzten 3 s gemerkt)
        internal static bool RainSeen(List<KeyValuePair<object, float>> seen, object ev, bool rainNow, float now)
        {
            bool known = false;
            for (int i = seen.Count - 1; i >= 0; i--)
            {
                if (now - seen[i].Value > 3f) { seen.RemoveAt(i); continue; }
                if (ReferenceEquals(seen[i].Key, ev)) known = true;
            }
            if (known) return true;
            if (!rainNow || ev == null) return false;
            seen.Add(new KeyValuePair<object, float>(ev, now));
            return true;
        }

        static int ExtraProjectiles(object e)
        {
            if (mCastProjectiles == null) return 0;
            try { return Mathf.Clamp(Convert.ToInt32(mCastProjectiles.Invoke(null, new[] { e })), 0, 6); }
            catch (Exception) { return 0; }
        }

        // Aus PackTick: faellige Schuesse abfeuern (PoVs Shoot; ShootPrefix wendet die Effekt-Supports und Twin Echo an)
        static void ShaftTick()
        {
            if (shafts == null || shafts.Count == 0) return;
            float now = Time.time;
            for (int i = shafts.Count - 1; i >= 0; i--)
            {
                Shaft s = shafts[i];
                if (now < s.At) continue;
                shafts.RemoveAt(i);
                if (s.Me == null || s.Me.IsDead() || !ReferenceEquals(s.Me, Player.m_localPlayer) || s.Prefab == null) continue;
                Vector3 center = s.Target != null && !s.Target.IsDead() ? s.Target.GetCenterPoint() : s.Pos + Vector3.up * 0.5f;
                Vector2 off = UnityEngine.Random.insideUnitCircle * s.Radius;
                Vector3 point = center + new Vector3(off.x, 0f, off.y);
                Vector3 origin = point + new Vector3(-off.x * 0.3f, ShaftHeight, -off.y * 0.3f);
                Vector3 dir = (point - origin).normalized;
                SetupRun(s.Node);
                inEcho = s.Echo;
                echoScale = s.Scale;
                try
                {
                    var h = mCastCopy.Invoke(null, new object[] { s.Node, s.Me, s.D, origin, dir, true }) as HitData;
                    if (h != null) Shoot(s.Prefab, s.Me, origin, dir, ShaftSpeed, h, s.Node, null);
                }
                catch (Exception ex) { Fail("Hail of Shafts", ex); }
                finally { curRunNode = null; curRunAny = false; inEcho = false; echoScale = 1f; }
            }
        }

        // 2.4.4 (PoV 7.5.0): GemRuntime.Shoot hat einen neunten Parameter "ItemDrop.ItemData source" bekommen (PoV reicht ihn nur an
        // StarterStaves.FitBlast weiter: Blast-Groesse von PoVs Starter-Staeben; null = keine Anpassung). Die Form mit acht Parametern
        // gibt es dort nicht mehr; GE 2.4.3 band nur sie, darum waren Hail of Shafts, Wraith Stars, Phantom Bows, Hraesvelg's Arrow
        // und Twin Ravens unter 7.5.0 ohne Wirkung. Eine Stelle fuer alle Bindungen: neun Typen zuerst, Rueckfall acht (bis 7.4.0).
        // Seit 7.5.0 ruft Shoot Volleys.JoinBoard(p, e): alle Geschosse desselben Gems (Node) im selben Bild sind eine Salve und
        // treffen ein Ziel nur einmal (Entscheidung des Nutzers 08.12.2026: "Ja, wie bei PoV", keine Ausnahme fuer unsere Gems).
        // GE gibt deshalb je Gem immer denselben Knoten weiter und haengt nichts an VolleyShot.
        // Die Typliste steht in der Methode, nicht in einem statischen Feld: typeof(Player) im Typ-Initialisierer liesse das Plugin
        // in der Offline-Suite (.NET Framework) gar nicht mehr laden. Pov750Test liest die Liste aus dem IL dieser Methode.
        internal static MethodInfo ShootOf(Type tRuntime, Type node)
        {
            if (tRuntime == null || node == null) return null;
            var eight = new List<Type> { typeof(GameObject), typeof(Player), typeof(Vector3), typeof(Vector3), typeof(float), typeof(HitData), node, typeof(GameObject) };
            var nine = new List<Type>(eight) { typeof(ItemDrop.ItemData) };
            const BindingFlags sf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
            MethodInfo m = tRuntime.GetMethod("Shoot", sf, null, nine.ToArray(), null) ?? tRuntime.GetMethod("Shoot", sf, null, eight.ToArray(), null);
            return m != null && typeof(Projectile).IsAssignableFrom(m.ReturnType) ? m : null;
        }

        // Aufruf mit den acht Werten, die GE kennt; weitere Parameter (source) fuellt PadArgs mit null bzw. dem Vorgabewert.
        internal static Projectile Shoot(GameObject prefab, Player me, Vector3 origin, Vector3 dir, float speed, HitData h, object node, GameObject ignore)
        {
            return mShootFx.Invoke(null, PadArgs(mShootFx, new object[] { prefab, me, origin, dir, speed, h, node, ignore })) as Projectile;
        }

        // Aus InitEffects
        static void InitShafts(Harmony harmony, Type tRuntime, Type tCast, Type tEvent, List<string> failed)
        {
            shafts = new List<Shaft>();
            // 2.0.4: Regenpfeile von PoVs Arrow Rain erkennen
            Type tMarksman = AccessTools.TypeByName("PassiveTree.Marksman");
            Type tRain = tMarksman != null ? AccessTools.Inner(tMarksman, "Rain") : null;
            tRainFall = tRain != null ? AccessTools.Inner(tRain, "RainFall") : null;
            if (tRainFall != null && !typeof(Component).IsAssignableFrom(tRainFall)) tRainFall = null;
            MethodInfo mOnHit = AccessTools.Method(typeof(Projectile), "OnHit", new[] { typeof(Collider), typeof(Vector3), typeof(bool), typeof(Vector3) });
            if (tRainFall != null && mOnHit != null)
            {
                var pre = Hm("RainHitPrefix");
                pre.priority = Priority.First;
                Try(failed, "Projectile.OnHit (Hail of Shafts / Arrow Rain)", delegate { harmony.Patch(mOnHit, prefix: pre, finalizer: Hm("RainHitFinalizer")); });
            }
            else failed.Add("PoV Marksman.Rain.RainFall oder Projectile.OnHit fehlt (Hail of Shafts kopiert auch Arrow-Rain-Pfeile)");
            if (tEvent != null)
            {
                fEvShotPrefab = PovField(tEvent, "ShotPrefab");
                if (fEvShotPrefab != null && fEvShotPrefab.FieldType != typeof(string)) fEvShotPrefab = null;
            }
            // 2.0.0: Ueberladungen ueber die Parametertypen festgelegt (PoV 7)
            mShootFx = ShootOf(tRuntime, tNode); // 2.4.4: neun Parameter ab PoV 7.5.0, sonst acht
            if (tCast != null && tNode != null)
            {
                mCastCopy = AccessTools.Method(tCast, "Copy", new[] { tNode, typeof(Player), typeof(HitData.DamageTypes), typeof(Vector3), typeof(Vector3), typeof(bool) });
                if (mCastCopy != null && mCastCopy.ReturnType != typeof(HitData)) mCastCopy = null;
                // 2.0.3: Sterne und Geisterpfeile wie PoVs eigene Geschosse (GemRuntime.Shards) ueber GemCast.Build(projectile: true)
                mCastBuild = AccessTools.Method(tCast, "Build", new[] { tNode, typeof(Player), typeof(Character), typeof(HitData.DamageTypes), typeof(Vector3), typeof(Vector3), typeof(float), typeof(bool), typeof(bool) });
                if (mCastBuild != null && mCastBuild.ReturnType != typeof(HitData)) mCastBuild = null;
                mCastProjectiles = AccessTools.Method(tCast, "Projectiles", new[] { tNode });
            }
            if (mShootFx == null || mCastCopy == null || fEvShotPrefab == null || fEvHitDamage == null)
                failed.Add("GemRuntime.Shoot/GemCast.Copy/GemEvent.ShotPrefab fehlt (Hail of Shafts ohne Wirkung)");
        }
    }
}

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
            d.m_blunt = WeaponBase(me, ev) * V(def, "share", rank) * More(fDamageMore, mods);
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
            string shot = fEvShotPrefab.GetValue(ev) as string;
            if (string.IsNullOrEmpty(shot) || ZNetScene.instance == null) return; // nur aus einem Schuss (wie Bowstring Echo)
            GameObject prefab = ZNetScene.instance.GetPrefab(shot);
            if (prefab == null || prefab.GetComponent<Projectile>() == null) return;
            var d = (HitData.DamageTypes)fEvHitDamage.GetValue(ev);
            d.Modify(V(def, "share", rank) * More(fDamageMore, mods));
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
                    if (h != null) mShootFx.Invoke(null, new object[] { s.Prefab, s.Me, origin, dir, ShaftSpeed, h, s.Node, null });
                }
                catch (Exception ex) { Fail("Hail of Shafts", ex); }
                finally { curRunNode = null; curRunAny = false; inEcho = false; echoScale = 1f; }
            }
        }

        // Aus InitEffects
        static void InitShafts(Type tRuntime, Type tCast, Type tEvent, List<string> failed)
        {
            shafts = new List<Shaft>();
            if (tEvent != null)
            {
                fEvShotPrefab = AccessTools.Field(tEvent, "ShotPrefab");
                if (fEvShotPrefab != null && fEvShotPrefab.FieldType != typeof(string)) fEvShotPrefab = null;
            }
            if (tRuntime != null)
            {
                mShootFx = AccessTools.Method(tRuntime, "Shoot");
                if (mShootFx != null && mShootFx.GetParameters().Length != 8) mShootFx = null;
            }
            if (tCast != null && tNode != null)
            {
                mCastCopy = AccessTools.Method(tCast, "Copy");
                if (mCastCopy != null && mCastCopy.GetParameters().Length != 6) mCastCopy = null;
                // 1.6.3: Sterne und Geisterpfeile wie PoVs eigene Geschosse (GemRuntime.Shards) ueber GemCast.Build(projectile: true)
                mCastBuild = AccessTools.Method(tCast, "Build", new[] { tNode, typeof(Player), typeof(Character), typeof(HitData.DamageTypes), typeof(Vector3), typeof(Vector3), typeof(float), typeof(bool), typeof(bool) });
                if (mCastBuild != null && mCastBuild.ReturnType != typeof(HitData)) mCastBuild = null;
                mCastProjectiles = AccessTools.Method(tCast, "Projectiles", new[] { tNode });
            }
            if (mShootFx == null || mCastCopy == null || fEvShotPrefab == null || fEvHitDamage == null)
                failed.Add("GemRuntime.Shoot/GemCast.Copy/GemEvent.ShotPrefab fehlt (Hail of Shafts ohne Wirkung)");
        }
    }
}

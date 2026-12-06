// PoV Gem Extensions 2.0.7, Nachtraege des Nutzers (05.12.2026, ueber den Hauptchat): "Ich will das die Gem Extensions auch bei jedem
// Tooltip einer Aura, Effect oder Skill gems hinzufuegen welcher Gem diese Supporten kann. Ausserem scheint es so zu sein das die neuen
// skill effect gems von PoV nicht mit meinen supports funktionieren."
// (1) Fehler, Ursache (IL von PoV 7.0.2 belegt):
//     a) SupportsPostfix liess unsere Effekt-Supports (Hair Trigger ... Afterburn) nur an Rolle 1 zu. PoV erlaubt Supports auch an
//        Rolle 4/5 (Techniken und Gifts mit Chips, Accepts & Tags) - die neuen PoV-7-Skills. Folge: nicht anlegbar.
//     b) Die Wirkung (Infusion, Keen Facet, Afterburn) lief nur waehrend GemRuntime.Run, das PoV nur aus MetaEnergy.Feed ruft (ausgeloest).
//        Spells von Hand (SpellGems.Run, Comet, Firestorm, Waende ...) und Techniken (TechniqueUse.Hit) treffen ueber GemHits.Deal mit
//        ihrem Knoten; DealPrefix brach dort ab. Folge: nur die Nachteile (SupportMods) wirkten.
//     Fix: DealPrefix wendet ausserhalb von Run die Supports des treffenden Knotens an; Narrow Focus, Keen Facet, Frost/Storm Infusion
//     und Afterburn passen jetzt auch an Techniken/Gifts (wenn PoVs Regel ja sagt). Hair Trigger und Twin Echo bleiben bei Effekten
//     (Rolle 1), weil sie nur beim Ausloesen wirken (Ruhezeit, Wiederholung).
// (2) Tooltip-Zeile "Compatible supports (n): ..." (bis 2.0.10 "Supported by (n)") an jedem Gem, der Supports aufnimmt. Die Liste fragt fuer jeden Support-Gem PoVs
//     GemBoard.Supports(s, gem) - dieselbe Methode (mit allen Postfixes), die im Spiel ueber das Anlegen entscheidet.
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
        static readonly float[] hitSup = new float[16];
        static readonly Dictionary<object, float> hitPoolAt = new Dictionary<object, float>();
        static readonly Dictionary<object, string> supportedByCache = new Dictionary<object, string>();
        static float supportedByStamp;
        static MethodInfo mSbAll, mSbName;
        static FieldInfo fSbHidden;

        // Reine Regel (offline getestet): welche unserer Effekt-Supports an welche Rolle passen (PoVs Tag-Regel kommt noch dazu).
        internal static bool EffectSupportFits(int kind, int role)
        {
            if (role == 1) return true;
            if (role != 4 && role != 5) return false;
            var k = (SupportKind)kind;
            return k == SupportKind.NarrowFocus || k == SupportKind.KeenFacet || k == SupportKind.FrostInfusion ||
                   k == SupportKind.StormInfusion || k == SupportKind.Afterburn;
        }

        // Treffer eines Knotens ausserhalb von GemRuntime.Run (Spell von Hand, Technik): seine eigenen Supports anwenden.
        static void DealOwnNode(Character c, ref HitData.DamageTypes d, Vector3 origin, object e, bool area)
        {
            try
            {
                if (!OwnSupports(e, hitSup)) return;
                if (hitSup[(int)SupportKind.FrostInfusion] > 0f || hitSup[(int)SupportKind.StormInfusion] > 0f)
                {
                    float total = d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
                    bool frost = hitSup[(int)SupportKind.FrostInfusion] >= hitSup[(int)SupportKind.StormInfusion];
                    d.m_blunt = d.m_slash = d.m_pierce = d.m_fire = d.m_frost = d.m_lightning = d.m_poison = d.m_spirit = 0f;
                    if (frost) d.m_frost = total; else d.m_lightning = total;
                }
                if (hitSup[(int)SupportKind.KeenFacet] > 0f)
                {
                    float chance = 0f, mult = 1.5f;
                    if (mCastOwn != null) FireCrit(giDef(nodeGem(e)), mCastOwn.Invoke(null, new[] { e }), out chance, out mult);
                    if (UnityEngine.Random.value < Mathf.Clamp01(chance + hitSup[(int)SupportKind.KeenFacet]))
                    {
                        d.Modify(Mathf.Max(1.5f, mult));
                        if (c != null && mMarkCrit != null) { try { mMarkCrit.Invoke(null, new object[] { c }); } catch (Exception) { } }
                    }
                }
                float burn = hitSup[(int)SupportKind.Afterburn];
                if (area && burn > 0f && mPool != null)
                {
                    float last;
                    if (!hitPoolAt.TryGetValue(e, out last) || Time.time - last > 1f)
                    {
                        hitPoolAt[e] = Time.time;
                        if (hitPoolAt.Count > 64) hitPoolAt.Clear();
                        mPool.Invoke(null, new object[] { origin, d.GetTotalDamage() * burn, 0f, 3f, groundSpell });
                    }
                }
                else if (!area && burn > 0f) ImpactBurn(e, c, origin, d.GetTotalDamage(), burn); // 2.2.3: Mjoelnir
            }
            catch (Exception ex) { Fail("Effekt-Supports an Spells/Techniken", ex); }
        }

        // ---------------------------------------------------------------- 2.2.3: Afterburn an Mjoelnir und Einherjar Blades
        // Entscheidung des Nutzers 06.12.2026 11:40 (ueber den Hauptchat): Afterburn soll an beiden wirken, nicht nur den Nachteil bringen.
        // - PoV bekommt die Treffer weiter mit area=false. Mit area=true haengte PoV HitTag Area (16) und Subject Area (114) an den
        //   Treffer (GemHits.Deal -> GemCast.Build -> GemCast.Tags/HitContext.Of, gleich in 7.0.2, 7.1.2, 7.2.1); Flaechenschaden-Boni
        //   des Spielers kaemen dazu = versteckter Mehrschaden. Ohne Afterburn bleibt der Schaden deshalb genau wie in 2.2.2.
        // - GE legt die Brandflaeche selbst (AilmentOps.Pool, wie jedes Afterburn) unter das getroffene Ziel: Mjoelnir am Hauptziel des
        //   Blitzes (Spruenge zaehlen nicht, wie die weiteren Ziele einer Flaeche), Einherjar Blades am Ziel des Schwertstosses.
        //   2.2.4 (Variante B, Entscheidung des Nutzers 13:00): bei Mjoelnir zaehlt der Keulenschlag mit (ImpactBlow sammelt, der Blitz
        //   legt die Flaeche aus Schlag + Blitz). 2.2.3 brannte nur aus dem Blitz.
        // - Viele Treffer: PoV addiert gleichartige Brandflaechen nicht (GroundEffects.Compute nimmt je Art die staerkste). GE sammelt
        //   deshalb den Schaden je Knoten UND Ziel und legt hoechstens alle 3 s (Lebensdauer der Flaeche) eine Flaeche mit burn x
        //   Gesammeltem je Sekunde unter dieses Ziel. Je Schadenspunkt brennt so genau so viel wie bei einem Flaechentreffer (burn x 3 s),
        //   egal wie oft getroffen wird. Je Ziel getrennt, weil eine Flaeche jeden Gegner darin trifft: aus der Summe ueber alle Ziele
        //   bekaeme in einer Gruppe jeder die ganze Summe (bei einem Flaechentreffer speist auch nur ein Treffer die Glut).
        internal const float AfterburnLife = 3f;
        static readonly Dictionary<object, float[]> impactLedgers = new Dictionary<object, float[]>();
        static bool impactSkip;

        // Reine Regel (offline getestet). st = { gesammelt, Zeit der letzten Flaeche, Zeit des letzten Treffers, Treffer }; Start
        // { 0, -1000, -1000, 0 }. Rueckgabe: Brand je Sekunde der jetzt faelligen Flaeche, 0 = keine. Ein Rest verfaellt, wenn
        // AfterburnLife lang nichts traf.
        internal static float ImpactStep(float[] st, float now, float dmg, float burn, out int hits, out float sum)
        {
            hits = 0; sum = 0f;
            if (st == null || dmg <= 0f || burn <= 0f) return 0f;
            if (now - st[2] > AfterburnLife) { st[0] = 0f; st[3] = 0f; }
            st[2] = now; st[0] += dmg; st[3] += 1f;
            if (now - st[1] < AfterburnLife) return 0f;
            hits = (int)st[3]; sum = st[0];
            st[1] = now; st[0] = 0f; st[3] = 0f;
            return sum * burn;
        }

        // 2.2.4 (Entscheidung des Nutzers 13:00, Variante B): Mjoelnirs Keulenschlag zaehlt fuer Afterburn wie ein Flaechentreffer.
        // Nur sammeln, keine Flaeche legen: der Blitz desselben Schlags (naechstes Update) legt sie dann aus Schlag + Blitz. Reine Regel
        // wie ImpactStep (gleiches st, gleiche Verfallsregel), offline getestet.
        internal static void ImpactCollect(float[] st, float now, float dmg)
        {
            if (st == null || dmg <= 0f) return;
            if (now - st[2] > AfterburnLife) { st[0] = 0f; st[3] = 0f; }
            st[2] = now; st[0] += dmg; st[3] += 1f;
        }

        static float[] ImpactLedger(object e, Character c)
        {
            object key = c != null ? (object)Tuple.Create(e, (object)c) : e; // je Knoten und Ziel
            float[] st;
            if (!impactLedgers.TryGetValue(key, out st))
            {
                if (impactLedgers.Count > 64) impactLedgers.Clear();
                st = new[] { 0f, -1000f, -1000f, 0f };
                impactLedgers[key] = st;
            }
            return st;
        }

        // Mjoelnirs Keulenschlag (TechDamagePrefix, vor dem Blitz): Schaden des Schlags ins Gesammelte, wenn Afterburn im Sockel steckt.
        // PoV bekommt den Schlag unveraendert (kein HitTag/Subject Area): ohne Afterburn bleibt alles wie in 2.2.3.
        static void ImpactBlow(object node, Character c, float blow)
        {
            if (node == null || c == null || blow <= 0f || mPool == null) return;
            try
            {
                if (!OwnSupports(node, hitSup) || hitSup[(int)SupportKind.Afterburn] <= 0f) return;
                ImpactCollect(ImpactLedger(node, c), Time.time, blow);
            }
            catch (Exception ex) { Fail("Afterburn am Einschlag (Schlag)", ex); }
        }

        // Mjoelnir oder Einherjar Blades? (Name fuer die Diagnosezeile, sonst null)
        static string ImpactGemName(object def)
        {
            if (def == null) return null;
            object m; EffectSpec es;
            if (techDefById.TryGetValue(MjolnirId, out m) && ReferenceEquals(m, def)) return "Mjölnir";
            if (effectByDef.TryGetValue(def, out es) && es.Kind == EffectKind.Blades) return es.Name;
            return null;
        }

        static void ImpactBurn(object e, Character c, Vector3 origin, float dmg, float burn)
        {
            if (impactSkip || e == null || mPool == null || burn <= 0f || dmg <= 0f) return;
            try
            {
                object gi = nodeGem(e);
                string name = ImpactGemName(gi != null ? giDef(gi) : null);
                if (name == null) return;
                float[] st = ImpactLedger(e, c);
                int hits; float sum;
                float dps = ImpactStep(st, Time.time, dmg, burn, out hits, out sum);
                if (dps <= 0f) return;
                Vector3 at = c != null ? c.transform.position : origin; // unter dem Ziel (PoV sucht den Boden darunter)
                mPool.Invoke(null, new object[] { at, dps, 0f, AfterburnLife, groundSpell });
                GemDiag(name, gi != null ? EffRank(gi) : 1, "Afterburn am Einschlag", hits, dps * AfterburnLife,
                        "Brandflaeche " + dps.ToString("0.#") + " Feuer/s fuer " + AfterburnLife.ToString("0") + " s aus " + sum.ToString("0.#") +
                        " gesammeltem Trefferschaden (" + Pct(burn) + " je s)" + (c != null ? ", unter " + Utils.GetPrefabName(c.gameObject) : ""));
            }
            catch (Exception ex) { Fail("Afterburn am Einschlag", ex); }
        }

        // ---------------------------------------------------------------- "Compatible supports" (bis 2.0.10 "Supported by")
        // 2.0.11: eigener, neuer Schluessel, damit nichts mit PoVs "Supported by" (gem.ui.supported, Supports in der Reihe) verwechselt
        // wird und keine alte Uebersetzung des frueheren Schluessels gem.prop.supportedby stehen bleibt.
        internal const string CompatibleSupportsKey = "gem.prop.compatible-supports", CompatibleSupportsEn = "Compatible supports";

        internal static List<object> SupportersOf(object def)
        {
            var r = new List<object>();
            if (def == null || mSupportsFn == null || fDefRole == null || !SbBind()) return r;
            var all = mSbAll.Invoke(null, null) as IEnumerable;
            if (all == null) return r;
            foreach (object s in all)
            {
                if (s == null || Convert.ToInt32(fDefRole.GetValue(s)) != 2 || (fSbHidden != null && (bool)fSbHidden.GetValue(s))) continue;
                if ((bool)mSupportsFn.Invoke(null, new[] { s, def })) r.Add(s);
            }
            return r;
        }

        static bool SbBind()
        {
            if (mSbAll != null && mSbName != null) return true;
            if (tCat == null || tGemDef == null) return false;
            mSbAll = AccessTools.PropertyGetter(tCat, "All");
            mSbName = AccessTools.Method(tCat, "Name", new[] { tGemDef });
            fSbHidden = AccessTools.Field(tGemDef, "Hidden");
            return mSbAll != null && mSbName != null;
        }

        internal static string SupportedByText(object def)
        {
            if (def == null || fDefRole == null || Convert.ToInt32(fDefRole.GetValue(def)) == 2) return null;
            if (Time.realtimeSinceStartup - supportedByStamp > 30f) { supportedByCache.Clear(); supportedByStamp = Time.realtimeSinceStartup; }
            string t;
            if (supportedByCache.TryGetValue(def, out t)) return t;
            var names = new List<string>();
            foreach (object s in SupportersOf(def)) names.Add(mSbName.Invoke(null, new[] { s }) as string);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            t = names.Count == 0 ? null
                : "<size=85%><color=#9FB7C9>" + CwL(CompatibleSupportsKey, CompatibleSupportsEn) + " (" + names.Count + "):</color> " +
                  string.Join(", ", names.ToArray()) + "</size>";
            supportedByCache[def] = t;
            return t;
        }

        static void AddSupportedBy(ItemDrop.ItemData item, List<string> rows)
        {
            try
            {
                object def = ItemDef(item);
                string t = def != null ? SupportedByText(def) : null;
                if (t != null && !rows.Contains(t)) rows.Add(t);
            }
            catch (Exception e) { Fail("Tooltip Compatible supports", e); }
        }
    }
}

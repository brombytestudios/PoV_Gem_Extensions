// PoV Gem Extensions 2.0.10 (05.12.2026, Wunsch des Nutzers nach Spieltest 4, Wortlaut: „kannst du bitte das so machen das wenn
// gems von supports unterstützt werden oder durch tree nodes das die gems auch korrekt anzeigen wie viel % Buff sie gerade geben“).
//
// Der Tooltip eines gesteckten, wirkenden Gems zeigt die Werte, die gerade wirken:
// - Im Beschreibungstext steht hinter jedem Wert, den Supports, Baum oder Ausruestung aendern, "(now X)" (gruen wie PoVs "Active").
//   Dazu laeuft PoVs GemCatalog.Describe ein zweites Mal; waehrend dieses Laufs liefert ein Postfix auf GemCatalog.Value fuer
//   diesen Gem den wirkenden Wert. Beide Texte werden Zahl fuer Zahl zusammengefuehrt (NowMerge).
// - Darunter eine Zeile mit der Herkunft, z. B. "Now: aura effect +32% (supports +20%, tree/gear +10%)" oder
//   "Now: supports 30% more damage".
// Eine Quelle der Wahrheit: der wirkende Wert kommt aus denselben Funktionen, mit denen die Wirkung rechnet:
// - eigene Auren: AuraNow (P x GemAuras.Strength, PulsePostfix) und ZoneNow (Zonen-Auren, ZonePulse), Radius GemAuras.Radius;
// - eigene Effekte: FxNow (PoVGemLevels.Effects.cs, einzige Stelle, die rangabhaengige Effektwerte liest);
// - PoVs Auren Rune/Endurance/Renewal (P x GemAuras.Strength) und Poison (dazu GemCast.Periodic): PoVs eigene Formel aus
//   GemAuras.Pulse, CutWindowTest prueft sie im IL von PoV 7.0.2 und 7.0.3.
// Nicht abgedeckt (siehe Docs\Zusatzmods.md, 2.0.10): PoVs Skill-Schaden, Projektions- und Fluch-Aura, Auren anderer Mods
// (GemDef.Ext), die Feuer-Aura (zeigt ihren aktuellen Schaden schon selbst). PoVs eigene Live-Zeile ("With your attributes":
// Radius, Projektile, Dauer, Fluch-Wert, Krit) bleibt, wie sie ist.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        const string NowColor = NowText.Color;

        // PoVs eigene Auren mit einem Wert, der mit GemAuras.Strength waechst (GemAuras.Pulse in PoV 7.0.2/7.0.3)
        static readonly Dictionary<string, string> PovAuraParam = new Dictionary<string, string>
        {
            { "rune-aura", "shield" }, { "endurance-aura", "more" }, { "renewal-aura", "regen" }, { "poison-aura", "dps" }
        };

        static MethodInfo mNowDescribe, mNowCellOf, mNowWorking1, mNowAurasStrength, mNowCastS, mNowWorks, mNowNodeRank;
        static FieldInfo fNowGiDef, fNowGiRank;
        static bool nowOn;
        static NowCtx nowCtx;

        sealed class NowCtx
        {
            public object Def, Node, Gi, Mods;
            public int Rank;
            public float Strength = 1f;
            public AuraSpec Aura;
            public readonly HashSet<string> AuraScaled = new HashSet<string>();
            public string PovParam;
            public bool Fx, Busy;
            public readonly NowWhy Why = new NowWhy();
        }

        // Herkunft der Abweichung fuer die Tooltip-Zeile (FxNow fuellt sie bei der Anzeige, bei der Wirkung ist sie null)
        sealed class NowWhy
        {
            readonly List<string> keys = new List<string>();
            public readonly List<string> Parts = new List<string>();

            void Put(string key, string text)
            {
                if (keys.Contains(key)) return;
                keys.Add(key);
                Parts.Add(text);
            }

            public void More(string key, float f, string what) // Supports: "x% more <what>"
            {
                if (NowChanged(f)) Put("more-" + key, "supports " + Num(Mathf.Abs(f - 1f) * 100f) + "% " + (f >= 1f ? "more " : "less ") + what);
            }

            public void Inc(string key, float f, string what) // Supports: "+x% <what>"
            {
                if (NowChanged(f)) Put("inc-" + key, "supports " + NowSigned(f) + " " + what);
            }

            public void Tree(string key, float f, string what) // Baum, Gaben und Ausruestung: "+x% <what>"
            {
                if (NowChanged(f)) Put("tree-" + key, "tree/gear " + NowSigned(f) + " " + what);
            }

            public void Note(string key, string text) { Put("note-" + key, text); }
        }

        static bool NowChanged(float f) { return Mathf.Abs(f - 1f) > 0.0005f; }

        static string NowSigned(float f)
        {
            float p = (f - 1f) * 100f;
            return (p < 0f ? "-" : "+") + Num(Mathf.Abs(p)) + "%";
        }

        // Wert eines eigenen Aura-Parameters, wie er wirkt: P x GemAuras.Strength (PulsePostfix und Tooltip)
        static float AuraNow(object def, string param, float strength) { return P(def, param) * strength; }

        // ---------------------------------------------------------------- Einrichten

        static string InitNow(Harmony harmony, List<string> failed)
        {
            Type tText = AccessTools.TypeByName("PassiveTree.Gems.GemText");
            Type tLevels = AccessTools.TypeByName("PassiveTree.Gems.GemLevels");
            Type tAurasCore = AccessTools.TypeByName("PassiveTree.Auras");
            Type tCast = AccessTools.TypeByName("PassiveTree.Gems.GemCast");
            Type tStatSet = AccessTools.TypeByName("PassiveTree.StatSet");
            if (tText == null || tLevels == null || tCat == null || tGemDef == null || tGemInstance == null || tNode == null)
                return "Wirkwert-Anzeige aus (PoV-Typen fehlen)";
            mNowDescribe = AccessTools.Method(tCat, "Describe", new[] { tGemDef, typeof(int), typeof(bool) });
            mNowCellOf = AccessTools.Method(tText, "CellOf", new[] { typeof(ItemDrop.ItemData) });
            mNowWorking1 = AccessTools.Method(tLevels, "Working", new[] { tGemInstance });
            mNowWorks = AccessTools.PropertyGetter(tNode, "Works");
            mNowNodeRank = AccessTools.PropertyGetter(tNode, "Rank");
            fNowGiDef = AccessTools.Field(tGemInstance, "Def");
            fNowGiRank = AccessTools.Field(tGemInstance, "Rank");
            // optional: Anteil von Baum und Ausruestung an der Aura-Wirkung (Auras.Strength(GemCast.S), ohne die Supports der Reihe)
            mNowAurasStrength = tAurasCore != null && tStatSet != null ? AccessTools.Method(tAurasCore, "Strength", new[] { tStatSet }) : null;
            mNowCastS = tCast != null ? AccessTools.PropertyGetter(tCast, "S") : null;

            var need = new object[] { mNowDescribe, mNowCellOf, mNowWorking1, mNowWorks, mNowNodeRank, fNowGiDef, fNowGiRank, mCatValue,
                                      mAuraStrength, mAuraRadius, mDefP, fNodeMods, mSchemeGet, fSchemeNodes, mRank };
            string[] names = ("GemCatalog.Describe,GemText.CellOf,GemLevels.Working,Node.Works,Node.Rank,GemInstance.Def,GemInstance.Rank," +
                              "GemCatalog.Value,GemAuras.Strength,GemAuras.Radius,GemDef.P,Node.Mods,GemPlayer.Scheme,Scheme.Nodes,GemCatalog.Rank").Split(',');
            for (int i = 0; i < need.Length; i++) if (need[i] == null) return "Wirkwert-Anzeige aus (fehlt: " + names[i] + ")";
            if (mNowDescribe.ReturnType != typeof(string) || mNowCellOf.ReturnType != typeof(string) || mNowWorking1.ReturnType != typeof(int))
                return "Wirkwert-Anzeige aus (Signaturen)";

            int before = failed.Count;
            Try(failed, "GemCatalog.Value (Wirkwert)", delegate { harmony.Patch(mCatValue, null, Hm("ValueNowPostfix")); });
            if (failed.Count > before) return "Wirkwert-Anzeige aus (GemCatalog.Value nicht gepatcht)";
            nowOn = true;

            int pov = 0;
            foreach (string id in PovAuraParam.Keys)
            {
                try { if (mCatFind.Invoke(null, new object[] { id }) != null) pov++; }
                catch (Exception) { }
            }
            int auras = 0;
            foreach (AuraSpec a in auraById.Values) if (a.Works || a.Zone != ZoneKind.None) auras++;
            return "Wirkwert-Anzeige an: eigene Auren " + auras + ", PoV-Auren " + pov + "/" + PovAuraParam.Count + ", eigene Effekte " +
                   effectByDef.Count + (mNowAurasStrength != null && mNowCastS != null ? "" : " (ohne Aufteilung Baum/Supports)") + ".";
        }

        // ---------------------------------------------------------------- Tooltip

        // Aus RowsPostfix: rows[0] ist PoVs Beschreibung (GemCatalog.Describe mit dem Rang des Items).
        static void AddNow(ItemDrop.ItemData item, List<string> rows)
        {
            if (!nowOn || item == null || rows == null || rows.Count == 0 || nowCtx != null) return;
            try
            {
                object node = NodeOfItem(item);
                if (node == null) return;
                object def = DefOfNode(node);
                if (def == null) return;
                int rank;
                if (!DescribeRank(def, item, rows[0], out rank)) return;
                string line, now;
                string merged = NowDescribe(node, rank, rows[0], out line, out now);
                if (merged == null && now == null) return;
                if (merged != null) rows[0] = merged;
                else rows.Insert(1, "<color=" + NowColor + ">" + CwL("gem.now.label", "Now") + ":</color> " + now);
                if (line != null) rows.Insert(1, line);
            }
            catch (Exception e) { Fail("Wirkwert-Anzeige", e); }
        }

        // Kern (auch fuer die Sonde): Beschreibung desc (Rang rank) mit den wirkenden Werten des Nodes. Ergebnis: zusammengefuehrter
        // Text oder null (nichts weicht ab oder der Text passt nicht Zahl fuer Zahl; dann steht der Text mit wirkenden Werten in now).
        static string NowDescribe(object node, int rank, string desc, out string line, out string now)
        {
            line = null;
            now = null;
            NowCtx c = NewNowCtx(node);
            if (c == null) return null;
            string text;
            nowCtx = c;
            try { text = (string)mNowDescribe.Invoke(null, new object[] { c.Def, rank, true }); }
            finally { nowCtx = null; }
            if (text == null || text == desc) return null;
            string merged = NowMerge(desc, text);
            line = NowLine(c);
            if (merged == null) { now = text; return null; }
            return merged == desc ? null : merged;
        }

        static object DefOfNode(object node)
        {
            object gi = node != null ? nodeGem(node) : null;
            return gi != null ? giDef(gi) : null;
        }

        static object NodeOfItem(ItemDrop.ItemData item)
        {
            string cell = mNowCellOf.Invoke(null, new object[] { item }) as string;
            if (string.IsNullOrEmpty(cell)) return null;
            object scheme = mSchemeGet.Invoke(null, null);
            var nodes = scheme != null ? fSchemeNodes.GetValue(scheme) as IDictionary : null;
            object node = nodes != null && nodes.Contains(cell) ? nodes[cell] : null;
            if (node == null || !(bool)mNowWorks.Invoke(node, null)) return null;
            return node;
        }

        // Rang, mit dem PoVs Rows die Beschreibung gebaut hat: GemLevels.Working(new GemInstance { Def, Rank = Rang des Items }).
        // Der Rang des Items ist EffRankOfItem (RowsTranspiler), sonst PoVs RankOf. Nur wenn der Text gleich herauskommt.
        static bool DescribeRank(object def, ItemDrop.ItemData item, string desc, out int rank)
        {
            rank = 0;
            var tries = new List<int> { EffRankOfItem(item) };
            if (mRankOfItem != null)
            {
                try { tries.Add((int)mRankOfItem.Invoke(null, new object[] { item })); }
                catch (Exception) { }
            }
            foreach (int r in tries)
            {
                object gi = Activator.CreateInstance(tGemInstance);
                fNowGiDef.SetValue(gi, def);
                fNowGiRank.SetValue(gi, r);
                int w = (int)mNowWorking1.Invoke(null, new[] { gi });
                if ((string)mNowDescribe.Invoke(null, new object[] { def, w, true }) == desc) { rank = w; return true; }
            }
            return false;
        }

        static NowCtx NewNowCtx(object node)
        {
            object gi = nodeGem(node);
            object def = gi != null ? giDef(gi) : null;
            if (def == null) return null;
            var c = new NowCtx { Node = node, Gi = gi, Def = def, Mods = fNodeMods.GetValue(node), Rank = EffRank(gi) };
            string id = defId(def), pov;
            AuraSpec a;
            if (id != null && auraById.TryGetValue(id, out a) && (a.Works || a.Zone != ZoneKind.None))
            {
                c.Aura = a;
                if (a.Works)
                    for (int m = 0; m < a.ModStats.Count; m++)
                        if (a.StatValues[m] != null && a.ModParams[m] >= 0) c.AuraScaled.Add(a.Params[a.ModParams[m]]);
            }
            else if (id != null && PovAuraParam.TryGetValue(id, out pov)) c.PovParam = pov;
            else if (effectByDef.ContainsKey(def)) c.Fx = true;
            else return null;
            if (c.Aura != null || c.PovParam != null) c.Strength = Convert.ToSingle(mAuraStrength.Invoke(null, new[] { node }));
            return c;
        }

        // Postfix auf GemCatalog.Value: nur waehrend NowDescribe und nur fuer den Gem des Kontexts; Wiedereintritt (FxNow liest
        // selbst GemCatalog.Value) liefert den unveraenderten Wert.
        static void ValueNowPostfix(object __0, string __1, ref float __result)
        {
            NowCtx c = nowCtx;
            if (c == null || c.Busy || __1 == null || !ReferenceEquals(__0, c.Def)) return;
            c.Busy = true;
            try
            {
                float v;
                if (TryNow(c, __1, out v)) __result = v;
            }
            catch (Exception e) { Fail("Wirkwert", e); }
            finally { c.Busy = false; }
        }

        static bool TryNow(NowCtx c, string name, out float v)
        {
            v = 0f;
            if (c.Aura != null || c.PovParam != null)
            {
                if (name == "radius") { v = Convert.ToSingle(mAuraRadius.Invoke(null, new[] { c.Node })); return true; } // wie Pulse
                if (c.Aura != null)
                {
                    if (c.Aura.Works) { if (!c.AuraScaled.Contains(name)) return false; v = AuraNow(c.Def, name, c.Strength); return true; }
                    if (c.Aura.Params.Count > 0 && name == c.Aura.Params[0]) { v = ZoneNow(c.Aura, c.Def, c.Strength); return true; }
                    return false;
                }
                if (name != c.PovParam) return false;
                return PovAuraNow(c, name, out v);
            }
            if (c.Fx && Array.IndexOf(FxNowParams, name) >= 0) { v = FxNow(c.Def, name, c.Rank, c.Mods, c.Node, c.Why); return true; }
            return false;
        }

        // PoVs Auren wie in GemAuras.Pulse: Rune (shield), Endurance (more), Renewal (regen je Sekunde) = P x Strength; Poison: je Puls
        // P(dps) x Puls x Strength durch GemCast.Periodic, hier zurueck auf je Sekunde.
        static bool PovAuraNow(NowCtx c, string name, out float v)
        {
            v = AuraNow(c.Def, name, c.Strength);
            if (name != "dps") return true;
            if (mPeriodic == null || mTunOf == null) return false;
            float pulse = Mathf.Max(0.1f, Convert.ToSingle(mTunOf.Invoke(null, new object[] { "gem.board.aura-pulse" })));
            var d = new HitData.DamageTypes();
            d.m_poison = P(c.Def, "dps") * pulse * c.Strength;
            var args = new object[] { d, c.Node };
            mPeriodic.Invoke(null, args);
            v = ((HitData.DamageTypes)args[0]).m_poison / pulse;
            return true;
        }

        // Zeile unter der Beschreibung: Herkunft der Abweichung
        static string NowLine(NowCtx c)
        {
            var parts = new List<string>();
            if (c.Aura != null || c.PovParam != null)
            {
                int nodeRank = (int)mNowNodeRank.Invoke(c.Node, null);
                float rankFactor = Convert.ToSingle(mRank.Invoke(null, new object[] { 1f, nodeRank }));
                float total = c.Strength / Mathf.Max(0.0001f, rankFactor);
                if (!NowChanged(total)) return null;
                float tree = AuraTreeFactor();
                float sup = total / Mathf.Max(0.0001f, tree);
                var why = new List<string>();
                if (NowChanged(sup)) why.Add("supports " + NowSigned(sup));
                if (NowChanged(tree)) why.Add("tree/gear " + NowSigned(tree));
                parts.Add("aura effect " + NowSigned(total) + (why.Count > 0 ? " (" + string.Join(", ", why.ToArray()) + ")" : ""));
            }
            else parts.AddRange(c.Why.Parts);
            if (parts.Count == 0) return null;
            return "<size=85%><color=" + NowColor + ">" + CwL("gem.now.label", "Now") + ":</color> <color=#9FB7C9>" +
                   string.Join(" · ", parts.ToArray()) + "</color></size>";
        }

        // Aura-Wirkung aus Baum und Ausruestung allein: Auras.Strength(GemCast.S) (ohne die Support-Werte der Reihe); sonst 1
        static float AuraTreeFactor()
        {
            if (mNowAurasStrength == null || mNowCastS == null) return 1f;
            try { return Convert.ToSingle(mNowAurasStrength.Invoke(null, new[] { mNowCastS.Invoke(null, null) })); }
            catch (Exception) { return 1f; }
        }

        static string NowMerge(string a, string b) { return NowText.Merge(a, b); }
    }

    // Reine Textarbeit (ohne Unity, offline in CutWindowTest geprueft): zwei Beschreibungen, die sich nur in Zahlen unterscheiden,
    // zusammenfuehren. Hinter jede abweichende Zahl (samt %, </color> und Einheit m/s) kommt "(now X)" in Gruen. null, wenn die
    // Texte nicht Zahl fuer Zahl zusammenpassen.
    internal static class NowText
    {
        internal const string Color = "#8fe08f"; // PoVs Farbe fuer "Active"
        static readonly Regex Number = new Regex(@"(\d+(?:[.,]\d+)?)");
        static readonly Regex Tail = new Regex(@"^(?<pct>%)?(?<close></color>)?(?<unit> (?:m|s)(?![\w]))?");

        internal static string Merge(string a, string b)
        {
            if (a == null || b == null) return null;
            if (a == b) return a;
            string[] x = Number.Split(a), y = Number.Split(b);
            if (x.Length != y.Length) return null;
            for (int i = 0; i < x.Length; i += 2) if (x[i] != y[i]) return null;
            var sb = new StringBuilder(a.Length + 64);
            string carry = null; // Rest des Textstuecks nach einer markierten Zahl
            for (int i = 0; i < x.Length; i++)
            {
                if ((i & 1) == 0) { sb.Append(carry ?? x[i]); carry = null; continue; }
                sb.Append(x[i]);
                if (x[i] == y[i]) continue;
                string next = i + 1 < x.Length ? x[i + 1] : "";
                Match m = Tail.Match(next);
                string pct = m.Groups["pct"].Value, unit = m.Groups["unit"].Value;
                sb.Append(m.Value).Append(" <color=").Append(Color).Append(">(now ").Append(y[i]).Append(pct).Append(unit).Append(")</color>");
                carry = next.Substring(m.Value.Length);
            }
            return sb.ToString();
        }
    }
}

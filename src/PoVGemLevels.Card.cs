// PoV Gem Extensions 2.3.6: GE-Zeilen auf PoVs kompakter Gem-Karte (ab PoV 7.3.0).
// PoV 7.3.0 baut den Gem-Tooltip aus GemText.Card(item): Titel mit Level, Kennzahlen (Metrics), Beschreibung, Zeilen (Rows) und,
// nur mit gehaltenem Alt, "Requires", "Damage types" und "Tags". GemText.Rows und GemText.Properties ruft dort nur noch der alte
// Text-Tooltip (GemItems.Describe); die Patches darauf bleiben fuer ihn und fuer PoV 7.2.1. Der Bridge-Testbau liest dieselbe
// Karte (PovModel.ReadCard) und bekommt damit dieselben Zeilen.
// - Transpiler: GemItems.RankOf(item) -> EffRankOfItem(item), damit Titel, Kennzahlen und Beschreibung mit dem Gem-Level rechnen.
// - Postfix, kompakter Teil: wirkende Werte "(now X)" in der Beschreibung (bzw. Zeile "Now:"), Schaden der Feuer-Aura, goldene
//   Zeile "Level l/max ... XP a/b", Kennzahl "Eitr reserve" mit dem festen Wert statt des Prozentwerts.
// - Postfix, Alt-Teil: "Compatible supports (n): ..." als zweite Zeile unter "Tags", "rest as <Art>" hinter "Damage types".
// Unter PoV 7.2.1 gibt es GemText.Card nicht: nichts wird gepatcht, alles bleibt wie in 2.3.5.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        static Harmony povHarmony; // fuer spaete Patches (Bridge-Tooltip, erst beim ersten Oeffnen des Schleiffensters geladen)
        static MethodInfo mCard;
        static FieldInfo fCardTitle, fCardNode, fCardMetrics, fCardDescription, fCardRows, fCardDamageTypes, fCardTags, fNodeReserve;
        static int cardSites;
        static bool cardOn;

        static string ReserveRuleInfo()
        {
            return "Eitr-Reserve je Support: " + (ReserveNewRule ? "PoVs Anteil (fester Wert x (1 + Anteil x Supports))" : "+5 Eitr (Regel bis PoV 7.2)");
        }

        static string InitCard(Harmony harmony, List<string> failed)
        {
            Type tText = AccessTools.TypeByName("PassiveTree.Gems.GemText");
            mCard = tText != null
                ? tText.GetMethod("Card", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(ItemDrop.ItemData) }, null)
                : null;
            if (mCard == null)
                return "Gem-Karte: PoV hat keine (vor 7.3.0), GE-Zeilen wie bisher ueber GemText.Rows und Properties. " + ReserveRuleInfo() + ".";
            Type tCard = mCard.ReturnType;
            fCardNode = PovField(tCard, "Node");
            fCardTitle = PovField(tCard, "Title"); // optional, nur fuer die Diagnose-Zeile
            fCardMetrics = PovField(tCard, "Metrics");
            fCardDescription = PovField(tCard, "Description");
            fCardRows = PovField(tCard, "Rows");
            fCardDamageTypes = PovField(tCard, "DamageTypes");
            fCardTags = PovField(tCard, "Tags");
            fNodeReserve = tNode != null ? PovField(tNode, "Reserve") : null; // optional: was die Aura gerade reserviert
            if (fNodeReserve != null && fNodeReserve.FieldType != typeof(float)) fNodeReserve = null;
            string miss = CardMissing();
            if (miss != null)
            {
                failed.Add("GemText.Card: " + miss + " (GE-Zeilen fehlen auf der Gem-Karte)");
                return "Gem-Karte: GE-Zeilen AUS (" + miss + "). " + ReserveRuleInfo() + ".";
            }
            int before = failed.Count;
            Try(failed, "GemText.Card", delegate { harmony.Patch(mCard, null, Hm("CardPostfix"), Hm("CardTranspiler")); });
            if (failed.Count > before) return "Gem-Karte: GE-Zeilen AUS (nicht gepatcht). " + ReserveRuleInfo() + ".";
            if (cardSites != 1) failed.Add("GemText.Card: " + cardSites + " statt 1 Rang-Stelle (Titel und Werte der Karte stehen evtl. auf Level 5)");
            cardOn = true;
            return "Gem-Karte (ab PoV 7.3.0): GE-Zeilen an (wirkende Werte, Level und XP, feste Eitr-Reserve; mit Alt: Compatible supports, " +
                   "rest as), Rang-Stellen: " + cardSites + ", Node.Reserve " + (fNodeReserve != null ? "gelesen" : "fehlt (Reserve gerechnet)") +
                   ". " + ReserveRuleInfo() + ".";
        }

        static string CardMissing()
        {
            var need = new object[] { fCardNode, fCardMetrics, fCardDescription, fCardRows, fCardDamageTypes, fCardTags, mItemOf };
            string[] names = "GemCard.Node,GemCard.Metrics,GemCard.Description,GemCard.Rows,GemCard.DamageTypes,GemCard.Tags,GemItems".Split(',');
            for (int i = 0; i < need.Length; i++) if (need[i] == null) return "fehlt: " + names[i];
            if (fCardMetrics.FieldType != typeof(List<KeyValuePair<string, string>>)) return "GemCard.Metrics hat einen anderen Typ";
            if (fCardRows.FieldType != typeof(List<string>)) return "GemCard.Rows hat einen anderen Typ";
            if (fCardDescription.FieldType != typeof(string) || fCardDamageTypes.FieldType != typeof(string) || fCardTags.FieldType != typeof(string))
                return "GemCard.Description, DamageTypes oder Tags ist kein Text";
            return null;
        }

        // Wie RowsTranspiler: der Rang des Items ist das Gem-Level (Gems mit Hoechstrang 5), sonst PoVs Rang.
        static IEnumerable<CodeInstruction> CardTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo eff = AccessTools.Method(typeof(PoVGemLevelsPlugin), "EffRankOfItem");
            foreach (CodeInstruction ci in instructions)
            {
                var m = ci.operand as MethodInfo;
                if (ci.opcode == OpCodes.Call && m != null && m.Name == "RankOf" && m.DeclaringType == mItemOf.DeclaringType)
                {
                    ci.operand = eff;
                    cardSites++;
                }
                yield return ci;
            }
        }

        static void CardPostfix(ItemDrop.ItemData item, object __result)
        {
            if (!cardOn || item == null || __result == null) return;
            object def = null;
            List<string> rows = null;
            try
            {
                def = ItemDef(item);
                if (def == null) return;
                rows = fCardRows.GetValue(__result) as List<string>;
                if (rows == null) { rows = new List<string>(); fCardRows.SetValue(__result, rows); }
            }
            catch (Exception e) { Fail("Gem-Karte", e); return; }
            CardNow(__result, item, rows);
            try
            {
                if (fireDef != null && firePrefabId != null && item.m_dropPrefab != null && item.m_dropPrefab.name == firePrefabId)
                    FireRows(item, rows); // aktueller Schaden der Feuer-Aura
                string level = LevelLine(item);
                if (level != null) rows.Add(level);
            }
            catch (Exception e) { Fail("Gem-Karte (Level)", e); }
            CardReserve(__result, def);
            CardDetails(__result, def);
            CardDiag(__result, def, rows);
        }

        // Je Gem eine Zeile fuer den Spieltest (einmal je Gem und Lage, hoechstens 80 je Sitzung)
        static readonly HashSet<string> cardDiagSeen = new HashSet<string>();

        static void CardDiag(object card, object def, List<string> rows)
        {
            try
            {
                if (cardDiagSeen.Count >= 80) return;
                bool board = fCardNode.GetValue(card) != null;
                string id = defId(def);
                if (!cardDiagSeen.Add(id + "|" + board)) return;
                string reserve = "-";
                var metrics = fCardMetrics.GetValue(card) as List<KeyValuePair<string, string>>;
                int at = metrics != null ? ReserveMetric(metrics, CwL("gem.card.reserve", "Eitr reserve")) : -1;
                if (at >= 0) reserve = metrics[at].Value;
                bool level = false;
                foreach (string r in rows) if (r != null && r.StartsWith("<color=#E8C25A>Level ", StringComparison.Ordinal)) level = true;
                string tags = fCardTags.GetValue(card) as string, types = fCardDamageTypes.GetValue(card) as string;
                log.LogInfo("[Gem-Diag] Karte " + id + (board ? " (im Board)" : " (nicht im Board)") + ": Titel '" + (fCardTitle != null ? fCardTitle.GetValue(card) : "?") +
                            "', Eitr reserve '" + reserve + "', Level-Zeile " + (level ? "ja" : "nein") + ", Zeilen " + rows.Count +
                            ", Compatible supports " + (tags != null && tags.IndexOf(CwL(CompatibleSupportsKey, CompatibleSupportsEn), StringComparison.Ordinal) >= 0 ? "ja" : "nein") +
                            ", rest as " + (types != null && types.IndexOf("rest as", StringComparison.Ordinal) >= 0 ? "ja" : "nein"));
            }
            catch (Exception e) { Fail("Gem-Karte (Diagnose)", e); }
        }

        // Wirkende Werte: AddNow arbeitet auf einer Liste, deren erster Eintrag PoVs Beschreibung ist. Auf der Karte ist das das Feld
        // Description; was AddNow dahinter einfuegt (Herkunft, "Now: ..."), kommt an den Anfang der Zeilen.
        static void CardNow(object card, ItemDrop.ItemData item, List<string> rows)
        {
            try
            {
                string desc = fCardDescription.GetValue(card) as string;
                if (string.IsNullOrEmpty(desc)) return;
                var tmp = new List<string> { desc };
                AddNow(item, tmp);
                if (tmp[0] != desc) fCardDescription.SetValue(card, tmp[0]);
                for (int i = tmp.Count - 1; i >= 1; i--) rows.Insert(0, tmp[i]);
            }
            catch (Exception e) { Fail("Gem-Karte (Wirkwerte)", e); }
        }

        // Kennzahl "Eitr reserve": PoV zeigt den Anteil in Prozent ("25% (+40%)"). Auren mit festem Wert zeigen Eitr: ohne Board den
        // festen Wert, auf dem Board das, was die Aura gerade reserviert (Node.Reserve, dieselbe Zahl, die Gem Rows je Reihe summiert),
        // dahinter wie bei PoV der Zusatz der Supports.
        static void CardReserve(object card, object def)
        {
            try
            {
                ConfigEntry<float> fixedEitr;
                if (reserveById.Count == 0 || !reserveById.TryGetValue(defId(def), out fixedEitr)) return;
                var metrics = fCardMetrics.GetValue(card) as List<KeyValuePair<string, string>>;
                if (metrics == null) return;
                object node = fCardNode.GetValue(card);
                float inc = 0f, now = -1f, costMore = 1f;
                if (node != null)
                {
                    inc = ReserveInc(node);
                    if (fNodeReserve != null) now = (float)fNodeReserve.GetValue(node);
                    object mods = fNodeMods != null ? fNodeMods.GetValue(node) : null;
                    if (mods != null && fCostMore != null) costMore = CostMoreSafe((float)fCostMore.GetValue(mods)); // 2.4.2: wie ReservePostfix
                }
                string value = ReserveText(Math.Max(0f, fixedEitr.Value), inc, costMore, now);
                string label = CwL("gem.card.reserve", "Eitr reserve");
                int at = ReserveMetric(metrics, label);
                if (at >= 0) metrics[at] = new KeyValuePair<string, string>(metrics[at].Key, value);
                else metrics.Add(new KeyValuePair<string, string>(label, value));
            }
            catch (Exception e) { Fail("Gem-Karte (Reserve)", e); }
        }

        // Rein (offline getestet): Stelle der Kennzahl "Eitr reserve". PoV legt den Namen ueber Wiki.Wrap("gem:reserve", Name) ab.
        internal static int ReserveMetric(List<KeyValuePair<string, string>> metrics, string label)
        {
            for (int i = 0; i < metrics.Count; i++)
            {
                string k = metrics[i].Key;
                if (k != null && (k == label || k.IndexOf("gem:reserve", StringComparison.Ordinal) >= 0 ||
                                  (!string.IsNullOrEmpty(label) && k.IndexOf(label, StringComparison.Ordinal) >= 0))) return i;
            }
            return -1;
        }

        // Rein (offline getestet): Text der Kennzahl. now > 0: was die Aura gerade reserviert; sonst fester Wert x (1 + Anteil) x CostMore.
        internal static string ReserveText(float fixedVal, float inc, float costMore, float now)
        {
            float add = Math.Max(0f, inc);
            float v = now > 0f ? now : fixedVal * (1f + add) * (costMore > 0f ? costMore : 1f);
            string s = ((float)Math.Round(v, 1)).ToString("0.#", CultureInfo.InvariantCulture);
            if (add > 0f) s += " (+" + ((float)Math.Round(add * 100f, 1)).ToString("0.#", CultureInfo.InvariantCulture) + "%)";
            return s;
        }

        // Alt-Teil der Karte: PoV schreibt je eine Zeile "Requires: ...", "Damage types: ..." und "Tags: ...".
        static void CardDetails(object card, object def)
        {
            try
            {
                string sup = SupportedByCard(def);
                if (sup != null)
                {
                    string tags = fCardTags.GetValue(card) as string;
                    fCardTags.SetValue(card, JoinDetail(tags, sup, "\n"));
                }
                string note = SpellRestNote(def);
                if (note != null)
                {
                    string types = fCardDamageTypes.GetValue(card) as string;
                    if (!string.IsNullOrEmpty(types)) fCardDamageTypes.SetValue(card, JoinDetail(types, note, "; "));
                }
            }
            catch (Exception e) { Fail("Gem-Karte (Alt-Zeilen)", e); }
        }

        // Rein (offline getestet): haengt extra mit sep an text, nie doppelt.
        internal static string JoinDetail(string text, string extra, string sep)
        {
            if (string.IsNullOrEmpty(extra)) return text;
            if (string.IsNullOrEmpty(text)) return extra;
            return text.IndexOf(extra, StringComparison.Ordinal) >= 0 ? text : text + sep + extra;
        }

        // "Compatible supports (n): a, b" ohne die Groessen-Marke des alten Tooltips
        internal static string SupportedByCard(object def)
        {
            string t = SupportedByText(def);
            return t == null ? null : t.Replace("<size=85%>", "").Replace("</size>", "");
        }
    }
}

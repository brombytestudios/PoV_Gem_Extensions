// PoV Gem Extensions 2.0.7: ein Uncut Gem fuer alles (Entscheidung des Nutzers 05.12.2026: "I want all uncut gems unified in one
// Uncut gem with the same functions like this window in the screenshot and all Categories"; Rueckfragen: "New item, convert old",
// "Same total").
// - Neuer Rohstein PT_GemUncutAll "Uncut Gem" (wie PoVs Rohsteine ueber GemItems.One, Stapel 20, Rang 1-5). Er oeffnet jeden Gem,
//   den einer der bisherigen Rohsteine oeffnet (Rollen Trigger, Effect, Support, Aura, Technique; Gift wie bei PoV nie).
// - Loot: in PoVs Loot-Katalog (Waehrungs-Pool je Familie und jede Beute-Tabelle) bekommen die vier alten Sorten Gewicht 0 und der
//   Uncut Gem die Summe ihrer Gewichte. Gleiche Gesamtmenge an Rohsteinen, Haendler und Belohnungen ziehen aus demselben Pool.
// - Altbestand: Inventory.Changed (Prefix, laeuft nach Load, AddItem, Verschieben) wandelt alte Rohsteine in Uncut Gems um, Rang und
//   Stapel bleiben. Spieler-Inventar beim Login, Truhen beim Laden/Oeffnen, Bodenfunde beim Aufheben. Alte Steine, die noch irgendwo
//   liegen, oeffnen bis dahin ebenfalls alles.
// - Config "10 - Uncut Gem" / "One Uncut Gem" (synchron). Aus: alles wie 2.0.6 (vier Sorten), bereits umgewandelte Steine bleiben
//   Uncut Gems und oeffnen weiter alles.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        const string UncutAll = "PT_GemUncutAll";
        const string UncutAllName = "Uncut Gem";
        const string UncutAllFlavor = "A raw stone with a spark inside. Cut it into any gem: skill, technique, support, trigger or aura.";
        const string UncutAllHint = "Right-click to cut it into any gem of its rank.";
        const string UncutAllIconRes = "item_uncut-all.png";
        const int RoleGift = 5;
        internal static readonly string[] OldUncuts = { "PT_GemUncutEffect", "PT_GemUncutSupport", "PT_GemUncutTrigger", "PT_GemUncutAura" };

        static ConfigEntry<bool> cfgUnified;
        static bool allMade;
        static GameObject allPrefab;
        static int convertedCount;
        // Loot: Zeile -> urspruengliches Gewicht (alte Sorten) bzw. eigene Zeilen des Uncut Gem
        static readonly Dictionary<object, float> oldLootWeights = new Dictionary<object, float>();
        static readonly List<KeyValuePair<object, List<object>>> allLootRows = new List<KeyValuePair<object, List<object>>>();
        static bool allLootLogged;

        static bool UnifiedOn { get { return cfgUnified != null && cfgUnified.Value && allMade; } }

        static void BindUncutConfig(ConfigFile cfg)
        {
            cfgUnified = cfg.Bind("10 - Uncut Gem", "One Uncut Gem", true, Synced(
                "An: ein Rohstein 'Uncut Gem' fuer alle Gems (Effekte, Techniken, Supports, Trigger, Auren). Er droppt so oft wie die " +
                "vier alten Sorten zusammen; alte Rohsteine werden beim Laden oder Aufheben umgewandelt (Rang bleibt). Aus: vier Sorten " +
                "wie bis 2.0.6.", null));
            cfgUnified.SettingChanged += delegate { ApplyUncutLoot(); if (fBeyondOffers != null) ApplyBeyond(); };
        }

        internal static bool IsOldUncut(string prefab) { return prefab != null && Array.IndexOf(OldUncuts, prefab) >= 0; }
        internal static bool IsAnyUncut(string prefab) { return prefab == UncutAll || IsOldUncut(prefab); }

        // Reine Regel (offline getestet): welche Rollen der Uncut Gem oeffnet. Wie die Vereinigung von PoVs GemItems.Opens.
        internal static bool AllOpensRole(int role) { return role >= RoleTrigger && role <= 4 && role != RoleGift; }

        // Reine Regel (offline getestet): Summe je Gruppe, fuer "Same total".
        internal static float MergedWeight(IList<float> weights)
        {
            float s = 0f;
            if (weights != null) foreach (float w in weights) s += Mathf.Max(0f, w);
            return s;
        }

        // Teil von OpensPostfix (vor OpensAura): Uncut Gem oeffnet alles; bei aktiver Vereinigung auch die alten Sorten.
        static bool UnifiedOpens(string uncut, object g, ref bool __result)
        {
            if (g == null || fDefRole == null) return false;
            bool all = uncut == UncutAll && allMade;
            if (!all && !(UnifiedOn && IsOldUncut(uncut))) return false;
            try { __result = AllOpensRole(Convert.ToInt32(fDefRole.GetValue(g))); }
            catch (Exception e) { Fail("Uncut Gem oeffnet", e); }
            return true;
        }

        static void MakeUncutAll(ObjectDB odb, GameObject ruby)
        {
            if (odb.GetItemPrefab(UncutAll) == null)
            {
                Color tint = new Color(0.78f, 0.74f, 0.66f, 1f);
                Func<Sprite> icon = UncutAllIcon;
                mItemsOne.Invoke(null, new object[] { odb, ruby, UncutAll, UncutAllName, UncutAllFlavor, tint, 20, 5, icon, 0.85f });
            }
            allPrefab = odb.GetItemPrefab(UncutAll);
            bool made = allPrefab != null;
            bool first = made && !allMade;
            if (made && !allMade) log.LogInfo("Uncut Gem angelegt (" + UncutAll + ", Stapel 20, Rang 1-5), vereint: " + (cfgUnified.Value ? "an" : "aus") + ".");
            allMade = made;
            if (first && fBeyondOffers != null) ApplyBeyond(); // Beyond: Aura-Angebot faellt mit dem Uncut Gem weg
        }

        static Sprite UncutAllIcon()
        {
            Sprite s = LoadIcon(UncutAllIconRes);
            if (s == null && mArtUncut != null && fDefRole != null)
            {
                try { s = mArtUncut.Invoke(null, new[] { Enum.ToObject(fDefRole.FieldType, RoleEffect) }) as Sprite; }
                catch (Exception) { }
            }
            return s;
        }

        // ---------------------------------------------------------------- Altbestand umwandeln
        // Inventory.Changed laeuft nach Load, AddItem und Verschieben und speichert danach (Container.OnContainerChanged).
        static void InvChangedPrefix(Inventory __instance)
        {
            if (!UnifiedOn || __instance == null) return;
            try
            {
                List<ItemDrop.ItemData> items = __instance.GetAllItems();
                for (int i = 0; i < items.Count; i++) ConvertUncut(items[i]);
            }
            catch (Exception e) { Fail("Uncut Gem umwandeln", e); }
        }

        internal static bool ConvertUncut(ItemDrop.ItemData it)
        {
            if (it == null || it.m_dropPrefab == null || allPrefab == null || !IsOldUncut(it.m_dropPrefab.name)) return false;
            ItemDrop d = allPrefab.GetComponent<ItemDrop>();
            if (d == null || d.m_itemData == null || d.m_itemData.m_shared == null) return false;
            it.m_dropPrefab = allPrefab;
            it.m_shared = d.m_itemData.m_shared;
            it.m_quality = Mathf.Clamp(it.m_quality, 1, Mathf.Max(1, it.m_shared.m_maxQuality));
            convertedCount++;
            if (convertedCount == 1 || convertedCount % 50 == 0) log.LogInfo("Uncut Gem: alte Rohsteine umgewandelt (bisher " + convertedCount + " Stapel).");
            return true;
        }

        // ---------------------------------------------------------------- Loot zusammenlegen
        static void MergeUncutLoot()
        {
            try
            {
                if (allPrefab == null) return;
                var cur = fLootCurrency.GetValue(null) as IList;
                if (cur == null || cur.Count == 0) return;
                bool have = false; // Katalog neu geladen (neue Zeilen)? Dann neu aufbauen.
                foreach (object r in cur) if (fCurId.GetValue(r) as string == UncutAll) { have = true; break; }
                if (!have) { allLootRows.Clear(); oldLootWeights.Clear(); }
                if (allLootRows.Count == 0)
                {
                    // Waehrungs-Pool: je Familie eine eigene Zeile (Kopie der ersten alten Zeile)
                    var byFamily = new Dictionary<string, List<object>>();
                    foreach (object r in cur)
                    {
                        string id = fCurId.GetValue(r) as string;
                        if (!IsOldUncut(id)) continue;
                        string fam = (fCurFamily.GetValue(r) as string) ?? "";
                        List<object> l;
                        if (!byFamily.TryGetValue(fam, out l)) byFamily[fam] = l = new List<object>();
                        l.Add(r);
                    }
                    foreach (var kv in byFamily)
                    {
                        object mine = Clone(kv.Value[0]);
                        fCurId.SetValue(mine, UncutAll);
                        cur.Add(mine);
                        allLootRows.Add(new KeyValuePair<object, List<object>>(mine, kv.Value));
                    }
                    // Beute-Tabellen
                    MergeUncutTables(fLootTables.GetValue(null) as IList);
                }
                ApplyUncutLoot();
            }
            catch (Exception e) { Fail("Uncut Gem im Loot", e); }
        }

        // Je Beute-Tabelle mit alten Rohsteinen eine eigene Zeile "Uncut Gem" (Gewichte setzt ApplyUncutLoot). Eigene Methode seit
        // 2.4.4, damit die Suite sie ohne Unity-Objekt ausfuehren kann (Pov750Test).
        internal static void MergeUncutTables(IList tabs)
        {
            firstKillTables = 0;
            if (tabs == null) return;
            foreach (object t in tabs)
            {
                var entries = t != null ? fTabEntries.GetValue(t) as IList : null;
                if (entries == null) continue;
                // 2.4.4 (PoV 7.5.0): Erstkill-Tabellen bleiben unberuehrt. PoV gibt dort jede Zeile einmal; eine
                // zusammengelegte Zeile machte aus 2-3 Rohsteinen einen ("Same total": die Zahl der Steine bleibt).
                if (IsFirstKillTable(t)) { firstKillTables++; continue; }
                var olds = new List<object>();
                foreach (object e in entries)
                    if (e != null && IsOldUncut(fEntId.GetValue(e) as string)) olds.Add(e);
                if (olds.Count == 0) continue;
                object own = Clone(olds[0]);
                fEntId.SetValue(own, UncutAll);
                entries.Add(own);
                allLootRows.Add(new KeyValuePair<object, List<object>>(own, olds));
            }
        }

        // Gewichte setzen: vereint -> alte 0, eigene = Summe der alten (Originalwerte); getrennt -> alte zurueck, eigene 0.
        static void ApplyUncutLoot()
        {
            try
            {
                bool on = UnifiedOn;
                int pools = 0, tables = 0;
                float total = 0f;
                foreach (var kv in allLootRows)
                {
                    bool isCur = fCurId.DeclaringType.IsInstanceOfType(kv.Key);
                    var ws = new List<float>();
                    foreach (object r in kv.Value)
                    {
                        FieldInfo fw = isCur ? fCurWeight : fEntWeight;
                        float w;
                        if (!oldLootWeights.TryGetValue(r, out w)) { w = Convert.ToSingle(fw.GetValue(r)); oldLootWeights[r] = w; }
                        // Uncut Aura Gem: sein Gewicht kommt aus der Config (ApplyLootWeight), nicht aus dem Schnappschuss
                        if ((isCur ? fCurId : fEntId).GetValue(r) as string == UncutAura && cfgAuraUncutWeight != null) w = Mathf.Max(0f, cfgAuraUncutWeight.Value);
                        ws.Add(w);
                        fw.SetValue(r, on ? 0f : w);
                    }
                    float sum = MergedWeight(ws) * UncutFactorNow(); // 2.3.0: mehr Rohsteine fuer den groesseren Pool
                    (isCur ? fCurWeight : fEntWeight).SetValue(kv.Key, on ? sum : 0f);
                    if (isCur) pools++; else tables++;
                    if (isCur) total += sum;
                }
                if (!allLootLogged && allLootRows.Count > 0)
                {
                    allLootLogged = true;
                    log.LogInfo("Uncut Gem im Loot: " + pools + " Waehrungs-Familie(n), " + tables + " Beute-Tabelle(n), Pool-Gewicht " + Num(total) +
                                " = Summe der alten Sorten x Faktor 2.3, vereint: " + (on ? "an" : "aus") + ". Erstkill-Tabellen unberuehrt: " +
                                firstKillTables + (fTabFirstKill != null ? " (PoV gibt dort jede Zeile einmal)." : " (PoV kennt keine)."));
                }
            }
            catch (Exception e) { Fail("Uncut Gem Gewicht", e); }
        }

        static string InitUncut(Harmony harmony, List<string> failed)
        {
            if (!uncutOk) return "Uncut Gem AUS (PoV-Rohsteine nicht gebunden)";
            MethodInfo mChanged = AccessTools.Method(typeof(Inventory), "Changed"); // Valheim 0.221: Changed(bool, bool), frueher Changed()
            if (mChanged == null) { failed.Add("Inventory.Changed fehlt (alte Rohsteine werden nicht umgewandelt)"); return "Uncut Gem: Umwandlung AUS"; }
            int before = failed.Count;
            iconKeys["item:" + UncutAll] = UncutAllIconRes;
            Try(failed, "Inventory.Changed (Uncut Gem)", delegate { harmony.Patch(mChanged, prefix: Hm("InvChangedPrefix")); });
            return "Uncut Gem " + (failed.Count > before ? "teilweise" : "an") + (cfgUnified.Value ? "" : " (Config aus: vier Sorten)");
        }
    }
}

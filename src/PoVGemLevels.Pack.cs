// PoV Gem Extensions 1.6.0: Gem-Paket (Auftrag des Hauptchats 03.12.2026, Wunsch des Nutzers "All of them").
// Stufe 1: Uncut Aura Gem (alle Auren nur noch daraus), Zonen-Auren (Dread Presence, Fimbulwinter, Thunder Circle,
// Hearthfire Cloak, Calm Waters) und Effekt-Supports (Hair Trigger, Twin Echo, Narrow Focus, Keen Facet, Frost/Storm
// Infusion, Afterburn). Die Daten (Auren, Supports, Reserven, Looks) stehen in PoVGemLevels.cs, hier liegt die Wirkung.
// PoV 6.0.16 nur per Reflection (mit Mono.Cecil geprueft, Notizen in Docs\Zusatzmods.md). Fehlt ein Teil, bleibt nur
// dieser Teil aus; die Log-Zeile "Gem-Paket 1.6.0" nennt es.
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
    public partial class PoVGemLevelsPlugin
    {
        enum ZoneKind { None, Dread, Winter, Thunder, Hearth, Calm, Cry, Mantle, // Cry: Raven's Cry (Stufe 2, zeitweise Zone)
                        // >>> 2.3 Stufe B: ZoneKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                        SkaldThunder, SkaldIce, SkaldAsh, // 2.3.0 Stufe B: Herolde (Gems23B.cs), wirken nur beim Traeger
                        // <<< 2.3 Stufe B
                        // >>> 2.3 Stufe C: ZoneKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                        // <<< 2.3 Stufe C
                        // >>> 2.3 Stufe D: ZoneKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                        // <<< 2.3 Stufe D
        }

        // ---------------------------------------------------------------- Uncut Aura Gem

        const string UncutAura = "PT_GemUncutAura";
        const string UncutAuraName = "Uncut Aura Gem";
        const string UncutAuraFlavor = "A raw stone that hums with a steady glow. Cut it into an aura.";
        const string UncutEffectFlavorNew = "A raw stone with a spark inside. Cut it into an effect or a curse.";
        const string UncutAuraIconRes = "item_uncut-aura.png";
        const int RoleTrigger = 0, RoleEffect = 1, RoleAura = 3;

        static ConfigEntry<bool> cfgAuraUncut;
        static ConfigEntry<float> cfgAuraUncutWeight;
        static FieldInfo fDefRole;
        static MethodInfo mItemsOne, mRoleColour, mArtUncut;
        static object roleAura;
        static bool uncutOk, uncutMade;
        static string uncutEffectFlavorOld; // PoVs Text (ggf. uebersetzt), fuer das Zuruecksetzen

        static FieldInfo fLootCurrency, fLootTables, fCurId, fCurWeight, fCurFamily, fTabId, fTabEntries, fEntId, fEntWeight;
        // 2.4.4 (PoV 7.5.0): Erstkill-Tabellen (TableDef.FirstKill, z. B. "eikthyr-first-gems"). PoVs FirstKillGifts.Give wuerfelt dort
        // nicht nach Gewicht, sondern gibt JEDE Zeile mit Gewicht > 0 einmal. Das Zusammenlegen auf eine Zeile "Uncut Gem" machte aus
        // zwei Rohsteinen einen, eine zusaetzliche Zeile "Uncut Aura Gem" aus zwei drei. Beides widerspricht "Same total" (Nutzer
        // 05.12.2026). Solche Tabellen bleiben deshalb, wie PoV sie liefert; die alten Sorten wandelt GE beim Aufheben um (Uncut.cs).
        // Das Feld fehlt bis PoV 7.4.0 (dann gibt es keine Erstkill-Tabellen).
        static FieldInfo fTabFirstKill;
        internal static int firstKillTables; // gezaehlt beim letzten Zusammenlegen (Startzeile, Autopilot)

        internal static bool IsFirstKillTable(object table)
        {
            if (table == null || fTabFirstKill == null) return false;
            try { return (bool)fTabFirstKill.GetValue(table); }
            catch (Exception) { return false; }
        }
        static object auraCurrencyRow;
        static readonly List<object> auraTableRows = new List<object>();
        static readonly List<string> auraTableIds = new List<string>();
        static bool lootAdded;

        static void BindPackConfig(ConfigFile cfg)
        {
            const string u = "5 - Uncut Aura Gem";
            cfgAuraUncut = cfg.Bind(u, "Auras only from Uncut Aura Gem", true, Synced(
                "An: alle Auren (PoVs 9 und die eigenen) lassen sich nur aus dem Uncut Aura Gem schleifen; der Uncut Effect Gem gibt " +
                "nur noch Effekte und Flueche. Aus: wie bis 1.5.0, Auren auch aus dem Uncut Effect Gem (der Uncut Aura Gem bleibt).", null));
            cfgAuraUncutWeight = cfg.Bind(u, "Drop weight", 130f, Synced(
                "Gewicht des Uncut Aura Gem in PoVs Waehrungs-Pool (Familie skill-gems: Gegner, Gem-Raeume der Hallen, Haendler, " +
                "Hallen-Belohnungen) und in den Beute-Tabellen mit dem Uncut Effect Gem (Schatzkarte 'treasure-gems'). 130 = wie der " +
                "Uncut Effect Gem, 0 = droppt nicht.", new AcceptableValueRange<float>(0f, 1000f)));
            cfgAuraUncut.SettingChanged += delegate { ApplyUncutTexts(); };
            cfgAuraUncutWeight.SettingChanged += delegate { ApplyLootWeight(); ApplyUncutLoot(); };
        }

        // Auren nur aus dem Uncut Aura Gem; der Uncut Aura Gem gibt nur Auren. Vorhandene Uncut Effect Gems bleiben gueltig.
        static void OpensAura(string uncut, object g, ref bool __result)
        {
            if (g == null || fDefRole == null) return;
            try
            {
                bool aura = Convert.ToInt32(fDefRole.GetValue(g)) == RoleAura;
                if (uncut == UncutAura) { __result = aura && uncutMade; return; }
                if (aura && uncut == UncutEffect && cfgAuraUncut != null && cfgAuraUncut.Value && uncutMade) __result = false;
            }
            catch (Exception e) { Fail("Uncut Aura Gem", e); }
        }

        static void IsUncutPostfix(string __0, ref bool __result)
        {
            if (!__result && (__0 == UncutAura || (__0 == UncutAll && allMade))) __result = true;
        }

        // Nach PoVs GemItems.Make (ObjectDB.Awake, CopyOtherDB, ZNetScene.Awake): den vierten Rohstein wie PoVs drei anlegen.
        static void UncutMakePostfix()
        {
            try
            {
                ObjectDB odb = ObjectDB.instance;
                if (odb == null || odb.m_items == null || odb.m_items.Count == 0) return;
                if (odb.GetItemPrefab(UncutAura) == null)
                {
                    GameObject ruby = odb.GetItemPrefab("Ruby");
                    if (ruby == null || odb.GetItemPrefab(UncutEffect) == null) return; // PoV hat seine Rohsteine noch nicht
                    Color tint = (Color)mRoleColour.Invoke(null, new[] { roleAura }) * 0.7f;
                    Func<Sprite> icon = UncutAuraIcon;
                    mItemsOne.Invoke(null, new object[] { odb, ruby, UncutAura, UncutAuraName, UncutAuraFlavor, tint, 20, 5, icon, 0.85f });
                }
                GameObject rb = odb.GetItemPrefab("Ruby");
                if (rb != null && odb.GetItemPrefab(UncutEffect) != null) MakeUncutAll(odb, rb); // 2.0.7
                bool made = odb.GetItemPrefab(UncutAura) != null;
                if (made && !uncutMade) log.LogInfo("Uncut Aura Gem angelegt (" + UncutAura + ", Stapel 20, Rang 1-5).");
                uncutMade = made;
                ApplyUncutTexts();
                if (fLootCurrency != null) MergeUncutLoot(); // 2.0.7
            }
            catch (Exception e) { Fail("Uncut Aura Gem anlegen", e); }
        }

        static Sprite UncutAuraIcon()
        {
            Sprite s = LoadIcon(UncutAuraIconRes);
            if (s == null && mArtUncut != null)
            {
                try { s = mArtUncut.Invoke(null, new[] { roleAura }) as Sprite; }
                catch (Exception) { }
            }
            return s;
        }

        // Beschreibung des Uncut Effect Gem: ohne "or an aura", solange die Auren umgezogen sind.
        static void ApplyUncutTexts()
        {
            try
            {
                ObjectDB odb = ObjectDB.instance;
                GameObject go = odb != null ? odb.GetItemPrefab(UncutEffect) : null;
                ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
                if (drop == null || drop.m_itemData == null || drop.m_itemData.m_shared == null) return;
                ItemDrop.ItemData.SharedData sh = drop.m_itemData.m_shared;
                if (uncutEffectFlavorOld == null && sh.m_description != UncutEffectFlavorNew) uncutEffectFlavorOld = sh.m_description;
                bool moved = cfgAuraUncut.Value && uncutMade;
                if (moved) sh.m_description = UncutEffectFlavorNew;
                else if (uncutEffectFlavorOld != null) sh.m_description = uncutEffectFlavorOld;
            }
            catch (Exception e) { Fail("Uncut-Texte", e); }
        }

        static void UseHintPostfix(ItemDrop.ItemData __0, ref string __result)
        {
            if (__0 == null || __0.m_dropPrefab == null) return;
            string n = __0.m_dropPrefab.name;
            if (n == UncutAll || (UnifiedOn && IsOldUncut(n))) { __result = UncutAllHint; return; } // 2.0.7
            if (n == UncutAura) __result = "Right-click to cut it into an aura of its rank.";
            else if (n == UncutEffect && cfgAuraUncut.Value && uncutMade) __result = "Right-click to cut it into an effect or a curse of its rank.";
        }

        // PoVs Loot-Katalog (eingebettet, loot.catalog.json): Zeile des Uncut Effect Gem kopieren, als vierte Sorte mit
        // eigenem Gewicht. Waehrungs-Pool (Familie skill-gems) und jede Beute-Tabelle, die den Uncut Effect Gem enthaelt.
        static void LootLoadPostfix() { AddAuraLoot(); MergeUncutLoot(); }

        static void AddAuraLoot()
        {
            try
            {
                var cur = fLootCurrency.GetValue(null) as IList;
                if (cur == null || cur.Count == 0) return;
                object effectRow = null, mine = null;
                foreach (object r in cur)
                {
                    string id = fCurId.GetValue(r) as string;
                    if (id == UncutEffect) effectRow = r;
                    else if (id == UncutAura) mine = r;
                }
                if (effectRow == null)
                {
                    log.LogWarning("Uncut Aura Gem: PoVs Loot-Katalog hat keine Zeile fuer den Uncut Effect Gem, der Uncut Aura Gem droppt nicht.");
                    return;
                }
                if (mine == null) { mine = Clone(effectRow); fCurId.SetValue(mine, UncutAura); cur.Add(mine); }
                auraCurrencyRow = mine;
                auraTableRows.Clear();
                auraTableIds.Clear();
                var tabs = fLootTables.GetValue(null) as IList;
                if (tabs != null)
                    foreach (object t in tabs)
                    {
                        var entries = t != null ? fTabEntries.GetValue(t) as IList : null;
                        if (entries == null || IsFirstKillTable(t)) continue; // 2.4.4: Erstkill-Tabellen bekommen keine Zeile dazu
                        object eff = null, own = null;
                        foreach (object e in entries)
                        {
                            string id = e != null ? fEntId.GetValue(e) as string : null;
                            if (id == UncutEffect) eff = e;
                            else if (id == UncutAura) own = e;
                        }
                        if (eff == null) continue;
                        if (own == null) { own = Clone(eff); fEntId.SetValue(own, UncutAura); entries.Add(own); }
                        auraTableRows.Add(own);
                        auraTableIds.Add(fTabId.GetValue(t) as string);
                    }
                ApplyLootWeight();
                if (!lootAdded)
                {
                    lootAdded = true;
                    log.LogInfo("Uncut Aura Gem im Loot: Waehrungs-Pool (Familie " + fCurFamily.GetValue(mine) + ", " + FamilyShares(cur) +
                                "), Beute-Tabellen " + auraTableRows.Count + " (" + string.Join(", ", auraTableIds.ToArray()) + "), Gewicht " +
                                Num(cfgAuraUncutWeight.Value) + ".");
                }
            }
            catch (Exception e) { Fail("Uncut Aura Gem im Loot", e); }
        }

        static void ApplyLootWeight()
        {
            try
            {
                float w = Mathf.Max(0f, cfgAuraUncutWeight.Value);
                if (auraCurrencyRow != null) fCurWeight.SetValue(auraCurrencyRow, w);
                foreach (object r in auraTableRows) fEntWeight.SetValue(r, w);
            }
            catch (Exception e) { Fail("Uncut Aura Gem Gewicht", e); }
        }

        // Anteile in der Familie skill-gems (fuer den Bericht: wie stark der vierte Rohstein die anderen verduennt)
        static string FamilyShares(IList cur)
        {
            string fam = auraCurrencyRow != null ? fCurFamily.GetValue(auraCurrencyRow) as string : null;
            float sum = 0f, eff = 0f, aura = 0f;
            int n = 0;
            foreach (object r in cur)
            {
                if ((fCurFamily.GetValue(r) as string) != fam) continue;
                float w = Convert.ToSingle(fCurWeight.GetValue(r));
                string id = fCurId.GetValue(r) as string;
                if (id == UncutAura) { aura = w; continue; }
                sum += w; n++;
                if (id == UncutEffect) eff = w;
            }
            float wa = Mathf.Max(0f, cfgAuraUncutWeight.Value);
            if (sum <= 0f) return "Familie leer";
            return n + " Eintraege, Summe " + Num(sum) + "; Uncut Effect " + Num(eff) + " = " + Num(Mathf.Round(eff / sum * 1000f) / 10f) +
                   " % vorher, " + Num(Mathf.Round(eff / (sum + wa) * 1000f) / 10f) + " % mit Uncut Aura " + Num(wa);
        }

        // ---------------------------------------------------------------- Zonen-Auren

        // Der Traeger veroeffentlicht je Puls seine Zonen im eigenen ZDO ("Art,Radius,Wert,nur-Traeger;..."). Jeder Client liest
        // die ZDOs der geladenen Spieler: Gegner-Zonen (Dread, Winter) wirken beim Besitzer des Gegners (Schaden, Tempo),
        // Verbuendeten-Zonen (Hearth, Calm) beim jeweiligen Spieler. Thunder Circle schlaegt direkt beim Traeger zu.
        sealed class AuraZone { public ZoneKind Kind; public float Radius, Value; public bool Self; }
        static readonly int ZoneKey = StableHash("senfdeckel.zones");
        static readonly List<AuraZone> zonesNow = new List<AuraZone>();
        static string zonesSent;
        static Player zonesSentFor;
        static readonly Dictionary<string, AuraZone[]> zoneParse = new Dictionary<string, AuraZone[]>();
        static List<KeyValuePair<Player, AuraZone[]>> zonesSeen; // Valheim-Typen: erst in InitPack anlegen (offline nicht ladbar)
        static Dictionary<Character, float> dreadNow;
        static Dictionary<Character, float> winterNow;
        static Dictionary<Character, float> cryNow; // 1.6.0 Stufe 2
        static bool anyCry;
        sealed class TimedZone { public ZoneKind Kind; public float Radius, Value, Until; }
        static readonly List<TimedZone> timedZones = new List<TimedZone>();
        static HashSet<Character> winterAnim;
        static readonly Dictionary<string, float> thunderNext = new Dictionary<string, float>();
        static Dictionary<StatusEffect, float> calmSeen;
        static bool anyDread, anyWinter, hearthOn, inEnvUpdate;
        static float calmNow, zoneTickAt;
        static int zoneAuras;
        static Func<object, ZDO> zoneZdo;
        static Func<object, Character> semanChar;
        static Func<object, ZSyncAnimation> charZanim;
        static Func<object, float> seTime;
        static Action<object, float> seSetTime;
        static MethodInfo mCurseOf, mWeaponBase, mDeal, mBoltShow;
        static MethodInfo mDealPatch; // 2.4.0: Patch-Ziel der Effekt-Supports (DealScaled ab PoV 7.4.0, sonst Deal)
        internal static string dealTargets = "-"; // 2.4.0: fuer die Startzeile
        // 2.4.2 (Gegenlesen C2, Frage 6 und H9): die drei Pflichtziele. Fehlt eines, fehlt die Wirkung im Spiel still; deshalb
        // eine Fehlerzeile beim Start (MustCheck) und ein Feld, das der Autopilot-Fall umgebung240 als FAIL wertet.
        internal static bool mustDeal, mustPeriodic, mustAltAdd;
        // 2.4.4 (Lehre aus PoV 7.5.0): GemRuntime.Shoot ist das vierte Pflichtziel. Unter 7.5.0 band 2.4.3 es nicht mehr, fuenf Gems
        // waren ohne Wirkung und im Log stand nur eine Warnzeile unter vielen. mustShootPatch = ShootPrefix haengt (Effekt-Supports).
        internal static bool mustShootPatch;
        internal static string mustMissing = "";   // leer = alle Pflichtziele gebunden
        internal static string mustState = "-";    // Text der Startzeile
        static readonly List<string> mustNotes = new List<string>(); // Ausnahmen beim Aufzaehlen von PoVs Methoden (H9)

        // H9: das Aufzaehlen von PoVs Methoden darf den Rest der Anmeldung nie abbrechen
        static MethodInfo MustFind(string what, Func<MethodInfo> find)
        {
            try { return find(); }
            catch (Exception e) { mustNotes.Add(what + " nicht aufzaehlbar (" + e.GetType().Name + ": " + e.Message + ")"); return null; }
        }

        // Nach allen Init-Schritten: fehlt ein Pflichtziel? Gibt den Text der Startzeile zurueck.
        static string MustCheck()
        {
            var miss = new List<string>(mustNotes);
            string dealWant = msPov74 ? "DealScaled" : "Deal";
            if (!mustDeal) miss.Add("GemHits." + dealWant + " nicht gepatcht (Effekt-Supports wirken nicht je Treffer)");
            else if (msPov74 && (mDealPatch == null || mDealPatch.Name != "DealScaled" || mDealPatch.GetParameters().Length != 10))
                miss.Add("GemHits.DealScaled/10 erwartet, gebunden ist " + (mDealPatch != null ? mDealPatch.Name + "/" + mDealPatch.GetParameters().Length : "nichts"));
            if (!mustPeriodic) miss.Add("GemHits.DealPeriodic nicht gepatcht (Effekt-Supports wirken nicht auf Schaden ueber Zeit)");
            else if (msPov74 && (mDealPeriodicPatch == null || mDealPeriodicPatch.GetParameters().Length != 7))
                miss.Add("GemHits.DealPeriodic/7 erwartet, gebunden ist DealPeriodic/" + (mDealPeriodicPatch != null ? mDealPeriodicPatch.GetParameters().Length.ToString() : "-"));
            if (techByDef.Count > 0 && !mustAltAdd) miss.Add("AltAttacks.Add nicht gebunden (Waffen-Techniken ohne Angriff)");
            // 2.4.4: GemRuntime.Shoot (neun Parameter ab PoV 7.5.0, acht davor)
            if (mShootFx == null) miss.Add("GemRuntime.Shoot nicht gebunden (Hail of Shafts, Wraith Stars, Phantom Bows, Hraesvelg's Arrow und Twin Ravens ohne Wirkung)");
            else if (!mustShootPatch) miss.Add("GemRuntime.Shoot nicht gepatcht (Effekt-Supports wirken nicht auf Geschosse)");
            mustMissing = string.Join("; ", miss.ToArray());
            return mustState = miss.Count == 0
                ? "Pflichtziele gebunden: AltAttacks.Add" + (techByDef.Count > 0 ? "" : " (keine Technik angemeldet)") + ", " + dealTargets +
                  ", GemRuntime.Shoot/" + mShootFx.GetParameters().Length
                : "PFLICHTZIEL FEHLT: " + mustMissing + ". Die betroffene Wirkung fehlt im Spiel ohne weitere Meldung.";
        }
        static int seBurning, sePoison, seFrost, seLightning;

        static void ZonesBegin() { zonesNow.Clear(); }

        static void ZonePulse(Player me, object node, object def, AuraSpec a, float radius)
        {
            float strength = Convert.ToSingle(mAuraStrength.Invoke(null, new[] { node }));
            float v = ZoneNow(a, def, strength); // 2.0.10: dieselbe Formel wie der Tooltip
            if (a.Zone == ZoneKind.Thunder) { ThunderPulse(me, node, v, radius); return; }
            if (a.Zone == ZoneKind.Mantle) { MantlePulse(node, def, v); return; } // 2.3.0: Rime Mantle wirkt nur beim Traeger, nichts im ZDO
            if (a.Zone == ZoneKind.SkaldThunder || a.Zone == ZoneKind.SkaldIce || a.Zone == ZoneKind.SkaldAsh)
            { Skald23BPulse(a.Id, node, def, v, strength, radius); return; } // 2.3.0 Stufe B: Herolde wirken nur beim Traeger, nichts im ZDO
            zonesNow.Add(new AuraZone { Kind = a.Zone, Radius = radius, Value = v, Self = IsBearerOnly(node) });
        }

        // 2.0.10: Wert einer Zonen-Aura, wie er wirkt (Wirkung und Tooltip): erster Parameter mal GemAuras.Strength, gedeckelt
        // wie bisher (Dread 100 %, Winter 60 %, Calm 80 %; Thunder ohne Deckel). Ohne Parameter 1.
        static float ZoneNow(AuraSpec a, object def, float strength)
        {
            float v = 1f;
            if (a.Params.Count > 0) v = AuraNow(def, a.Params[0], strength);
            if (a.Zone == ZoneKind.Dread) v = Mathf.Min(v, 1f);
            else if (a.Zone == ZoneKind.Winter) v = Mathf.Min(v, 0.6f);
            else if (a.Zone == ZoneKind.Calm) v = Mathf.Min(v, 0.8f);
            return v;
        }

        static void ZonesPublish(Player me)
        {
            if (zoneZdo == null || me == null) return;
            try
            {
                ZDO zdo = zoneZdo(me);
                if (zdo == null) return;
                var sb = new StringBuilder();
                foreach (AuraZone z in zonesNow) AppendZone(sb, z.Kind, z.Radius, z.Value, z.Self);
                float now = Time.time;
                foreach (TimedZone t in timedZones) if (t.Until > now) AppendZone(sb, t.Kind, t.Radius, t.Value, false); // 1.6.0 Stufe 2
                string s = sb.ToString();
                if (s == zonesSent && ReferenceEquals(me, zonesSentFor)) return;
                zdo.Set(ZoneKey, s);
                zonesSent = s;
                zonesSentFor = me;
            }
            catch (Exception e) { Fail("Zonen", e); }
        }

        static void AppendZone(StringBuilder sb, ZoneKind kind, float radius, float value, bool self)
        {
            if (sb.Length > 0) sb.Append(';');
            sb.Append((int)kind).Append(',').Append(Num(Mathf.Round(radius * 10f) / 10f)).Append(',')
              .Append(Num(Mathf.Round(value * 1000f) / 1000f)).Append(',').Append(self ? '1' : '0');
        }

        // Zeitweise Zonen (Raven's Cry): abgelaufene entfernen und die Zonen neu veroeffentlichen
        static void TimedZonesTick()
        {
            if (timedZones.Count == 0) return;
            float now = Time.time;
            if (timedZones.RemoveAll(delegate(TimedZone t) { return t.Until <= now; }) > 0) ZonesPublish(Player.m_localPlayer);
        }

        static AuraZone[] ParseZones(string s)
        {
            AuraZone[] zs;
            if (zoneParse.TryGetValue(s, out zs)) return zs;
            var list = new List<AuraZone>();
            foreach (string part in s.Split(';'))
            {
                string[] f = part.Split(',');
                if (f.Length < 4) continue;
                int k; float r, v;
                if (!int.TryParse(f[0], System.Globalization.NumberStyles.Integer, Inv, out k) ||
                    !float.TryParse(f[1], System.Globalization.NumberStyles.Float, Inv, out r) ||
                    !float.TryParse(f[2], System.Globalization.NumberStyles.Float, Inv, out v)) continue;
                list.Add(new AuraZone { Kind = (ZoneKind)k, Radius = r, Value = v, Self = f[3] == "1" });
            }
            zs = list.ToArray();
            if (zoneParse.Count > 200) zoneParse.Clear();
            zoneParse[s] = zs;
            return zs;
        }

        static float ZoneAt(ZoneKind kind, Character who)
        {
            if (who == null) return 0f;
            Vector3 pos = who.transform.position;
            float best = 0f;
            foreach (KeyValuePair<Player, AuraZone[]> kv in zonesSeen)
            {
                if (kv.Key == null) continue;
                float d2 = (kv.Key.transform.position - pos).sqrMagnitude;
                foreach (AuraZone z in kv.Value)
                {
                    if (z.Kind != kind) continue;
                    if (z.Self ? !ReferenceEquals(kv.Key, who) : d2 > z.Radius * z.Radius) continue;
                    if (z.Value > best) best = z.Value;
                }
            }
            return best;
        }

        static bool IsFoe(Character c) { return c != null && !(c is Player) && !c.IsTamed() && !c.IsDead(); }

        // Alle 0,25 s: Zonen aller geladenen Spieler lesen, Gegner in Dread-/Winter-Zonen merken, Angriffs-Tempo der eigenen
        // Gegner setzen (wie PoVs Curses.AnimTick, mit Norns' Fetters verrechnet), Hearthfire und Calm Waters fuer den eigenen Spieler.
        static void ZoneTick()
        {
            if (zoneZdo == null || Time.time < zoneTickAt) return;
            zoneTickAt = Time.time + 0.25f;
            zonesSeen.Clear();
            anyDread = anyWinter = anyCry = false;
            foreach (Player p in Player.GetAllPlayers())
            {
                if (p == null || p.IsDead()) continue;
                ZDO zdo = zoneZdo(p);
                string s = zdo != null ? zdo.GetString(ZoneKey, "") : "";
                if (string.IsNullOrEmpty(s)) continue;
                AuraZone[] zs = ParseZones(s);
                if (zs.Length == 0) continue;
                zonesSeen.Add(new KeyValuePair<Player, AuraZone[]>(p, zs));
                foreach (AuraZone z in zs)
                {
                    if (z.Kind == ZoneKind.Dread) anyDread = true;
                    else if (z.Kind == ZoneKind.Winter) anyWinter = true;
                    else if (z.Kind == ZoneKind.Cry) anyCry = true;
                }
            }
            dreadNow.Clear();
            winterNow.Clear();
            cryNow.Clear();
            if (anyDread || anyWinter || anyCry)
                foreach (Character c in Character.GetAllCharacters())
                {
                    if (!IsFoe(c)) continue;
                    if (anyDread) { float v = ZoneAt(ZoneKind.Dread, c); if (v > 0f) dreadNow[c] = v; }
                    if (anyWinter) { float v = ZoneAt(ZoneKind.Winter, c); if (v > 0f) winterNow[c] = c.IsBoss() ? v * 0.5f : v; }
                    if (anyCry) { float v = ZoneAt(ZoneKind.Cry, c); if (v > 0f) cryNow[c] = v; }
                }
            WinterAnimTick();
            Player me = Player.m_localPlayer;
            hearthOn = me != null && ZoneAt(ZoneKind.Hearth, me) > 0f;
            calmNow = me != null ? ZoneAt(ZoneKind.Calm, me) : 0f;
            CalmTick(me);
        }

        static void WinterAnimTick()
        {
            if (charZanim == null) return;
            try
            {
                foreach (KeyValuePair<Character, float> kv in winterNow)
                {
                    Character c = kv.Key;
                    ZDO zdo = zoneZdo(c);
                    if (zdo == null || !zdo.IsOwner()) continue;
                    ZSyncAnimation za = charZanim(c);
                    if (za == null) continue;
                    za.SetSpeed(Mathf.Clamp(PovSlow(c) * (1f - kv.Value), 0.2f, 1f));
                    winterAnim.Add(c);
                }
                if (winterAnim.Count == 0) return;
                var gone = new List<Character>();
                foreach (Character c in winterAnim) if (c == null || !winterNow.ContainsKey(c)) gone.Add(c);
                foreach (Character c in gone)
                {
                    winterAnim.Remove(c);
                    if (c == null) continue;
                    ZSyncAnimation za = charZanim(c);
                    if (za != null) za.SetSpeed(PovSlow(c)); // zurueck auf PoVs Wert (Norns' Fetters) oder 1
                }
            }
            catch (Exception e) { Fail("Fimbulwinter", e); }
        }

        // PoVs Anteil am Animations-Tempo (Norns' Fetters, "curse-time"), wie Curses.AnimTick ihn setzt
        static float PovSlow(Character c)
        {
            if (mCurseOf == null) return 1f;
            try { return Mathf.Clamp(1f - Convert.ToSingle(mCurseOf.Invoke(null, new object[] { c, "curse-time" })), 0.2f, 1f); }
            catch (Exception) { return 1f; }
        }

        // Calm Waters: bei jedem neuen oder erneuerten Brand/Gift/Frost/Schock auf dem eigenen Spieler die Restzeit kuerzen
        // (weniger Ticks, also auch weniger Schaden). Erneuert = m_time springt zurueck.
        static void CalmTick(Player me)
        {
            if (me == null || seTime == null)
            {
                calmSeen.Clear();
                return;
            }
            try
            {
                List<StatusEffect> list = me.GetSEMan().GetStatusEffects();
                var keep = new Dictionary<StatusEffect, float>();
                foreach (StatusEffect se in list)
                {
                    if (se == null) continue;
                    int h = se.NameHash();
                    if (h != seBurning && h != sePoison && h != seFrost && h != seLightning) continue;
                    float t = seTime(se), last;
                    bool fresh = !calmSeen.TryGetValue(se, out last) || t + 0.05f < last;
                    if (fresh && calmNow > 0f && se.m_ttl > 0f && t < se.m_ttl)
                    {
                        t += (se.m_ttl - t) * calmNow;
                        seSetTime(se, t);
                    }
                    keep[se] = t;
                }
                calmSeen.Clear();
                foreach (KeyValuePair<StatusEffect, float> kv in keep) calmSeen[kv.Key] = kv.Value;
            }
            catch (Exception e) { Fail("Calm Waters", e); }
        }

        // Dread Presence: beim Besitzer des Gegners (Character.RPC_Damage) mehr koerperlicher Schaden
        static void DreadDamagePrefix(Character __instance, HitData hit)
        {
            if (!anyDread || hit == null || __instance == null) return;
            float v;
            if (!dreadNow.TryGetValue(__instance, out v) || v <= 0f) return;
            hit.m_damage.m_blunt *= 1f + v;
            hit.m_damage.m_slash *= 1f + v;
            hit.m_damage.m_pierce *= 1f + v;
        }

        // Fimbulwinter: Lauftempo beim Besitzer (wie PoVs Curses.Slow)
        static void WinterSpeedPostfix(SEMan __instance, ref float speed)
        {
            if (!anyWinter || semanChar == null) return;
            Character c = semanChar(__instance);
            float v;
            if (c != null && winterNow.TryGetValue(c, out v)) speed *= 1f - v;
        }

        // Hearthfire Cloak: waehrend Player.UpdateEnvStatusEffects melden EnvMan.IsFreezing/IsCold "nein"; Valheim nimmt dann
        // Cold und Freezing selbst weg. Frostschaden und Frost-Resistenz bleiben unberuehrt.
        static void EnvPrefix(Player __instance) { inEnvUpdate = hearthOn && ReferenceEquals(__instance, Player.m_localPlayer); }
        static void EnvPostfix() { inEnvUpdate = false; }
        static void ColdPostfix(ref bool __result) { if (inEnvUpdate) __result = false; }

        // Thunder Circle: alle 2 s ein Blitz auf einen zufaelligen Gegner im Radius, Schaden ueber PoVs GemHits.Deal mit dem
        // Aura-Knoten (Supports, Rang, Level, Baum wirken wie bei PoV-Effekten).
        static void ThunderPulse(Player me, object node, float share, float radius)
        {
            if (mWeaponBase == null || mDeal == null || me.IsDead()) return;
            object gi = nodeGem(node);
            string iid = gi != null ? giIid(gi) : "";
            float next;
            if (thunderNext.TryGetValue(iid ?? "", out next) && Time.time < next) return;
            var near = mEnemiesNear.Invoke(null, new object[] { me.transform.position, radius, me }) as IList;
            if (near == null || near.Count == 0) return;
            var list = new List<Character>(near.Count);
            bool will = ThunderWillActive();
            foreach (object o in near) { var c = o as Character; if (IsFoe(c) && !ThunderSkips(will, will && IsWet(c))) list.Add(c); }
            if (list.Count == 0) return;
            thunderNext[iid ?? ""] = Time.time + 2f;
            Character t = list[UnityEngine.Random.Range(0, list.Count)];
            float baseDmg = Convert.ToSingle(mWeaponBase.Invoke(null, new object[] { me, me.GetCurrentWeapon() }));
            var dt = new HitData.DamageTypes();
            dt.m_lightning = Mathf.Max(0f, baseDmg * share);
            Vector3 at = t.GetCenterPoint();
            if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { at + new Vector3(0.6f, 14f, 0.4f), at }); } catch (Exception) { } }
            mDeal.Invoke(null, new object[] { t, me, dt, at, node, 0f, false });
        }

        // 2.0.4 (Entscheidung des Nutzers 04.12.2026): kein Doppel mit PoVs Will of Thunder (Storm Lord: Blitz auf einen zufaelligen
        // nassen Gegner). Hat der Traeger Will of Thunder, laesst Thunder Circle nasse Gegner aus. Ohne Will of Thunder trifft er wie
        // bisher alle, sonst waere die Aura bei Regen wirkungslos. Ist PoVs Abfrage nicht da, gelten nasse Gegner immer als ausgelassen.
        static MethodInfo mStormWet, mGrantWorking;
        static object thunderWillStat;

        internal static bool ThunderSkips(bool hasWill, bool wet) { return hasWill && wet; }

        // Wie PoVs StormLord.Tick: Will of Thunder wirkt nur, solange sein verliehener Gem auf dem Board arbeitet
        static bool ThunderWillActive()
        {
            if (mGrantWorking == null || thunderWillStat == null) return true;
            try { return (bool)mGrantWorking.Invoke(null, new[] { thunderWillStat }); }
            catch (Exception) { return true; }
        }

        static bool IsWet(Character c)
        {
            if (c == null) return false;
            if (mStormWet != null)
            {
                try { return (bool)mStormWet.Invoke(null, new object[] { c }); }
                catch (Exception) { }
            }
            SEMan se = c.GetSEMan();
            return se != null && se.HaveStatusEffect(SEMan.s_statusEffectWet);
        }

        // ---------------------------------------------------------------- Effekt-Supports

        static FieldInfo fDamageMore, fCooldownMore, fNodeEffects;
        static MethodInfo mRun, mWorks, mPool;
        static object groundSpell;
        static readonly float[] runSup = new float[16];
        static object curRunNode;
        static bool curRunAny, afterSet, inEcho, hairDirty = true, hairAny, runPatched;
        static Vector3 afterOrigin;
        static float afterDamage, echoScale = 1f, runCrit, runCritMult = 1.5f;
        static readonly Dictionary<string, float> hairByTrigger = new Dictionary<string, float>();
        sealed class EchoJob { public float At, Share; public object Node, Ev; public Player Me; }
        static readonly List<EchoJob> echoes = new List<EchoJob>();

        static void PackSupportOn(SupportSpec s, float benefit, float drawback, object mods)
        {
            switch (s.Kind)
            {
                case SupportKind.HairTrigger: MulF(fCostMore, mods, 1f + drawback); break; // kuerzere Ruhe: MetaCooldownPostfix
                case SupportKind.TwinEcho: MulF(fCooldownMore, mods, 1f + drawback); break;
                case SupportKind.NarrowFocus: MulF(fDamageMore, mods, 1f + benefit); AddF(fAreaInc, mods, -drawback); break;
                case SupportKind.KeenFacet: MulF(fDamageMore, mods, Mathf.Max(0f, 1f - drawback)); break;
                case SupportKind.Afterburn: MulF(fDamageMore, mods, Mathf.Max(0f, 1f - drawback)); break;
                case SupportKind.ThousandEdges: // Stufe 5: Anzahl in Stars/Bows
                case SupportKind.PhantomHost: MulF(fDamageMore, mods, Mathf.Max(0f, 1f - drawback)); break;
            }
        }

        static void MulF(FieldInfo f, object o, float k) { if (f != null && o != null) f.SetValue(o, (float)f.GetValue(o) * k); }
        static void AddF(FieldInfo f, object o, float k) { if (f != null && o != null) f.SetValue(o, (float)f.GetValue(o) + k); }

        // Eigene Effekt-Supports an einem Effekt-Knoten: Wert je Art (Vorteil nach Rang/Level wie PoV), 0 = keiner.
        static bool OwnSupports(object node, float[] into)
        {
            Array.Clear(into, 0, into.Length);
            if (node == null || fNodeSupports == null || supportByDef.Count == 0) return false;
            var sups = fNodeSupports.GetValue(node) as IList;
            if (sups == null || sups.Count == 0) return false;
            bool any = false;
            foreach (object sn in sups)
            {
                if (sn == null || Convert.ToInt32(fNodeState.GetValue(sn)) != StateWorking) continue;
                object gi = nodeGem(sn);
                object d = gi != null ? giDef(gi) : null;
                SupportSpec s;
                if (d == null || !supportByDef.TryGetValue(d, out s) || !s.ForEffects) continue;
                // Stufe 5: Anzahl-Supports merken sich Rang/Level (die Stufen rechnet die Wirkung), die anderen ihren Vorteil
                float v = s.Kind == SupportKind.ThousandEdges || s.Kind == SupportKind.PhantomHost ? EffRank(gi)
                        : s.Benefit != null ? SupportValue(d, s.Benefit, EffRank(gi)) : 1f;
                int k = (int)s.Kind;
                if (v > into[k]) into[k] = v;
                any = true;
            }
            return any;
        }

        // 1.6.0 Stufe 2: eigene Effekte laufen hier (RunOwn) und lassen PoVs Run aus; der Postfix (Afterburn, Twin Echo) laeuft trotzdem.
        static bool RunPrefix(object e, object ev, Player me)
        {
            SetupRun(e);
            if (effectByDef.Count == 0) return true;
            return !RunOwn(e, ev, me);
        }

        static void SetupRun(object e)
        {
            curRunNode = e;
            afterSet = false;
            afterDamage = 0f;
            try
            {
                curRunAny = OwnSupports(e, runSup);
                if (curRunAny && runSup[(int)SupportKind.KeenFacet] > 0f)
                {
                    object def = giDef(nodeGem(e));
                    float chance = 0f, mult = 1.5f;
                    if (mCastOwn != null) FireCrit(def, mCastOwn.Invoke(null, new[] { e }), out chance, out mult);
                    runCrit = Mathf.Clamp01(chance + runSup[(int)SupportKind.KeenFacet]);
                    runCritMult = Mathf.Max(1.5f, mult);
                }
            }
            catch (Exception ex) { curRunAny = false; Fail("Effekt-Supports", ex); }
        }

        static void RunPostfix(object e, object ev, Player me)
        {
            try
            {
                if (!curRunAny) return;
                float burn = runSup[(int)SupportKind.Afterburn];
                if (burn > 0f && afterSet && afterDamage > 0f && mPool != null)
                    mPool.Invoke(null, new object[] { afterOrigin, afterDamage * burn, 0f, 3f, groundSpell });
                float echo = runSup[(int)SupportKind.TwinEcho];
                if (echo > 0f && !inEcho && me != null)
                    echoes.Add(new EchoJob { At = Time.time + 0.5f, Node = e, Ev = ev, Me = me, Share = echo });
            }
            catch (Exception ex) { Fail("Effekt-Supports", ex); }
            finally { curRunNode = null; curRunAny = false; }
        }

        // Umwandlung, Krit und Echo-Anteil auf Schaden aus dem gerade laufenden Effekt
        static void ModifyDamage(ref HitData.DamageTypes d, Character target)
        {
            if (curRunAny)
            {
                if (runSup[(int)SupportKind.FrostInfusion] > 0f || runSup[(int)SupportKind.StormInfusion] > 0f)
                {
                    float total = d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
                    bool frost = runSup[(int)SupportKind.FrostInfusion] >= runSup[(int)SupportKind.StormInfusion];
                    d.m_blunt = d.m_slash = d.m_pierce = d.m_fire = d.m_frost = d.m_lightning = d.m_poison = d.m_spirit = 0f;
                    if (frost) d.m_frost = total; else d.m_lightning = total;
                }
                if (runSup[(int)SupportKind.KeenFacet] > 0f && UnityEngine.Random.value < runCrit)
                {
                    d.Modify(runCritMult);
                    if (target != null && mMarkCrit != null) { try { mMarkCrit.Invoke(null, new object[] { target }); } catch (Exception) { } }
                }
            }
            if (inEcho) d.Modify(echoScale);
        }

        static void DealPrefix(Character c, ref HitData.DamageTypes d, Vector3 origin, object e, bool area)
        {
            if (!inEcho && (!curRunAny || !ReferenceEquals(e, curRunNode)))
            {
                // 2.0.7: Spells von Hand und Techniken treffen ohne GemRuntime.Run - Supports ihres Knotens hier anwenden
                if (e != null) DealOwnNode(c, ref d, origin, e, area);
                return;
            }
            try
            {
                ModifyDamage(ref d, c);
                if (curRunAny && area && !afterSet && runSup[(int)SupportKind.Afterburn] > 0f)
                {
                    afterSet = true;
                    afterOrigin = origin;
                    afterDamage = d.GetTotalDamage();
                }
                // 2.2.3: Schwertstoesse von Einherjar Blades (BladeStrike laeuft mit SetupRun) -> Afterburn am Einschlag (SupportFix.cs)
                else if (curRunAny && !area && runSup[(int)SupportKind.Afterburn] > 0f)
                    ImpactBurn(e, c, origin, d.GetTotalDamage(), runSup[(int)SupportKind.Afterburn]);
            }
            catch (Exception ex) { Fail("Effekt-Supports", ex); }
        }

        static void DealOtherPrefix(Character c, ref HitData.DamageTypes d)
        {
            if (!inEcho && !curRunAny) return;
            try { ModifyDamage(ref d, c); }
            catch (Exception ex) { Fail("Effekt-Supports", ex); }
        }

        static void ShootPrefix(HitData h, object e)
        {
            if (h == null || (!inEcho && (!curRunAny || !ReferenceEquals(e, curRunNode)))) return;
            try { ModifyDamage(ref h.m_damage, null); }
            catch (Exception ex) { Fail("Effekt-Supports", ex); }
        }

        // Hair Trigger, Twin Echo und Last Stand (RankRest) aendern die Ruhezeit eines Triggers. 2.0.0 (PoV 7): die Ruhezeit
        // eines Meta-Gems rechnet MetaEnergy.Cooldown(Node) (Cooldowns.Of("cooldown")); ein Postfix multipliziert sie mit dem
        // Faktor je Trigger (Iid). PoV 7 nimmt das CooldownMore der Effekte nicht mehr; Twin Echo verlaengert deshalb hier.
        static void MetaCooldownPostfix(object __0, ref float __result)
        {
            if (!(__result > 0f) || __0 == null) return;
            try
            {
                if (hairDirty) RebuildHair();
                if (!hairAny) return;
                object gi = nodeGem(__0);
                float scale;
                if (gi != null && hairByTrigger.TryGetValue(giIid(gi), out scale)) __result *= scale;
            }
            catch (Exception e) { Fail("Hair Trigger", e); }
        }

        static void RebuildHair()
        {
            hairDirty = false;
            hairByTrigger.Clear();
            hairAny = false;
            if (fNodeEffects == null || mSchemeGet == null) return;
            try
            {
                object scheme = mSchemeGet.Invoke(null, null);
                var nodes = scheme != null ? fSchemeNodes.GetValue(scheme) as IDictionary : null;
                if (nodes == null) return;
                var tmp = new float[16];
                foreach (object n in nodes.Values)
                {
                    object gi = n != null ? nodeGem(n) : null;
                    object d = gi != null ? giDef(gi) : null;
                    if (d == null || Convert.ToInt32(fDefRole.GetValue(d)) != RoleTrigger) continue;
                    var effects = fNodeEffects.GetValue(n) as IList;
                    float cut = 0f, slower = 1f;
                    if (effects != null && supportByDef.Count > 0)
                        foreach (object en in effects)
                        {
                            if (OwnSupports(en, tmp)) cut = Mathf.Max(cut, tmp[(int)SupportKind.HairTrigger]);
                            slower = Mathf.Max(slower, TwinSlower(en));
                        }
                    // 1.6.0 Stufe 3: Last Stand ruht mit Rang/Level kuerzer (PoVs Rangfaktor)
                    float scale = (1f - Mathf.Min(cut, 0.8f)) * slower * RankRestScale(d, gi);
                    if (Mathf.Abs(scale - 1f) < 0.0001f) continue;
                    hairByTrigger[giIid(gi)] = scale;
                    hairAny = true;
                }
            }
            catch (Exception e) { Fail("Hair Trigger", e); }
        }

        // Twin Echo an einem Effekt: seine Trigger ruhen um den Nachteil laenger (1 + slower, wird mit dem Rang schwaecher)
        static float TwinSlower(object effectNode)
        {
            var sups = effectNode != null && fNodeSupports != null ? fNodeSupports.GetValue(effectNode) as IList : null;
            if (sups == null) return 1f;
            float best = 1f;
            foreach (object sn in sups)
            {
                if (sn == null || Convert.ToInt32(fNodeState.GetValue(sn)) != StateWorking) continue;
                object gi = nodeGem(sn);
                object d = gi != null ? giDef(gi) : null;
                SupportSpec s;
                if (d == null || !supportByDef.TryGetValue(d, out s) || s.Kind != SupportKind.TwinEcho || s.Drawback == null) continue;
                best = Mathf.Max(best, 1f + SupportValue(d, s.Drawback, EffRank(gi)));
            }
            return best;
        }

        static void EchoTick()
        {
            if (echoes.Count == 0) return;
            float now = Time.time;
            for (int i = echoes.Count - 1; i >= 0; i--)
            {
                EchoJob q = echoes[i];
                if (now < q.At) continue;
                echoes.RemoveAt(i);
                if (q.Me == null || q.Me.IsDead() || !ReferenceEquals(q.Me, Player.m_localPlayer)) continue;
                try { if (mWorks != null && !(bool)mWorks.Invoke(q.Node, null)) continue; }
                catch (Exception) { continue; }
                inEcho = true;
                echoScale = q.Share;
                try { mRun.Invoke(null, new object[] { q.Node, q.Ev, q.Me }); }
                catch (Exception e) { Fail("Twin Echo", e); }
                finally { inEcho = false; echoScale = 1f; }
            }
        }

        // ---------------------------------------------------------------- Einbau

        static void PackTick()
        {
            try
            {
                EchoTick();
                ZoneTick();
                TimedZonesTick(); // 1.6.0 Stufe 2
                PupWatchTick(); // 2.0.3 Diagnose Fenrir's Pup
                ShaftTick(); // Stufe 4
                TemperTick();
                if (triggersWorking > 0) { EnsureRpc(); RhythmTick(); } // Stufe 3
            }
            catch (Exception e) { Fail("Gem-Paket", e); }
        }

        static string InitPack(Harmony harmony, List<string> failed)
        {
            var parts = new List<string>();
            zonesSeen = new List<KeyValuePair<Player, AuraZone[]>>();
            dreadNow = new Dictionary<Character, float>();
            winterNow = new Dictionary<Character, float>();
            winterAnim = new HashSet<Character>();
            calmSeen = new Dictionary<StatusEffect, float>();
            Type tCat = PoVGemLevelsPlugin.tCat;
            fDefRole = PovField(tGemDef, "Role");
            Type tRole = AccessTools.TypeByName("PassiveTree.Gems.Role");
            Type tItems = AccessTools.TypeByName("PassiveTree.Gems.GemItems");
            Type tText = AccessTools.TypeByName("PassiveTree.Gems.GemText");
            Type tArt = AccessTools.TypeByName("PassiveTree.Gems.GemArt");
            Type tRuntime = AccessTools.TypeByName("PassiveTree.Gems.GemRuntime");
            Type tHits = AccessTools.TypeByName("PassiveTree.Gems.GemHits");
            Type tLoot = AccessTools.TypeByName("PassiveTree.Loot.LootCatalog");

            // Uncut Aura Gem
            int before = failed.Count;
            MethodInfo mMake = tItems != null ? AccessTools.Method(tItems, "Make", Type.EmptyTypes) : null;
            MethodInfo mIsUncut = tItems != null ? AccessTools.Method(tItems, "IsUncut", new[] { typeof(string) }) : null;
            MethodInfo mUseHint = tText != null ? AccessTools.Method(tText, "UseHint", new[] { typeof(ItemDrop.ItemData) }) : null;
            mItemsOne = tItems != null ? AccessTools.Method(tItems, "One") : null;
            mRoleColour = tRole != null ? AccessTools.Method(tCat, "RoleColour", new[] { tRole }) : null;
            mArtUncut = tArt != null && tRole != null ? AccessTools.Method(tArt, "Uncut", new[] { tRole }) : null;
            if (tRole != null) roleAura = Enum.ToObject(tRole, RoleAura);
            uncutOk = fDefRole != null && mMake != null && mIsUncut != null && mItemsOne != null && mRoleColour != null && roleAura != null &&
                      mItemsOne.GetParameters().Length == 10 && mOpens != null;
            if (uncutOk)
            {
                iconKeys["item:" + UncutAura] = UncutAuraIconRes;
                Try(failed, "GemItems.Make", delegate { harmony.Patch(mMake, null, Hm("UncutMakePostfix")); });
                Try(failed, "GemItems.IsUncut", delegate { harmony.Patch(mIsUncut, null, Hm("IsUncutPostfix")); });
                if (mUseHint != null) Try(failed, "GemText.UseHint", delegate { harmony.Patch(mUseHint, null, Hm("UseHintPostfix")); });
                UncutMakePostfix(); // falls ObjectDB schon steht
                if (tLoot != null)
                {
                    const BindingFlags nf = BindingFlags.Public | BindingFlags.NonPublic;
                    Type tCur = tLoot.GetNestedType("CurrencyDef", nf), tTab = tLoot.GetNestedType("TableDef", nf), tEnt = tLoot.GetNestedType("EntryDef", nf);
                    fLootCurrency = PovField(tLoot, "Currency");
                    fLootTables = PovField(tLoot, "Tables");
                    if (tCur != null) { fCurId = PovField(tCur, "Id"); fCurWeight = PovField(tCur, "Weight"); fCurFamily = PovField(tCur, "Family"); }
                    if (tTab != null)
                    {
                        fTabId = PovField(tTab, "Id"); fTabEntries = PovField(tTab, "Entries");
                        fTabFirstKill = PovField(tTab, "FirstKill"); // 2.4.4: ab PoV 7.5.0, sonst null
                        if (fTabFirstKill != null && fTabFirstKill.FieldType != typeof(bool)) fTabFirstKill = null;
                    }
                    if (tEnt != null) { fEntId = PovField(tEnt, "Id"); fEntWeight = PovField(tEnt, "Weight"); }
                    MethodInfo mLoad = AccessTools.Method(tLoot, "Load", Type.EmptyTypes);
                    bool lootOk = mLoad != null && fLootCurrency != null && fLootTables != null && fCurId != null && fCurWeight != null &&
                                  fCurFamily != null && fTabId != null && fTabEntries != null && fEntId != null && fEntWeight != null &&
                                  fCurWeight.FieldType == typeof(float) && fEntWeight.FieldType == typeof(float);
                    if (lootOk)
                    {
                        Try(failed, "LootCatalog.Load", delegate { harmony.Patch(mLoad, null, Hm("LootLoadPostfix")); });
                        AddAuraLoot(); // falls PoV den Katalog schon geladen hat
                        MergeUncutLoot(); // 2.0.7
                    }
                    else failed.Add("LootCatalog (Felder) fehlt: Uncut Aura Gem droppt nicht");
                }
                else failed.Add("LootCatalog fehlt: Uncut Aura Gem droppt nicht");
            }
            parts.Add("Uncut Aura Gem " + (uncutOk && failed.Count == before ? "an" : uncutOk ? "teilweise" : "AUS") +
                      ", Auren nur daraus: " + (cfgAuraUncut.Value ? "ja" : "nein"));

            // Zonen-Auren
            FieldInfo fNview = PovField(typeof(Character), "m_nview");
            if (fNview != null) zoneZdo = ZdoGetter(fNview);
            FieldInfo fSemanChar = PovField(typeof(SEMan), "m_character");
            if (fSemanChar != null) semanChar = Getter<Character>(fSemanChar);
            FieldInfo fZanim = PovField(typeof(Character), "m_zanim");
            if (fZanim != null && fZanim.FieldType == typeof(ZSyncAnimation)) charZanim = Getter<ZSyncAnimation>(fZanim);
            FieldInfo fSeTime = PovField(typeof(StatusEffect), "m_time");
            if (fSeTime != null && fSeTime.FieldType == typeof(float)) { seTime = Getter<float>(fSeTime); seSetTime = Setter<float>(fSeTime); }
            seBurning = SEMan.s_statusEffectBurning; sePoison = SEMan.s_statusEffectPoison;
            seFrost = SEMan.s_statusEffectFrost; seLightning = SEMan.s_statusEffectLightning;
            Type tCurses = AccessTools.TypeByName("PassiveTree.Gems.Curses");
            if (tCurses != null) mCurseOf = AccessTools.Method(tCurses, "Of", new[] { typeof(Character), typeof(string) });
            if (tRuntime != null) mWeaponBase = AccessTools.Method(tRuntime, "WeaponBase", new[] { typeof(Player), typeof(ItemDrop.ItemData) });
            if (tHits != null) mDeal = AccessTools.Method(tHits, "Deal");
            Type tBolts = AccessTools.TypeByName("PassiveTree.Gems.GemBolts");
            if (tBolts != null) mBoltShow = AccessTools.Method(tBolts, "Show", new[] { typeof(Vector3), typeof(Vector3) });
            foreach (AuraSpec a in auraById.Values) if (a.Zone != ZoneKind.None) zoneAuras++;
            if (zoneAuras > 0 && zoneZdo != null)
            {
                MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage", new[] { typeof(long), typeof(HitData) });
                MethodInfo mSpeed = AccessTools.Method(typeof(SEMan), "ApplyStatusEffectSpeedMods");
                MethodInfo mEnv = AccessTools.Method(typeof(Player), "UpdateEnvStatusEffects", new[] { typeof(float) });
                MethodInfo mFreezing = AccessTools.Method(typeof(EnvMan), "IsFreezing", Type.EmptyTypes);
                MethodInfo mCold = AccessTools.Method(typeof(EnvMan), "IsCold", Type.EmptyTypes);
                if (mRpcDamage != null) Try(failed, "Character.RPC_Damage (Dread)", delegate { harmony.Patch(mRpcDamage, Hm("DreadDamagePrefix")); });
                else failed.Add("Character.RPC_Damage fehlt (Dread Presence wirkt nicht)");
                if (mSpeed != null && semanChar != null) Try(failed, "SEMan.ApplyStatusEffectSpeedMods", delegate { harmony.Patch(mSpeed, null, Hm("WinterSpeedPostfix")); });
                else failed.Add("SEMan.ApplyStatusEffectSpeedMods fehlt (Fimbulwinter bremst das Laufen nicht)");
                if (mEnv != null && mFreezing != null && mCold != null)
                {
                    Try(failed, "Player.UpdateEnvStatusEffects", delegate { harmony.Patch(mEnv, Hm("EnvPrefix"), Hm("EnvPostfix")); });
                    Try(failed, "EnvMan.IsFreezing", delegate { harmony.Patch(mFreezing, null, Hm("ColdPostfix")); });
                    Try(failed, "EnvMan.IsCold", delegate { harmony.Patch(mCold, null, Hm("ColdPostfix")); });
                }
                else failed.Add("Kaelte-Methoden fehlen (Hearthfire Cloak wirkt nicht)");
                if (mWeaponBase == null || mDeal == null) failed.Add("GemRuntime.WeaponBase/GemHits.Deal fehlt (Thunder Circle trifft nicht)");
                if (seTime == null) failed.Add("StatusEffect.m_time fehlt (Calm Waters wirkt nicht)");
                if (charZanim == null) failed.Add("Character.m_zanim fehlt (Fimbulwinter bremst Angriffe nicht)");
            }
            parts.Add("Zonen-Auren " + zoneAuras);

            // Effekt-Supports
            int effSup = 0;
            foreach (SupportSpec s in supportByDef.Values) if (s.ForEffects) effSup++;
            if (effSup > 0 && tRuntime != null && tHits != null)
            {
                Type tMods = fNodeMods.FieldType;
                fDamageMore = PovField(tMods, "DamageMore");
                fCooldownMore = PovField(tMods, "CooldownMore");
                fNodeEffects = PovField(tNode, "Effects");
                mWorks = AccessTools.PropertyGetter(tNode, "Works");
                Type tEv = AccessTools.TypeByName("PassiveTree.Gems.GemEvent");
                // 2.0.0: Ueberladungen ueber die Parametertypen festlegen (PoV 7 hat neue Ueberladungen und Parameter)
                mRun = AccessTools.Method(tRuntime, "Run", new[] { tNode, tEv, typeof(Player) });
                MethodInfo mShoot = ShootOf(tRuntime, tNode); // 2.4.4: neun Parameter ab PoV 7.5.0, sonst acht (PoVGemLevels.Effects4.cs)
                if (mShoot != null && !HasParams(mShoot, "h", "e")) mShoot = null; // ShootPrefix bindet h und e ueber den Namen
                MethodInfo mDealCopy = AccessTools.Method(tHits, "DealCopy", new[] { typeof(Character), typeof(Player), typeof(HitData.DamageTypes),
                                                                                    typeof(Vector3), fNodeMods.FieldType, tNode });
                Type tMeta = AccessTools.TypeByName("PassiveTree.Gems.MetaEnergy");
                MethodInfo mMetaCool = tMeta != null ? AccessTools.Method(tMeta, "Cooldown", new[] { tNode }) : null;
                if (mMetaCool != null && mMetaCool.ReturnType != typeof(float)) mMetaCool = null;
                Type tAil = AccessTools.TypeByName("PassiveTree.AilmentOps");
                Type tGround = AccessTools.TypeByName("PassiveTree.GroundSource");
                if (tAil != null && tGround != null)
                {
                    mPool = AccessTools.Method(tAil, "Pool", new[] { typeof(Vector3), typeof(float), typeof(float), typeof(float), tGround });
                    groundSpell = Enum.ToObject(tGround, 0); // Spell
                }
                if (mRun != null && mDeal != null && fDamageMore != null && fCooldownMore != null)
                {
                    Try(failed, "GemRuntime.Run", delegate { harmony.Patch(mRun, Hm("RunPrefix"), Hm("RunPostfix")); runPatched = true; });
                    // 2.4.0: Patch-Ziele sind die innersten Formen (PoV 7.4.0: DealScaled und DealPeriodic mit sieben Parametern);
                    // genau ein Ziel je Familie, nie Huelle und innere Form zugleich (DealInnerOf, DealPeriodicInnerOf).
                    mDealPatch = MustFind("GemHits.DealScaled", delegate { return DealInnerOf(tHits); }) ?? mDeal; // 2.4.2 (H9): ohne Abbruch
                    MethodInfo perTarget = HasParams(mDealPeriodicPatch, "c", "d") ? mDealPeriodicPatch : mDealPeriodic;
                    Try(failed, "GemHits." + mDealPatch.Name, delegate { harmony.Patch(mDealPatch, Hm("DealPrefix")); mustDeal = true; });
                    if (perTarget != null) Try(failed, "GemHits.DealPeriodic", delegate { harmony.Patch(perTarget, Hm("DealOtherPrefix")); mustPeriodic = true; });
                    dealTargets = "GemHits." + mDealPatch.Name + "/" + mDealPatch.GetParameters().Length + ", DealPeriodic/" +
                                  (perTarget != null ? perTarget.GetParameters().Length.ToString() : "-");
                    if (mDealCopy != null) Try(failed, "GemHits.DealCopy", delegate { harmony.Patch(mDealCopy, Hm("DealOtherPrefix")); });
                    else failed.Add("GemHits.DealCopy fehlt (Effekt-Supports wirken nicht auf Kopien)");
                    if (mShoot != null) Try(failed, "GemRuntime.Shoot", delegate { harmony.Patch(mShoot, Hm("ShootPrefix")); mustShootPatch = true; });
                    else failed.Add("GemRuntime.Shoot fehlt (Effekt-Supports wirken nicht auf Geschosse)");
                    // 2.0.0: Trigger-Ruhezeit (Hair Trigger, Twin Echo, Last Stand) ueber PoVs Energie-Modell
                    if (mMetaCool != null && fNodeEffects != null)
                        Try(failed, "MetaEnergy.Cooldown (Hair Trigger, Twin Echo, Last Stand)", delegate { harmony.Patch(mMetaCool, null, Hm("MetaCooldownPostfix")); });
                    else failed.Add("MetaEnergy.Cooldown fehlt (Hair Trigger, Twin Echo und Last Stand aendern keine Ruhezeit)");
                    if (mPool == null) failed.Add("AilmentOps.Pool fehlt (Afterburn ohne Boden)");
                }
                else failed.Add("GemRuntime.Run/GemHits.Deal fehlt (Effekt-Supports ohne Wirkung)");
            }
            parts.Add("Effekt-Supports " + effSup);

            // Stufe 2: Effekte, Flueche, Quiet Mind, Tempered Facet
            if (mRun == null && tRuntime != null)
                mRun = AccessTools.Method(tRuntime, "Run", new[] { tNode, AccessTools.TypeByName("PassiveTree.Gems.GemEvent"), typeof(Player) });
            parts.Add(InitEffects(harmony, failed, tRuntime, tHits));
            parts.Add(InitSpells(harmony, failed)); // 2.0.6
            parts.Add(InitUncut(harmony, failed)); // 2.0.7
            parts.Add(InitCutWindow(harmony, failed)); // 2.0.7
            parts.Add(InitTriggers(harmony, failed, tRuntime)); // Stufe 3
            parts.Add(uncutOk ? InitBeyond(harmony, failed) : "Beyond-Haendler aus (kein Uncut Aura Gem)");
            return "Gem-Paket 1.6.0: " + string.Join("; ", parts.ToArray()) + ".";
        }
    }
}

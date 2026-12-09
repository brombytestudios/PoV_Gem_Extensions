// PoV Gem Extensions 2.4.0 (PoV 7.4.0): was von den Magic_Supremacy-Staeben bleibt.
// Die Stab-Zauber von GE 2.1.0 bis 2.3.6 (PoVGemLevels.MsStaves.cs, jetzt archiv\ms-staves-2.3.6) entfallen: Entscheidung des
// Nutzers 07.12.2026 "PoV uebernimmt". PoV 7.4.0 gibt den 16 Waffen selbst Gems (ImportedWeaponSkills); GE traegt weder
// StaffSpells.byStaff noch ItemGrants.Register ein, damit PoV die Waffen nicht ueberspringt.
// Hier stehen
//  (1) der Vertraeglichkeits-Patch auf PoVs Blasts.Grow: Flaechen von Magic_Supremacy-Prefabs (_DO) wachsen nur im Radius,
//      das Modell bleibt in Originalgroesse (Befund des Nutzers 05.12.2026, Steinpfeiler von Prime Monolith). Haengt an keinem
//      Gem und fasst kein Asset von Magic_Supremacy an.
//  (2) der AUFRUF der Umstellung (Kern: PoVGemLevels.MsMigrate.cs) an zwei Stellen, die vor PoVs BoardState.Parse und vor
//      Gem Rows' BeforeLoad liegen:
//        a) Postfix an Player.Load (Inventar und m_customData sind gelesen), nur fuer Player.m_localPlayer (W4: die
//           Charakterauswahl laedt jeden Vorschau-Charakter ueber dieselbe Methode; deren Daten bleiben unberuehrt);
//        b) Prefix an PoVs GemPlayer.Load(Player), Priority.First und vor der Harmony-Id von Gem Rows. PoV ruft die Methode
//           nur aus GemPlayer.Ensure fuer den lokalen Spieler. Dieser Weg traegt, wenn eine Waffe ausgeruestet ist: dann laeuft
//           ItemGrants.Sync schon innerhalb von Player.Load (EquipInventoryItems) und laedt das Board vor Postfix a.
//      Doppelt ist folgenlos (kein Merker, der zweite Lauf findet nichts). Jede Ausnahme wird gefangen und gemeldet (W1);
//      der Kern schreibt erst, wenn sein ganzer Plan steht.
//  (3) die Nachschau (W3): PoVs Abgleich kann den weitergegebenen Platz verwerfen (Zelle im Lade-Zwischenstand nicht offen
//      oder belegt); dann liegt der Gem in der Ablage. Das faellt nicht mehr still aus: einige Sekunden nach dem Laden
//      schreibt GE eine Zeile mit dem Ergebnis je Platz und sagt es dem Spieler einmal.
// 2.4.2 (Gegenlesen C2): die Kennung der Waffe liest MsUidOf wie PoV (pt.uid, sonst Huelle; W1); der Kern fragt ueber
//      MsKnownGem, ob PoV den Ersatz-Gem kennt (W2); ein unbekanntes Schema gibt nur noch die Warnzeile (H1); die Nachschau gilt
//      fuer den Charakter, fuer den umgestellt wurde (H2), wartet auf PoVs Abgleich (H3) und leert Merker ohne Gem (W2).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        internal const string GemRowsHarmonyId = "senfdeckel.povgemrows"; // PoVGemRowsPlugin.PluginGuid (Gem Rows 2.1.3)
        internal static string msState = "nicht eingebaut";
        internal static bool msPov74;          // PoV traegt ImportedWeaponSkills (ab 7.4.0)
        internal static int msRuns, msErrors;  // Zaehler fuer Tests und Diagnose

        static string InitMsCompat(Harmony harmony, List<string> failed)
        {
            var parts = new List<string>();

            // (1) Flaechen in Originalgroesse
            Type tBlasts = AccessTools.TypeByName("PassiveTree.Blasts");
            MethodInfo mGrow = tBlasts != null ? tBlasts.GetMethod("Grow", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                new[] { typeof(Aoe), typeof(float) }, null) : null;
            if (mGrow != null)
            {
                int before = failed.Count;
                Try(failed, "Blasts.Grow (MS-Flaechen nur Radius)", delegate { harmony.Patch(mGrow, prefix: Hm("MsGrowPrefix")); });
                parts.Add("Flaechen nur im Radius " + (failed.Count == before ? "an" : "AUS"));
            }
            else
            {
                WarnOnce("ms-grow", "MS-Vertraeglichkeit: PoV Blasts.Grow nicht gefunden - Flaechen von Magic_Supremacy wachsen wie bei PoV");
                parts.Add("Flaechen nur im Radius AUS (Blasts.Grow fehlt)");
            }

            // PoV 7.4.0 verleiht den Waffen selbst Gems. Fehlt der Typ, laeuft GE unter einer aelteren PoV-Fassung: GE meldet sich
            // NICHT ab (PoV verwuerfe sonst alle senf-Gems vom Board), sondern warnt laut.
            msPov74 = AccessTools.TypeByName("PassiveTree.Gems.ImportedWeaponSkills") != null;
            if (!msPov74)
                log.LogWarning("PoV Gem Extensions " + PluginVersion + " ist nur fuer Path of Valheiman 7.4.0 freigegeben. Diese PoV-Fassung gibt " +
                               "den Magic_Supremacy-Waffen keine eigenen Gems (ImportedWeaponSkills fehlt): die Waffen haben hier KEINEN Zauber. " +
                               "Alle uebrigen Gems dieses Plugins bleiben angemeldet.");

            // (2) Umstellung der senf-granted-Gems: nur beim Spieler, auf dem dedizierten Server gibt es keinen Charakter
            if (IsDedicatedServer()) parts.Add("Umstellung: aus (dedizierter Server)");
            else
            {
                MethodInfo mPlayerLoad = AccessTools.Method(typeof(Player), "Load", new[] { typeof(ZPackage) });
                Type tGemPlayer = AccessTools.TypeByName("PassiveTree.Gems.GemPlayer");
                MethodInfo mGemLoad = tGemPlayer != null ? AccessTools.Method(tGemPlayer, "Load", new[] { typeof(Player) }) : null;
                bool a = false, b = false;
                if (mPlayerLoad == null) failed.Add("Player.Load fehlt (MS-Umstellung laeuft nur ueber GemPlayer.Load)");
                else Try(failed, "Player.Load (MS-Umstellung)", delegate
                {
                    HarmonyMethod post = Hm("MsPlayerLoadPostfix");
                    post.priority = Priority.First;
                    post.before = new[] { GemRowsHarmonyId };
                    harmony.Patch(mPlayerLoad, postfix: post);
                    a = true;
                });
                if (mGemLoad == null) failed.Add("GemPlayer.Load(Player) fehlt (MS-Umstellung laeuft nur ueber Player.Load)");
                else Try(failed, "GemPlayer.Load (MS-Umstellung)", delegate
                {
                    HarmonyMethod pre = Hm("MsGemLoadPrefix");
                    pre.priority = Priority.First;
                    pre.before = new[] { GemRowsHarmonyId };
                    harmony.Patch(mGemLoad, prefix: pre);
                    b = true;
                });
                parts.Add("Umstellung senf-granted: Player.Load " + (a ? "an" : "AUS") + ", GemPlayer.Load " + (b ? "an (vor " + GemRowsHarmonyId + ")" : "AUS"));
                // 2.4.2 (W1): Kennung der Waffe wie PoVs ItemGrants.UidOf (pt.uid, sonst Guid der Loot-Huelle). Fehlt PoVs Leser,
                // liest der Kern den Anfang der Huelle selbst. (H3) PoVs Zaehler der Abgleiche fuer die Nachschau.
                Type tGear = AccessTools.TypeByName("PassiveTree.Loot.GearEnvelope");
                mMsGearOf = tGear != null ? AccessTools.Method(tGear, "Of", new[] { typeof(ItemDrop.ItemData) }) : null;
                fMsGearGuid = tGear != null ? PovField(tGear, "Guid") : null;
                if (mMsGearOf != null && (!mMsGearOf.IsStatic || mMsGearOf.ReturnType != tGear)) mMsGearOf = null;
                if (fMsGearGuid != null && fMsGearGuid.FieldType != typeof(string)) fMsGearGuid = null;
                Type tGrants = AccessTools.TypeByName("PassiveTree.Gems.ItemGrants");
                fMsSynced = tGrants != null ? PovField(tGrants, "Synced") : null;
                if (fMsSynced != null && (!fMsSynced.IsStatic || fMsSynced.FieldType != typeof(int))) fMsSynced = null;
                parts.Add("Kennung der Waffen: pt.uid, sonst Huelle (" + (mMsGearOf != null && fMsGearGuid != null ? "PoVs GearEnvelope.Of" : "eigener Leser") + ")");
                if (!a && !b)
                    log.LogError("MS-Umstellung ist NICHT eingebaut: PoV verwirft alte senf-granted-Gems selbst vom Board; tote Eintraege " +
                                 "(Input, On, Hotbar-Bindung) bleiben stehen.");
            }
            return msState = "MS-Vertraeglichkeit: Stab-Zauber entfallen (PoV " + (msPov74 ? "verleiht selbst" : "OHNE Waffen-Gems") + "), " +
                             string.Join(", ", parts.ToArray()) + ", Effekt-Supports an " + dealTargets;
        }

        // gleiche Zeile hoechstens einmal je Sekunde (je Text)
        static readonly Dictionary<string, float> msDiagSeen = new Dictionary<string, float>();

        internal static void MsDiag(string s)
        {
            try
            {
                float now = Time.time, last;
                if (msDiagSeen.TryGetValue(s, out last) && now - last < 1f) return;
                if (msDiagSeen.Count > 200) msDiagSeen.Clear();
                msDiagSeen[s] = now;
                if (log != null) log.LogInfo("[MS-Diag] " + s);
            }
            catch (Exception) { }
        }

        // PoV Blasts.Grow(aoe, factor): bei MS-Prefabs (_DO) nur den Radius vergroessern, nicht Partikel-Modelle und Collider
        // (Nutzer 05.12.2026, Prime Monolith rechts: Steinpfeiler riesig). Sonst PoV unveraendert.
        static bool MsGrowPrefix(Aoe __0, float __1)
        {
            try
            {
                if (__0 == null || __0.gameObject == null || !__0.gameObject.name.Contains("_DO")) return true;
                float f = Mathf.Max(0.1f, __1);
                if (Mathf.Approximately(f, 1f)) return true;
                __0.m_radius *= f;
                MsDiag("PoV-Flaeche " + __0.gameObject.name + ": Radius x" + f.ToString("0.##") + " auf " + __0.m_radius.ToString("0.#") + " m, Modell bleibt Originalgroesse");
                return false;
            }
            catch (Exception) { return true; }
        }

        // ---------------------------------------------------------------- Aufruf der Umstellung

        // Nachschau und Meldung: Plaetze, die dieser Prozess fuer den lokalen Spieler weitergegeben oder zurueckgehalten hat
        static readonly List<MsPlace> msPlaces = new List<MsPlace>();
        static int msRemoved;                 // entfernte Board-Zellen und Ablage-Eintraege in diesem Prozess (lokaler Spieler)
        static float msLookAt = -1f;          // Zeitpunkt der Nachschau (Time.realtimeSinceStartup), -1 = keine faellig
        static int msZeroLoggedFor;           // Player.GetInstanceID, fuer den die Zeile "nichts zu tun" schon steht
        internal const float MsLookDelay = 10f;

        // a) nach Player.Load. Nur fuer den lokalen Spieler (W4).
        static void MsPlayerLoadPostfix(Player __instance)
        {
            try
            {
                if (__instance == null) return;
                if (!ReferenceEquals(__instance, Player.m_localPlayer))
                {
                    log.LogDebug("MS-Umstellung: Player.Load fuer einen Vorschau-Charakter, nichts angefasst");
                    return;
                }
                MsRunFor(__instance, "Player.Load");
            }
            catch (Exception e) { MsFailed("Player.Load", e); }
        }

        // b) vor PoVs GemPlayer.Load(Player): vor BoardState.Parse und vor Gem Rows' LoadPrefix
        static void MsGemLoadPrefix(Player __0)
        {
            try
            {
                if (__0 == null) return;
                MsRunFor(__0, "GemPlayer.Load");
            }
            catch (Exception e) { MsFailed("GemPlayer.Load", e); }
        }

        // W1: eine Ausnahme darf weder Player.Load (PlayerProfile.LoadPlayerData) noch PoVs Ensure (jeden Tick) erreichen.
        // Der Kern hat bis zu seinem Schreib-Schritt nichts geaendert; der naechste Aufruf versucht es wieder.
        static void MsFailed(string where, Exception e)
        {
            msErrors++;
            try { log.LogError("MS-Umstellung fehlgeschlagen (" + where + "), Laden laeuft weiter, die Daten des Charakters sind unveraendert: " + e); }
            catch (Exception) { }
        }

        // 2.4.2 (W1): PoVs Loot-Huelle und PoVs Zaehler der Abgleiche, beide nur lesend
        static MethodInfo mMsGearOf;
        static FieldInfo fMsGearGuid, fMsSynced;
        static long msPlacesFor;              // H2: Player.GetPlayerID des Charakters, dem msPlaces gehoert (bleibt ueber Tod und Respawn gleich)
        static int msSchemaWarnedFor;         // H1: Player.GetInstanceID, fuer den die Schema-Warnung schon steht
        static int msSyncedAt = -1, msLookTries; // H3: Stand von ItemGrants.Synced beim letzten Lauf der Umstellung

        // Kennung einer Waffe wie PoVs ItemGrants.UidOf(ItemData): pt.uid, sonst die Guid der Loot-Huelle. OHNE zu schreiben:
        // UidOf selbst legte pt.uid an, wenn beides fehlt. null: der Kern liest die Huelle dann selbst (MsMigrate.GearGuid).
        static string MsUidOf(ItemDrop.ItemData it)
        {
            string v;
            if (it.m_customData != null && it.m_customData.TryGetValue(MsMigrate.UidKey, out v) && !string.IsNullOrEmpty(v)) return v;
            if (mMsGearOf == null || fMsGearGuid == null) return null;
            try
            {
                object env = mMsGearOf.Invoke(null, new object[] { it });
                string g = env != null ? fMsGearGuid.GetValue(env) as string : null;
                return string.IsNullOrEmpty(g) ? null : g;
            }
            catch (Exception) { return null; }
        }

        // W2 (2): kennt PoVs Katalog den Ersatz-Gem? PoV meldet die Waffen-Gems im Prefix von Player.Load an
        // (ImportedWeaponSkills/PlayerLoad ruft DiscoverAll), also vor beiden Einstiegen der Umstellung. Fehlt er dann, verleiht
        // PoV dieser Waffe keinen Hauptangriff-Gem: kein Platz auf Vorrat.
        static bool MsKnownGem(string gemId) { return msPov74 && MsRoleOfGem(gemId) >= 0; }

        static int MsSyncedNow()
        {
            try { return fMsSynced != null ? Convert.ToInt32(fMsSynced.GetValue(null)) : -1; }
            catch (Exception) { return -1; }
        }

        static void MsRunFor(Player p, string where)
        {
            Dictionary<string, string> data = p.m_customData;
            if (data == null || data.Count == 0) return; // PoV laedt einmal zu frueh, vor PlayerProfile.LoadPlayerData: nichts da
            var items = new List<MsItem>();
            Inventory inv = p.GetInventory();
            if (inv != null)
                foreach (ItemDrop.ItemData it in inv.GetAllItems())
                {
                    if (it == null || it.m_dropPrefab == null) continue;
                    string prefab = it.m_dropPrefab.name;
                    if (MsMigrate.OldOf(prefab) == null) continue;
                    if (it.m_customData == null) it.m_customData = new Dictionary<string, string>();
                    items.Add(new MsItem { Prefab = prefab, Data = it.m_customData, TopRow = it.m_gridPos.y == 0, Uid = MsUidOf(it) });
                }
            msRuns++;
            MsMigrateResult res = MsMigrate.Run(data, items, MsRoleOfGem, MsKnownGem);
            bool local = ReferenceEquals(p, Player.m_localPlayer);
            if (res.SchemaSkipped != null)
            {
                // H1: nichts umgestellt, also nur die Warnzeile (einmal je geladenem Charakter): keine Nachschau, keine Meldung im Spiel
                int id0 = p.GetInstanceID();
                if (msSchemaWarnedFor != id0)
                {
                    msSchemaWarnedFor = id0;
                    log.LogWarning("MS-Umstellung: pt.gb hat ein unbekanntes Schema (" + res.SchemaSkipped + "), nichts angefasst. PoV liest nur Schema 1.");
                }
                return;
            }
            bool tell = res.Changed || res.TriggerRows + res.BlockedRows + res.OtherPlaces + res.Orphans > 0;
            if (!tell)
            {
                // W4: Zeile mit Nullen einmal je geladenem lokalem Charakter, sonst nur auf Debug
                int id = p.GetInstanceID();
                if (!local || msZeroLoggedFor == id) return;
                msZeroLoggedFor = id;
                log.LogInfo(res.LogLine("(lokaler Charakter, " + where + ")"));
                return;
            }
            log.LogInfo(res.LogLine("(" + (local ? "lokaler Charakter" : "anderer Spieler-Stand") + ", " + where + ")") +
                        (res.Backup ? "; Sicherung in " + MsMigrate.SafeKey : ""));
            foreach (MsPlace pl in res.Places)
                log.LogInfo("MS-Umstellung Platz " + pl.Cell + " (" + pl.Prefab + "): " +
                            (pl.State == MsPlace.Handed ? "weitergegeben an " + pl.NewGem
                             : pl.State == MsPlace.NewGemOnBoard ? "nichts zu tun (" + pl.Why + ")"
                             : "NICHT weitergegeben (" + pl.Why + "), PoVs Gem kommt in die Ablage"));
            // 2.4.2 (W1, W2): je geleertem alten Merker und je Zelle, zu der keine Waffe im Inventar gehoert, eine Zeile
            foreach (string note in res.Notes) log.LogInfo("MS-Umstellung " + note);
            if (!local) return;
            long who = p.GetPlayerID();
            if (msPlacesFor != who) { msPlaces.Clear(); msRemoved = 0; msPlacesFor = who; } // H2: Reste eines anderen Charakters verwerfen
            msRemoved += res.Cells + res.HomeCells;
            foreach (MsPlace pl in res.Places)
            {
                bool known = false;
                foreach (MsPlace o in msPlaces) if (ReferenceEquals(o.Item.Data, pl.Item.Data) && o.NewGem == pl.NewGem) known = true;
                if (!known) msPlaces.Add(pl);
            }
            msSyncedAt = MsSyncedNow();
            msLookTries = 0;
            msLookAt = Time.realtimeSinceStartup + MsLookDelay;
        }

        // Rolle ueber PoVs Katalog (B1): nur im Aufruf-Teil, der Kern kennt PoV nicht. -1 = unbekannt (gilt als Hindernis).
        static int MsRoleOfGem(string gemId)
        {
            try
            {
                if (string.IsNullOrEmpty(gemId) || mCatFind == null || fDefRole == null) return -1;
                object def = mCatFind.Invoke(null, new object[] { gemId });
                return def != null ? Convert.ToInt32(fDefRole.GetValue(def)) : -1;
            }
            catch (Exception) { return -1; }
        }

        // Nachschau (W3) und einmalige Meldung, aus Update. Laeuft erst, wenn der lokale Spieler steht.
        // 2.4.2: H2 (gilt nur fuer den Charakter, fuer den umgestellt wurde), H3 (wartet auf einen Abgleich von PoV, bevor sie
        // "zugeordnet" sagt), W2 (3) (leert einen Merker, den PoV nicht einloesen kann: kein Platz auf Vorrat).
        static void MsCompatTick()
        {
            if (msLookAt < 0f || Time.realtimeSinceStartup < msLookAt) return;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead() || me.IsTeleporting()) { msLookAt = Time.realtimeSinceStartup + 2f; return; }
            if (me.GetPlayerID() != msPlacesFor)
            {
                // H2: inzwischen ist ein anderer Charakter geladen: dessen Spieler bekommt weder Zeilen noch Meldung des vorigen
                msLookAt = -1f; msPlaces.Clear(); msRemoved = 0;
                log.LogDebug("MS-Umstellung Nachschau verworfen: anderer Charakter geladen");
                return;
            }
            int syncedNow = MsSyncedNow();
            bool synced = msSyncedAt < 0 || syncedNow < 0 || syncedNow != msSyncedAt;
            if (!synced && msLookTries < 3) { msLookTries++; msLookAt = Time.realtimeSinceStartup + MsLookDelay; return; } // H3: PoV hat noch nicht abgeglichen
            msLookAt = -1f;
            try
            {
                int placed = 0, tray = 0, noGem = 0, waiting = 0, held = 0, open = 0;
                foreach (MsPlace pl in msPlaces)
                {
                    if (pl.State != MsPlace.Handed) { held++; continue; }
                    string key = MsMigrate.CellKey + pl.NewGem, v;
                    bool has = pl.Item.Data.TryGetValue(key, out v);
                    bool noGemNow = MsRoleOfGem(pl.NewGem) < 0, waitingNow = !pl.Item.TopRow;
                    string what;
                    if (noGemNow || waitingNow)
                    {
                        // W2 (3): der Kern gibt in beiden Faellen seit 2.4.2 schon nichts weiter; das hier ist das Netz darunter
                        if (noGemNow) { noGem++; what = "PoV verleiht dieser Waffe keinen Hauptangriff-Gem (Sockel bleibt leer)"; }
                        else { waiting++; what = "Waffe nicht in der obersten Inventarreihe"; }
                        if (has && v == pl.Cell) { pl.Item.Data[key] = ""; what += "; Merker geleert (kein Platz auf Vorrat)"; }
                    }
                    else if (has && v == pl.Cell && !synced) { open++; what = "Merker steht auf dem alten Sockel, PoV hat seit dem Laden aber noch nicht abgeglichen (offen)"; }
                    else if (has && v == pl.Cell) { placed++; what = "PoVs Gem ist dem alten Sockel zugeordnet (Merker steht nach PoVs Abgleich auf der Zelle)"; }
                    else { tray++; what = "PoVs Gem liegt in der Ablage (Zelle beim Abgleich nicht offen oder belegt)"; }
                    log.LogInfo("MS-Umstellung Nachschau " + pl.Cell + " (" + pl.Prefab + "): " + what);
                }
                log.LogInfo("MS-Umstellung Nachschau: " + placed + " dem alten Sockel zugeordnet, " + tray + " in der Ablage, " + noGem +
                            " ohne Hauptangriff-Gem von PoV, " + waiting + " wartend, " + open + " offen (kein Abgleich von PoV), " + held +
                            " nicht weitergegeben (Trigger oder anderer Gem in der Reihe, kein Haupt-Sockel); entfernte alte Gems " + msRemoved);
                string msg = "Magic Supremacy weapons now grant Path of Valheiman's own weapon gems. The old staff spells are gone.";
                if (placed > 0) msg += " " + placed + " took over the old socket.";
                int empty = tray + held + noGem + waiting;
                if (empty > 0) msg += " " + empty + " old socket" + (empty == 1 ? " is" : "s are") +
                                      " empty: put the new gem from your granted gems into a row (not beside a trigger).";
                me.Message(MessageHud.MessageType.Center, msg);
                log.LogInfo("MS-Umstellung Meldung im Spiel: " + msg);
                msPlaces.Clear();
                msRemoved = 0;
            }
            catch (Exception e) { MsFailed("Nachschau", e); }
        }
    }
}

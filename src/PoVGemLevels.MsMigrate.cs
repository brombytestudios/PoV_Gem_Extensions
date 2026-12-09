// PoV Gem Extensions 2.4.0 (PoV 7.4.0, Version 3.0.0): Umstellung der Magic_Supremacy-Stab-Gems.
// Entscheidung des Nutzers 07.12.2026 "PoV uebernimmt": die Stab-Zauber von GE 2.1.0 bis 2.3.6 entfallen, PoV 7.4.0 gibt den
// 16 Waffen selbst Gems (addon-weapon-<24 Hex>-attack / -alternate). Diese Datei raeumt die bisher verliehenen
// "senf-granted-..."-Gems aus den Daten des Charakters, bevor PoV und Gem Rows das Board lesen.
//
// REIN: arbeitet nur auf Woerterbuechern (Player.m_customData, ItemDrop.ItemData.m_customData). Keine PoV-, Unity-, Valheim-
// oder BepInEx-Typen: dieselbe Datei wird in das Offline-Werkzeug (Tools\PoVGemLevels\fchcheck) und in die Tests uebersetzt.
// Der Aufruf im Spiel steht in PoVGemLevels.MsCompat.cs.
//
// Grundsaetze (Docs\SkillGems-2.4.0-Bau.md, Abschnitt "Umstellung"):
// - Ohne Merker: jeder Schritt sucht, was er entfernt; der zweite Lauf findet nichts und aendert kein Zeichen.
// - Erst planen, dann schreiben: Run liest alles, legt die neuen Werte in einen Plan und schreibt erst, wenn der ganze Plan
//   steht. Wirft die Planung, ist kein Zeichen geaendert (W1 des Gegenlesens; der Aufrufer faengt und meldet).
// - Nur Schema "v1" (W2): ein Board mit anderem Schema wird nicht angefasst, auch die Hotbar und die Items dann nicht.
// - Es entsteht kein Item, nichts geht in Tasche, Gem-Inventar oder auf den Boden. Entfernt werden nur Eintraege, deren
//   Gem-ID mit "senf-granted-" beginnt (verliehene Gems sind keine Items und tragen weder XP noch Level des Spielers).
// - Der Praefix "senf-granted-" ist fuer immer vergeben: nie wieder fuer einen neuen Gem benutzen (H3).
//
// 2.4.2 (Gegenlesen C2, Docs\SkillGems-2.4.0-Gegenlesen.md):
// - W1: die Kennung einer Waffe wird gelesen wie in PoVs ItemGrants.UidOf: pt.uid, sonst die Guid der Loot-Huelle pt.gear
//   (Staebe mit Affixen tragen nie pt.uid). Der Aufrufer reicht PoVs eigene Lesart in MsItem.Uid durch; fehlt sie (Offline-
//   Werkzeug), liest der Kern den Anfang der Huelle selbst (GearGuid). Geschrieben wird dabei nichts.
// - W2: ein Platz, der NICHT weitergegeben wird, wird gesperrt: steht am Item noch ein alter Merker pt.gcell:<PoVs Gem> (aus
//   einem frueheren Update), wird er geleert, sonst legte PoV den Gem dort hin - auch neben einen Trigger. Kein Platz, wenn
//   PoV den Ersatz-Gem nicht kennt oder die Waffe nicht in der obersten Reihe liegt (kein Platz auf Vorrat).
// - H4: "Reihe mit Trigger" zaehlt nur noch Trigger; ein anderer Gem, der kein Support ist, zaehlt eigens.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Senfdeckel.PoVGemLevels
{
    public sealed class MsItem
    {
        public string Prefab;
        public Dictionary<string, string> Data; // ItemDrop.ItemData.m_customData (darf null sein)
        public bool TopRow;                     // m_gridPos.y == 0: nur dort verleiht PoV (ItemGrants.Sources)
        public string Uid;                      // 2.4.2: Kennung nach PoV (pt.uid, sonst Guid der Huelle), vom Aufrufer gelesen; darf null sein
    }

    /// <summary>Platz eines alten Stab-Gems in einer Reihe und was mit ihm geschieht.</summary>
    public sealed class MsPlace
    {
        public const int Handed = 1, TriggerRow = 2, NotMainSocket = 3, NewGemOnBoard = 4, OtherInRow = 5, NoNewGem = 6, NotTopRow = 7;
        public string Prefab, OldGem, NewGem, Cell, Why;
        public int State;
        public MsItem Item;
    }

    /// <summary>Rolle eines Gems nach PoVs Katalog: 0 Trigger, 1 Effekt, 2 Support, 3 Aura, 4 Technik; -1 = unbekannt.</summary>
    public delegate int MsRoleOf(string gemId);

    /// <summary>Kennt PoV diesen Gem (steht er im Katalog)? Fuer PoVs Ersatz-Gem einer Waffe.</summary>
    public delegate bool MsKnownGem(string gemId);

    public sealed class MsMigrateResult
    {
        public int Cells, HomeCells, Inputs, Ons, Binds, BackupCells, StashRaws, PendingRaws, XpKeys, ItemKeys;
        public int TriggerRows, OtherPlaces;      // Plaetze, die NICHT weitergegeben wurden (B1 bzw. nicht der Haupt-Sockel und Uebriges)
        public int BlockedRows;                   // 2.4.2 (H4): Reihe mit einem anderen Gem, der kein Support ist (Effekt, unbekannte Id)
        public int KeysCleared;                   // 2.4.2 (W2): geleerte alte Merker pt.gcell:<PoVs Gem> an Items
        public int Orphans;                       // 2.4.2 (W1): Reihen-Zellen mit altem Stab-Gem, zu denen keine Waffe im Inventar gehoert
        public string SchemaSkipped;              // != null: Board hat ein unbekanntes Schema, nichts angefasst (W2)
        public bool Backup;                       // dieser Lauf hat die Sicherungs-Schluessel geschrieben
        public readonly List<MsPlace> Places = new List<MsPlace>();
        public readonly List<string> Notes = new List<string>(); // 2.4.2: je geleertem Merker und je Zelle ohne Waffe eine Zeile fuers Log

        public bool Changed { get { return Cells + HomeCells + Inputs + Ons + Binds + BackupCells + StashRaws + PendingRaws + XpKeys + ItemKeys + KeysCleared > 0; } }

        public string LogLine(string character)
        {
            return "MS-Umstellung " + character + ": Board " + Cells + " Zellen + " + HomeCells + " Ablage, Input " + Inputs + ", On " + Ons +
                   ", Hotbar " + Binds + ", Reihen-Sicherung " + BackupCells + ", Gem-Inventar " + StashRaws + ", wartend " + PendingRaws +
                   ", XP-Eintraege " + XpKeys + ", Item-Plaetze uebernommen " + ItemKeys + ", nicht uebernommen: Reihe mit Trigger " + TriggerRows +
                   ", Reihe mit anderem Gem " + BlockedRows + ", sonst " + OtherPlaces + ", ohne Waffe im Inventar " + Orphans +
                   ", alte Platz-Merker geleert " + KeysCleared + (SchemaSkipped != null ? ", BOARD NICHT ANGEFASST (Schema " + SchemaSkipped + ")" : "");
        }
    }

    public static class MsMigrate
    {
        public const string OldPrefix = "senf-granted-";
        public const string BoardKey = "pt.gb", HotbarKey = "pt.hb", RowsBackupKey = "senfdeckel.gemrows.board",
                            StashKey = "senfdeckel.gemrows.stash", PendingKey = "senfdeckel.gemrows.pending",
                            XpKey = "senfdeckel.gemlevels", GrantKey = "senfdeckel.gemgrant", CellKey = "pt.gcell:", UidKey = "pt.uid",
                            GearKey = "pt.gear";
        // PoVs Loot-Huelle (GearEnvelope.Decode, 7.4.0): Rohtext hoechstens 32768 Zeichen, Base64; int32 Format (= 2), dann die Guid
        // als BinaryReader-Text (hoechstens 128 Zeichen), dann Herkunft, Item-Level, Affixe.
        public const int GearFormat = 2, GearMaxRaw = 32768, GearMaxText = 128;
        /// <summary>Sicherung der unveraenderten Rohtexte (einmalig, nur Beleg und Notanker; kein Schritt liest sie).</summary>
        public const string SafeKey = "senfdeckel.gemlevels.ms740";
        public const string Schema = "v1";
        public const int RoleTrigger = 0, RoleSupport = 2;

        // Prefab -> bisher verliehener Gem (zehn eigene, sechs Anschluesse an PoV-Zauber); Stand GE 2.3.6, MsStaves.cs:38-95
        public static readonly string[][] Old =
        {
            new[] { "StaffMushroomcallerMushroom_DO", "senf-granted-spore-cap" }, new[] { "StaffTotemcallerTotem_DO", "senf-granted-rite-totem" },
            new[] { "StaffTotemcallerBoomerang_DO", "senf-granted-spirit-boomerang" }, new[] { "StaffDeathcallerBlaster_DO", "senf-granted-grave-rot" },
            new[] { "StaffFirecallerBlaster_DO", "senf-granted-ember-torrent" }, new[] { "StaffFirecallerRing_DO", "senf-granted-ember-halo" },
            new[] { "StaffLightcallerHeal_DO", "senf-granted-mending-glow" }, new[] { "StaffLightcallerSphere_DO", "senf-granted-judging-light" },
            new[] { "StaffWindcallerBuff_DO", "senf-granted-petal-shelter" }, new[] { "StaffBloodcallerShotgun_DO", "senf-granted-crimson-spiral" },
            new[] { "StaffFrostcallerShotgun_DO", "spell-rime-volley" }, new[] { "BowFrostcallerIce_DO", "spell-rime-volley" },
            new[] { "StaffStonecallerBurst_DO", "spell-fracture" }, new[] { "StaffStormcallerShocker_DO", "spell-thunder-scatter" },
            new[] { "StaffStormcallerSphere_DO", "spell-thunderfall" }, new[] { "StaffBloodcallerHeal_DO", "spell-blood-ward" },
        };

        public static string OldOf(string prefab)
        {
            if (prefab == null) return null;
            foreach (string[] o in Old) if (o[0] == prefab) return o[1];
            return null;
        }

        // wie PoV 7.4.0 ImportedWeaponSkills.Id(prefab, primary): "addon-weapon-" + 12 Byte SHA256(UTF8) klein + "-attack"/"-alternate"
        public static string NewId(string prefab, bool primary)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(prefab));
                return "addon-weapon-" + BitConverter.ToString(h, 0, 12).Replace("-", "").ToLowerInvariant() + (primary ? "-attack" : "-alternate");
            }
        }

        // Rohtext eines Gems: <Gem>~<Iid>~<Level>~<Rev>
        public static string DefOfRaw(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            int t = raw.IndexOf('~');
            return t < 0 ? raw : raw.Substring(0, t);
        }

        public static string IidOfRaw(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] p = raw.Split('~');
            return p.Length > 1 ? p[1] : "";
        }

        static bool IsOld(string raw) { return DefOfRaw(raw).StartsWith(OldPrefix, StringComparison.Ordinal); }

        static string Get(Dictionary<string, string> d, string k) { string v; return d != null && d.TryGetValue(k, out v) ? v : null; }

        /// <summary>Guid aus PoVs Loot-Huelle (Wert von pt.gear) oder null. Liest nur den Anfang: Format und Guid. PoV selbst
        /// verwirft die Huelle, wenn ein spaeterer Teil nicht lesbar ist, und vergibt dann pt.uid; dieser Fall kommt hier
        /// nicht vor, weil pt.uid in UidOf vorgeht.</summary>
        public static string GearGuid(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw.Length > GearMaxRaw) return null;
            try
            {
                byte[] b = Convert.FromBase64String(raw);
                using (var ms = new MemoryStream(b))
                using (var r = new BinaryReader(ms, Encoding.UTF8))
                {
                    if (r.ReadInt32() != GearFormat) return null;
                    string g = r.ReadString();
                    return g.Length == 0 || g.Length > GearMaxText ? null : g;
                }
            }
            catch (Exception) { return null; }
        }

        /// <summary>Kennung einer Waffe wie PoVs ItemGrants.UidOf(ItemData), aber ohne zu schreiben: pt.uid; sonst die Guid der
        /// Huelle (vom Aufrufer ueber PoV gelesen, ersatzweise hier selbst); sonst null (PoV hat diesem Item noch nie einen Gem
        /// verliehen und vergaebe erst beim ersten Verleihen eine pt.uid).</summary>
        public static string UidOf(MsItem it)
        {
            if (it == null) return null;
            string uid = Get(it.Data, UidKey);
            if (!string.IsNullOrEmpty(uid)) return uid;
            if (!string.IsNullOrEmpty(it.Uid)) return it.Uid;
            return GearGuid(Get(it.Data, GearKey));
        }

        static string PrefabsOfOld(string oldGem)
        {
            var names = new List<string>();
            foreach (string[] o in Old) if (o[1] == oldGem) names.Add(o[0]);
            return names.Count == 0 ? "?" : string.Join("/", names.ToArray());
        }

        /// <summary>Reihen-Zelle von Gem Rows "r&lt;Reihe&gt;s&lt;Sockel&gt;" (RowCells.Id); false bei Aura-Plaetzen (ra, rb), Ablage und allem anderen.</summary>
        public static bool RowCell(string cell, out int row, out int slot)
        {
            row = slot = -1;
            if (string.IsNullOrEmpty(cell) || cell.Length < 4 || cell[0] != 'r') return false;
            int s = cell.IndexOf('s');
            if (s < 2 || s >= cell.Length - 1) return false;
            for (int i = 1; i < cell.Length; i++) if (i != s && (cell[i] < '0' || cell[i] > '9')) return false;
            return int.TryParse(cell.Substring(1, s - 1), out row) && int.TryParse(cell.Substring(s + 1), out slot);
        }

        /// <summary>Zellen eines Boards (Zelle -> Rohtext) oder null, wenn der Text kein Board im Schema v1 ist.</summary>
        public static Dictionary<string, string> CellsOf(string board)
        {
            if (string.IsNullOrEmpty(board)) return null;
            string[] p = board.Split('|');
            if (p.Length < 6 || p[0] != Schema) return null;
            var cells = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string e in p[3].Split(';'))
            {
                int eq = e.IndexOf('=');
                if (eq > 0) cells[e.Substring(0, eq)] = e.Substring(eq + 1);
            }
            return cells;
        }

        sealed class ItemWrite { public Dictionary<string, string> Data; public string Key, Value; }

        /// <summary>Die Umstellung. roleOf darf null sein: dann gilt jeder Gem in den Sockeln als Hindernis (nichts wird weitergegeben).
        /// known darf null sein: dann gilt PoVs Ersatz-Gem als bekannt (Offline-Werkzeug, Tests); im Spiel fragt der Aufrufer PoVs
        /// Katalog (W2: kein Platz fuer einen Gem, den PoV dieser Waffe gar nicht verleiht).</summary>
        public static MsMigrateResult Run(Dictionary<string, string> player, IList<MsItem> items, MsRoleOf roleOf, MsKnownGem known = null)
        {
            var res = new MsMigrateResult();
            if (player == null) return res;

            // ---- 1. Planen (liest nur; wirft hier etwas, ist nichts geaendert)
            var set = new Dictionary<string, string>(StringComparer.Ordinal); // Schluessel -> neuer Wert, null = entfernen
            var itemSet = new List<ItemWrite>();
            Plan(player, items, roleOf, known, res, set, itemSet);
            if (set.Count == 0 && itemSet.Count == 0) return res;

            // ---- 2. Sicherung der unveraenderten Rohtexte: einmalig, beim ersten Lauf, der Board oder Hotbar aendert. Wird nie
            //         erneuert (die erste Fassung ist der Stand vor Version 3.0.0) und von keinem Schritt gelesen.
            if ((set.ContainsKey(BoardKey) || set.ContainsKey(HotbarKey)) && !player.ContainsKey(SafeKey))
            {
                string gb0 = Get(player, BoardKey), hb0 = Get(player, HotbarKey);
                player[SafeKey] = Schema + "|" + DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") + "|" + res.LogLine("-");
                if (gb0 != null) player[SafeKey + ".gb"] = gb0;
                if (hb0 != null) player[SafeKey + ".hb"] = hb0;
                res.Backup = true;
            }

            // ---- 3. Schreiben (nur Zuweisungen an Woerterbuecher)
            foreach (KeyValuePair<string, string> kv in set)
            {
                if (kv.Value == null) player.Remove(kv.Key); else player[kv.Key] = kv.Value;
            }
            foreach (ItemWrite w in itemSet) w.Data[w.Key] = w.Value;
            return res;
        }

        static void Plan(Dictionary<string, string> player, IList<MsItem> items, MsRoleOf roleOf, MsKnownGem known, MsMigrateResult res,
                         Dictionary<string, string> set, List<ItemWrite> itemSet)
        {
            // W2: ein Board, das PoV nicht als Schema 1 liest, kennen wir nicht. Dann bleibt alles, wie es ist.
            string gb = Get(player, BoardKey);
            Dictionary<string, string> cells = null;
            if (!string.IsNullOrEmpty(gb))
            {
                cells = CellsOf(gb);
                if (cells == null)
                {
                    int bar = gb.IndexOf('|');
                    string head = bar < 0 ? gb : gb.Substring(0, bar);
                    res.SchemaSkipped = head.Length > 12 ? head.Substring(0, 12) : head;
                    return;
                }
            }

            // 1) Board und Reihen-Sicherung von Gem Rows: Zellen mit altem Gem samt Input (beide Richtungen) und On.
            //    Schema, Revision, Unlocked und Receipts bleiben Zeichen fuer Zeichen gleich (PoVs Save vergleicht die Revision).
            if (cells != null)
            {
                int c, h, i, o;
                string next = CleanBoard(gb, out c, out h, out i, out o);
                if (next != gb) { set[BoardKey] = next; res.Cells += c; res.HomeCells += h; res.Inputs += i; res.Ons += o; }
            }
            string bak = Get(player, RowsBackupKey);
            if (!string.IsNullOrEmpty(bak))
            {
                int c, h, i, o;
                string next = CleanBoard(bak, out c, out h, out i, out o);
                if (next != bak) { set[RowsBackupKey] = next; res.BackupCells += c + h; }
            }

            // 2) Hotbar-Sockel (Spalte=<Gem>~<Kennung>;...): Bindungen an ein altes Gem; dazu Bindungen an einen PoV-Zauber,
            //    den eine Magic_Supremacy-Waffe im Inventar verliehen hat (Kennung i:<UID der Waffe>:<Gem>).
            var joinIids = new HashSet<string>(StringComparer.Ordinal);
            if (items != null)
                foreach (MsItem it in items)
                {
                    string old = it != null ? OldOf(it.Prefab) : null, uid = old != null ? UidOf(it) : null; // 2.4.2 (W1): wie PoV
                    if (old != null && !string.IsNullOrEmpty(uid)) joinIids.Add("i:" + uid + ":" + old);
                }
            string hb = Get(player, HotbarKey);
            if (!string.IsNullOrEmpty(hb))
            {
                var keep = new List<string>();
                int n = 0;
                foreach (string e in hb.Split(';'))
                {
                    int eq = e.IndexOf('='), t = e.IndexOf('~');
                    if (eq > 0 && t > eq + 1)
                    {
                        string def = e.Substring(eq + 1, t - eq - 1), iid = e.Substring(t + 1);
                        if (def.StartsWith(OldPrefix, StringComparison.Ordinal) || joinIids.Contains(iid)) { n++; continue; }
                    }
                    keep.Add(e);
                }
                if (n > 0)
                {
                    string next = string.Join(";", keep.ToArray());
                    set[HotbarKey] = next.Length == 0 ? null : next;
                    res.Binds += n;
                }
            }

            // 3) Gem Rows: Gem-Inventar (der Platz bleibt und wird leer, Platznummern bleiben) und wartende Gems.
            //    Erwartet 0: verliehene Gems laesst Gem Rows dort nie hin (GemStash.cs:161, 188). Raeumt nur Reste von Fehlwegen.
            string stash = Get(player, StashKey);
            if (!string.IsNullOrEmpty(stash))
            {
                string[] p = stash.Split('|');
                int n = 0;
                for (int k = 0; k < p.Length; k++) if (IsOld(p[k])) { p[k] = ""; n++; }
                if (n > 0) { set[StashKey] = string.Join("|", p); res.StashRaws += n; }
            }
            string pend = Get(player, PendingKey);
            if (!string.IsNullOrEmpty(pend))
            {
                var keep = new List<string>();
                int n = 0;
                foreach (string e in pend.Split('|')) { if (IsOld(e)) n++; else keep.Add(e); }
                if (n > 0) { set[PendingKey] = string.Join("|", keep.ToArray()); res.PendingRaws += n; }
            }

            // 4) Eigene XP- und Stand-Eintraege (Iid=Wert;...): erwartet 0, verliehene Gems sammeln keine GE-XP (Hoechstrang 15).
            foreach (string key in new[] { XpKey, GrantKey })
            {
                string raw = Get(player, key);
                if (string.IsNullOrEmpty(raw) || raw.IndexOf(":" + OldPrefix, StringComparison.Ordinal) < 0) continue;
                var keep = new List<string>();
                int n = 0;
                foreach (string e in raw.Split(';'))
                {
                    int eq = e.IndexOf('=');
                    if (eq > 0 && e.Substring(0, eq).IndexOf(":" + OldPrefix, StringComparison.Ordinal) >= 0) { n++; continue; }
                    keep.Add(e);
                }
                if (n > 0) { set[key] = string.Join(";", keep.ToArray()); res.XpKeys += n; }
            }

            // 5) Platz weitergeben (Entscheidung des Nutzers 08.12.2026: "Gleicher Sockel, ausser mit Trigger").
            //    PoVs ItemGrants.Sync legt einen NEU verliehenen Gem an den Platz aus pt.gcell:<Gem> am Item, wenn die Zelle offen
            //    und frei ist - ohne Regelpruefung und egal, wann der Merker entstand. Deshalb gibt die Umstellung den Platz nur
            //    weiter, wenn
            //      a) der alte Gem dieser Waffe JETZT auf dem Board liegt (Kennung i:<Kennung der Waffe>:<alter Gem>), und zwar
            //      b) im Haupt-Sockel einer Reihe (r<n>s0), und
            //      c) in den uebrigen Sockeln derselben Reihe nur Supports liegen (B1: PoVs Ersatz-Gem ist eine Technik, Gem Rows
            //         erlaubt einen Trigger nur neben einem Effekt, RowRules.cs:90-94), und
            //      e) PoV den Ersatz-Gem kennt (2.4.2; PoV meldet die Waffen-Gems im Prefix von Player.Load an, also vorher), und
            //      f) die Waffe in der obersten Inventarreihe liegt (2.4.2; nur von dort verleiht PoV), und
            //      d) PoVs Ersatz-Gem noch nicht auf dem Board liegt.
            //    2.4.2 (W2): Wird der Platz NICHT weitergegeben (b, c, e, f oder der alte Gem lag in der Ablage), dann wird ein
            //    Merker pt.gcell:<PoVs Gem>, der aus einem frueheren Update noch am Item steht, geleert. Sonst legte PoV den Gem
            //    an den alten Platz, auch wenn dort inzwischen ein Trigger in der Reihe liegt (Rueckweg, Umbau, erneutes Update).
            //    Leer ist auch PoVs eigener Wert fuer "liegt in der Ablage"; der zweite Lauf findet leer und aendert nichts.
            //    Liegt PoVs Gem schon auf dem Board (d), fuehrt PoV den Merker selbst: nichts anfassen.
            //    Eine Waffe, deren alter Gem gerade nicht auf dem Board liegt (nicht in der obersten Inventarreihe, Kiste, Tasche),
            //    bekommt bewusst keinen Platz: ein gemerkter Platz, der erst spaeter greift, koennte dann in einer inzwischen
            //    umgebauten Reihe (mit Trigger) landen. Ihr Merker fuer PoVs Gem bleibt, wie er ist (PoVs eigene Buchfuehrung).
            //    Nur an den Hauptangriff-Gem (-attack): der alte Gem ersetzte den Hauptangriff. Der Zweitangriff-Gem (-alternate)
            //    geht immer in die Ablage. Der alte Schluessel pt.gcell:<alter Gem> bleibt stehen (toter Eintrag; beim Rueckweg
            //    auf Version 2.1.0 bringt er den alten Gem wieder an seinen Platz).
            if (cells == null) return;
            var byIid = new Dictionary<string, string>(StringComparer.Ordinal); // Kennung -> Zelle
            foreach (KeyValuePair<string, string> kv in cells)
            {
                string iid = IidOfRaw(kv.Value);
                if (iid.Length > 0 && !byIid.ContainsKey(iid)) byIid[iid] = kv.Key;
            }
            var matched = new HashSet<string>(StringComparer.Ordinal);  // Zellen, zu denen eine Waffe im Inventar gehoert
            var noUid = new Dictionary<string, int>(StringComparer.Ordinal); // alter Gem -> Waffen ohne lesbare Kennung
            if (items != null)
                foreach (MsItem it in items)
                {
                    string old = it != null ? OldOf(it.Prefab) : null;
                    if (old == null || it.Data == null) continue;
                    string uid = UidOf(it);                                                      // 2.4.2 (W1): pt.uid, sonst Huelle
                    if (string.IsNullOrEmpty(uid))
                    {
                        int n0; noUid.TryGetValue(old, out n0); noUid[old] = n0 + 1;
                        continue;
                    }
                    string cell;
                    if (!byIid.TryGetValue("i:" + uid + ":" + old, out cell)) continue;         // a) liegt nicht auf dem Board
                    matched.Add(cell);
                    string newGem = NewId(it.Prefab, true), key = CellKey + newGem, have = Get(it.Data, key);
                    bool newOnBoard = byIid.ContainsKey("i:" + uid + ":" + newGem);
                    if (cell.StartsWith("home:", StringComparison.Ordinal))                     // Ablage: nichts weiterzugeben
                    {
                        if (!newOnBoard && !string.IsNullOrEmpty(have))
                        {
                            itemSet.Add(new ItemWrite { Data = it.Data, Key = key, Value = "" });
                            res.KeysCleared++;
                            res.Notes.Add("Merker " + key + " (" + it.Prefab + ") stand auf " + have + ": geleert (der alte Gem lag in der Ablage), PoVs Gem kommt in die Ablage");
                        }
                        continue;
                    }
                    var pl = new MsPlace { Prefab = it.Prefab, OldGem = old, NewGem = newGem, Cell = cell, Item = it };
                    res.Places.Add(pl);
                    int row, slot;
                    string block = null;
                    bool trigger = false;
                    if (!RowCell(cell, out row, out slot) || slot != 0)                          // b)
                    {
                        pl.State = MsPlace.NotMainSocket; pl.Why = "kein Haupt-Sockel einer Reihe";
                        res.OtherPlaces++;
                    }
                    else
                    {
                        foreach (KeyValuePair<string, string> kv in cells)                       // c)
                        {
                            int r2, s2;
                            if (!RowCell(kv.Key, out r2, out s2) || r2 != row || s2 == 0) continue;
                            string def = DefOfRaw(kv.Value);
                            int role = roleOf != null ? roleOf(def) : -1;
                            if (role == RoleSupport) continue;
                            trigger = role == RoleTrigger;
                            block = (trigger ? "Trigger " : "kein Support: ") + def + " in " + kv.Key;
                            if (trigger) break;                                                  // ein Trigger nennt den Grund zuerst
                        }
                        if (block != null)
                        {
                            pl.State = trigger ? MsPlace.TriggerRow : MsPlace.OtherInRow; pl.Why = block;
                            if (trigger) res.TriggerRows++; else res.BlockedRows++;              // H4: getrennt gezaehlt
                        }
                        else if (known != null && !known(newGem))                                // e)
                        {
                            pl.State = MsPlace.NoNewGem; pl.Why = "PoV kennt fuer diese Waffe keinen Hauptangriff-Gem";
                            res.OtherPlaces++;
                        }
                        else if (!it.TopRow)                                                     // f)
                        {
                            pl.State = MsPlace.NotTopRow; pl.Why = "Waffe nicht in der obersten Inventarreihe";
                            res.OtherPlaces++;
                        }
                        else if (newOnBoard)                                                     // d)
                        {
                            pl.State = MsPlace.NewGemOnBoard; pl.Why = "PoVs Gem liegt schon auf dem Board";
                            res.OtherPlaces++;
                        }
                        else pl.State = MsPlace.Handed;
                    }
                    if (pl.State == MsPlace.Handed)
                    {
                        if (have == cell) continue;                                              // steht schon so da (zweiter Aufruf)
                        itemSet.Add(new ItemWrite { Data = it.Data, Key = key, Value = cell });
                        res.ItemKeys++;
                    }
                    else if (!newOnBoard && !string.IsNullOrEmpty(have))                         // W2: Platz sperren
                    {
                        itemSet.Add(new ItemWrite { Data = it.Data, Key = key, Value = "" });
                        res.KeysCleared++;
                        res.Notes.Add("Merker " + key + " (" + it.Prefab + ") stand auf " + have + ": geleert (" + pl.Why + "), PoVs Gem kommt in die Ablage");
                    }
                }

            // 2.4.2 (W1): Reihen-Zellen mit einem alten Stab-Gem, zu denen keine Waffe im Inventar gehoert (Waffe in Kiste oder
            // Tasche, weitergegeben, oder ihre Kennung ist nicht lesbar). Die Zelle wird in Schritt 1 geraeumt; hier steht, warum
            // ihr Platz an niemanden geht - bisher fiel das still aus.
            foreach (KeyValuePair<string, string> kv in cells)
            {
                if (!IsOld(kv.Value) || kv.Key.StartsWith("home:", StringComparison.Ordinal) || matched.Contains(kv.Key)) continue;
                string def = DefOfRaw(kv.Value);
                int n1; noUid.TryGetValue(def, out n1);
                res.Orphans++;
                res.Notes.Add("Platz " + kv.Key + " (" + def + ", " + PrefabsOfOld(def) + "): NICHT weitergegeben (keine Waffe mit dieser Kennung im Inventar" +
                              (n1 > 0 ? "; " + n1 + " Waffe(n) dieses Typs ohne lesbare Kennung" : "") + "), PoVs Gem kommt in die Ablage");
            }
        }

        // v1|Revision|Unlocked,..|Zelle=Roh;..|Input a=b;..|On,..[|Receipts,..]
        public static string CleanBoard(string raw, out int cells, out int homes, out int inputs, out int ons)
        {
            cells = homes = inputs = ons = 0;
            string[] p = raw.Split('|');
            if (p.Length < 6 || p[0] != Schema) return raw; // W2: nur Schema v1, sonst nichts anfassen
            var gone = new HashSet<string>(StringComparer.Ordinal);
            var keep = new List<string>();
            foreach (string e in p[3].Split(';'))
            {
                int eq = e.IndexOf('=');
                if (eq > 0 && IsOld(e.Substring(eq + 1)))
                {
                    string id = e.Substring(0, eq);
                    gone.Add(id);
                    if (id.StartsWith("home:", StringComparison.Ordinal)) homes++; else cells++;
                    continue;
                }
                keep.Add(e);
            }
            if (gone.Count == 0) return raw;
            p[3] = string.Join(";", keep.ToArray());
            keep.Clear();
            foreach (string e in p[4].Split(';'))
            {
                int eq = e.IndexOf('=');
                if (eq > 0 && (gone.Contains(e.Substring(0, eq)) || gone.Contains(e.Substring(eq + 1)))) { inputs++; continue; }
                keep.Add(e);
            }
            p[4] = string.Join(";", keep.ToArray());
            keep.Clear();
            foreach (string e in p[5].Split(',')) { if (gone.Contains(e)) { ons++; continue; } keep.Add(e); }
            p[5] = string.Join(",", keep.ToArray());
            return string.Join("|", p);
        }
    }
}

// PoV Gem Extensions 2.0.7: Schleiffenster fuer alle Uncut Gems (Auftrag des Hauptchats 05.12.2026, Wunsch des Nutzers: "Bitte fuer
// alle Uncut Gems das UI Ueberarbeiten und Uebersichtlicher machen, mit Suche und Kategorien. Am besten ohne das man Scrollen muss";
// danach direkt: "I want all uncut gems unified in one Uncut gem with the same functions like this window in the screenshot and all
// Categories" - Screenshot = PoVs Schleiffenster ab 7.0.3: Suitable mit "For <Skill>", Kacheln, Cut, Close).
// - Eigenes Panel unter PoVs GemCutWindow-root (PoVs Canvas und Holz-Look), PoVs "win" wird ausgeblendet. Oben Suche (PoVs Suchfeld und
//   Heuhaufen HayOf/Words/Matches), Mitte Kacheln 7 x 4 je Seite mit PoVs Kachel-Text und PoVs Vorschau-Tooltip, Blaettern statt
//   Scrollen (Knoepfe, Mausrad, Gamepad-Schultertasten).
// - 2.3.1 (Wunsch des Nutzers 06.12.2026): statt der Kategorien links und der Element-Leiste (je eine Auswahl)
//   * Typ-Reiter ueber dem Raster: Suitable, Attack, Spell, Aura, Minion, Curse, Trigger, Support, (Other), All, jeder mit Trefferzahl.
//     Jeder Gem steht in genau einem Typ-Reiter (CutPick.TypeOf aus PoVs Rolle, IsCurse, Tag Minion) und in All.
//   * Filter-Chips links, an- und abwaehlbar und kombinierbar (UND): Element (PoVs Tags), Waffe (PoVs WeaponKind ueber
//     GemGrants.Kinds, fuer Spells von Hand der Stab wie SpellGems.MayCast), Art (Tags Area, Projectile, Melee, Movement).
//     Darueber die Trefferzahl und "Clear filters".
//   * Suche: PoVs Heuhaufen (Name, Rolle, Tags, Text der Stufe) plus Typ, Waffen und "Frost" (CutPick.Extra).
// - PoV-Logik unveraendert: Kandidaten = PoVs Liste "cuts" nach Fill (Reihenfolge, Sperrgrund Entry.Why), Schneiden =
//   GemCut.Cut(blank, def) und bei null GemCutWindow.Close() (PoV 7.0.2 Kachel, 7.0.3 CutChosen), Heben = GemCut.Raise(blank, rr) wie
//   PoVs Heben-Knopf (RaisableFor(uncut, RankOf(blank)), hoechstens 4), Schliessen wie PoVs Update.
// - Suitable: Logik von PoVs GemSuit (7.0.3) nachgebaut, damit es auch unter 7.0.2 geht (Supports je Skill auf dem Brett, Trigger an
//   Skills, Spells fuer die Hotbar-Waffen).
// - SeneaL-Bridge (Client): ihr Fill-Signal GemCutDialog.Filled wird umgeleitet und ihr Opened uebersprungen, solange dieses Fenster
//   aktiv ist (sonst versteckt sie PoVs root und zeigt ihre Scrollliste).
// - Bei jedem Fehler: Rueckfall auf PoVs bzw. die Bridge-Liste (Config "10 - Cut window" lokal, je Spieler).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Senfdeckel.PoVGemLevels
{
    // Reines Modell (ohne Unity-Objekte), offline getestet.
    internal static class CutPick
    {
        internal const int Cols = 7;
        internal const float CellH = 112f, HeadH = 30f, PageH = 4 * 112f;
        internal static readonly long[] ElemTags = { 8192L, 2048L, 4096L, 1024L, 16384L, 524288L };
        internal static readonly string[] ElemWords = { "Physical", "Fire", "Cold", "Lightning", "Poison", "Spirit" };
        // 2.3.1: Wort, das die Suche zusaetzlich findet (PoVs Tag heisst Cold, Valheims Schaden Frost)
        internal static readonly string[] ElemAlso = { null, null, "Frost", null, null, null };

        // 2.3.1: Typ-Reiter. Jeder Gem hat genau einen Typ, abgeleitet aus PoVs Rolle (Gems.Role: Trigger 0, Effect 1, Support 2,
        // Aura 3, Technique 4, Gift 5), PoVs IsCurse und PoVs Tag Minion. Keine eigene Einteilung: dieselben Merkmale, nach denen
        // PoVs Fenster seine Kategorien fuellt (GemCutWindow.In), nur ohne Ueberschneidung. Movement ist darum ein Chip, kein Reiter.
        internal const int TabSuitable = -2, TabAll = -1;
        internal const int TAttack = 0, TSpell = 1, TAura = 2, TMinion = 3, TCurse = 4, TTrigger = 5, TSupport = 6, TOther = 7, Types = 8;
        internal static readonly string[] TypeWords = { "Attack", "Spell", "Aura", "Minion", "Curse", "Trigger", "Support", "Other" };
        internal const long TagArea = 4L, TagProjectile = 8L, TagMinion = 128L, TagMovement = 8589934592L, TagMelee = 34359738368L;
        // Chips "Art": PoVs Tags Area, Projectile, Melee (ab PoV 7.1), Movement
        internal static readonly long[] KindTags = { TagArea, TagProjectile, TagMelee, TagMovement };
        internal static readonly string[] KindWords = { "Area", "Projectile", "Melee", "Movement" };
        // Chips "Waffe": PoVs WeaponKind, nach Namen (verschobene Zahlen stoeren so nicht). Unarmed und BareHands sind ein Chip,
        // ElementalMagic und BloodMagic auch (PoVs SpellGems.Staff nimmt beide als Stab).
        internal static readonly string[] WeaponWords = { "Swords", "Knives", "Clubs", "Polearms", "Spears", "Axes", "Fists", "Bows", "Crossbows",
                                                          "Staves", "Pickaxes", "Bombs", "Scepters", "Traps", "Torches" };
        internal static readonly string[] WeaponAlso = { null, "Knife", null, null, null, null, "Unarmed", null, null, "Staff", null, null, null, null, null };
        internal const int WeaponStaves = 9;
        internal const int WeaponScepters = 12; // 2.3.6: ab PoV 7.3.0 wirkt man Zauber von Hand mit Stab oder Zepter (SpellGems.Caster)

        internal struct Row { public int Section; public int Start; public int Count; public bool Head; }

        internal static int MaskOf(long tags, long[] table)
        {
            int m = 0;
            for (int i = 0; i < table.Length; i++) if ((tags & table[i]) != 0) m |= 1 << i;
            return m;
        }

        internal static int ElemsOf(long tags) { return MaskOf(tags, ElemTags); }
        internal static int KindsOf(long tags) { return MaskOf(tags, KindTags); }

        internal static int TypeOf(int role, bool curse, long tags)
        {
            if (role == 0) return TTrigger;
            if (role == 2) return TSupport;
            if (role != 1 && role != 3 && role != 4 && role != 5) return TOther;
            if (curse) return TCurse;
            if ((tags & TagMinion) != 0) return TMinion;
            if (role == 3) return TAura;
            if (role == 1) return TSpell;
            if (role == 4) return TAttack;
            return TOther; // Gift: der Uncut Gem oeffnet es nie
        }

        // Bit des Waffen-Chips zu PoVs WeaponKind-Namen, -1 = kein Chip (None, unbekannte Art)
        internal static int WeaponBit(string kind)
        {
            switch (kind)
            {
                case "Swords": return 0;
                case "Knives": return 1;
                case "Clubs": return 2;
                case "Polearms": return 3;
                case "Spears": return 4;
                case "Axes": return 5;
                case "Unarmed": case "BareHands": return 6;
                case "Bows": return 7;
                case "Crossbows": return 8;
                case "ElementalMagic": case "BloodMagic": return WeaponStaves;
                case "Pickaxes": return 10;
                case "Bombs": return 11;
                case "Scepters": return 12;
                case "Traps": return 13;
                case "Torch": return 14;
            }
            return -1;
        }

        // tab < 0 = jeder Typ (TabAll; bei TabSuitable prueft der Aufrufer die Liste). Chips: jeder gewaehlte muss passen (UND),
        // darum engt jeder weitere Chip die Liste ein.
        internal static bool Pass(int type, int elems, int weapons, int kinds, int tab, int selE, int selW, int selK)
        {
            if (tab >= 0 && type != tab) return false;
            return (elems & selE) == selE && (weapons & selW) == selW && (kinds & selK) == selK;
        }

        // Zusatz zum Heuhaufen der Suche. PoVs HayOf kennt schon Name, Rolle, Tags (uebersetzt und englisch), den Text der Stufe und
        // den Rohtext; dazu kommen der Typ, die Waffen der Chips, "Frost" fuer Cold und PoVs Waffen-Zeile (requires).
        internal static string Extra(int type, int elems, int weapons, int kinds, string requires)
        {
            var sb = new System.Text.StringBuilder();
            if (type >= 0 && type < TypeWords.Length) sb.Append('\n').Append(TypeWords[type]);
            for (int i = 0; i < ElemWords.Length; i++)
                if ((elems & (1 << i)) != 0) { sb.Append('\n').Append(ElemWords[i]); if (ElemAlso[i] != null) sb.Append(' ').Append(ElemAlso[i]); }
            for (int i = 0; i < WeaponWords.Length; i++)
                if ((weapons & (1 << i)) != 0) { sb.Append('\n').Append(WeaponWords[i]); if (WeaponAlso[i] != null) sb.Append(' ').Append(WeaponAlso[i]); }
            for (int i = 0; i < KindWords.Length; i++)
                if ((kinds & (1 << i)) != 0) sb.Append('\n').Append(KindWords[i]);
            if (!string.IsNullOrEmpty(requires)) sb.Append('\n').Append(requires);
            return sb.ToString();
        }

        // Reihenfolge der Reiter: Suitable (wenn es Passendes gibt), die Typen mit Gems, All
        internal static List<int> TabOrder(bool suitable, int[] typeTotals)
        {
            var l = new List<int>();
            if (suitable) l.Add(TabSuitable);
            for (int t = 0; t < Types; t++) if (typeTotals != null && t < typeTotals.Length && typeTotals[t] > 0) l.Add(t);
            l.Add(TabAll);
            return l;
        }

        // Filter-Spalte: Zeilenhoehe so, dass alle Chip-Zeilen und Gruppenkoepfe in die Spalte passen (hoechstens max)
        internal static float ChipRowH(int rows, int heads, float avail, float headH, float max)
        {
            if (rows <= 0) return max;
            return Math.Min(max, Math.Max(12f, (avail - heads * headH) / rows));
        }

        // Abschnitte (mit oder ohne Kopf) -> Seiten nach Hoehe; ein Abschnitt, der auf die naechste Seite laeuft, wiederholt seinen Kopf.
        internal static List<List<Row>> Paginate(IList<string> heads, IList<List<int>> sections, float pageH)
        {
            var pages = new List<List<Row>>();
            var page = new List<Row>();
            float h = 0f;
            for (int s = 0; s < sections.Count; s++)
            {
                List<int> items = sections[s];
                if (items == null || items.Count == 0) continue;
                bool head = heads != null && s < heads.Count && !string.IsNullOrEmpty(heads[s]);
                for (int i = 0; i < items.Count; i += Cols)
                {
                    bool withHead = head && (i == 0 || h <= 0f);
                    float need = CellH + (withHead ? HeadH : 0f);
                    if (h > 0f && h + need > pageH + 0.01f)
                    {
                        pages.Add(page);
                        page = new List<Row>();
                        h = 0f;
                        withHead = head;
                    }
                    if (withHead) { page.Add(new Row { Section = s, Head = true }); h += HeadH; }
                    page.Add(new Row { Section = s, Start = i, Count = Math.Min(Cols, items.Count - i) });
                    h += CellH;
                }
            }
            if (page.Count > 0 || pages.Count == 0) pages.Add(page);
            return pages;
        }

        // 2.0.8: Sortierung fuer PoVs Fenster-Canvas: knapp ueber dem hoechsten Chat-Canvas (gleich hoch zaehlt als darueber),
        // nie tiefer als PoVs eigener Wert; Unity erlaubt hoechstens 32767.
        internal static int CoverOrder(int own, IList<int> others)
        {
            int top = own;
            if (others != null)
                foreach (int o in others)
                    if (o >= top) top = o >= 32767 ? 32767 : o + 1;
            return top;
        }
    }

    public partial class PoVGemLevelsPlugin
    {
        const float CwW = 1060f, CwH = 720f, CwGridX = 236f, CwGridY = 130f, CwGridW = 808f, CwCell = 104f, CwSideH = 462f;
        // PoVs Kategorie (GemCutWindow.Cat) je Typ-Reiter, fuer PoVs Namen und Uebersetzung; null = eigener Text (Minion: PoVs Tag-Wort)
        static readonly string[] CwTypeCats = { "Attack", "Spell", "Aura", null, "Curse", "Trigger", "Support", null };

        static ConfigEntry<bool> cfgCutWindow;
        static bool cwBound, cwBroken, cwActive, cwBridgeDone;
        static bool cwCasterSceptre, cwSceptreDiag; // 2.3.6: PoV hat SpellGems.Caster (Stab oder Zepter)

        // Ab PoV 7.3.0 fragt SpellGems.MayCast nicht mehr Staff, sondern Caster (Stab oder Zepter). Der Chip "Scepters" gehoert dann
        // zu jedem Zauber von Hand, der nicht mit jeder Waffe geht.
        static bool CwHasCaster(Type tSpells)
        {
            if (tSpells == null) return false;
            foreach (MethodInfo m in tSpells.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == "Caster" && m.ReturnType == typeof(bool)) return true;
            return false;
        }
        static Harmony cwHarmony;
        static Type tCw, tCwCat, tCwTextKind, tCwTreeSearch, tCwTag;
        static FieldInfo fCwRoot, fCwWin, fCwBlank, fCwUncut, fCwCuts, fCwCutDef, fCwCutE, fCwEntryWhy, fCwRaisDef, fCwRaisRank, fCwRaisItem,
                         fCwGiDef, fCwGiIid, fCwGiRank, fCwGiRev, fCwDefRole, fCwDefReplaces, fCwGbCells, fCwCellId, fCwBridgeWant;
        static MethodInfo mCwClose, mCwIsOpen, mCwGui, mCwIn, mCwCatName, mCwHayOf, mCwWords, mCwMatches, mCwMark, mCwLabel, mCwButton,
                          mCwCut, mCwRaise, mCwRaisableFor, mCwRankOf, mCwLevelOfTier, mCwItemOf, mCwArtCut, mCwName, mCwColour, mCwHex,
                          mCwShownTags, mCwTagWords, mCwTip, mCwWood, mCwSunken, mCwSearchField, mCwGameLook, mCwIsSpell, mCwMayCast,
                          mCwWhyNotFeed, mCwSupports, mCwState, mCwAt, mCwIsOpenCell, mCwOnItem,
                          mCwIsCurse, mCwKinds, mCwAnyWeapon, mCwOfKind, mCwRequires, mCwFold; // 2.3.1
        static FieldInfo fCwDefCastWith, fCwDefCurse;
        static Type tCwWeaponKind;
        static Dictionary<int, int> cwSubjectBit; // PoV Subject (Zahl) -> Bit des Waffen-Chips, ueber PoVs Subjects.OfKind
        static object[] cwCats;     // Cat-Werte zu CwTypeCats (null, wenn es die Kategorie nicht gibt)
        static object cwCatAll, cwCatSuitable;
        static Action cwBridgeFilled;

        // Zustand des offenen Fensters
        static object cwPov;
        static GameObject cwPanel;
        static RectTransform cwGrid, cwTabBar, cwFilterBox, cwRaiseBar;
        static TMP_InputField cwSearch;
        static Image cwSearchClear;
        static TMP_Text cwTitle, cwHint, cwPageText;
        static Image cwBlankIcon;
        static GameObject cwCutBtn;
        static string cwUncut;
        // 2.3.1: cwTab = Reiter (CutPick.TabSuitable, TabAll oder ein Typ), cwSelE/W/K = gewaehlte Chips (Element, Waffe, Art) als Bits
        static int cwRank, cwOpenedFrame, cwTab = CutPick.TabAll, cwSelE, cwSelW, cwSelK, cwPage, cwSel = -1;
        static string[] cwWords;
        static readonly List<object> cwDefs = new List<object>();
        static readonly List<string> cwWhy = new List<string>(), cwHay = new List<string>(), cwLabel = new List<string>();
        static readonly List<int> cwType = new List<int>(), cwElems = new List<int>(), cwWeapons = new List<int>(), cwKindBits = new List<int>();
        static readonly List<bool> cwMatch = new List<bool>(); // Treffer der Suche je Gem, einmal je Anzeige gerechnet
        static readonly int[] cwTypeTotal = new int[CutPick.Types];
        static int cwHasE, cwHasW, cwHasK; // Chips, die es im Angebot ueberhaupt gibt
        static readonly HashSet<int> cwSuitable = new HashSet<int>();
        static readonly List<string> cwSuitHeads = new List<string>();
        static readonly List<List<int>> cwSuitSections = new List<List<int>>();
        static readonly List<object> cwRaise = new List<object>();
        static readonly List<KeyValuePair<int, Image>> cwMarks = new List<KeyValuePair<int, Image>>();
        static List<List<CutPick.Row>> cwPages;
        static List<string> cwPageHeads;
        static List<List<int>> cwPageSections;

        static bool CutWinOn { get { return cfgCutWindow == null || cfgCutWindow.Value; } }
        static bool CwTakesOver { get { return cwBound && !cwBroken && CutWinOn; } }

        static void BindCutWindowConfig(ConfigFile cfg)
        {
            cfgCutWindow = cfg.Bind("10 - Cut window", "Compact cut window", true, new ConfigDescription(
                "An: Schleiffenster mit Typ-Reitern, Filter-Chips (Element, Waffe, Art), Suche und Seiten statt Scrollen (auch statt der SeneaL-Liste). " +
                "Aus: PoVs Fenster bzw. die SeneaL-Liste. Nur fuer diesen Spieler."));
        }

        static string CwL(string id, string en)
        {
            try { return mLocId != null ? (string)mLocId.Invoke(null, new object[] { id, en }) : en; }
            catch (Exception) { return en; }
        }

        // ---------------------------------------------------------------- Bindung
        static string InitCutWindow(Harmony harmony, List<string> failed)
        {
            cwHarmony = harmony;
            const BindingFlags nf = BindingFlags.Public | BindingFlags.NonPublic;
            tCw = AccessTools.TypeByName("PassiveTree.Gems.GemCutWindow");
            Type tCut = AccessTools.TypeByName("PassiveTree.Gems.GemCut"), tItems = AccessTools.TypeByName("PassiveTree.Gems.GemItems");
            Type tArt = AccessTools.TypeByName("PassiveTree.Gems.GemArt"), tCatalog = AccessTools.TypeByName("PassiveTree.Gems.GemCatalog");
            Type tTip = AccessTools.TypeByName("PassiveTree.UI.ItemTooltip"), tLook = AccessTools.TypeByName("PassiveTree.Gems.GemBoardLook");
            Type tSet = AccessTools.TypeByName("PassiveTree.UI.SettingsWindow"), tCraft = AccessTools.TypeByName("PassiveTree.UI.CraftCategories");
            Type tBoard = AccessTools.TypeByName("PassiveTree.Gems.GemBoard"), tPlayer = AccessTools.TypeByName("PassiveTree.Gems.GemPlayer");
            Type tState = AccessTools.TypeByName("PassiveTree.Gems.BoardState"), tCell = AccessTools.TypeByName("PassiveTree.Gems.Cell");
            Type tSpells = AccessTools.TypeByName("PassiveTree.Gems.SpellGems"), tGrants = AccessTools.TypeByName("PassiveTree.Gems.GemGrants");
            tCwTreeSearch = AccessTools.TypeByName("PassiveTree.UI.TreeSearchInput");
            tCwTag = AccessTools.TypeByName("PassiveTree.Gems.Tag");
            if (tCw == null || tCut == null || tItems == null || tCatalog == null || tGemDef == null || tGemInstance == null)
            {
                failed.Add("PoV GemCutWindow/GemCut fehlt (Schleiffenster: PoV bzw. SeneaL wie bisher)");
                return "Schleiffenster AUS";
            }
            Type tCwCutRow = tCw.GetNestedType("Cut", nf), tEntry = tCw.GetNestedType("Entry", nf), tRais = tCut.GetNestedType("Raisable", nf);
            tCwCat = tCw.GetNestedType("Cat", nf);
            tCwTextKind = tLook != null ? tLook.GetNestedType("Text", nf) : null;
            fCwRoot = PovField(tCw, "root"); fCwWin = PovField(tCw, "win"); fCwBlank = PovField(tCw, "blank");
            fCwUncut = PovField(tCw, "uncut"); fCwCuts = PovField(tCw, "cuts");
            if (tCwCutRow != null) { fCwCutDef = PovField(tCwCutRow, "Def"); fCwCutE = PovField(tCwCutRow, "E"); }
            if (tEntry != null) fCwEntryWhy = PovField(tEntry, "Why");
            if (tRais != null) { fCwRaisDef = PovField(tRais, "Def"); fCwRaisRank = PovField(tRais, "Rank"); fCwRaisItem = PovField(tRais, "Item"); }
            fCwGiDef = PovField(tGemInstance, "Def"); fCwGiIid = PovField(tGemInstance, "Iid");
            fCwGiRank = PovField(tGemInstance, "Rank"); fCwGiRev = PovField(tGemInstance, "Rev");
            fCwDefRole = PovField(tGemDef, "Role"); fCwDefReplaces = PovField(tGemDef, "Replaces");
            mCwClose = AccessTools.Method(tCw, "Close", Type.EmptyTypes); mCwIsOpen = AccessTools.PropertyGetter(tCw, "IsOpen");
            mCwGui = AccessTools.PropertyGetter(tCw, "Gui");
            if (tCwCat != null) { mCwIn = AccessTools.Method(tCw, "In", new[] { tGemDef, tCwCat }); mCwCatName = AccessTools.Method(tCw, "CatName", new[] { tCwCat }); }
            mCwHayOf = AccessTools.Method(tCw, "HayOf", new[] { tGemDef, typeof(int) }); mCwWords = AccessTools.Method(tCw, "Words", new[] { typeof(string) });
            mCwMatches = AccessTools.Method(tCw, "Matches", new[] { typeof(string), typeof(string[]) });
            mCwMark = AccessTools.Method(tCw, "Mark", new[] { typeof(GameObject) });
            if (tCwTextKind != null) mCwLabel = AccessTools.Method(tCw, "Label", new[] { typeof(Transform), typeof(string), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), typeof(TextAlignmentOptions), tCwTextKind });
            mCwButton = AccessTools.Method(tCw, "Button", new[] { typeof(Transform), typeof(string), typeof(float), typeof(float), typeof(float), typeof(float), typeof(Action) });
            mCwCut = AccessTools.Method(tCut, "Cut", new[] { typeof(ItemDrop.ItemData), tGemDef });
            if (tRais != null) mCwRaise = AccessTools.Method(tCut, "Raise", new[] { typeof(ItemDrop.ItemData), tRais });
            mCwRaisableFor = AccessTools.Method(tCut, "RaisableFor", new[] { typeof(string), typeof(int) });
            mCwRankOf = AccessTools.Method(tItems, "RankOf", new[] { typeof(ItemDrop.ItemData) });
            mCwLevelOfTier = AccessTools.Method(tItems, "LevelOfTier", new[] { tGemDef, typeof(int) });
            mCwItemOf = AccessTools.Method(tItems, "ItemOf", new[] { tGemInstance });
            mCwArtCut = tArt != null ? AccessTools.Method(tArt, "Cut", new[] { tGemDef }) : null;
            mCwName = AccessTools.Method(tCatalog, "Name", new[] { tGemDef }); mCwColour = AccessTools.Method(tCatalog, "Colour", new[] { tGemDef });
            mCwHex = AccessTools.Method(tCatalog, "Hex", new[] { typeof(Color) }); mCwShownTags = AccessTools.Method(tCatalog, "ShownTags", new[] { tGemDef });
            if (tCwTag != null) mCwTagWords = AccessTools.Method(tCatalog, "TagWords", new[] { tCwTag });
            mCwTip = tTip != null ? AccessTools.Method(tTip, "ForItem", new[] { typeof(GameObject), typeof(ItemDrop.ItemData) }) : null;
            if (tLook != null) { mCwWood = AccessTools.Method(tLook, "Wood", new[] { typeof(InventoryGui), typeof(RectTransform) }); mCwSunken = AccessTools.Method(tLook, "Sunken", new[] { typeof(InventoryGui), typeof(RectTransform) }); }
            mCwSearchField = tSet != null ? AccessTools.Method(tSet, "MakeSearchField") : null;
            mCwGameLook = tCraft != null ? AccessTools.Method(tCraft, "GameLook", new[] { typeof(InventoryGui), typeof(TMP_InputField) }) : null;
            // Suitable (PoVs GemSuit, 7.0.3) - optional
            mCwIsSpell = AccessTools.PropertyGetter(tGemDef, "IsSpell");
            mCwMayCast = tSpells != null ? AccessTools.Method(tSpells, "MayCast", new[] { tGemDef, typeof(ItemDrop.ItemData) }) : null;
            if (tBoard != null) { mCwWhyNotFeed = AccessTools.Method(tBoard, "WhyNotFeed", new[] { tGemDef, tGemDef }); mCwSupports = AccessTools.Method(tBoard, "Supports", new[] { tGemDef, tGemDef }); fCwGbCells = PovField(tBoard, "Cells"); }
            mCwState = tPlayer != null ? AccessTools.PropertyGetter(tPlayer, "State") : null;
            if (tState != null) { mCwAt = AccessTools.Method(tState, "At", new[] { typeof(string) }); mCwIsOpenCell = AccessTools.Method(tState, "IsOpen", new[] { typeof(string) }); }
            fCwCellId = tCell != null ? PovField(tCell, "Id") : null;
            mCwOnItem = tGrants != null ? AccessTools.Method(tGrants, "OnItem", new[] { tGemDef, typeof(Player), typeof(ItemDrop.ItemData) }) : null;
            // 2.3.1: Typ-Reiter und Chips aus PoVs eigenen Merkmalen; alles ausser der Rolle ist optional (fehlt etwas, fehlt nur der Chip)
            Type tSubjects = AccessTools.TypeByName("PassiveTree.Subjects"), tWeapons = AccessTools.TypeByName("PassiveTree.Gems.GemWeapons");
            Type tWiki = AccessTools.TypeByName("PassiveTree.Wiki");
            tCwWeaponKind = AccessTools.TypeByName("PassiveTree.WeaponKind");
            mCwIsCurse = AccessTools.PropertyGetter(tGemDef, "IsCurse");
            fCwDefCurse = PovField(tGemDef, "Curse");
            fCwDefCastWith = PovField(tGemDef, "CastWith");
            mCwKinds = tGrants != null ? AccessTools.Method(tGrants, "Kinds", new[] { tGemDef }) : null;
            mCwAnyWeapon = tSpells != null ? AccessTools.Method(tSpells, "AnyWeapon", new[] { tGemDef }) : null;
            mCwOfKind = tSubjects != null && tCwWeaponKind != null ? AccessTools.Method(tSubjects, "OfKind", new[] { tCwWeaponKind }) : null;
            mCwRequires = tWeapons != null ? AccessTools.Method(tWeapons, "RequiresWord", new[] { tGemDef }) : null;
            mCwFold = tWiki != null ? AccessTools.Method(tWiki, "FoldSearch", new[] { typeof(string) }) : null;
            if (mCwKinds != null && (!mCwKinds.IsStatic || !typeof(IEnumerable).IsAssignableFrom(mCwKinds.ReturnType))) mCwKinds = null;
            if (mCwAnyWeapon != null && (!mCwAnyWeapon.IsStatic || mCwAnyWeapon.ReturnType != typeof(bool))) mCwAnyWeapon = null;
            cwCasterSceptre = CwHasCaster(tSpells); // 2.3.6
            if (mCwOfKind != null && !mCwOfKind.IsStatic) mCwOfKind = null;
            if (mCwRequires != null && (!mCwRequires.IsStatic || mCwRequires.ReturnType != typeof(string))) mCwRequires = null;
            if (mCwFold != null && (!mCwFold.IsStatic || mCwFold.ReturnType != typeof(string))) mCwFold = null;
            if (fCwDefCastWith != null && !fCwDefCastWith.FieldType.IsArray) fCwDefCastWith = null;

            MethodInfo mFill = AccessTools.Method(tCw, "Fill", new[] { typeof(string) }), mUpdate = AccessTools.Method(tCw, "Update", Type.EmptyTypes);
            MethodInfo mTyping = AccessTools.PropertyGetter(tCw, "Typing");
            var miss = new List<string>();
            Need(miss, "Fill", mFill); Need(miss, "Update", mUpdate); Need(miss, "Close", mCwClose); Need(miss, "IsOpen", mCwIsOpen); Need(miss, "Gui", mCwGui);
            Need(miss, "root/win/blank/uncut/cuts", fCwRoot != null && fCwWin != null && fCwBlank != null && fCwUncut != null && fCwCuts != null ? (object)1 : null);
            Need(miss, "Cut.Def/E, Entry.Why", fCwCutDef != null && fCwCutE != null && fCwEntryWhy != null ? (object)1 : null);
            Need(miss, "Cat/In/CatName", mCwIn != null && mCwCatName != null ? (object)1 : null);
            Need(miss, "HayOf/Words/Matches", mCwHayOf != null && mCwWords != null && mCwMatches != null ? (object)1 : null);
            Need(miss, "Label/Button/Mark", mCwLabel != null && mCwButton != null && mCwMark != null ? (object)1 : null);
            Need(miss, "GemCut.Cut/Raise/RaisableFor", mCwCut != null && mCwRaise != null && mCwRaisableFor != null && fCwRaisDef != null && fCwRaisRank != null ? (object)1 : null);
            Need(miss, "GemItems.RankOf/LevelOfTier/ItemOf", mCwRankOf != null && mCwLevelOfTier != null && mCwItemOf != null ? (object)1 : null);
            Need(miss, "GemInstance.Def/Iid/Rank/Rev", fCwGiDef != null && fCwGiIid != null && fCwGiRank != null && fCwGiRev != null ? (object)1 : null);
            Need(miss, "GemArt.Cut, GemCatalog.Name/Colour/Hex/ShownTags", mCwArtCut != null && mCwName != null && mCwColour != null && mCwHex != null && mCwShownTags != null ? (object)1 : null);
            Need(miss, "GemBoardLook.Wood, SettingsWindow.MakeSearchField", mCwWood != null && mCwSearchField != null && mCwSearchField.GetParameters().Length == 7 ? (object)1 : null);
            if (miss.Count > 0)
            {
                failed.Add("PoV-Schleiffenster passt nicht (" + string.Join(", ", miss.ToArray()) + "): PoV bzw. SeneaL wie bisher");
                return "Schleiffenster AUS";
            }
            cwCats = new object[CwTypeCats.Length];
            for (int i = 0; i < CwTypeCats.Length; i++) cwCats[i] = CwTypeCats[i] != null ? CwCatByName(CwTypeCats[i]) : null;
            cwCatAll = CwCatByName("All");
            cwCatSuitable = CwCatByName("Suitable");
            int before = failed.Count;
            Try(failed, "GemCutWindow.Fill (Schleiffenster)", delegate
            {
                harmony.Patch(mFill, prefix: new HarmonyMethod(typeof(PoVGemLevelsPlugin), "CwFillPrefix") { priority = Priority.First },
                              postfix: new HarmonyMethod(typeof(PoVGemLevelsPlugin), "CwFillPostfix") { priority = Priority.Last });
            });
            Try(failed, "GemCutWindow.Update (Schleiffenster)", delegate { harmony.Patch(mUpdate, prefix: Hm("CwUpdatePrefix")); });
            Try(failed, "GemCutWindow.Close (Schleiffenster)", delegate { harmony.Patch(mCwClose, postfix: Hm("CwClosePostfix")); });
            if (mTyping != null) Try(failed, "GemCutWindow.Typing (Schleiffenster)", delegate { harmony.Patch(mTyping, postfix: Hm("CwTypingPostfix")); });
            cwBound = failed.Count == before;
            string keys = cwBound ? "; " + BindCutKeys(harmony) : ""; // 2.0.9
            return "Schleiffenster " + (cwBound ? "an" : "AUS") + (CutWinOn ? "" : " (Config aus)") + (cwCatSuitable != null ? ", PoV mit Suitable" : "") +
                   (mCwOnItem != null ? "" : ", Suitable ohne Techniken (PoV 7.0.2)") +
                   (mCwKinds != null && mCwOfKind != null ? ", Waffen-Chips an" : ", ohne Waffen-Chips (PoV GemGrants.Kinds/Subjects.OfKind fehlt)") + keys;
        }

        static void Need(List<string> miss, string what, object o) { if (o == null) miss.Add(what); }

        static object CwCatByName(string n)
        {
            try { return tCwCat != null && Enum.IsDefined(tCwCat, n) ? Enum.Parse(tCwCat, n) : null; }
            catch (Exception) { return null; }
        }

        // ---------------------------------------------------------------- SeneaL-Bridge
        static void CwHookBridge()
        {
            if (cwBridgeDone) return;
            cwBridgeDone = true;
            try
            {
                Type tDlg = AccessTools.TypeByName("SeneaLUI.PovSkills.GemCutDialog");
                if (tDlg == null) return; // keine Bridge (Server, Spieler ohne SeneaL)
                FieldInfo fFilled = PovField(tDlg, "Filled");
                MethodInfo mOpened = AccessTools.Method(tDlg, "Opened", new[] { typeof(bool) });
                Type tWinBase = AccessTools.TypeByName("SeneaLUI.PovSkills.Window");
                fCwBridgeWant = tWinBase != null ? PovField(tWinBase, "Want") : null;
                if (fFilled == null || !fFilled.IsStatic || fFilled.FieldType != typeof(Action) || mOpened == null || fCwBridgeWant == null)
                {
                    WarnOnce("cw-bridge", "SeneaL-Bridge: GemCutDialog passt nicht (Filled/Opened/Want), neues Schleiffenster bleibt aus.");
                    cwBroken = true;
                    return;
                }
                cwBridgeFilled = fFilled.GetValue(null) as Action;
                fFilled.SetValue(null, (Action)CwBridgeFilled);
                cwHarmony.Patch(mOpened, prefix: Hm("CwBridgeOpenedPrefix"));
                log.LogInfo("Schleiffenster: SeneaL-Bridge-Liste umgeleitet (bei 'Compact cut window' aus bleibt sie wie bisher).");
            }
            catch (Exception e) { Fail("Schleiffenster SeneaL", e); cwBroken = true; }
        }

        static void CwBridgeFilled()
        {
            if (CwTakesOver) return;
            if (cwBridgeFilled != null) cwBridgeFilled();
        }

        static bool CwBridgeOpenedPrefix(object __instance)
        {
            if (!CwTakesOver) return true;
            try { fCwBridgeWant.SetValue(__instance, false); } catch (Exception) { }
            return false;
        }

        // ---------------------------------------------------------------- PoV-Haken
        static void CwFillPrefix() { if (cwBound && !cwBridgeDone) CwHookBridge(); }

        static void CwFillPostfix(object __instance)
        {
            if (!cwBound) return;
            try
            {
                if (!CwTakesOver) { CwRelease(__instance); return; }
                if (!(bool)mCwIsOpen.Invoke(null, null)) return;
                CwOpen(__instance);
            }
            catch (Exception e)
            {
                Fail("Schleiffenster", e);
                cwBroken = true;
                CwRelease(__instance);
            }
        }

        static void CwRelease(object pov)
        {
            if (cwActive) CwSenTipLayer(false); // 2.0.9
            cwActive = false;
            try
            {
                if (cwPanel != null) cwPanel.SetActive(false);
                var win = pov != null ? fCwWin.GetValue(pov) as RectTransform : null;
                if (win != null && !win.gameObject.activeSelf) win.gameObject.SetActive(true);
            }
            catch (Exception) { }
        }

        static void CwClosePostfix()
        {
            if (!cwActive) return;
            cwActive = false;
            cwSel = -1;
            if (cwSearch != null) cwSearch.DeactivateInputField();
            if (cwPanel != null) cwPanel.SetActive(false);
            CwSenTipLayer(false); // 2.0.9
        }

        static void CwTypingPostfix(ref bool __result)
        {
            if (!__result && cwActive && cwSearch != null && cwSearch.isFocused) __result = true;
        }

        // Wie PoVs Update (Schliessen), dazu Mausrad/Gamepad; PoVs Update selbst ruht (sonst schneidet Joy-A versteckte Eintraege).
        static bool CwUpdatePrefix(object __instance)
        {
            if (!cwActive) return true;
            try
            {
                if (!(bool)mCwIsOpen.Invoke(null, null)) { cwActive = false; return true; }
                Player p = Player.m_localPlayer;
                var blank = fCwBlank.GetValue(__instance) as ItemDrop.ItemData;
                if (p == null || p.IsDead() || !InventoryGui.IsVisible() || blank == null || !p.GetInventory().ContainsItem(blank))
                {
                    mCwClose.Invoke(null, null);
                    return false;
                }
                if (senTipOk && (senTipCanvas == null || !senTipCanvas.overrideSorting)) CwSenTipLayer(true); // 2.0.9: falls SeneaL spaet anlegt
                if (Time.frameCount <= cwOpenedFrame + 1) return false;
                var pr = cwPanel != null ? cwPanel.GetComponent<RectTransform>() : null;
                if (Input.GetMouseButtonDown(1) && pr != null && !RectTransformUtility.RectangleContainsScreenPoint(pr, Input.mousePosition, null))
                {
                    mCwClose.Invoke(null, null);
                    return false;
                }
                CwInput(pr);
            }
            catch (Exception e) { Fail("Schleiffenster-Update", e); cwBroken = true; CwRelease(__instance); return true; }
            return false;
        }

        static void CwInput(RectTransform pr)
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && pr != null && RectTransformUtility.RectangleContainsScreenPoint(pr, Input.mousePosition, null))
                CwFlip(wheel < 0f ? 1 : -1);
            if (!ZInput.IsGamepadActive()) return;
            if (ZInput.GetButtonDown("JoyTabLeft")) CwStepTab(-1);
            else if (ZInput.GetButtonDown("JoyTabRight")) CwStepTab(1);
            else if (ZInput.GetButtonDown("JoyLTrigger")) CwFlip(-1);
            else if (ZInput.GetButtonDown("JoyRTrigger")) CwFlip(1);
            else if (ZInput.GetButtonDown("JoyDPadRight")) CwStepSel(1);
            else if (ZInput.GetButtonDown("JoyDPadLeft")) CwStepSel(-1);
            else if (ZInput.GetButtonDown("JoyDPadDown")) CwStepSel(CutPick.Cols);
            else if (ZInput.GetButtonDown("JoyDPadUp")) CwStepSel(-CutPick.Cols);
            else if (ZInput.GetButtonDown("JoyButtonA"))
            {
                ZInput.ResetButtonStatus("JoyButtonA");
                if (cwSel >= 0) CwCutNow(); else CwStepSel(0);
            }
        }

        // ---------------------------------------------------------------- Oeffnen und Daten
        static void CwOpen(object pov)
        {
            var root = fCwRoot.GetValue(pov) as GameObject;
            var win = fCwWin.GetValue(pov) as RectTransform;
            var blank = fCwBlank.GetValue(pov) as ItemDrop.ItemData;
            if (root == null || win == null || blank == null) return;
            string uncut = fCwUncut.GetValue(pov) as string;
            bool fresh = !cwActive || uncut != cwUncut || cwPov != pov;
            cwPov = pov;
            cwUncut = uncut;
            cwRank = (int)mCwRankOf.Invoke(null, new object[] { blank });
            CwCollect(pov);
            if (cwPanel == null || cwPanel.transform.parent != root.transform || cwSkinDirty || CwThemeOn() != cwThemed) CwBuild(root.transform); // 2.0.8: Theme
            win.gameObject.SetActive(false);
            cwPanel.SetActive(true);
            cwPanel.transform.SetAsLastSibling();
            CwCoverChat(pov);
            SenBind();
            CwSenTipLayer(true); // 2.0.9: SeneaLs Tooltip ueber unser Fenster
            cwActive = true;
            cwOpenedFrame = Time.frameCount;
            if (fresh)
            {
                cwSelE = cwSelW = cwSelK = 0; cwPage = 0; cwSel = -1; cwWords = null;
                cwTab = cwSuitable.Count > 0 ? CutPick.TabSuitable : CutPick.TabAll;
                log.LogInfo("Schleiffenster: " + CwSummary()); // 2.3.1: eine Zeile je Oeffnen (Beleg fuer Typen und Chips)
                if (cwSearch != null) cwSearch.SetTextWithoutNotify("");
                if (cwSearchClear != null) cwSearchClear.gameObject.SetActive(false);
            }
            if (cwBlankIcon != null) cwBlankIcon.sprite = blank.GetIcon();
            if (cwTitle != null)
                cwTitle.text = string.Format(CwL("gem.cut.title", "Cut: {0} (rank {1})"), Localization.instance.Localize(blank.m_shared.m_name), cwRank);
            CwRefresh();
        }

        static void CwCollect(object pov)
        {
            cwDefs.Clear(); cwWhy.Clear(); cwHay.Clear(); cwLabel.Clear(); cwType.Clear(); cwElems.Clear(); cwWeapons.Clear(); cwKindBits.Clear();
            Array.Clear(cwTypeTotal, 0, cwTypeTotal.Length);
            cwHasE = cwHasW = cwHasK = 0;
            CwBindSubjects();
            var cuts = fCwCuts.GetValue(pov) as IList;
            var seen = new HashSet<object>();
            if (cuts != null)
                foreach (object c in cuts)
                {
                    object def = c != null ? fCwCutDef.GetValue(c) : null;
                    if (def == null || !seen.Add(def)) continue; // 7.0.3 legt Gems je Abschnitt mehrfach an
                    object e = fCwCutE.GetValue(c);
                    string why = e != null ? fCwEntryWhy.GetValue(e) as string : null;
                    int level = (int)mCwLevelOfTier.Invoke(null, new object[] { def, cwRank });
                    cwDefs.Add(def);
                    cwWhy.Add(string.IsNullOrEmpty(why) ? null : why);
                    // 2.3.1: Typ und Chips aus PoVs Rolle, IsCurse, Tags (ShownTags) und Waffenarten
                    long tags = Convert.ToInt64(mCwShownTags.Invoke(null, new object[] { def }));
                    int role = Convert.ToInt32(fCwDefRole.GetValue(def));
                    bool curse = CwIsCurse(def);
                    int type = CutPick.TypeOf(role, curse, tags), elems = CutPick.ElemsOf(tags), kinds = CutPick.KindsOf(tags);
                    int weapons = CwWeaponsOf(def, role, curse);
                    cwType.Add(type); cwElems.Add(elems); cwWeapons.Add(weapons); cwKindBits.Add(kinds);
                    cwTypeTotal[type]++;
                    cwHasE |= elems; cwHasW |= weapons; cwHasK |= kinds;
                    cwHay.Add(((mCwHayOf.Invoke(null, new object[] { def, level }) as string) ?? "") + CwFold(CutPick.Extra(type, elems, weapons, kinds, CwRequires(def))));
                    string hex = mCwHex.Invoke(null, new object[] { mCwColour.Invoke(null, new object[] { def }) }) as string;
                    cwLabel.Add("<color=" + hex + ">" + mCwName.Invoke(null, new object[] { def }) + "</color>" +
                                (string.IsNullOrEmpty(why) ? "" : "\n<size=9><color=#ff8a6a>" + why + "</color></size>"));
                }
            cwRaise.Clear();
            var rs = mCwRaisableFor.Invoke(null, new object[] { cwUncut, cwRank }) as IList;
            if (rs != null) for (int i = 0; i < rs.Count && i < 4; i++) cwRaise.Add(rs[i]); // PoV: Take(4)
            CwCollectSuitable();
        }

        // PoVs GemSuit (7.0.3) nachgebaut: Supports je Skill auf dem Brett, Trigger an Skills, Spells/Techniken fuer die Hotbar.
        static void CwCollectSuitable()
        {
            cwSuitable.Clear(); cwSuitHeads.Clear(); cwSuitSections.Clear();
            Player p = Player.m_localPlayer;
            if (p == null || mCwSupports == null || mCwState == null || mCwAt == null || mCwIsOpenCell == null || fCwGbCells == null || fCwCellId == null) return;
            try
            {
                var board = new List<object>();
                object st = mCwState.Invoke(null, null);
                var cells = st != null ? fCwGbCells.GetValue(null) as Array : null;
                if (cells != null)
                    foreach (object cell in cells)
                    {
                        string id = fCwCellId.GetValue(cell) as string;
                        object gi = mCwAt.Invoke(st, new object[] { id });
                        object d = gi != null ? fCwGiDef.GetValue(gi) : null;
                        if (d != null && (bool)mCwIsOpenCell.Invoke(st, new object[] { id }) && !board.Contains(d)) board.Add(d);
                    }
                var hot = new List<ItemDrop.ItemData>();
                Inventory inv = p.GetInventory();
                for (int x = 0; x < 8 && inv != null; x++) { var it = inv.GetItemAt(x, 0); if (it != null && it.m_shared != null) hot.Add(it); }
                var hotSec = new List<int>();
                var trigSec = new List<int>();
                for (int i = 0; i < cwDefs.Count; i++)
                {
                    object g = cwDefs[i];
                    int role = Convert.ToInt32(fCwDefRole.GetValue(g));
                    bool fit = false;
                    if (role == RoleTrigger && mCwWhyNotFeed != null)
                    {
                        foreach (object t in board)
                            if (Convert.ToInt32(fCwDefRole.GetValue(t)) == RoleEffect && mCwWhyNotFeed.Invoke(null, new[] { g, t }) == null) { fit = true; break; }
                        if (fit) trigSec.Add(i);
                    }
                    else if (role == RoleEffect && mCwIsSpell != null && (bool)mCwIsSpell.Invoke(g, null))
                    {
                        bool grants = fCwDefReplaces != null && Convert.ToInt32(fCwDefReplaces.GetValue(g)) != 0;
                        foreach (var it in hot)
                        {
                            if (grants ? (mCwOnItem != null && (bool)mCwOnItem.Invoke(null, new object[] { g, p, it }))
                                       : (mCwMayCast != null && (bool)mCwMayCast.Invoke(null, new object[] { g, it }))) { fit = true; break; }
                        }
                        if (fit) hotSec.Add(i);
                    }
                    else if (role == 4 && mCwOnItem != null)
                    {
                        foreach (var it in hot) if ((bool)mCwOnItem.Invoke(null, new object[] { g, p, it })) { fit = true; break; }
                        if (fit) hotSec.Add(i);
                    }
                    if (fit) cwSuitable.Add(i);
                }
                if (hotSec.Count > 0) { cwSuitHeads.Add(CwL("gem.cutwin.forhotbar", "For your hotbar")); cwSuitSections.Add(hotSec); }
                // Supports je Skill (PoV: GemSuit.Sections, jeder Brett-Gem ausser Supports)
                foreach (object t in board)
                {
                    if (Convert.ToInt32(fCwDefRole.GetValue(t)) == 2) continue;
                    var sec = new List<int>();
                    for (int i = 0; i < cwDefs.Count; i++)
                        if (Convert.ToInt32(fCwDefRole.GetValue(cwDefs[i])) == 2 && (bool)mCwSupports.Invoke(null, new[] { cwDefs[i], t })) sec.Add(i);
                    if (sec.Count == 0) continue;
                    foreach (int i in sec) cwSuitable.Add(i);
                    string hex = mCwHex.Invoke(null, new object[] { mCwColour.Invoke(null, new object[] { t }) }) as string;
                    cwSuitHeads.Add(string.Format(CwL("gem.cutwin.for", "For {0}"), "<color=" + hex + ">" + mCwName.Invoke(null, new object[] { t }) + "</color>"));
                    cwSuitSections.Add(sec);
                }
                if (trigSec.Count > 0) { cwSuitHeads.Add(CwL("gem.cutwin.forskills", "Triggers for your skills")); cwSuitSections.Add(trigSec); }
            }
            catch (Exception e) { Fail("Schleiffenster Suitable", e); cwSuitable.Clear(); cwSuitHeads.Clear(); cwSuitSections.Clear(); }
        }

        // ---------------------------------------------------------------- 2.3.1: Typ, Chips, Suche
        static bool CwIsCurse(object def)
        {
            try
            {
                if (mCwIsCurse != null) return (bool)mCwIsCurse.Invoke(def, null);
                return fCwDefCurse != null && fCwDefCurse.GetValue(def) != null; // PoV: IsCurse = Curse != null
            }
            catch (Exception) { return false; }
        }

        // PoV Subject -> Waffen-Chip, ueber PoVs eigene Zuordnung Subjects.OfKind(WeaponKind) (wie GemGrants.Kinds sie liest)
        static void CwBindSubjects()
        {
            if (cwSubjectBit != null) return;
            cwSubjectBit = new Dictionary<int, int>();
            if (mCwOfKind == null || tCwWeaponKind == null) return;
            try
            {
                foreach (string name in Enum.GetNames(tCwWeaponKind))
                {
                    int bit = CutPick.WeaponBit(name);
                    if (bit < 0) continue;
                    int subject = Convert.ToInt32(mCwOfKind.Invoke(null, new[] { Enum.Parse(tCwWeaponKind, name) }));
                    if (subject != 0) cwSubjectBit[subject] = bit;
                }
            }
            catch (Exception e) { Fail("Schleiffenster Waffenarten", e); }
        }

        // Waffen eines Gems wie PoV sie kennt: GemGrants.Kinds (Grants, Chips, OnKinds: Techniken und gewaehrte Skills) und, fuer
        // Spells von Hand, PoVs Regel aus SpellGems.MayCast: ein Stab, ausser der Spell geht mit jeder Waffe, dazu CastWith.
        // Gems ohne Waffenbindung (Auren, Supports, Trigger, Spells fuer jede Waffe) tragen keinen Waffen-Chip.
        static int CwWeaponsOf(object def, int role, bool curse)
        {
            int m = 0;
            try
            {
                if (mCwKinds != null)
                {
                    var set = mCwKinds.Invoke(null, new[] { def }) as IEnumerable;
                    if (set != null)
                        foreach (object k in set) { int b = CutPick.WeaponBit(k.ToString()); if (b >= 0) m |= 1 << b; }
                }
            }
            catch (Exception e) { WarnOnce("cw-kinds", "Schleiffenster: PoVs GemGrants.Kinds nicht lesbar (" + (e.InnerException ?? e).Message + "), Waffen-Chips unvollstaendig."); }
            try // eigener Block: scheitert Kinds an einem Gem, behalten Spells trotzdem ihren Stab-Chip
            {
                if (role == RoleEffect && !curse && (fCwDefReplaces == null || Convert.ToInt32(fCwDefReplaces.GetValue(def)) == 0))
                {
                    bool any = mCwAnyWeapon != null && (bool)mCwAnyWeapon.Invoke(null, new[] { def });
                    if (!any) m |= 1 << CutPick.WeaponStaves;
                    if (!any && cwCasterSceptre)
                    {
                        m |= 1 << CutPick.WeaponScepters; // 2.3.6
                        if (!cwSceptreDiag)
                        {
                            cwSceptreDiag = true;
                            log.LogInfo("[Gem-Diag] Schleiffenster: Zepter-Kaestchen an Zaubern von Hand (PoV SpellGems.Caster), erster: " + defId(def));
                        }
                    }
                    var with = fCwDefCastWith != null ? fCwDefCastWith.GetValue(def) as Array : null;
                    if (with != null && cwSubjectBit != null)
                        foreach (object s in with) { int b; if (cwSubjectBit.TryGetValue(Convert.ToInt32(s), out b)) m |= 1 << b; }
                }
            }
            catch (Exception e) { WarnOnce("cw-weapons", "Schleiffenster: Waffenarten eines Gems nicht lesbar (" + (e.InnerException ?? e).Message + "), Waffen-Chips unvollstaendig."); }
            return m;
        }

        static string CwRequires(object def)
        {
            try { return mCwRequires != null ? mCwRequires.Invoke(null, new[] { def }) as string : null; }
            catch (Exception) { return null; }
        }

        // wie PoV den Heuhaufen faltet (Wiki.FoldSearch: klein, ohne Akzente); PoVs Words faltet die Suchworte genauso
        static string CwFold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            try { if (mCwFold != null) return (mCwFold.Invoke(null, new object[] { s }) as string) ?? ""; }
            catch (Exception) { }
            return s.ToLowerInvariant();
        }

        static int CwBitCount(int m) { int n = 0; for (; m != 0; m &= m - 1) n++; return n; }

        static string CwSummary()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(cwDefs.Count).Append(" Gems");
            for (int t = 0; t < CutPick.Types; t++) if (cwTypeTotal[t] > 0) sb.Append(", ").Append(CutPick.TypeWords[t]).Append(' ').Append(cwTypeTotal[t]);
            sb.Append("; Suitable ").Append(cwSuitable.Count).Append("; Chips: Element ").Append(CwBitCount(cwHasE)).Append(", Waffe ").Append(CwBitCount(cwHasW))
              .Append(", Art ").Append(CwBitCount(cwHasK));
            return sb.ToString();
        }

        static void CwMatchWords()
        {
            cwMatch.Clear();
            bool none = cwWords == null || cwWords.Length == 0;
            for (int i = 0; i < cwDefs.Count; i++) cwMatch.Add(none || (bool)mCwMatches.Invoke(null, new object[] { cwHay[i], cwWords }));
        }

        static bool CwHit(int i, int tab, int selE, int selW, int selK)
        {
            if (tab == CutPick.TabSuitable && !cwSuitable.Contains(i)) return false;
            if (!CutPick.Pass(cwType[i], cwElems[i], cwWeapons[i], cwKindBits[i], tab, selE, selW, selK)) return false;
            return i >= cwMatch.Count || cwMatch[i];
        }

        static bool CwShown(int i) { return CwHit(i, cwTab, cwSelE, cwSelW, cwSelK); }

        // ---------------------------------------------------------------- Aufbau (einmal je Fenster)
        static RectTransform CwRect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        static TMP_Text CwText(Transform parent, string text, float x, float y, float w, float h, float size, TextAlignmentOptions align, int kind)
        {
            var t = mCwLabel.Invoke(null, new object[] { parent, text, x, y, w, h, size, align, Enum.ToObject(tCwTextKind, kind) }) as TMP_Text;
            if (t != null) t.richText = true;
            CwSkinText(t, kind); // 2.0.8: SeneaL-Schrift und -Farbe, wenn Theme da
            return t;
        }

        static GameObject CwBtn(Transform parent, string text, float x, float y, float w, float h, Action a)
        {
            var go = mCwButton.Invoke(null, new object[] { parent, text, x, y, w, h, a }) as GameObject;
            CwSkinButton(go, CutSkin.El.Button); // 2.0.8
            return go;
        }

        static Image CwFlat(Transform parent, string name, float x, float y, float w, float h, Color c, Action click)
        {
            var r = CwRect(name, parent, x, y, w, h);
            var img = r.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = click != null;
            if (click != null)
            {
                var b = r.gameObject.AddComponent<Button>();
                b.targetGraphic = img;
                var nav = new Navigation(); nav.mode = Navigation.Mode.None; b.navigation = nav;
                b.onClick.AddListener(delegate { click(); });
            }
            return img;
        }

        // 2.0.8 (Befund Screenshot-Sonde 05.12.): Das Chat-Panel von Clans (eigenes Canvas, overrideSorting, Sortierung wie Valheims
        // Chat-Canvas, sonst 900) ist bei offenem Inventar sichtbar und klickfest und lag ueber PoVs Fenster-Canvas (Max(Inventar, 600)
        // + 30 = 630). Solange unser Fenster offen ist, liegt PoVs Canvas knapp darueber: Sortierung, nicht Position, also bei jeder
        // Panel-Lage, ohne Clans-Config. PoVs Fill setzt den eigenen Wert bei jedem Oeffnen neu; Tooltips bleiben in PoVs Canvas.
        static FieldInfo fCwCanvas, fCwClansPanel;
        static bool cwCoverBound;
        static int cwCoverLogged = int.MinValue;

        static void CwCoverChat(object pov)
        {
            try
            {
                if (!cwCoverBound)
                {
                    cwCoverBound = true;
                    fCwCanvas = PovField(tCw, "canvas");
                    Type tClans = AccessTools.TypeByName("Clans.UI.ChatPanel");
                    fCwClansPanel = tClans != null ? PovField(tClans, "instance") : null;
                    if (fCwCanvas == null) log.LogWarning("Schleiffenster: PoVs GemCutWindow.canvas fehlt, Fenster bleibt auf PoVs Ebene.");
                }
                var canvas = fCwCanvas != null ? fCwCanvas.GetValue(pov) as Canvas : null;
                if (canvas == null) return;
                var orders = new List<int>(2);
                var chat = Chat.instance;
                if (chat != null && chat.m_chatWindow != null) CwAddOrder(orders, chat.m_chatWindow);
                var panel = fCwClansPanel != null ? fCwClansPanel.GetValue(null) as Component : null;
                if (panel != null) CwAddOrder(orders, panel.transform);
                int want = CutPick.CoverOrder(canvas.sortingOrder, orders);
                if (want == canvas.sortingOrder) return;
                if (want != cwCoverLogged)
                {
                    cwCoverLogged = want;
                    log.LogInfo("Schleiffenster: Ebene " + canvas.sortingOrder + " -> " + want + " (ueber dem Chat-Panel).");
                }
                canvas.sortingOrder = want;
            }
            catch (Exception e) { Fail("Schleiffenster-Ebene", e); }
        }

        static void CwAddOrder(List<int> orders, Transform t)
        {
            var c = t.GetComponentInParent<Canvas>(true);
            if (c == null) return;
            if (!c.overrideSorting && !c.isRootCanvas) c = c.rootCanvas;
            if (c != null) orders.Add(c.sortingOrder);
        }

        static void CwBuild(Transform root)
        {
            if (cwPanel != null) UnityEngine.Object.Destroy(cwPanel);
            var gui = mCwGui.Invoke(null, null) as InventoryGui;
            var pr = CwRect("PGE_CutWindow", root, 0f, 0f, CwW, CwH);
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f);
            pr.anchoredPosition = Vector2.zero;
            cwPanel = pr.gameObject;
            var bg = cwPanel.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0f);
            bg.raycastTarget = true;
            CwSkinLoad(root.GetComponentInParent<Canvas>()); // 2.0.8: SeneaL-Theme, sonst PoVs Holz
            if (!CwSkinWindow(pr)) mCwWood.Invoke(null, new object[] { gui, pr });
            Transform t = pr;

            var icon = CwRect("Blank", t, 18f, 10f, 36f, 36f).gameObject.AddComponent<Image>();
            icon.preserveAspect = true; icon.raycastTarget = false;
            cwBlankIcon = icon;
            cwTitle = CwText(t, "", 60f, 10f, CwW - 120f, 36f, 22f, TextAlignmentOptions.Center, 0);

            var args = new object[] { t, new Vector2(16f, -54f), new Vector2(CwW - 32f, 30f), CwL("gem.cutwin.search", "Search gems: name, type, tag, weapon, text"),
                                      (Action<string>)CwTyped, null, (Func<GameObject, TMP_InputField>)CwMakeInput };
            cwSearch = mCwSearchField.Invoke(null, args) as TMP_InputField;
            cwSearchClear = args[5] as Image;
            if (cwSearch != null)
            {
                cwSearch.gameObject.name = "PGE_CutSearch";
                cwSearch.resetOnDeActivation = false;
                CwWireSearchKeys(cwSearch); // 2.0.9: Esc/Enter wie PoVs Suchfeld
                if (cwThemed) CwSkinField(cwSearch);
                else if (mCwGameLook != null && gui != null) { try { mCwGameLook.Invoke(null, new object[] { gui, cwSearch }); } catch (Exception) { } }
            }

            // 2.3.1: Typ-Reiter ueber die ganze Breite, darunter links die Filter-Chips, rechts das Raster (Fenstergroesse unveraendert)
            cwTabBar = CwRect("Tabs", t, 16f, 94f, CwW - 32f, 30f);
            var filterBox = CwRect("Filters", t, 16f, CwGridY, 210f, CwSideH);
            CwBox(gui, filterBox);
            cwFilterBox = filterBox;
            var gridBox = CwRect("Grid", t, CwGridX, CwGridY, CwGridW, CwSideH);
            CwBox(gui, gridBox);
            cwGrid = gridBox;
            cwRaiseBar = CwRect("Raise", t, 16f, 600f, CwW - 32f, 42f);

            cwHint = CwText(t, "", 16f, 656f, 360f, 52f, 12f, TextAlignmentOptions.MidlineLeft, 2);
            CwBtn(t, "<", 392f, 664f, 44f, 36f, delegate { CwFlip(-1); });
            cwPageText = CwText(t, "", 438f, 664f, 92f, 36f, 14f, TextAlignmentOptions.Center, 2);
            CwBtn(t, ">", 532f, 664f, 44f, 36f, delegate { CwFlip(1); });
            cwCutBtn = CwBtn(t, CwL("gem.cutwin.cut", "Cut"), 620f, 658f, 220f, 46f, delegate { CwCutNow(); });
            CwSkinButton(cwCutBtn, CutSkin.El.Primary);
            CwBtn(t, CwL("gem.cutwin.close", "Close"), CwW - 16f - 140f, 664f, 140f, 36f, delegate { mCwClose.Invoke(null, null); });
        }

        // Innenflaeche: SeneaL "Inner" oder PoVs eingelassener Look
        static void CwBox(InventoryGui gui, RectTransform box)
        {
            if (cwThemed)
            {
                var img = box.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                if (CwSkinImage(img, CutSkin.PartOf(CutSkin.El.Box))) return;
                UnityEngine.Object.DestroyImmediate(img);
            }
            if (mCwSunken != null) mCwSunken.Invoke(null, new object[] { gui, box });
        }

        static TMP_InputField CwMakeInput(GameObject go)
        {
            return (tCwTreeSearch != null ? go.AddComponent(tCwTreeSearch) : go.AddComponent(typeof(TMP_InputField))) as TMP_InputField;
        }

        // ---------------------------------------------------------------- Anzeige
        static void CwTyped(string raw)
        {
            try
            {
                cwWords = mCwWords.Invoke(null, new object[] { raw ?? "" }) as string[];
                if (cwSearchClear != null) cwSearchClear.gameObject.SetActive(!string.IsNullOrEmpty(raw));
                if (!string.IsNullOrEmpty(raw) && cwTab == CutPick.TabSuitable) cwTab = CutPick.TabAll; // Suche gilt fuer alle
                cwPage = 0;
                CwRefresh();
            }
            catch (Exception e) { Fail("Schleiffenster-Suche", e); }
        }

        static void CwPickTab(int tab) { cwTab = tab; cwPage = 0; CwRefresh(); }

        // group: 0 Element, 1 Waffe, 2 Art; ein Klick schaltet den Chip an oder aus
        static void CwToggleChip(int group, int bit)
        {
            int b = 1 << bit;
            if (group == 0) cwSelE ^= b; else if (group == 1) cwSelW ^= b; else cwSelK ^= b;
            cwPage = 0;
            CwRefresh();
        }

        static void CwClearChips() { cwSelE = cwSelW = cwSelK = 0; cwPage = 0; CwRefresh(); }

        static void CwFlip(int d)
        {
            int n = cwPages != null ? cwPages.Count : 1;
            int p = Mathf.Clamp(cwPage + d, 0, Mathf.Max(0, n - 1));
            if (p == cwPage) return;
            cwPage = p;
            CwDrawPage();
        }

        static void CwStepTab(int d)
        {
            var order = CutPick.TabOrder(cwSuitable.Count > 0, cwTypeTotal);
            int cur = order.IndexOf(cwTab);
            CwPickTab(order[(Mathf.Max(0, cur) + d + order.Count) % order.Count]);
        }

        static List<int> CwPageTiles()
        {
            var l = new List<int>();
            if (cwPages == null || cwPage >= cwPages.Count) return l;
            foreach (var r in cwPages[cwPage]) if (!r.Head) for (int j = 0; j < r.Count; j++) l.Add(cwPageSections[r.Section][r.Start + j]);
            return l;
        }

        static void CwStepSel(int d)
        {
            var tiles = CwPageTiles();
            if (tiles.Count == 0) return;
            int pos = tiles.IndexOf(cwSel);
            pos = pos < 0 ? 0 : Mathf.Clamp(pos + d, 0, tiles.Count - 1);
            CwSelect(tiles[pos], false);
        }

        // Treffer, wenn dieser Reiter und diese Chips gewaehlt waeren (mit der laufenden Suche)
        static int CwCount(int tab, int selE, int selW, int selK)
        {
            int n = 0;
            for (int i = 0; i < cwDefs.Count; i++) if (CwHit(i, tab, selE, selW, selK)) n++;
            return n;
        }

        static void CwClear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i); if (c.name.StartsWith("PGE_")) UnityEngine.Object.Destroy(c.gameObject); } }

        static readonly Color CwRowOn = new Color(0.74f, 0.47f, 0.13f, 0.95f), CwChipOff = new Color(0.16f, 0.12f, 0.08f, 0.85f);

        static void CwRefresh()
        {
            if (cwPanel == null) return;
            CwMatchWords();
            // 2.3.1: Typ-Reiter mit Trefferzahl (Reiter ohne Gems im Angebot fehlen; die Zahl gilt mit Suche und Chips)
            var tabs = CutPick.TabOrder(cwSuitable.Count > 0, cwTypeTotal);
            if (!tabs.Contains(cwTab)) cwTab = CutPick.TabAll;
            CwClear(cwTabBar);
            float tw = (CwW - 32f) / tabs.Count;
            for (int i = 0; i < tabs.Count; i++)
                CwTabBtn(CwTabLabel(tabs[i]), CwCount(tabs[i], cwSelE, cwSelW, cwSelK), cwTab == tabs[i], i * tw, tw, tabs[i]);
            CwDrawFilters();
            // Seiten
            cwPageHeads = new List<string>();
            cwPageSections = new List<List<int>>();
            if (cwTab == CutPick.TabSuitable)
            {
                for (int s = 0; s < cwSuitSections.Count; s++)
                {
                    var l = new List<int>();
                    foreach (int i in cwSuitSections[s]) if (CwShown(i)) l.Add(i);
                    cwPageHeads.Add(cwSuitHeads[s]);
                    cwPageSections.Add(l);
                }
            }
            else
            {
                var l = new List<int>();
                for (int i = 0; i < cwDefs.Count; i++) if (CwShown(i)) l.Add(i);
                cwPageHeads.Add(null);
                cwPageSections.Add(l);
            }
            cwPages = CutPick.Paginate(cwPageHeads, cwPageSections, CutPick.PageH);
            cwPage = Mathf.Clamp(cwPage, 0, cwPages.Count - 1);
            // 2.3.1: ein Gem, den Reiter, Chips oder Suche gerade ausblenden, bleibt nicht gewaehlt (Cut und Gamepad-A schliffen ihn sonst unsichtbar)
            if (cwSel >= 0 && (cwSel >= cwDefs.Count || !CwShown(cwSel))) cwSel = -1;
            CwDrawRaise();
            CwDrawPage();
        }

        static string CwCatLabel(object cat, string id, string en)
        {
            if (cat != null) { try { return (string)mCwCatName.Invoke(null, new[] { cat }); } catch (Exception) { } }
            return id != null ? CwL(id, en) : en;
        }

        // PoVs Wort fuer einen Tag (uebersetzt), sonst das englische
        static string CwTagName(long tag, string en)
        {
            if (mCwTagWords != null && tCwTag != null)
            {
                try { var s = mCwTagWords.Invoke(null, new[] { Enum.ToObject(tCwTag, tag) }) as string; if (!string.IsNullOrEmpty(s)) return s; }
                catch (Exception) { }
            }
            return en;
        }

        static string CwTabKey(int tab) { return tab == CutPick.TabSuitable ? "Suitable" : tab == CutPick.TabAll ? "All" : CutPick.TypeWords[tab]; }

        static string CwTabLabel(int tab)
        {
            if (tab == CutPick.TabSuitable) return CwCatLabel(cwCatSuitable, "gem.cutwin.suitable", "Suitable");
            if (tab == CutPick.TabAll) return CwCatLabel(cwCatAll, "gem.cutwin.all", "All");
            if (tab == CutPick.TMinion) return CwTagName(CutPick.TagMinion, CutPick.TypeWords[tab]);
            if (tab == CutPick.TOther) return CwL("gem.cutwin.other", "Other");
            return CwCatLabel(cwCats[tab], null, CutPick.TypeWords[tab]);
        }

        // 2.3.4: bis 2.3.3 stand hier immer Ueberlauf "Ellipsis". Mit SeneaLs Schrift (ohne das Zeichen U+2026) schrieb TextMeshPro
        // dafuer je Text eine Warnung und schaltete selbst auf "Truncate" (siehe CwSkinFont in CutSkin.cs). Im SeneaL-Look darum
        // gleich "Truncate"; in PoVs Holz-Look bleibt es wie bisher. Der Text schrumpft vorher bis zur Mindestgroesse.
        static void CwOneLine(TMP_Text t, float min, float max)
        {
            if (t == null) return;
            t.enableAutoSizing = true;
            t.fontSizeMin = min; t.fontSizeMax = max;
            t.overflowMode = cwThemed ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
        }

        static void CwTabBtn(string label, int count, bool on, float x, float w, int tab)
        {
            int tb = tab;
            var b = CwFlat(cwTabBar, "PGE_Tab_" + CwTabKey(tab), x + 2f, 0f, w - 4f, 30f, on ? CwRowOn : CwChipOff, delegate { CwPickTab(tb); });
            var t = CwText(b.transform, "<nobr>" + label + "  <size=80%>" + count + "</size></nobr>", 4f, 0f, w - 12f, 30f, 15f, TextAlignmentOptions.Center, 1);
            CwOneLine(t, 10f, 15f);
            CwSkinFlat(b, on ? CutSkin.El.ChipOn : CutSkin.El.Chip, true);
            if (t != null && count == 0 && !on) t.alpha = 0.45f;
        }

        // Filter-Spalte links: Trefferzahl, "Clear filters", dann die Chips in drei Gruppen (nur Chips, die es im Angebot gibt).
        // Die Zahl an einem Chip sind die Treffer, wenn er dazukommt; ein Chip ohne Treffer ist blass und nicht klickbar.
        static void CwDrawFilters()
        {
            CwClear(cwFilterBox);
            int hits = CwCount(cwTab, cwSelE, cwSelW, cwSelK);
            bool any = (cwSelE | cwSelW | cwSelK) != 0;
            var ht = CwText(cwFilterBox, string.Format(CwL("gem.cutwin.hits", "{0} of {1} gems"), hits, cwDefs.Count), 8f, 4f, 194f, 22f, 14f, TextAlignmentOptions.MidlineLeft, 1);
            if (ht != null) ht.gameObject.name = "PGE_Hits";
            var clear = CwBtn(cwFilterBox, CwL("gem.cutwin.clear", "Clear filters"), 6f, 28f, 198f, 26f, delegate { CwClearChips(); });
            if (clear != null)
            {
                clear.name = "PGE_ClearFilters";
                var cb = clear.GetComponent<Button>();
                if (cb != null) cb.interactable = any;
                CwOneLine(clear.GetComponentInChildren<TMP_Text>(true), 10f, 14f);
            }
            int[] has = { cwHasE, cwHasW, cwHasK }, sel = { cwSelE, cwSelW, cwSelK };
            int[] sizes = { CutPick.ElemTags.Length, CutPick.WeaponWords.Length, CutPick.KindTags.Length };
            int rows = 0, heads = 0;
            for (int g = 0; g < 3; g++)
            {
                int n = 0;
                for (int b = 0; b < sizes[g]; b++) if ((has[g] & (1 << b)) != 0) n++;
                if (n > 0) { heads++; rows += (n + 1) / 2; }
            }
            const float top = 60f, headH = 20f;
            float rowH = CutPick.ChipRowH(rows, heads, CwSideH - top - 4f, headH, 26f), y = top;
            for (int g = 0; g < 3; g++)
            {
                if (has[g] == 0) continue;
                string head = g == 0 ? CwL("gem.cutwin.group.element", "Element") : g == 1 ? CwL("gem.cutwin.group.weapon", "Weapon") : CwL("gem.cutwin.group.kind", "Kind");
                var hd = CwText(cwFilterBox, head, 8f, y, 194f, headH, 12f, TextAlignmentOptions.BottomLeft, 2);
                if (hd != null) hd.gameObject.name = "PGE_Group";
                y += headH;
                int col = 0;
                for (int b = 0; b < sizes[g]; b++)
                {
                    int bit = 1 << b;
                    if ((has[g] & bit) == 0) continue;
                    bool on = (sel[g] & bit) != 0;
                    int n = on ? hits : CwCount(cwTab, cwSelE | (g == 0 ? bit : 0), cwSelW | (g == 1 ? bit : 0), cwSelK | (g == 2 ? bit : 0));
                    CwChip(g, b, CwChipLabel(g, b), n, on, 6f + col * 100f, y, 98f, rowH - 2f);
                    if (++col == 2) { col = 0; y += rowH; }
                }
                if (col != 0) y += rowH;
            }
        }

        static string CwChipKey(int group, int bit)
        {
            return group == 0 ? "E_" + CutPick.ElemWords[bit] : group == 1 ? "W_" + CutPick.WeaponWords[bit] : "K_" + CutPick.KindWords[bit];
        }

        static string CwChipLabel(int group, int bit)
        {
            if (group == 0) return CwTagName(CutPick.ElemTags[bit], CutPick.ElemWords[bit]);
            if (group == 2) return CwTagName(CutPick.KindTags[bit], CutPick.KindWords[bit]);
            return CwL("gem.cutwin.weapon." + CutPick.WeaponWords[bit].ToLowerInvariant(), CutPick.WeaponWords[bit]);
        }

        static void CwChip(int group, int bit, string label, int count, bool on, float x, float y, float w, float h)
        {
            int g = group, b = bit;
            bool usable = on || count > 0;
            var chip = CwFlat(cwFilterBox, "PGE_Chip_" + CwChipKey(group, bit), x, y, w, h, on ? CwRowOn : CwChipOff, usable ? (Action)delegate { CwToggleChip(g, b); } : null);
            var t = CwText(chip.transform, "<nobr>" + label + "  <size=80%>" + count + "</size></nobr>", 3f, 0f, w - 6f, h, 12f, TextAlignmentOptions.Center, 1);
            CwOneLine(t, 8f, 12f);
            CwSkinFlat(chip, on ? CutSkin.El.RowOn : CutSkin.El.Row, usable);
            if (t != null && !usable) t.alpha = 0.4f;
        }

        static void CwDrawRaise()
        {
            CwSenTipHide(); // 2.0.9
            CwClear(cwRaiseBar);
            if (cwRaise.Count == 0)
            {
                var none = CwText(cwRaiseBar, CwL("gem.cut.raise-none", "No gem of this kind below this rank to raise."), 0f, 0f, CwW - 32f, 42f, 14f, TextAlignmentOptions.MidlineLeft, 3);
                if (none != null) none.gameObject.name = "PGE_RaiseNone";
                return;
            }
            var head = CwText(cwRaiseBar, CwL("gem.cut.raise", "Or raise a gem by one rank:"), 0f, 0f, 230f, 42f, 14f, TextAlignmentOptions.MidlineLeft, 3);
            if (head != null) head.gameObject.name = "PGE_RaiseHead";
            for (int i = 0; i < cwRaise.Count; i++)
            {
                int ri = i;
                object rr = cwRaise[i], def = fCwRaisDef.GetValue(rr);
                int rank = Convert.ToInt32(fCwRaisRank.GetValue(rr));
                var b = CwBtn(cwRaiseBar, mCwName.Invoke(null, new object[] { def }) + " " + rank + "→" + (rank + 1), 236f + i * 200f, 2f, 192f, 38f, delegate { CwRaiseNow(ri); });
                if (b == null) continue;
                b.name = "PGE_Raise";
                var item = fCwRaisItem != null ? fCwRaisItem.GetValue(rr) as ItemDrop.ItemData : null;
                CwBindTip(b, item); // 2.0.9
            }
        }

        static void CwDrawPage()
        {
            CwSenTipHide(); // 2.0.9: Kacheln werden neu gebaut, ein offener SeneaL-Tooltip haengt sonst an einer geloeschten Kachel
            CwClear(cwGrid);
            cwMarks.Clear();
            int pages = cwPages.Count;
            if (cwPageText != null) cwPageText.text = (cwPage + 1) + " / " + pages;
            float y = 6f, step = CwGridW / CutPick.Cols;
            int shown = 0;
            foreach (var r in cwPages[cwPage])
            {
                if (r.Head)
                {
                    var h = CwText(cwGrid, cwPageHeads[r.Section], 10f, y, CwGridW - 20f, CutPick.HeadH, 16f, TextAlignmentOptions.MidlineLeft, 0);
                    if (h != null) h.gameObject.name = "PGE_Head";
                    if (h != null && cwThemed) h.color = CwSkinColor("Accent", h.color);
                    y += CutPick.HeadH;
                    continue;
                }
                for (int j = 0; j < r.Count; j++) { CwTile(cwPageSections[r.Section][r.Start + j], 4f + j * step + (step - CwCell) / 2f, y + 4f); shown++; }
                y += CutPick.CellH;
            }
            if (shown == 0)
            {
                var n = CwText(cwGrid, CwL("gem.cut.none", "No gems match"), 0f, 180f, CwGridW, 40f, 16f, TextAlignmentOptions.Center, 2);
                if (n != null) n.gameObject.name = "PGE_None";
            }
            CwInfo();
        }

        static void CwTile(int i, float x, float y)
        {
            int gi = i;
            var b = CwBtn(cwGrid, "", x, y, CwCell, CwCell, delegate { CwSelect(gi, true); });
            if (b == null) return;
            b.name = "PGE_Tile";
            CwSkinButton(b, CutSkin.El.Tile); // 2.0.8
            var ic = CwRect("Icon", b.transform, (CwCell - 56f) / 2f, 8f, 56f, 56f).gameObject.AddComponent<Image>();
            ic.sprite = mCwArtCut.Invoke(null, new[] { cwDefs[i] }) as Sprite;
            ic.preserveAspect = true; ic.raycastTarget = false;
            var label = b.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = cwLabel[i];
                label.richText = true;
                label.alignment = TextAlignmentOptions.Bottom;
                label.fontSize = 12f;
                label.margin = new Vector4(2f, 0f, 2f, 4f);
            }
            var mark = mCwMark.Invoke(null, new object[] { b }) as Image;
            if (mark != null && cwThemed) { var ac = CwSkinColor("Accent", mark.color); mark.color = new Color(ac.r, ac.g, ac.b, Mathf.Min(mark.color.a, 0.45f)); }
            if (mark != null) { mark.gameObject.SetActive(cwSel == i); cwMarks.Add(new KeyValuePair<int, Image>(i, mark)); }
            ItemDrop.ItemData item = null;
            try
            {
                object inst = Activator.CreateInstance(tGemInstance);
                fCwGiDef.SetValue(inst, cwDefs[i]);
                fCwGiIid.SetValue(inst, "preview");
                fCwGiRank.SetValue(inst, (int)mCwLevelOfTier.Invoke(null, new object[] { cwDefs[i], cwRank }));
                fCwGiRev.SetValue(inst, 2);
                item = mCwItemOf.Invoke(null, new[] { inst }) as ItemDrop.ItemData;
            }
            catch (Exception e) { Fail("Schleiffenster-Tooltip", e); }
            CwBindTip(b, item);    // 2.0.9: mit SeneaL UI SeneaLs Item-Tooltip, sonst PoVs
            CwSenSlot(b, item);    // 2.0.9: mit SeneaL-Theme SeneaLs Slot-Optik (nach dem Tooltip: Hover haengt sich an)
            if (cwWhy[i] != null)
            {
                var g = b.GetComponent<CanvasGroup>();
                if (g == null) g = b.AddComponent<CanvasGroup>();
                g.alpha = 0.6f;
            }
        }

        static void CwSelect(int i, bool clicked)
        {
            if (clicked && cwSel == i) { CwCutNow(); return; } // wie PoV 7.0.3: gewaehlte Kachel noch einmal = schneiden
            cwSel = i;
            if (cwWhy[i] != null && Player.m_localPlayer != null) Player.m_localPlayer.Message(MessageHud.MessageType.Center, cwWhy[i]);
            foreach (var kv in cwMarks) if (kv.Value != null) kv.Value.gameObject.SetActive(kv.Key == i);
            CwInfo();
        }

        static void CwInfo()
        {
            bool can = cwSel >= 0 && cwSel < cwDefs.Count && cwWhy[cwSel] == null;
            if (cwCutBtn != null) { var b = cwCutBtn.GetComponent<Button>(); if (b != null) b.interactable = can; }
            if (cwHint == null) return;
            if (cwSel >= 0 && cwSel < cwDefs.Count) cwHint.text = cwLabel[cwSel].Replace("\n", "  ");
            else cwHint.text = CwL("gem.cutwin.hint", "Click a gem, then Cut. Esc or right-click: close");
        }

        // ---------------------------------------------------------------- Aktionen (genau PoVs Aufrufe)
        static void CwCutNow()
        {
            if (cwSel < 0 || cwSel >= cwDefs.Count || cwPov == null) return;
            if (cwWhy[cwSel] != null) { if (Player.m_localPlayer != null) Player.m_localPlayer.Message(MessageHud.MessageType.Center, cwWhy[cwSel]); return; }
            object blank = fCwBlank.GetValue(cwPov);
            if (mCwCut.Invoke(null, new[] { blank, cwDefs[cwSel] }) == null) mCwClose.Invoke(null, null);
        }

        static void CwRaiseNow(int i)
        {
            if (i < 0 || i >= cwRaise.Count || cwPov == null) return;
            object blank = fCwBlank.GetValue(cwPov);
            if (mCwRaise.Invoke(null, new[] { blank, cwRaise[i] }) == null) mCwClose.Invoke(null, null);
        }
    }
}

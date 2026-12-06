// PoV Gem Extensions 2.0.7: Schleiffenster fuer alle Uncut Gems (Auftrag des Hauptchats 05.12.2026, Wunsch des Nutzers: "Bitte fuer
// alle Uncut Gems das UI Ueberarbeiten und Uebersichtlicher machen, mit Suche und Kategorien. Am besten ohne das man Scrollen muss";
// danach direkt: "I want all uncut gems unified in one Uncut gem with the same functions like this window in the screenshot and all
// Categories" - Screenshot = PoVs Schleiffenster ab 7.0.3: Suitable mit "For <Skill>", Kacheln, Cut, Close).
// - Eigenes Panel unter PoVs GemCutWindow-root (PoVs Canvas und Holz-Look), PoVs "win" wird ausgeblendet. Links Kategorien wie PoV
//   (Suitable, All, Attack, Spell, Movement, Support, Trigger, Aura, Curse; leere weg), oben Suche (PoVs Suchfeld und Heuhaufen
//   HayOf/Words/Matches) und Element-Leiste, Mitte Kacheln 7 x 4 je Seite mit PoVs Kachel-Text und PoVs Vorschau-Tooltip, Blaettern statt
//   Scrollen (Knoepfe, Mausrad, Gamepad-Schultertasten).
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

        internal struct Row { public int Section; public int Start; public int Count; public bool Head; }

        internal static int ElemsOf(long tags)
        {
            int m = 0;
            for (int i = 0; i < ElemTags.Length; i++) if ((tags & ElemTags[i]) != 0) m |= 1 << i;
            return m;
        }

        // kind/elem < 0 = alle
        internal static bool Pass(int kinds, int elems, int kind, int elem)
        {
            if (kind >= 0 && (kinds & (1 << kind)) == 0) return false;
            if (elem >= 0 && (elems & (1 << elem)) == 0) return false;
            return true;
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
        const float CwW = 1060f, CwH = 720f, CwGridX = 236f, CwGridY = 130f, CwGridW = 808f, CwCell = 104f;
        static readonly string[] CwKindNames = { "Attack", "Spell", "Movement", "Support", "Trigger", "Aura", "Curse" };

        static ConfigEntry<bool> cfgCutWindow;
        static bool cwBound, cwBroken, cwActive, cwBridgeDone;
        static Harmony cwHarmony;
        static Type tCw, tCwCat, tCwTextKind, tCwTreeSearch, tCwTag;
        static FieldInfo fCwRoot, fCwWin, fCwBlank, fCwUncut, fCwCuts, fCwCutDef, fCwCutE, fCwEntryWhy, fCwRaisDef, fCwRaisRank, fCwRaisItem,
                         fCwGiDef, fCwGiIid, fCwGiRank, fCwGiRev, fCwDefRole, fCwDefReplaces, fCwGbCells, fCwCellId, fCwBridgeWant;
        static MethodInfo mCwClose, mCwIsOpen, mCwGui, mCwIn, mCwCatName, mCwHayOf, mCwWords, mCwMatches, mCwMark, mCwLabel, mCwButton,
                          mCwCut, mCwRaise, mCwRaisableFor, mCwRankOf, mCwLevelOfTier, mCwItemOf, mCwArtCut, mCwName, mCwColour, mCwHex,
                          mCwShownTags, mCwTagWords, mCwTip, mCwWood, mCwSunken, mCwSearchField, mCwGameLook, mCwIsSpell, mCwMayCast,
                          mCwWhyNotFeed, mCwSupports, mCwState, mCwAt, mCwIsOpenCell, mCwOnItem;
        static object[] cwCats;     // Cat-Werte zu CwKindNames (null, wenn es die Kategorie nicht gibt)
        static object cwCatAll, cwCatSuitable;
        static Action cwBridgeFilled;

        // Zustand des offenen Fensters
        static object cwPov;
        static GameObject cwPanel;
        static RectTransform cwGrid, cwCats0, cwElemBar, cwRaiseBar;
        static TMP_InputField cwSearch;
        static Image cwSearchClear;
        static TMP_Text cwTitle, cwHint, cwPageText;
        static Image cwBlankIcon;
        static GameObject cwCutBtn;
        static string cwUncut;
        static int cwRank, cwOpenedFrame, cwKind = -1, cwElem = -1, cwPage, cwSel = -1;
        static bool cwSuitableTab;
        static string[] cwWords;
        static readonly List<object> cwDefs = new List<object>();
        static readonly List<string> cwWhy = new List<string>(), cwHay = new List<string>(), cwLabel = new List<string>();
        static readonly List<int> cwKinds = new List<int>(), cwElems = new List<int>();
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
                "An: Schleiffenster mit Kategorien links, Suche, Element-Leiste und Seiten statt Scrollen (auch statt der SeneaL-Liste). " +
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
            fCwRoot = AccessTools.Field(tCw, "root"); fCwWin = AccessTools.Field(tCw, "win"); fCwBlank = AccessTools.Field(tCw, "blank");
            fCwUncut = AccessTools.Field(tCw, "uncut"); fCwCuts = AccessTools.Field(tCw, "cuts");
            if (tCwCutRow != null) { fCwCutDef = AccessTools.Field(tCwCutRow, "Def"); fCwCutE = AccessTools.Field(tCwCutRow, "E"); }
            if (tEntry != null) fCwEntryWhy = AccessTools.Field(tEntry, "Why");
            if (tRais != null) { fCwRaisDef = AccessTools.Field(tRais, "Def"); fCwRaisRank = AccessTools.Field(tRais, "Rank"); fCwRaisItem = AccessTools.Field(tRais, "Item"); }
            fCwGiDef = AccessTools.Field(tGemInstance, "Def"); fCwGiIid = AccessTools.Field(tGemInstance, "Iid");
            fCwGiRank = AccessTools.Field(tGemInstance, "Rank"); fCwGiRev = AccessTools.Field(tGemInstance, "Rev");
            fCwDefRole = AccessTools.Field(tGemDef, "Role"); fCwDefReplaces = AccessTools.Field(tGemDef, "Replaces");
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
            if (tBoard != null) { mCwWhyNotFeed = AccessTools.Method(tBoard, "WhyNotFeed", new[] { tGemDef, tGemDef }); mCwSupports = AccessTools.Method(tBoard, "Supports", new[] { tGemDef, tGemDef }); fCwGbCells = AccessTools.Field(tBoard, "Cells"); }
            mCwState = tPlayer != null ? AccessTools.PropertyGetter(tPlayer, "State") : null;
            if (tState != null) { mCwAt = AccessTools.Method(tState, "At", new[] { typeof(string) }); mCwIsOpenCell = AccessTools.Method(tState, "IsOpen", new[] { typeof(string) }); }
            fCwCellId = tCell != null ? AccessTools.Field(tCell, "Id") : null;
            mCwOnItem = tGrants != null ? AccessTools.Method(tGrants, "OnItem", new[] { tGemDef, typeof(Player), typeof(ItemDrop.ItemData) }) : null;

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
            cwCats = new object[CwKindNames.Length];
            for (int i = 0; i < CwKindNames.Length; i++) cwCats[i] = CwCatByName(CwKindNames[i]);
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
                   (mCwOnItem != null ? "" : ", Suitable ohne Techniken (PoV 7.0.2)") + keys;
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
                FieldInfo fFilled = AccessTools.Field(tDlg, "Filled");
                MethodInfo mOpened = AccessTools.Method(tDlg, "Opened", new[] { typeof(bool) });
                Type tWinBase = AccessTools.TypeByName("SeneaLUI.PovSkills.Window");
                fCwBridgeWant = tWinBase != null ? AccessTools.Field(tWinBase, "Want") : null;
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
            if (ZInput.GetButtonDown("JoyTabLeft")) CwStepCat(-1);
            else if (ZInput.GetButtonDown("JoyTabRight")) CwStepCat(1);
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
                cwKind = -1; cwElem = -1; cwPage = 0; cwSel = -1; cwWords = null;
                cwSuitableTab = cwSuitable.Count > 0;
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
            cwDefs.Clear(); cwWhy.Clear(); cwHay.Clear(); cwLabel.Clear(); cwKinds.Clear(); cwElems.Clear();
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
                    cwHay.Add((mCwHayOf.Invoke(null, new object[] { def, level }) as string) ?? "");
                    int kinds = 0;
                    for (int k = 0; k < cwCats.Length; k++)
                        if (cwCats[k] != null && (bool)mCwIn.Invoke(null, new object[] { def, cwCats[k] })) kinds |= 1 << k;
                    cwKinds.Add(kinds);
                    cwElems.Add(CutPick.ElemsOf(Convert.ToInt64(mCwShownTags.Invoke(null, new object[] { def }))));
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

        static bool CwShown(int i)
        {
            if (!CutPick.Pass(cwKinds[i], cwElems[i], cwKind, cwElem)) return false;
            return cwWords == null || cwWords.Length == 0 || (bool)mCwMatches.Invoke(null, new object[] { cwHay[i], cwWords });
        }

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
                    fCwCanvas = AccessTools.Field(tCw, "canvas");
                    Type tClans = AccessTools.TypeByName("Clans.UI.ChatPanel");
                    fCwClansPanel = tClans != null ? AccessTools.Field(tClans, "instance") : null;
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

            var args = new object[] { t, new Vector2(16f, -54f), new Vector2(CwW - 32f, 30f), CwL("gem.cut.search", "Search gems: name, tag, text"),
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

            var catBox = CwRect("Categories", t, 16f, 96f, 210f, 496f);
            CwBox(gui, catBox);
            cwCats0 = catBox;
            cwElemBar = CwRect("Elements", t, CwGridX, 96f, CwGridW, 28f);
            var gridBox = CwRect("Grid", t, CwGridX, CwGridY, CwGridW, 462f);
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
                if (!string.IsNullOrEmpty(raw) && cwSuitableTab) cwSuitableTab = false; // Suche gilt fuer alle
                cwPage = 0;
                CwRefresh();
            }
            catch (Exception e) { Fail("Schleiffenster-Suche", e); }
        }

        static void CwPickCat(int kind, bool suitable) { cwKind = kind; cwSuitableTab = suitable; cwPage = 0; CwRefresh(); }
        static void CwPickElem(int elem) { cwElem = elem; cwPage = 0; CwRefresh(); }

        static void CwFlip(int d)
        {
            int n = cwPages != null ? cwPages.Count : 1;
            int p = Mathf.Clamp(cwPage + d, 0, Mathf.Max(0, n - 1));
            if (p == cwPage) return;
            cwPage = p;
            CwDrawPage();
        }

        static void CwStepCat(int d)
        {
            var order = new List<int>();
            if (cwSuitable.Count > 0) order.Add(-2);
            order.Add(-1);
            for (int k = 0; k < cwCats.Length; k++) if (CwCount(k, cwElem, false) > 0) order.Add(k);
            int cur = order.IndexOf(cwSuitableTab ? -2 : cwKind);
            int next = order[(Mathf.Max(0, cur) + d + order.Count) % order.Count];
            if (next == -2) CwPickCat(-1, true); else CwPickCat(next, false);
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

        static int CwCount(int kind, int elem, bool suitableOnly)
        {
            int n = 0;
            for (int i = 0; i < cwDefs.Count; i++)
            {
                if (suitableOnly && !cwSuitable.Contains(i)) continue;
                if (!CutPick.Pass(cwKinds[i], cwElems[i], kind, elem)) continue;
                if (cwWords != null && cwWords.Length > 0 && !(bool)mCwMatches.Invoke(null, new object[] { cwHay[i], cwWords })) continue;
                n++;
            }
            return n;
        }

        static void CwClear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i); if (c.name.StartsWith("PGE_")) UnityEngine.Object.Destroy(c.gameObject); } }

        static readonly Color CwRowOn = new Color(0.74f, 0.47f, 0.13f, 0.95f), CwRowOff = new Color(0f, 0f, 0f, 0f), CwChipOff = new Color(0.16f, 0.12f, 0.08f, 0.85f);

        static void CwRefresh()
        {
            if (cwPanel == null) return;
            // Kategorien links (leere weg, wie PoV)
            CwClear(cwCats0);
            float y = 8f;
            int suit = CwCount(-1, cwElem, true);
            if (cwSuitable.Count > 0) { CwCatRow(CwCatLabel(cwCatSuitable, "gem.cutwin.suitable", "Suitable"), suit, cwSuitableTab, y, -1, true); y += 34f; }
            CwCatRow(CwCatLabel(cwCatAll, "gem.cutwin.all", "All"), CwCount(-1, cwElem, false), !cwSuitableTab && cwKind < 0, y, -1, false); y += 34f;
            for (int k = 0; k < cwCats.Length; k++)
            {
                int n = CwCount(k, cwElem, false);
                if (n == 0 && cwKind != k) continue;
                CwCatRow(CwCatLabel(cwCats[k], null, CwKindNames[k]), n, !cwSuitableTab && cwKind == k, y, k, false);
                y += 34f;
            }
            // Element-Leiste
            CwClear(cwElemBar);
            float x = 0f, cw = CwGridW / (CutPick.ElemTags.Length + 1);
            CwChip(CwL("gem.cutwin.anyelem", "Any element"), cwElem < 0, true, x, cw, -1); x += cw;
            for (int e = 0; e < CutPick.ElemTags.Length; e++)
            {
                int n = cwSuitableTab ? CwCount(-1, e, true) : CwCount(cwKind, e, false);
                CwChip(CwElemName(e) + "  " + n, cwElem == e, n > 0 || cwElem == e, x, cw, e);
                x += cw;
            }
            // Seiten
            cwPageHeads = new List<string>();
            cwPageSections = new List<List<int>>();
            if (cwSuitableTab)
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
            CwDrawRaise();
            CwDrawPage();
        }

        static string CwCatLabel(object cat, string id, string en)
        {
            if (cat != null) { try { return (string)mCwCatName.Invoke(null, new[] { cat }); } catch (Exception) { } }
            return id != null ? CwL(id, en) : en;
        }

        static string CwElemName(int e)
        {
            if (mCwTagWords != null && tCwTag != null)
            {
                try { var s = mCwTagWords.Invoke(null, new[] { Enum.ToObject(tCwTag, CutPick.ElemTags[e]) }) as string; if (!string.IsNullOrEmpty(s)) return s; }
                catch (Exception) { }
            }
            return CutPick.ElemWords[e];
        }

        static void CwCatRow(string label, int count, bool on, float y, int kind, bool suitable)
        {
            int k = kind; bool s = suitable;
            var row = CwFlat(cwCats0, "PGE_Cat", 6f, y, 198f, 30f, on ? CwRowOn : CwRowOff, delegate { CwPickCat(k, s); });
            CwText(row.transform, label, 10f, 0f, 140f, 30f, 16f, TextAlignmentOptions.MidlineLeft, 1);
            var c = CwText(row.transform, count.ToString(), 140f, 0f, 50f, 30f, 13f, TextAlignmentOptions.MidlineRight, 2);
            if (c != null && !cwThemed) c.color = new Color(0.85f, 0.78f, 0.62f, 0.8f);
            CwSkinFlat(row, on ? CutSkin.El.RowOn : CutSkin.El.Row, true); // 2.0.8
        }

        static void CwChip(string label, bool on, bool usable, float x, float w, int elem)
        {
            int e = elem;
            var chip = CwFlat(cwElemBar, "PGE_Elem", x + 2f, 0f, w - 4f, 28f, on ? CwRowOn : CwChipOff, usable ? (Action)delegate { CwPickElem(e); } : null);
            var t = CwText(chip.transform, label, 2f, 0f, w - 8f, 28f, 13f, TextAlignmentOptions.Center, 1);
            CwSkinFlat(chip, on ? CutSkin.El.ChipOn : CutSkin.El.Chip, usable); // 2.0.8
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

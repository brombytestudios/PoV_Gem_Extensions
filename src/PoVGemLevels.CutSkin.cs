// PoV Gem Extensions 2.0.8: Schleiffenster in SeneaL-Optik (Spieltest 05.12.2026, Wortlaut des Nutzers: "Uncut Gem Fenster OK aber
// nicht im Seneal UI Style. Das muss geaendert werden bzw es muss wenn seneal installiert ist ins Seneal UI wechseln.").
// - Mit SeneaL API und Theme-Anbieter (SeneaL UI): Rahmen, Flaechen, Knoepfe, Reiter, Zeilen, Suchfeld, Schriften und Farben aus
//   SeneaL.API.Themes (Sprite(ThemePart), Font(ThemeFont), TryColor(ThemeColor), PixelsPerUnit, Changed). Ohne SeneaL: PoVs Holz-Look.
// - Nur Reflection: kein Verweis beim Bau, keine Abhaengigkeit beim Laden (Hexium fuehrt SeneaL nur optional). Fehlt ein Teil oder
//   wirft SeneaL, bleibt das betroffene Element in PoVs Look.
// - Theme-Wechsel (Themes.Changed) baut das Fenster beim naechsten Oeffnen neu.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Senfdeckel.PoVGemLevels
{
    // Zuordnung Fenster-Element -> SeneaL-Theme-Teil (Namen wie SeneaL.API.ThemePart/ThemeFont/ThemeColor 1.2.0; offline geprueft).
    internal static class CutSkin
    {
        internal enum El { Window, Box, Button, Primary, Tile, Row, RowOn, Chip, ChipOn, Field }

        internal static string PartOf(El e)
        {
            switch (e)
            {
                case El.Window: return "Window";
                case El.Box: return "Inner";
                case El.Primary: return "Primary";
                case El.Tile: return "Card";
                case El.Row: return "Row";
                case El.RowOn: return "RowOn";
                case El.Chip: return "Tab";
                case El.ChipOn: return "TabOn";
                case El.Field: return "Field";
                default: return "Button";
            }
        }

        // Sprite fuer Maus darueber / Fokus (null = keiner)
        internal static string HoverOf(El e)
        {
            switch (e)
            {
                case El.Button: case El.Tile: return "ButtonHover";
                case El.Primary: return "PrimaryHover";
                case El.Row: case El.RowOn: return "RowHover";
                case El.Chip: return "TabHover";
                case El.Field: return "FieldFocus";
                default: return null;
            }
        }

        // PoVs GemBoardLook.Text: Header 0, Name 1, Body 2, Accent 3
        internal static string FontOf(int kind) { return kind == 0 ? "Title" : kind == 1 || kind == 3 ? "Strong" : "Body"; }
        internal static string ColorOf(int kind) { return kind == 2 ? "Muted" : kind == 3 ? "Accent" : "Text"; }

        internal static readonly string[] Parts = { "Window", "Inner", "Card", "Button", "ButtonHover", "Primary", "PrimaryHover", "Field",
                                                    "FieldFocus", "Row", "RowHover", "RowOn", "Tab", "TabHover", "TabOn" };
        internal static readonly string[] Fonts = { "Body", "Strong", "Title" };
        internal static readonly string[] Colors = { "Text", "Muted", "Accent", "OnPrimary", "Shade" };
    }

    public partial class PoVGemLevelsPlugin
    {
        static bool cwSkinBound, cwSkinHooked, cwSkinDirty, cwThemed;
        static MethodInfo mSnHas, mSnSprite, mSnFont, mSnColor;
        static PropertyInfo pSnProvider, pSnPpu;
        static Type tSnPart, tSnFont, tSnColor;
        static float cwSkinMult = 1f;
        static readonly Dictionary<string, Sprite> cwSkinSprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, TMP_FontAsset> cwSkinFonts = new Dictionary<string, TMP_FontAsset>();
        static readonly Dictionary<string, Color> cwSkinColors = new Dictionary<string, Color>();

        static void CwSkinBind()
        {
            if (cwSkinBound) return;
            cwSkinBound = true;
            Type tApi = AccessTools.TypeByName("SeneaL.API.Api"), tThemes = AccessTools.TypeByName("SeneaL.API.Themes");
            if (tApi == null || tThemes == null) return;
            tSnPart = AccessTools.TypeByName("SeneaL.API.ThemePart");
            tSnFont = AccessTools.TypeByName("SeneaL.API.ThemeFont");
            tSnColor = AccessTools.TypeByName("SeneaL.API.ThemeColor");
            mSnHas = AccessTools.Method(tApi, "Has", new[] { typeof(string) });
            pSnProvider = AccessTools.Property(tThemes, "HasProvider");
            pSnPpu = AccessTools.Property(tThemes, "PixelsPerUnit");
            if (tSnPart != null) mSnSprite = AccessTools.Method(tThemes, "Sprite", new[] { tSnPart });
            if (tSnFont != null) mSnFont = AccessTools.Method(tThemes, "Font", new[] { tSnFont });
            if (tSnColor != null) mSnColor = AccessTools.Method(tThemes, "TryColor", new[] { tSnColor, typeof(Color).MakeByRefType() });
            try
            {
                EventInfo ev = tThemes.GetEvent("Changed", BindingFlags.Public | BindingFlags.Static);
                if (ev != null) { ev.AddEventHandler(null, (Action)delegate { cwSkinDirty = true; }); cwSkinHooked = true; }
            }
            catch (Exception e) { log.LogWarning("SeneaL-Theme: Changed nicht abonnierbar (" + e.Message + "), Wechsel erst nach Neustart."); }
            log.LogInfo("Schleiffenster: SeneaL API gefunden, Theme " + (mSnSprite != null && mSnFont != null && mSnColor != null ? "lesbar" : "unvollstaendig") +
                        (cwSkinHooked ? ", folgt Theme-Wechseln." : "."));
        }

        // Theme jetzt nutzbar? (SeneaL API mit Feature "theme" und Anbieter, z. B. SeneaL UI)
        static bool CwThemeOn()
        {
            try
            {
                CwSkinBind();
                if (mSnHas == null || pSnProvider == null || mSnSprite == null) return false;
                return (bool)mSnHas.Invoke(null, new object[] { "theme" }) && (bool)pSnProvider.GetValue(null, null);
            }
            catch (Exception e) { WarnSkin(e); return false; }
        }

        static bool skinWarned;
        static void WarnSkin(Exception e)
        {
            if (skinWarned) return;
            skinWarned = true;
            log.LogWarning("Schleiffenster: SeneaL-Theme nicht lesbar, PoV-Look bleibt (" + (e.InnerException ?? e).Message + ").");
        }

        // Theme fuer einen Aufbau laden (Sprites, Schriften, Farben, Pixel-Masstab fuer 9-Slice)
        static void CwSkinLoad(Canvas canvas)
        {
            cwSkinSprites.Clear(); cwSkinFonts.Clear(); cwSkinColors.Clear();
            cwSkinDirty = false;
            cwThemed = CwThemeOn();
            if (!cwThemed) return;
            try
            {
                foreach (string p in CutSkin.Parts)
                {
                    var s = mSnSprite.Invoke(null, new[] { Enum.Parse(tSnPart, p) }) as Sprite;
                    if (s != null) cwSkinSprites[p] = s;
                }
                if (mSnFont != null)
                    foreach (string f in CutSkin.Fonts)
                    {
                        var fa = mSnFont.Invoke(null, new[] { Enum.Parse(tSnFont, f) }) as TMP_FontAsset;
                        if (fa != null) cwSkinFonts[f] = fa;
                    }
                if (mSnColor != null)
                    foreach (string c in CutSkin.Colors)
                    {
                        var args = new object[] { Enum.Parse(tSnColor, c), Color.white };
                        if ((bool)mSnColor.Invoke(null, args)) cwSkinColors[c] = (Color)args[1];
                    }
                float ppu = pSnPpu != null ? Convert.ToSingle(pSnPpu.GetValue(null, null)) : 0f;
                cwSkinMult = canvas != null && ppu > 0f ? canvas.referencePixelsPerUnit / ppu : 1f;
                if (!cwSkinSprites.ContainsKey("Window")) cwThemed = false; // ohne Fensterrahmen lieber ganz PoV
            }
            catch (Exception e) { WarnSkin(e); cwThemed = false; }
        }

        static Color CwSkinColor(string name, Color fallback)
        {
            Color c;
            return cwSkinColors.TryGetValue(name, out c) ? c : fallback;
        }

        // Bild mit Theme-Teil belegen (9-Slice); false = Teil fehlt, Aufrufer behaelt PoVs Look
        static bool CwSkinImage(Image img, string part)
        {
            Sprite s;
            if (img == null || part == null || !cwSkinSprites.TryGetValue(part, out s)) return false;
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = cwSkinMult;
            img.color = Color.white;
            return true;
        }

        // Fensterrahmen: SeneaLs Window-Sprite ist halbtransparent (Spielansicht 05.12.: Inventar, Crafting und Chat schienen durch).
        // Darum wie PoVs Holz ("Opaque underlay") eine deckende Unterlage, etwas eingerueckt unter den runden Ecken, darueber der Rahmen.
        static bool CwSkinWindow(RectTransform pr)
        {
            if (!cwThemed || !cwSkinSprites.ContainsKey("Window")) return false;
            var under = CwRect("SkinUnder", pr, 0f, 0f, 10f, 10f);
            under.anchorMin = Vector2.zero; under.anchorMax = Vector2.one; under.pivot = new Vector2(0.5f, 0.5f);
            under.offsetMin = new Vector2(6f, 6f); under.offsetMax = new Vector2(-6f, -6f);
            var ui = under.gameObject.AddComponent<Image>();
            ui.raycastTarget = false;
            Color sh = CwSkinColor("Shade", new Color(0.07f, 0.06f, 0.05f, 1f));
            ui.color = new Color(sh.r, sh.g, sh.b, 1f);
            var frame = CwRect("SkinFrame", pr, 0f, 0f, 10f, 10f);
            frame.anchorMin = Vector2.zero; frame.anchorMax = Vector2.one; frame.pivot = new Vector2(0.5f, 0.5f);
            frame.offsetMin = Vector2.zero; frame.offsetMax = Vector2.zero;
            var fi = frame.gameObject.AddComponent<Image>();
            fi.raycastTarget = false;
            return CwSkinImage(fi, "Window");
        }

        static void CwSkinHover(Selectable b, string hover)
        {
            Sprite s;
            if (b == null || hover == null || !cwSkinSprites.TryGetValue(hover, out s)) return;
            b.transition = Selectable.Transition.SpriteSwap;
            var ss = new SpriteState();
            ss.highlightedSprite = s; ss.pressedSprite = s; ss.selectedSprite = s;
            b.spriteState = ss;
        }

        // 2.3.4 (Client-Log des Nutzers, Version 2.0.0, 07.12.2026: 7980 Unity-Warnungen "The character used for Ellipsis is not available
        // in font asset [SeneaLUI Alegreya-SemiBold.ttf]"): PoVs Label-Fabrik (GemCutWindow.Label) setzt fuer jeden Text den Ueberlauf
        // "Ellipsis". SeneaLs Schriften haben das Zeichen U+2026 nicht; TextMeshPro schaltet dann je Text beim ersten Setzen auf
        // "Truncate" und schreibt eine Warnung (TextMeshProUGUI.SetArraySizes). Reiter, Trefferzahl, Chips und "Clear filters" entstehen
        // bei jedem Neuzeichnen neu: 35 Warnungen je Oeffnen, Reiter, Chip und Suchbuchstabe. Darum bekommt ein Text mit SeneaLs
        // Schrift gleich "Truncate": dasselbe Bild wie bisher, ohne Warnung. Jede Schriftzuweisung des Fensters laeuft hier durch.
        static void CwSkinFont(TMP_Text t, TMP_FontAsset f)
        {
            if (t == null || f == null) return;
            t.font = f;
            if (t.overflowMode == TextOverflowModes.Ellipsis) t.overflowMode = TextOverflowModes.Truncate;
        }

        static void CwSkinText(TMP_Text t, int kind)
        {
            if (!cwThemed || t == null) return;
            TMP_FontAsset f;
            if (cwSkinFonts.TryGetValue(CutSkin.FontOf(kind), out f)) CwSkinFont(t, f);
            t.color = CwSkinColor(CutSkin.ColorOf(kind), t.color);
        }

        // PoV-Knopf (Image + Button + Text) in Theme-Optik
        static void CwSkinButton(GameObject go, CutSkin.El el)
        {
            if (!cwThemed || go == null) return;
            try
            {
                var b = go.GetComponent<Button>();
                var img = b != null && b.targetGraphic is Image ? (Image)b.targetGraphic : go.GetComponent<Image>();
                if (!CwSkinImage(img, CutSkin.PartOf(el))) return;
                CwSkinHover(b, CutSkin.HoverOf(el));
                var label = go.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    TMP_FontAsset f;
                    if (cwSkinFonts.TryGetValue(el == CutSkin.El.Tile ? "Body" : "Strong", out f)) CwSkinFont(label, f);
                    label.color = el == CutSkin.El.Primary ? CwSkinColor("OnPrimary", Color.white) : CwSkinColor("Text", label.color);
                }
            }
            catch (Exception e) { WarnSkin(e); }
        }

        // Flaeche (Kategorie-Zeile, Element-Reiter) in Theme-Optik
        static void CwSkinFlat(Image img, CutSkin.El el, bool usable)
        {
            if (!cwThemed || img == null) return;
            if (!CwSkinImage(img, CutSkin.PartOf(el))) return;
            img.raycastTarget = true;
            if (usable) CwSkinHover(img.GetComponent<Button>(), CutSkin.HoverOf(el));
            foreach (var t in img.GetComponentsInChildren<TMP_Text>(true))
                if (el == CutSkin.El.RowOn || el == CutSkin.El.ChipOn) t.color = CwSkinColor("Text", t.color);
        }

        // Suchfeld (PoVs MakeSearchField) in Theme-Optik
        static void CwSkinField(TMP_InputField f)
        {
            if (!cwThemed || f == null) return;
            try
            {
                var img = f.targetGraphic as Image ?? f.GetComponent<Image>();
                if (CwSkinImage(img, "Field")) CwSkinHover(f, "FieldFocus");
                TMP_FontAsset body;
                bool hasBody = cwSkinFonts.TryGetValue("Body", out body);
                if (f.textComponent != null) { if (hasBody) CwSkinFont(f.textComponent, body); f.textComponent.color = CwSkinColor("Text", f.textComponent.color); }
                var ph = f.placeholder as TMP_Text;
                if (ph != null) { if (hasBody) CwSkinFont(ph, body); ph.color = CwSkinColor("Muted", ph.color); }
            }
            catch (Exception e) { WarnSkin(e); }
        }
    }
}

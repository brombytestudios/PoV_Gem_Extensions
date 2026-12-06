// PoV Gem Extensions 2.0.9: Tastensperre fuer das Suchfeld des Schleiffensters (Auftrag des Hauptchats nach dem Spieltest 05.12.2026,
// Nutzer: "wenn ich in der suche I eingebe geht das inventar zu").
// Ursache (IL und Config belegt): AdventureBackpacks liest "Open Backpack = I" selbst (ZInput, KeyboardShortcut, UnityEngine.Input) und
// schliesst bei "Close Inventory = true" Rucksack und Inventar. Als Texteingabe kennt es nur TextInput.IsVisible
// (InventoryGuiPatches.CheckForTextInput). PoVs BagUpdate haelt nur Valheims eigenes Schliessen auf (m_shownFrames). Weitere Mods lesen
// Buchstaben ebenso an Valheims Pruefungen vorbei (PoV: Sort bag K, Stack nearby L, Reload R, Fenster P; SeneaL Z/X/C; Cuisine Q/G ...).
// Loesung, nur solange unser Suchfeld den Fokus hat (CwTyping):
//  - TextInput.IsVisible meldet true: Valheims Signal "Texteingabe offen" (Player- und PlayerController.TakeInput, Minimap, Menu,
//    Chat oeffnen) und die Pruefung, die AdventureBackpacks und andere Mods machen.
//  - Keine Taste fuer das Spiel: ZInput.Get{Button,Key}{Down,,Up}, BepInEx-Eingabe (UnityInput, darueber KeyboardShortcut) und
//    UnityEngine.Input.GetKey* melden false. Es bleiben nur Esc, Umschalt/Strg/Alt/AltGr/Win und die Maustasten.
//  - PoVs eigene Tastenabfrage (Plugin.Pressed, Gear.Keys.Pressed) meldet false.
//  - Esc/Enter wie in PoVs Suchfeld (TreeSearchInput.EscapeKey/FinishEditing): Esc leert die Suche und verlaesst das Feld, PoVs
//    BagUpdate laesst das Inventar offen (escFrame); das naechste Esc schliesst das Fenster. Enter verlaesst das Feld, die Suche bleibt.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    // Reines Modell (offline getestet): welche Tasten beim Tippen fuers Spiel bleiben
    internal static class CutKeys
    {
        // KeyCode: Escape 27, RightShift 303 ... AltGr 313 (Umschalt, Strg, Alt, Cmd, Win, AltGr), Mouse0 323 ... Mouse6 329
        internal static bool Passes(int key) { return key == 27 || (key >= 303 && key <= 313) || (key >= 323 && key <= 329); }

        internal static readonly string[] ButtonReads = { "GetButtonDown", "GetButton", "GetButtonUp" };
        internal static readonly string[] KeyReads = { "GetKeyDown", "GetKey", "GetKeyUp" };
        internal static readonly string[] BepInExInputs = { "BepInEx.LegacyInputSystem", "BepInEx.NewInputSystem" };
    }

    public partial class PoVGemLevelsPlugin
    {
        static FieldInfo fCwEscFrame, fCwSearchEsc, fCwSearchFinish;
        static MethodInfo mCwSearchClear, mCwSearchBlur;

        internal static bool CwTyping { get { return cwActive && cwSearch != null && cwSearch.isFocused; } }

        static string BindCutKeys(Harmony harmony)
        {
            fCwEscFrame = AccessTools.Field(tCw, "escFrame");
            if (tCwTreeSearch != null)
            {
                fCwSearchEsc = AccessTools.Field(tCwTreeSearch, "EscapeKey");
                fCwSearchFinish = AccessTools.Field(tCwTreeSearch, "FinishEditing");
                mCwSearchClear = AccessTools.Method(tCwTreeSearch, "ClearQuery", Type.EmptyTypes);
                mCwSearchBlur = AccessTools.Method(tCwTreeSearch, "Blur", Type.EmptyTypes);
                if (fCwSearchEsc != null && fCwSearchEsc.FieldType != typeof(Action)) fCwSearchEsc = null;
                if (fCwSearchFinish != null && fCwSearchFinish.FieldType != typeof(Action<bool>)) fCwSearchFinish = null;
            }
            var got = new List<string>();
            if (CwKeyPatch(harmony, AccessTools.Method(typeof(TextInput), "IsVisible", Type.EmptyTypes), "CwKeyTextInput") > 0) got.Add("TextInput");
            int n = 0;
            foreach (string b in CutKeys.ButtonReads) n += CwKeyPatch(harmony, AccessTools.Method(typeof(ZInput), b, new[] { typeof(string) }), "CwKeyButton");
            foreach (string k in CutKeys.KeyReads) n += CwKeyPatch(harmony, AccessTools.Method(typeof(ZInput), k, new[] { typeof(KeyCode), typeof(bool) }), "CwKeyCode");
            got.Add("ZInput " + n + "/6");
            n = 0;
            foreach (string tn in CutKeys.BepInExInputs)
            {
                Type t = AccessTools.TypeByName(tn);
                if (t == null) continue;
                foreach (string k in CutKeys.KeyReads) n += CwKeyPatch(harmony, AccessTools.Method(t, k, new[] { typeof(KeyCode) }), "CwKeyCode");
            }
            if (n == 0) // aeltere BepInEx-Fassung: wenigstens die Tastenkuerzel
                foreach (string k in new[] { "IsDown", "IsPressed", "IsUp" }) n += CwKeyPatch(harmony, AccessTools.Method(typeof(KeyboardShortcut), k, Type.EmptyTypes), "CwKeyFalse");
            got.Add("BepInEx " + n);
            n = 0;
            foreach (string k in CutKeys.KeyReads) n += CwKeyPatch(harmony, AccessTools.Method(typeof(Input), k, new[] { typeof(KeyCode) }), "CwKeyCode");
            got.Add("Input " + n + "/3");
            n = 0;
            Type tPlug = AccessTools.TypeByName("PassiveTree.Plugin"), tKeys = AccessTools.TypeByName("PassiveTree.Gear.Keys");
            if (tPlug != null) n += CwKeyPatch(harmony, AccessTools.Method(tPlug, "Pressed", new[] { typeof(ConfigEntry<KeyboardShortcut>) }), "CwKeyFalse");
            if (tKeys != null) n += CwKeyPatch(harmony, AccessTools.Method(tKeys, "Pressed", new[] { typeof(KeyboardShortcut) }), "CwKeyFalse");
            got.Add("PoV " + n + "/2");
            bool esc = fCwEscFrame != null && fCwSearchEsc != null && fCwSearchFinish != null;
            return "Suchfeld-Tastensperre: " + string.Join(", ", got.ToArray()) + (esc ? "; Esc/Enter wie PoV" : "; Esc/Enter OHNE PoV-Verhalten");
        }

        static int CwKeyPatch(Harmony harmony, MethodInfo target, string postfix)
        {
            if (target == null) return 0;
            try { harmony.Patch(target, postfix: Hm(postfix)); return 1; }
            catch (Exception e)
            {
                WarnOnce("cwkey-" + target.DeclaringType.FullName + "." + target.Name,
                         "Suchfeld-Tastensperre: " + target.DeclaringType.Name + "." + target.Name + " nicht gepatcht (" + e.Message + ")");
                return 0;
            }
        }

        // Postfixe: nur wenn eine Taste gemeldet wird (bzw. TextInput zu ist) und unser Feld den Fokus hat
        static void CwKeyTextInput(ref bool __result) { if (!__result && CwTyping) __result = true; }
        static void CwKeyButton(ref bool __result) { if (__result && CwTyping) __result = false; }
        static void CwKeyCode(KeyCode __0, ref bool __result) { if (__result && CwTyping && !CutKeys.Passes((int)__0)) __result = false; }
        static void CwKeyFalse(ref bool __result) { if (__result && CwTyping) __result = false; }

        // Esc/Enter im Suchfeld wie PoVs eigenes Suchfeld (GemCutWindow.Fill: search.EscapeKey / search.FinishEditing)
        static void CwWireSearchKeys(UnityEngine.Object s)
        {
            if (s == null || fCwSearchEsc == null || fCwSearchFinish == null || !fCwSearchEsc.DeclaringType.IsInstanceOfType(s)) return;
            try
            {
                fCwSearchEsc.SetValue(s, (Action)CwSearchEscape);
                fCwSearchFinish.SetValue(s, (Action<bool>)CwSearchFinish);
            }
            catch (Exception e) { Fail("Schleiffenster-Suchfeld", e); }
        }

        static void CwSearchEscape() { CwMarkEsc(); }

        static void CwSearchFinish(bool cancel)
        {
            try
            {
                if (cancel)
                {
                    CwMarkEsc();
                    if (cwSearch != null && !string.IsNullOrEmpty(cwSearch.text))
                    {
                        if (mCwSearchClear != null) mCwSearchClear.Invoke(cwSearch, null); else cwSearch.text = "";
                    }
                }
                if (cwSearch != null)
                {
                    if (mCwSearchBlur != null) mCwSearchBlur.Invoke(cwSearch, null); else cwSearch.DeactivateInputField();
                }
            }
            catch (Exception e) { Fail("Schleiffenster-Suchfeld", e); }
        }

        static void CwMarkEsc()
        {
            try { if (fCwEscFrame != null && cwPov != null) fCwEscFrame.SetValue(cwPov, Time.frameCount); }
            catch (Exception) { }
        }
    }
}

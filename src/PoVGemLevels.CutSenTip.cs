// PoV Gem Extensions 2.0.9: Mit SeneaL UI zeigen Kacheln und Heben-Knoepfe SeneaLs Item-Tooltip wie im Inventar (Kopf mit Icon, Name
// und Typ, Zeilen Weight/Quality/Tags/Replaces/Requires/Level/Capacity, Text, "Compatible supports (n)"), und die Kacheln tragen SeneaLs
// Slot (Hintergrund, Rahmen, Seltenheit, Stufe). Wunsch des Nutzers nach dem Spieltest 05.12.2026 (Screenshot 43 = SeneaLs Tooltip).
// - Nur Reflection: SeneaLUI.Components.Tooltip.Bind(rt, Func<Tip>, rt), SeneaLUI.Inv.Tips.ForItem(item, Tips.Info, false, -1)
//   (Info = ohne Tasten-Hinweise), SeneaLUI.Components.Slot(host, ...).Set(item). Keine Bau-Abhaengigkeit.
// - Ohne SeneaL UI, bei ausgeschaltetem SeneaL (Plugin.Active) oder wenn etwas fehlt: PoVs Tooltip und PoVs Kachel wie bisher.
// - SeneaL haengt seinen Tooltip jedes Frame an den Inventar-Canvas (Tooltip.Attach). Der liegt unter unserem Fenster (PoVs Canvas,
//   Sortierung 630 bzw. 901 ueber dem Chat). Solange unser Fenster offen ist, bekommt Tooltip._root ein eigenes Canvas eine Stufe
//   darueber; beim Schliessen wird es wieder entfernt.
using System;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        static bool senBound, senTipOk, senSlotOk;
        static FieldInfo fSenActive, fSenRoot;
        static MethodInfo mSenBind, mSenHide, mSenSlotSet, mSenSlotHover;
        static ConstructorInfo cSenSlot;
        static Func<ItemDrop.ItemData, Delegate> senTipOf;
        static Canvas senTipCanvas;

        static void SenBind()
        {
            if (senBound) return;
            senBound = true;
            try
            {
                Type tTooltip = AccessTools.TypeByName("SeneaLUI.Components.Tooltip"), tTips = AccessTools.TypeByName("SeneaLUI.Inv.Tips");
                Type tTip = AccessTools.TypeByName("SeneaLUI.Components.Tip"), tSlot = AccessTools.TypeByName("SeneaLUI.Components.Slot");
                Type tPlug = AccessTools.TypeByName("SeneaLUI.Plugin");
                if (tTooltip == null && tSlot == null) return; // kein SeneaL UI
                fSenActive = tPlug != null ? PovField(tPlug, "Active") : null;
                if (fSenActive != null && (!fSenActive.IsStatic || fSenActive.FieldType != typeof(bool))) fSenActive = null;
                if (tTooltip != null && tTips != null && tTip != null)
                {
                    Type fn = typeof(Func<>).MakeGenericType(tTip);
                    mSenBind = AccessTools.Method(tTooltip, "Bind", new[] { typeof(RectTransform), fn, typeof(RectTransform) });
                    mSenHide = AccessTools.Method(tTooltip, "Hide", Type.EmptyTypes);
                    fSenRoot = PovField(tTooltip, "_root");
                    MethodInfo forItem = AccessTools.Method(tTips, "ForItem", new[] { typeof(ItemDrop.ItemData), typeof(int), typeof(bool), typeof(int) });
                    if (mSenBind != null && forItem != null && forItem.ReturnType == tTip && fSenRoot != null && fSenRoot.FieldType == typeof(RectTransform))
                    {
                        int ctx = SenConst(tTips, "Info", 4);
                        var item = Expression.Parameter(typeof(ItemDrop.ItemData), "item");
                        var inner = Expression.Lambda(fn, Expression.Call(forItem, item, Expression.Constant(ctx), Expression.Constant(false), Expression.Constant(-1)));
                        senTipOf = Expression.Lambda<Func<ItemDrop.ItemData, Delegate>>(Expression.Convert(inner, typeof(Delegate)), item).Compile();
                        senTipOk = true;
                    }
                }
                if (tSlot != null)
                {
                    cSenSlot = tSlot.GetConstructor(new[] { typeof(RectTransform), typeof(int), typeof(int), typeof(string), typeof(bool), typeof(bool), typeof(bool) });
                    mSenSlotSet = AccessTools.Method(tSlot, "Set", new[] { typeof(ItemDrop.ItemData) });
                    mSenSlotHover = AccessTools.Method(tSlot, "SetHover", new[] { typeof(bool) });
                    senSlotOk = cSenSlot != null && mSenSlotSet != null;
                }
                log.LogInfo("Schleiffenster: SeneaL UI gefunden, Item-Tooltip " + (senTipOk ? "von SeneaL" : "von PoV (SeneaL-Tooltip passt nicht)") +
                            ", Kacheln " + (senSlotOk ? "als SeneaL-Slot (mit SeneaL-Theme)" : "wie bisher") + ".");
                SenBindHold();
            }
            catch (Exception e)
            {
                senTipOk = senSlotOk = false;
                WarnOnce("sen-tip", "Schleiffenster: SeneaL-Tooltip/Slot nicht nutzbar, PoVs Tooltip bleibt (" + e.Message + ").");
            }
        }

        // 2.3.6: Die SeneaL PoV Bridge haelt ab ihrem Testbau fuer PoV 7.3.0 einen Tooltip fest, solange Alt gedrueckt ist, und kann ihn
        // anpinnen (TooltipLinks). Ein gehaltener Tooltip bleibt beim Verlassen der Kachel stehen und nimmt Mausklicks an
        // (CanvasGroup.blocksRaycasts); im Schleiffenster liegt er ueber unserem Fenster und damit ueber Kacheln, die man anklicken
        // will. Alles Halten haengt an TooltipLinks.Holding (ShowPrefix, ExitPrefix und der Tick fragen nur dort; der Tick pinnt bei
        // true und loest bei false). Solange das Schleiffenster offen ist, sagt Holding deshalb "nein": der Tooltip verhaelt sich
        // wie ohne Alt (folgt der Maus, schluckt keine Klicks, kein Pin), ein vorher gepinnter wird vom Tick der Bridge geloest.
        // Aeltere Bridges (bis 4.9.0) haben TooltipLinks nicht; dann ist nichts zu tun.
        static bool senHoldBound, senHoldOk;
        static int senHoldDiagFrame = -1;

        static void SenBindHold()
        {
            if (senHoldBound) return;
            senHoldBound = true;
            try
            {
                Type tLinks = AccessTools.TypeByName("SeneaLUI.PovSkills.TooltipLinks");
                if (tLinks == null) return; // Bridge ohne Alt/Pin
                MethodInfo holding = tLinks.GetMethod("get_Holding", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                                                      Type.EmptyTypes, null);
                if (holding == null || holding.ReturnType != typeof(bool) || povHarmony == null)
                {
                    log.LogWarning("Schleiffenster: Alt/Pin-Tooltip der Bridge gefunden, aber TooltipLinks.Holding passt nicht. Ein mit Alt " +
                                   "gehaltener oder gepinnter Tooltip kann Kacheln ueberdecken und Klicks schlucken.");
                    return;
                }
                povHarmony.Patch(holding, null, Hm("SenHoldingPostfix"));
                senHoldOk = true;
                log.LogInfo("Schleiffenster: Alt/Pin-Tooltip der Bridge gefunden. Solange das Schleiffenster offen ist, wird kein Tooltip " +
                            "gehalten oder gepinnt (Kacheln bleiben frei und klickbar).");
            }
            catch (Exception e)
            {
                senHoldOk = false;
                log.LogWarning("Schleiffenster: Alt/Pin-Tooltip der Bridge nicht gebunden (" + (e.InnerException ?? e).Message + "). Ein mit Alt " +
                               "gehaltener oder gepinnter Tooltip kann Kacheln ueberdecken und Klicks schlucken.");
            }
        }

        // Rein (offline getestet)
        internal static bool HoldAllowed(bool holding, bool cutWindowOpen) { return holding && !cutWindowOpen; }

        static void SenHoldingPostfix(ref bool __result)
        {
            if (!__result || !senHoldOk || HoldAllowed(__result, cwActive)) return;
            __result = false;
            if (senHoldDiagFrame == cwOpenedFrame) return; // eine Zeile je Oeffnen des Fensters
            senHoldDiagFrame = cwOpenedFrame;
            log.LogInfo("[Gem-Diag] Schleiffenster: Tooltip nicht gehalten (Alt oder Pin der Bridge), Kacheln bleiben frei und klickbar");
        }

        static int SenConst(Type t, string name, int fallback)
        {
            FieldInfo f = PovField(t, name);
            try { return f == null ? fallback : Convert.ToInt32(f.IsLiteral ? f.GetRawConstantValue() : f.GetValue(null)); }
            catch (Exception) { return fallback; }
        }

        static bool SenOn
        {
            get
            {
                SenBind();
                try { return fSenActive == null || (bool)fSenActive.GetValue(null); }
                catch (Exception) { return false; }
            }
        }

        // Tooltip an Kachel bzw. Heben-Knopf: SeneaL, sonst PoV
        static void CwBindTip(GameObject go, ItemDrop.ItemData item)
        {
            if (go == null || item == null) return;
            if (senTipOk && SenOn)
            {
                try
                {
                    var rt = go.GetComponent<RectTransform>();
                    mSenBind.Invoke(null, new object[] { rt, senTipOf(item), rt });
                    return;
                }
                catch (Exception e)
                {
                    senTipOk = false;
                    WarnOnce("sen-tip-bind", "Schleiffenster: SeneaL-Tooltip nicht nutzbar, PoVs Tooltip bleibt (" + (e.InnerException ?? e).Message + ").");
                }
            }
            if (mCwTip != null) { try { mCwTip.Invoke(null, new object[] { go, item }); } catch (Exception) { } }
        }

        // Kachel als SeneaL-Slot: Hintergrund, Rahmen, Seltenheit, Stufe von SeneaL; unser Icon bleibt oben, der Name unten
        static bool CwSenSlot(GameObject b, ItemDrop.ItemData item)
        {
            if (!senSlotOk || !cwThemed || b == null || item == null || !SenOn) return false;
            try
            {
                var rt = b.GetComponent<RectTransform>();
                object slot = cSenSlot.Invoke(new object[] { rt, (int)CwCell, 56, null, false, false, false });
                mSenSlotSet.Invoke(slot, new object[] { item });
                var btn = b.GetComponent<Button>();
                var img = btn != null && btn.targetGraphic is Image ? (Image)btn.targetGraphic : b.GetComponent<Image>();
                if (img != null) { img.sprite = null; img.color = new Color(0f, 0f, 0f, 0f); } // bleibt Klickflaeche
                if (btn != null) btn.transition = Selectable.Transition.None;
                if (mSenSlotHover != null)
                {
                    var ih = b.GetComponent<UIInputHandler>();
                    if (ih == null) ih = b.AddComponent<UIInputHandler>();
                    Action<UIInputHandler> en = ih.m_onPointerEnter, ex = ih.m_onPointerExit;
                    ih.m_onPointerEnter = h => { if (en != null) en(h); SenHover(slot, true); };
                    ih.m_onPointerExit = h => { if (ex != null) ex(h); SenHover(slot, false); };
                }
                return true;
            }
            catch (Exception e)
            {
                senSlotOk = false;
                WarnOnce("sen-slot", "Schleiffenster: SeneaL-Slot nicht nutzbar, Kacheln wie bisher (" + (e.InnerException ?? e).Message + ").");
                return false;
            }
        }

        static void SenHover(object slot, bool on)
        {
            try { mSenSlotHover.Invoke(slot, new object[] { on }); } catch (Exception) { }
        }

        // SeneaLs Tooltip ueber unser Fenster heben (bzw. zurueck). Das Canvas bleibt nach dem ersten Mal am Tooltip, ohne eigene
        // Sortierung (overrideSorting aus) zeichnet es wie vorher im Inventar-Canvas. Hatte SeneaL selbst schon ein Canvas dort,
        // bekommt es beim Schliessen seine Werte zurueck.
        static bool senTipCanvasOwn, senTipPrevOverride;
        static int senTipPrevOrder;

        static void CwSenTipLayer(bool open)
        {
            if (!senTipOk || fSenRoot == null) return;
            try
            {
                if (!open)
                {
                    CwSenTipHide();
                    if (senTipCanvas == null) return;
                    senTipCanvas.overrideSorting = senTipCanvasOwn ? false : senTipPrevOverride;
                    if (!senTipCanvasOwn) senTipCanvas.sortingOrder = senTipPrevOrder;
                    return;
                }
                var root = fSenRoot.GetValue(null) as RectTransform;
                var ours = fCwCanvas != null && cwPov != null ? fCwCanvas.GetValue(cwPov) as Canvas : null;
                if (root == null || ours == null) return;
                if (senTipCanvas == null || senTipCanvas.gameObject != root.gameObject)
                {
                    senTipCanvas = root.GetComponent<Canvas>();
                    senTipCanvasOwn = senTipCanvas == null;
                    if (senTipCanvasOwn) senTipCanvas = root.gameObject.AddComponent<Canvas>();
                    else { senTipPrevOverride = senTipCanvas.overrideSorting; senTipPrevOrder = senTipCanvas.sortingOrder; }
                }
                senTipCanvas.overrideSorting = true;
                senTipCanvas.sortingOrder = Math.Min(32767, ours.sortingOrder + 1);
            }
            catch (Exception e) { WarnOnce("sen-tip-layer", "Schleiffenster: SeneaL-Tooltip-Ebene nicht gesetzt (" + e.Message + ")."); }
        }

        static void CwSenTipHide()
        {
            if (!senTipOk || mSenHide == null) return;
            try { mSenHide.Invoke(null, null); } catch (Exception) { }
        }
    }
}

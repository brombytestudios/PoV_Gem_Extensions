// PoV Gem Extensions 1.6.0: Uncut Aura Gem beim Beyond-Haendler (Brom8-Beyond 0.131.19, weiche Abhaengigkeit; Wunsch des
// Nutzers "Yes, add it", 03.12.2026). Beyond baut sein Angebot schon in seinem eigenen Awake (GUID brom8.beyond laedt vor
// senfdeckel.povgemlevels): ShopCatalogue.Offers ist eine ReadOnlyCollection ueber ein festes Array, die Preise kommen als
// Server-Schnappschuss (ShopPrices.extended) ueber ShopOffer.PriceIndex. Deshalb:
// - Klon des Angebots "Uncut Effect Gem" mit demselben PriceIndex (gleicher Preis, gleiche Config, gleicher Schnappschuss)
//   hinter dem Original in die Liste von Offers (das static-readonly-Feld selbst bleibt unberuehrt; ExtendedOffers auch, sonst
//   passt die Laenge des Preis-Schnappschusses nicht mehr);
// - Pov6SupplyDefinitions.CategoryForPrefab -> "uncut_gems" und SupplyProgressionFloor wie beim Uncut Effect Gem.
// Das Angebot entsteht auf jedem Rechner lokal aus Code; der Server prueft Kaeufe gegen seinen eigenen Katalog. Deshalb muss
// das Plugin ueberall gleich laufen; der Schalter ist server-synchron und wird zur Laufzeit nachgezogen.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        static ConfigEntry<bool> cfgBeyondAura;
        static FieldInfo fBeyondOffers, fOfferPrefab, fOfferName, fOfferRequest, fOfferStock, fRocList;
        static MethodInfo mCloneObj, mSupplyFloor;
        static object beyondClone;
        static string beyondState = "Beyond nicht geladen";

        static void BindBeyondConfig(ConfigFile cfg)
        {
            cfgBeyondAura = cfg.Bind("7 - Beyond 1.6.0", "Uncut Aura Gem in Beyond shop", true, Synced(
                "Nur mit Brom8-Beyond: Der Beyond-Haendler verkauft den Uncut Aura Gem zu Preis und Bedingungen des Uncut Effect Gem.", null));
            cfgBeyondAura.SettingChanged += delegate { ApplyBeyond(); };
        }

        static string InitBeyond(Harmony harmony, List<string> failed)
        {
            Type tCat = AccessTools.TypeByName("Beyond.Plugin.Integration.ShopCatalogue");
            Type tOffer = AccessTools.TypeByName("Beyond.Plugin.Integration.ShopOffer");
            Type tDefs = AccessTools.TypeByName("Beyond.Core.Pov6SupplyDefinitions");
            if (tCat == null || tOffer == null || tDefs == null) return beyondState; // Beyond fehlt: nichts zu tun
            string ver = "?";
            Type tPlugin = AccessTools.TypeByName("Beyond.Plugin.BeyondPlugin");
            FieldInfo fVer = tPlugin != null ? AccessTools.Field(tPlugin, "PluginVersion") : null;
            if (fVer != null) { try { ver = fVer.GetValue(null) as string ?? "?"; } catch (Exception) { } }
            fBeyondOffers = AccessTools.Field(tCat, "Offers");
            fOfferPrefab = AccessTools.Field(tOffer, "<Prefab>k__BackingField");
            fOfferName = AccessTools.Field(tOffer, "_displayName");
            fOfferRequest = AccessTools.Field(tOffer, "<Request>k__BackingField");
            fOfferStock = AccessTools.Field(tOffer, "<StockIdentity>k__BackingField");
            mCloneObj = AccessTools.Method(typeof(object), "MemberwiseClone");
            MethodInfo mCategory = AccessTools.Method(tDefs, "CategoryForPrefab", new[] { typeof(string) });
            mSupplyFloor = AccessTools.Method(tDefs, "SupplyProgressionFloor", new[] { typeof(string) });
            if (fBeyondOffers == null || fOfferPrefab == null || fOfferName == null || mCloneObj == null || mCategory == null || mSupplyFloor == null)
            {
                failed.Add("Beyond " + ver + ": ShopCatalogue/ShopOffer/Pov6SupplyDefinitions passt nicht (Uncut Aura Gem nicht im Haendler)");
                return beyondState = "Beyond " + ver + ": Haendler AUS (Stelle fehlt)";
            }
            int before = failed.Count;
            Try(failed, "Beyond Pov6SupplyDefinitions.CategoryForPrefab", delegate { harmony.Patch(mCategory, null, Hm("BeyondCategoryPostfix")); });
            Try(failed, "Beyond Pov6SupplyDefinitions.SupplyProgressionFloor", delegate { harmony.Patch(mSupplyFloor, null, Hm("BeyondFloorPostfix")); });
            if (failed.Count > before) return beyondState = "Beyond " + ver + ": Haendler AUS (Patch fehlgeschlagen)";
            beyondState = "Beyond " + ver;
            ApplyBeyond();
            return beyondState;
        }

        static void BeyondCategoryPostfix(string prefab, ref string __result)
        {
            if (prefab == UncutAura && string.IsNullOrEmpty(__result) && cfgBeyondAura != null && cfgBeyondAura.Value) __result = "uncut_gems";
        }

        static void BeyondFloorPostfix(string prefab, ref int __result)
        {
            if (prefab != UncutAura || mSupplyFloor == null) return;
            try { __result = (int)mSupplyFloor.Invoke(null, new object[] { UncutEffect }); } // wie der Uncut Effect Gem
            catch (Exception) { }
        }

        // Angebot ein- oder austragen (beim Start und wenn der synchrone Schalter sich aendert).
        static void ApplyBeyond()
        {
            if (fBeyondOffers == null || cfgBeyondAura == null) return;
            try
            {
                object roc = fBeyondOffers.GetValue(null);
                if (roc == null) return;
                if (fRocList == null) fRocList = AccessTools.Field(roc.GetType(), "list") ?? AccessTools.Field(roc.GetType(), "items");
                var inner = fRocList != null ? fRocList.GetValue(roc) as IList : null;
                if (inner == null) { log.LogWarning("Beyond: Angebotsliste nicht lesbar, Uncut Aura Gem fehlt im Haendler."); return; }
                Type tOffer = fOfferPrefab.DeclaringType;
                var items = new List<object>();
                object effect = null;
                bool have = false;
                bool want = cfgBeyondAura.Value && !UnifiedOn; // 2.0.7: mit dem Uncut Gem kein eigenes Aura-Angebot
                foreach (object o in inner)
                {
                    string pf = o != null ? fOfferPrefab.GetValue(o) as string : null;
                    if (pf == UncutAura) { have = true; if (!want) continue; }
                    items.Add(o);
                    if (pf == UncutEffect && effect == null) effect = o;
                }
                if (want == have) { LogBeyond(want, effect); return; }
                if (want)
                {
                    if (effect == null) { log.LogWarning("Beyond: kein Angebot fuer den Uncut Effect Gem gefunden, Uncut Aura Gem fehlt im Haendler."); return; }
                    if (beyondClone == null)
                    {
                        object c = mCloneObj.Invoke(effect, null);
                        fOfferPrefab.SetValue(c, UncutAura);
                        fOfferName.SetValue(c, UncutAuraName);
                        // eigene Kauf-Kennung: Beyond kauft ueber ShopCatalogue.ForRequest(Request), erster Treffer gewinnt ("buyx" + Preis-Index)
                        if (fOfferRequest != null) { var rq = fOfferRequest.GetValue(c) as string; if (rq != null) fOfferRequest.SetValue(c, rq.Contains(UncutEffect) ? rq.Replace(UncutEffect, UncutAura) : rq + "-aura"); }
                        if (fOfferStock != null) { var st = fOfferStock.GetValue(c) as string; if (st != null) fOfferStock.SetValue(c, st.Replace(UncutEffect, UncutAura)); }
                        beyondClone = c;
                    }
                    items.Insert(items.IndexOf(effect) + 1, beyondClone);
                }
                Array arr = Array.CreateInstance(tOffer, items.Count);
                for (int i = 0; i < items.Count; i++) arr.SetValue(items[i], i);
                fRocList.SetValue(roc, arr);
                LogBeyond(want, effect);
            }
            catch (Exception e) { Fail("Beyond-Haendler", e); }
        }

        static void LogBeyond(bool on, object effect)
        {
            string line = beyondState + ": Uncut Aura Gem im Haendler " + (on ? "an (wie Uncut Effect Gem)" : "aus (Config)");
            if (line == lastBeyondLine) return;
            lastBeyondLine = line;
            log.LogInfo(line + ".");
        }

        static string lastBeyondLine;
    }
}

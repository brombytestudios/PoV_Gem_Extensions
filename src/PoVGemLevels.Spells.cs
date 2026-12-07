// PoV Gem Extensions 2.0.6 (Auftrag des Hauptchats 04.12.2026 aus dem Spieltest, Wunsch des Nutzers: "Kannst du das bitte
// uebergreifend fuer alle Staffs fixen"): PoVs Spell-Gems mit "Takes from the weapon" nehmen von der Waffe nur ihre eigenen
// Schadensarten (SpellGems.Base -> StaffSpells.Keep). Ausgeloest (Meta-Gem "with any weapon", Gem-Reihen) prueft PoV die Arten
// nicht (DropSpells/NewSpells.CanRun): der Spell laeuft, die Animation kommt, der Schaden ist 0, wenn die Waffe die Arten nicht hat.
// Neu: innerhalb von SpellGems.Base bleiben passende Arten, der uebrige Waffenschaden zaehlt als Art des Gems (PoVs eigene Wahl
// SpellGems.AsType: Gift, Feuer, Frost, Blitz, ...). Holz-/Erzschaden (chop, pickaxe) zaehlt nicht. Alle anderen Aufrufe von Keep
// (Sperren MayCast/HasItsTypes, Bewegungs-Skills, Stab-Geschosse der verliehenen Spells) bleiben unveraendert; ein Stab ohne die
// Arten zaubert den Spell also weiter nicht von Hand, sondern behaelt seinen eigenen Alternativangriff.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // PoV HitData.DamageType (Flags) und Tag Damage
        const int DtBlunt = 1, DtSlash = 2, DtPierce = 4, DtChop = 8, DtPickaxe = 16, DtFire = 32, DtFrost = 64, DtLightning = 128,
                  DtPoison = 256, DtSpirit = 512, DtDamage = 1024, DtAllPoV = 999;

        static ConfigEntry<bool> cfgSpellConvert;
        static MethodInfo mSpellBase, mSpellKeep, mDescribe;
        static FieldInfo fDefTakes, fDefTagsSp;
        static bool spellConvert; // nur waehrend SpellGems.Base eines Gems mit Waffen-Arten, nur fuer dessen ersten Keep
        static int spellTakes;    // 2.2.1: Arten des Gems in diesem Base-Aufruf

        static void BindSpellConfig(ConfigFile cfg)
        {
            cfgSpellConvert = cfg.Bind("9 - Spell gems", "Other weapon damage counts", true, Synced(
                "An: PoVs Spell-Gems mit 'Takes from the weapon' behalten die passenden Schadensarten der Waffe; der uebrige " +
                "Waffenschaden zaehlt als Art des Gems (z. B. Fireball: als Feuer). Gilt, wo PoV den Spell ausloest (Meta-Gem 'with " +
                "any weapon', Gem-Reihen), mit jedem Stab und jeder Waffe. Aus: wie PoV (fehlende Arten = kein Schaden).", null));
        }

        static bool SpellConvertOn { get { return cfgSpellConvert == null || cfgSpellConvert.Value; } }

        // ---------------------------------------------------------------- rein (offline getestet)

        // Wie PoVs SpellGems.WeaponTyped: Arten gesetzt, nicht "alle" (999), Tag Damage
        internal static bool WeaponTypedFlags(int takes, long tags) { return takes != 0 && takes != DtAllPoV && (tags & 1L) != 0; }

        // Wie PoVs StaffSpells.Keep: Arten ausserhalb von takes auf 0
        internal static HitData.DamageTypes KeepTypes(HitData.DamageTypes d, int takes)
        {
            if ((takes & DtBlunt) == 0) d.m_blunt = 0f;
            if ((takes & DtSlash) == 0) d.m_slash = 0f;
            if ((takes & DtPierce) == 0) d.m_pierce = 0f;
            if ((takes & DtChop) == 0) d.m_chop = 0f;
            if ((takes & DtPickaxe) == 0) d.m_pickaxe = 0f;
            if ((takes & DtFire) == 0) d.m_fire = 0f;
            if ((takes & DtFrost) == 0) d.m_frost = 0f;
            if ((takes & DtLightning) == 0) d.m_lightning = 0f;
            if ((takes & DtPoison) == 0) d.m_poison = 0f;
            if ((takes & DtSpirit) == 0) d.m_spirit = 0f;
            if ((takes & DtDamage) == 0) d.m_damage = 0f;
            return d;
        }

        // Wie PoVs SpellGems.AsType: der ganze Wert in die erste passende Art (Reihenfolge aus PoV 7.0.2)
        internal static HitData.DamageTypes AsTypeOf(float v, int takes)
        {
            var d = new HitData.DamageTypes();
            if ((takes & DtPoison) != 0) d.m_poison = v;
            else if ((takes & DtFire) != 0) d.m_fire = v;
            else if ((takes & DtFrost) != 0) d.m_frost = v;
            else if ((takes & DtLightning) != 0) d.m_lightning = v;
            else if ((takes & DtSpirit) != 0 && (takes & DtPierce) != 0) d.m_pierce = v;
            else if ((takes & DtSpirit) != 0) d.m_spirit = v;
            else if ((takes & DtPierce) != 0 && (takes & DtSlash) != 0) { d.m_pierce = v * 0.5f; d.m_slash = v * 0.5f; }
            else if ((takes & DtPierce) != 0) d.m_pierce = v;
            else if ((takes & DtSlash) != 0) d.m_slash = v;
            else d.m_blunt = v;
            return d;
        }

        // Anzeigename der Art, in die der uebrige Schaden geht (Reihenfolge wie AsTypeOf)
        internal static string RestTypeName(int takes)
        {
            if ((takes & DtPoison) != 0) return "poison";
            if ((takes & DtFire) != 0) return "fire";
            if ((takes & DtFrost) != 0) return "frost";
            if ((takes & DtLightning) != 0) return "lightning";
            if ((takes & DtSpirit) != 0 && (takes & DtPierce) != 0) return "pierce";
            if ((takes & DtSpirit) != 0) return "spirit";
            if ((takes & DtPierce) != 0 && (takes & DtSlash) != 0) return "pierce and slash";
            if ((takes & DtPierce) != 0) return "pierce";
            if ((takes & DtSlash) != 0) return "slash";
            return "blunt";
        }

        // Passende Arten bleiben; der uebrige Kampfschaden (ohne chop/pickaxe) kommt als Art des Gems dazu.
        internal static HitData.DamageTypes SpellTyped(HitData.DamageTypes w, int takes)
        {
            HitData.DamageTypes kept = KeepTypes(w, takes);
            float rest = 0f;
            if ((takes & DtBlunt) == 0) rest += w.m_blunt;
            if ((takes & DtSlash) == 0) rest += w.m_slash;
            if ((takes & DtPierce) == 0) rest += w.m_pierce;
            if ((takes & DtFire) == 0) rest += w.m_fire;
            if ((takes & DtFrost) == 0) rest += w.m_frost;
            if ((takes & DtLightning) == 0) rest += w.m_lightning;
            if ((takes & DtPoison) == 0) rest += w.m_poison;
            if ((takes & DtSpirit) == 0) rest += w.m_spirit;
            if ((takes & DtDamage) == 0) rest += w.m_damage;
            if (rest <= 0f) return kept;
            HitData.DamageTypes add = AsTypeOf(rest, takes);
            kept.m_blunt += add.m_blunt; kept.m_slash += add.m_slash; kept.m_pierce += add.m_pierce;
            kept.m_fire += add.m_fire; kept.m_frost += add.m_frost; kept.m_lightning += add.m_lightning;
            kept.m_poison += add.m_poison; kept.m_spirit += add.m_spirit;
            return kept;
        }

        // PoVs Beschreibung der verliehenen Stab-Spells (8 Texte in 7.0.2, z. B. Fireball) an die neue Regel anpassen
        internal static string SpellText(string text, string rest)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(rest)) return text;
            text = text.Replace("its other damage types left out", "its other damage types count as " + rest);
            text = text.Replace("it takes those damage types from that weapon,",
                                "it takes those damage types from that weapon and counts the rest as " + rest + ",");
            return text;
        }

        // ---------------------------------------------------------------- Haken

        static int DefTakes(object def)
        {
            if (def == null || fDefTakes == null) return 0;
            try { return Convert.ToInt32(fDefTakes.GetValue(def)); }
            catch (Exception) { return 0; }
        }

        static bool SpellTypedDef(object def)
        {
            if (def == null || fDefTagsSp == null) return false;
            try { return WeaponTypedFlags(DefTakes(def), Convert.ToInt64(fDefTagsSp.GetValue(def))); }
            catch (Exception) { return false; }
        }

        // Prefix/Finalizer an SpellGems.Base(Node, ItemData, Player): Umwandlung nur fuer diesen Aufruf
        static void SpellBasePrefix(object __0)
        {
            spellConvert = false;
            spellTakes = 0;
            if (!SpellConvertOn || __0 == null) return;
            try
            {
                object gi = nodeGem(__0);
                object def = gi != null ? giDef(gi) : null;
                spellConvert = SpellTypedDef(def);
                spellTakes = spellConvert ? DefTakes(def) : 0;
            }
            catch (Exception) { spellConvert = false; }
        }

        static void SpellBaseFinalizer() { spellConvert = false; spellTakes = 0; }

        // 2.2.1: Umwandeln nur beim ersten Keep in Base und nur fuer die Arten des Gems. PoV 7.2 ruft Keep in Base danach noch je
        // geliehener Art auf (Borrowed-Supports, SupportMods.WeaponShare: nur diese eine Art, x Anteil); dort darf der uebrige
        // Waffenschaden nicht noch einmal umgewandelt werden, sonst zaehlte der Leih-Anteil den ganzen Waffenschaden.
        internal static bool KeepConverts(bool active, int takes, int gemTakes)
        {
            return active && takes != 0 && takes != DtAllPoV && takes == gemTakes;
        }

        // Prefix an StaffSpells.Keep(ref DamageTypes, DamageType): ersetzt den Filter nur waehrend SpellGems.Base
        static bool KeepPrefix(ref HitData.DamageTypes __0, HitData.DamageType __1)
        {
            if (!spellConvert) return true;
            int takes = (int)__1;
            bool convert = KeepConverts(spellConvert, takes, spellTakes);
            spellConvert = false; // nur der erste Keep (PoV 7.0-7.1: der einzige)
            if (!convert) return true;
            __0 = SpellTyped(__0, takes);
            return false;
        }

        // Postfix an GemCatalog.Describe(GemDef, int, bool)
        static void DescribePostfix(object __0, ref string __result)
        {
            if (!SpellConvertOn || __result == null || __result.IndexOf("damage types", StringComparison.Ordinal) < 0) return;
            try { if (SpellTypedDef(__0)) __result = SpellText(__result, RestTypeName(DefTakes(__0))); }
            catch (Exception e) { Fail("Spell-Text", e); }
        }

        // Tooltip-Zeile "Takes from the weapon": Hinweis auf die Umwandlung (aus PropertiesPostfix)
        static string SpellRestNote(object def)
        {
            if (!SpellConvertOn || mSpellBase == null || mSpellKeep == null || !SpellTypedDef(def)) return null;
            return "rest as " + RestTypeName(DefTakes(def));
        }

        static IEnumerable<KeyValuePair<string, string>> TakesRows(IEnumerable<KeyValuePair<string, string>> rows, string key, string note)
        {
            foreach (KeyValuePair<string, string> row in rows)
                yield return row.Key == key ? new KeyValuePair<string, string>(key, row.Value + "; " + note) : row;
        }

        // 2.3.5: GemDef.Takes und GemDef.Tags (Feld bis PoV 7.2.1, Property ab 7.3.0). Eigene Methode fuer den Offline-Test (TagsTest).
        static void BindSpellDef()
        {
            fDefTakes = tGemDef != null ? PovField(tGemDef, "Takes") : null;
            if (fDefTakes != null && fDefTakes.FieldType != typeof(HitData.DamageType)) fDefTakes = null;
            fDefTagsSp = tGemDef != null ? PovField(tGemDef, "Tags") : null;
        }

        // Aus PackInit (nach InitEffects)
        static string InitSpells(Harmony harmony, List<string> failed)
        {
            Type tSpells = AccessTools.TypeByName("PassiveTree.Gems.SpellGems");
            Type tStaff = AccessTools.TypeByName("PassiveTree.Gems.StaffSpells");
            BindSpellDef();
            mSpellBase = tSpells != null && tNode != null
                ? AccessTools.Method(tSpells, "Base", new[] { tNode, typeof(ItemDrop.ItemData), typeof(Player) }) : null;
            if (mSpellBase != null && mSpellBase.ReturnType != typeof(HitData.DamageTypes)) mSpellBase = null;
            mSpellKeep = tStaff != null
                ? AccessTools.Method(tStaff, "Keep", new[] { typeof(HitData.DamageTypes).MakeByRefType(), typeof(HitData.DamageType) }) : null;
            mDescribe = tCat != null && tGemDef != null ? AccessTools.Method(tCat, "Describe", new[] { tGemDef, typeof(int), typeof(bool) }) : null;
            if (mDescribe != null && mDescribe.ReturnType != typeof(string)) mDescribe = null;
            if (mSpellBase == null || mSpellKeep == null || fDefTakes == null || fDefTagsSp == null)
            {
                failed.Add("PoV " + (mSpellBase == null ? "SpellGems.Base " : "") + (mSpellKeep == null ? "StaffSpells.Keep " : "") + (fDefTakes == null ? "GemDef.Takes " : "") +
                           (fDefTagsSp == null ? "GemDef.Tags " : "") + "fehlt (Spell-Gems ohne passende Waffen-Arten machen weiter keinen Schaden)"); // 2.3.5: genau
                mSpellBase = null;
                return "Spell-Gems: Umwandlung AUS";
            }
            int before = failed.Count;
            Try(failed, "SpellGems.Base (Spell-Arten)", delegate { harmony.Patch(mSpellBase, prefix: Hm("SpellBasePrefix"), finalizer: Hm("SpellBaseFinalizer")); });
            Try(failed, "StaffSpells.Keep (Spell-Arten)", delegate { harmony.Patch(mSpellKeep, prefix: Hm("KeepPrefix")); });
            if (mDescribe != null) Try(failed, "GemCatalog.Describe (Spell-Text)", delegate { harmony.Patch(mDescribe, postfix: Hm("DescribePostfix")); });
            else failed.Add("PoV GemCatalog.Describe fehlt (Spell-Text sagt weiter 'left out')");
            return "Spell-Gems: uebriger Waffenschaden zaehlt als Gem-Art " + (failed.Count > before ? "(teilweise)" : "an") +
                   (SpellConvertOn ? "" : " (Config aus)");
        }
    }
}

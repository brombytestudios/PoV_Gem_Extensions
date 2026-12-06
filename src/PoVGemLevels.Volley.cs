// PoV Gem Extensions 2.0.12 (Auftrag des Hauptchats 05.12.2026, Wunsch des Nutzers: "Wenn eine Waffe bspw. ein Stab aktuell einen
// Skill granted und man diesen mit multiple projectiles bspw. ausloest, dann werden die stamina costen fuer jedes projektil einzeln
// abgezogen als ob man 3x angegriffen haette ... sollte nur 1x die stamina bezahlen. das bitte auch uebergreifend fuer andere
// waffenarten pruefen."): eine Zahlung je Ausloesung, egal wie viele Projektile.
//
// Ursache (PoV 7.0.2 und 7.0.3 gleich, IL geprueft): PassiveTree.ProjectileMods/VolleyResources.Postfix haengt an
// Attack.GetProjectileSpawnPoint und zieht fuer jedes Projektil ueber dem ersten noch einmal GetAttackStamina() und
// GetAttackEitr(Character, ItemData) ab (UseStamina/UseEitr(Kosten x extra)); reicht der Vorrat nicht, schiesst es weniger.
// Valheim selbst zahlt den Angriff einmal (Attack.Update, bzw. je Burst bei m_perBurstResourceUsage). Betroffen sind alle
// Projektil-Angriffe des eigenen Spielers mit mehr als einem Projektil: Staebe (auch verliehene Spells), Boegen, Armbrueste,
// Wurfwaffen und Speerwurf. PT_StaffStorm zaehlt seine Streuung bei PoV schon als eigen (dort zahlt PoV nichts extra).
// Gleiches Muster bei PoVs Met-Flaschen (MeadJarl.Release): zusaetzliche Wuerfe aus ProjectileMods.ThrownShots kosten je Wurf.
//
// Fix: Transpiler auf die beiden PoV-Methoden. In VolleyResources.Postfix wird der Wert von GetAttackStamina/GetAttackEitr
// durch VolleyCost geleitet (Config aus -> 0): PoVs Pruefungen "Kosten > 0" ueberspringen dann Deckel und Abzug; die
// Projektil-Zahl und PoVs Munitionsabzug (Charge) bleiben. In MeadJarl.Release geht der Deckel-Wert durch VolleyCost und der
// zweite UseStamina-Aufruf durch VolleyUseStamina. Findet der Transpiler das Muster nicht genau so, bleibt PoV unveraendert
// (Warnung im Log). Beschwoerungen (StarterStaves.Vanilla_Count: Ausdauer je zusaetzlicher Beschwoerung) sind keine Projektile
// und bleiben wie PoV.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        internal const string VolleySection = "11 - Projectiles", VolleyKey = "Extra projectiles cost resources";
        static ConfigEntry<bool> cfgVolleyCost;
        internal static int volleySites, jarSites; // gefundene Stellen (Log, Sonde)
        internal static string volleyState = "nicht gepatcht", jarState = "nicht gepatcht";

        static void BindVolleyConfig(ConfigFile cfg)
        {
            cfgVolleyCost = cfg.Bind(VolleySection, VolleyKey, false, Synced(
                "Aus (Standard): ein Angriff mit mehreren Projektilen (Multiple Projectiles, Volley, zusaetzliche Wuerfe) kostet " +
                "Ausdauer und Eitr nur einmal, wie ein Angriff mit einem Projektil. Pfeile und Bolzen verbraucht PoV weiter je " +
                "Projektil. An: wie PoV (jedes zusaetzliche Projektil kostet noch einmal die Angriffskosten).", null));
        }

        internal static bool ExtraShotsPay { get { return cfgVolleyCost != null && cfgVolleyCost.Value; } }

        // ---------------------------------------------------------------- rein (offline getestet)

        // Kosten eines zusaetzlichen Projektils: 0, ausser die Config verlangt PoVs Abrechnung
        internal static float VolleyCost(float cost) { return ExtraShotsPay ? cost : 0f; }

        internal static void VolleyUseStamina(Character c, float amount)
        {
            if (ExtraShotsPay && c != null) c.UseStamina(amount);
        }

        static bool IsCall(CodeInstruction ci, string name, int args)
        {
            var m = ci.operand as MethodInfo;
            return (ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt) && m != null && m.Name == name &&
                   m.GetParameters().Length == args;
        }

        // Valheim-Typen ueber den Namen (Offline-Test laedt Character/Player nicht: IMonoUpdater mit Default-Methoden)
        static bool Owner(MethodInfo m, string type) { return m.DeclaringType != null && m.DeclaringType.Name == type; }

        static bool IsLdloc(CodeInstruction ci)
        {
            OpCode o = ci.opcode;
            return o == OpCodes.Ldloc_0 || o == OpCodes.Ldloc_1 || o == OpCodes.Ldloc_2 || o == OpCodes.Ldloc_3 ||
                   o == OpCodes.Ldloc_S || o == OpCodes.Ldloc;
        }

        static bool IsStloc(CodeInstruction ci)
        {
            OpCode o = ci.opcode;
            return o == OpCodes.Stloc_0 || o == OpCodes.Stloc_1 || o == OpCodes.Stloc_2 || o == OpCodes.Stloc_3 ||
                   o == OpCodes.Stloc_S || o == OpCodes.Stloc;
        }

        // VolleyResources.Postfix: nach "callvirt Attack::GetAttackStamina()" und "callvirt Attack::GetAttackEitr(Character, ItemData)"
        // je ein "call VolleyCost(float)". Genau eine Stelle je Aufruf, sonst unveraendert.
        internal static List<CodeInstruction> VolleyRewrite(List<CodeInstruction> code, out string state)
        {
            MethodInfo cost = AccessTools.Method(typeof(PoVGemLevelsPlugin), "VolleyCost");
            int st = 0, ei = 0;
            foreach (CodeInstruction ci in code)
            {
                var m = ci.operand as MethodInfo;
                if (m == null || !Owner(m, "Attack")) continue;
                if (IsCall(ci, "GetAttackStamina", 0)) st++;
                else if (IsCall(ci, "GetAttackEitr", 2)) ei++;
            }
            if (st != 1 || ei != 1 || cost == null)
            {
                state = "Muster nicht gefunden (GetAttackStamina " + st + ", GetAttackEitr " + ei + "), PoV unveraendert";
                return code;
            }
            var res = new List<CodeInstruction>(code.Count + 2);
            foreach (CodeInstruction ci in code)
            {
                res.Add(ci);
                var m = ci.operand as MethodInfo;
                if (m != null && Owner(m, "Attack") && (IsCall(ci, "GetAttackStamina", 0) || IsCall(ci, "GetAttackEitr", 2)))
                    res.Add(new CodeInstruction(OpCodes.Call, cost));
            }
            state = "an (2 Stellen)";
            return res;
        }

        // MeadJarl.Release: nach "call ProjectileMods::ThrownShots(StatSet); stloc n" laedt PoV die Wurfkosten (ldloc) fuer den
        // Deckel -> dahinter VolleyCost; der naechste "callvirt Character::UseStamina(float)" (Kosten x Zusatzwuerfe) wird zu
        // VolleyUseStamina. Genau ein ThrownShots und genau ein UseStamina danach, sonst unveraendert.
        internal static List<CodeInstruction> JarRewrite(List<CodeInstruction> code, out string state)
        {
            MethodInfo cost = AccessTools.Method(typeof(PoVGemLevelsPlugin), "VolleyCost");
            MethodInfo use = AccessTools.Method(typeof(PoVGemLevelsPlugin), "VolleyUseStamina");
            int shots = -1, nShots = 0, nUse = 0, useAt = -1;
            for (int i = 0; i < code.Count; i++)
            {
                if (IsCall(code[i], "ThrownShots", 1) && Owner((MethodInfo)code[i].operand, "ProjectileMods")) { nShots++; shots = i; }
                else if (shots >= 0 && IsCall(code[i], "UseStamina", 1) && Owner((MethodInfo)code[i].operand, "Character"))
                {
                    nUse++;
                    useAt = i;
                }
            }
            bool shape = nShots == 1 && nUse == 1 && shots + 2 < code.Count && IsStloc(code[shots + 1]) && IsLdloc(code[shots + 2]);
            if (!shape || cost == null || use == null)
            {
                state = "Muster nicht gefunden (ThrownShots " + nShots + ", UseStamina danach " + nUse + "), PoV unveraendert";
                return code;
            }
            var res = new List<CodeInstruction>(code.Count + 1);
            for (int i = 0; i < code.Count; i++)
            {
                CodeInstruction ci = code[i];
                if (i == useAt)
                {
                    ci.opcode = OpCodes.Call;
                    ci.operand = use;
                }
                res.Add(ci);
                if (i == shots + 2) res.Add(new CodeInstruction(OpCodes.Call, cost));
            }
            state = "an (2 Stellen)";
            return res;
        }

        static IEnumerable<CodeInstruction> VolleyTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> res = VolleyRewrite(new List<CodeInstruction>(instructions), out volleyState);
            volleySites = volleyState.StartsWith("an") ? 2 : 0;
            return res;
        }

        static IEnumerable<CodeInstruction> JarTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> res = JarRewrite(new List<CodeInstruction>(instructions), out jarState);
            jarSites = jarState.StartsWith("an") ? 2 : 0;
            return res;
        }

        static string InitVolley(Harmony harmony, List<string> failed)
        {
            Type tVolley = AccessTools.TypeByName("PassiveTree.ProjectileMods+VolleyResources");
            Type tJar = AccessTools.TypeByName("PassiveTree.MeadJarl");
            MethodInfo mVolley = tVolley != null ? AccessTools.Method(tVolley, "Postfix", new[] { typeof(Attack) }) : null;
            MethodInfo mJar = tJar != null ? AccessTools.Method(tJar, "Release", new[] { typeof(Player) }) : null;
            if (mVolley != null) Try(failed, "ProjectileMods.VolleyResources (Kosten je Projektil)", delegate { harmony.Patch(mVolley, transpiler: Hm("VolleyTranspiler")); });
            else failed.Add("PoV ProjectileMods.VolleyResources.Postfix fehlt (Projektil-Kosten wie PoV)");
            if (mJar != null) Try(failed, "MeadJarl.Release (Kosten je Wurf)", delegate { harmony.Patch(mJar, transpiler: Hm("JarTranspiler")); });
            else failed.Add("PoV MeadJarl.Release fehlt (Wurf-Kosten wie PoV)");
            if (mVolley != null && volleySites == 0) failed.Add("VolleyResources: " + volleyState);
            if (mJar != null && jarSites == 0) failed.Add("MeadJarl: " + jarState);
            return "Projektile: eine Zahlung je Angriff - VolleyResources " + volleyState + ", MeadJarl " + jarState +
                   (ExtraShotsPay ? " (Config: jedes Projektil zahlt, wie PoV)" : "");
        }
    }
}

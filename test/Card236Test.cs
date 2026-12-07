// Offline-Pruefung 2.3.6 (Auftrag Hauptchat 07.12.2026, Version 2.1.0 = Update auf PoV 7.3.0):
// (1) Aura-Reserve: fester Wert x (1 + Anteil x Supports) unter PoV 7.3.0, dieselbe DLL rechnet unter PoV 7.2.1 weiter mit +5 Eitr je
//     Support. GEs Zuschlag (ReserveAdd) wird ausgefuehrt und gegen PoVs Formel beider Fassungen nachgerechnet; dass PoV wirklich so
//     rechnet, steht im IL der uebergebenen PoV-DLL (GemBoard.ReserveOf, SupportReserveInc).
// (2) Gem-Karte: PoV 7.3.0 hat GemText.Card(item) mit genau einer Rang-Stelle und den Feldern, die GE liest; GE patcht sie und haengt
//     wirkende Werte, Level-Zeile, feste Reserve und die Alt-Zeilen an. Die reinen Teile (Text der Kennzahl, Stelle der Kennzahl,
//     Anhaengen) werden ausgefuehrt. EffRank wird mit PoVs echter GemInstance ausgefuehrt: ein Rang ueber 5 bleibt das Level.
// (3) Zepter: Kaestchen "Scepters" fuer Zauber von Hand, wenn PoV SpellGems.Caster hat.
// (4) Alt/Pin der Bridge: Holding = nein, solange das Schleiffenster offen ist; im Bridge-Testbau (falls uebergeben) haengt alles
//     Halten an TooltipLinks.get_Holding.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<Mono.Cecil.dll> Card236Test.cs
// Aufruf: Card236Test.exe <Plugin-DLL> <PoV-DLL> <Bridge-DLL oder -> <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class Card236Test
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    static int Main(string[] args)
    {
        for (int i = 3; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { return Body(args); }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e); return 2; }
    }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string n = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs) { string f = Path.Combine(d, n); if (File.Exists(f)) return Assembly.LoadFrom(f); }
        return null;
    }

    static void Ok(bool ok, string what)
    {
        cases++;
        if (!ok) bad++;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what);
    }

    static object Call(string m, params object[] a)
    {
        MethodInfo mi = p.GetMethod(m, S);
        if (mi == null) throw new MissingMethodException(Plugin, m);
        try { return mi.Invoke(null, a); }
        catch (TargetInvocationException e) { throw e.InnerException ?? e; }
    }
    static void Set(string name, object v) { FieldInfo f = p.GetField(name, S); if (f == null) throw new MissingFieldException(Plugin, name); f.SetValue(null, v); }
    static bool Near(float a, float b) { return Math.Abs(a - b) < 0.001f; }

    // ---- Cecil
    static MethodDefinition M(TypeDefinition t, string name) { return t == null ? null : t.Methods.FirstOrDefault(x => x.Name == name); }
    static List<string> Tok(MethodDefinition m)
    {
        var l = new List<string>();
        if (m == null || !m.HasBody) return l;
        foreach (Instruction i in m.Body.Instructions)
        {
            string o = i.OpCode.Name;
            var mr = i.Operand as MethodReference;
            var fr = i.Operand as FieldReference;
            if (mr != null) l.Add("call:" + mr.DeclaringType.Name + "::" + mr.Name);
            else if (fr != null) l.Add(o.Substring(0, 2) == "st" ? "st:" + fr.Name : "ld:" + fr.Name);
            else if (i.Operand is string) l.Add("str:" + (string)i.Operand);
            else if (i.Operand is float) l.Add("r4:" + ((float)i.Operand).ToString(System.Globalization.CultureInfo.InvariantCulture));
            else l.Add(o);
        }
        return l;
    }
    // Teilfolge in dieser Reihenfolge (mit Luecken)
    static bool Seq(List<string> t, params string[] want)
    {
        int at = 0;
        foreach (string w in want)
        {
            while (at < t.Count && t[at] != w) at++;
            if (at >= t.Count) return false;
            at++;
        }
        return true;
    }
    // unmittelbar aufeinander
    static bool Run(List<string> t, params string[] want)
    {
        for (int i = 0; i + want.Length <= t.Count; i++)
        {
            bool all = true;
            for (int k = 0; k < want.Length && all; k++) all = t[i + k] == want[k];
            if (all) return true;
        }
        return false;
    }

    static int Body(string[] args)
    {
        Assembly pov = Assembly.LoadFrom(args[1]);
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType(Plugin, true);
        string ver = (string)p.GetField("PluginVersion").GetRawConstantValue();
        string povVer = "?";
        try { povVer = (string)pov.GetType("PassiveTree.Plugin", true).GetField("VERSION", S).GetRawConstantValue(); } catch (Exception) { }
        var src = new ManualLogSource("test");
        var logged = new List<string>();
        src.LogEvent += delegate(object s, LogEventArgs e) { logged.Add(e.Level + ": " + e.Data); };
        Set("log", src);

        ModuleDefinition pm = ModuleDefinition.ReadModule(args[1]);
        ModuleDefinition gm = ModuleDefinition.ReadModule(args[0]);
        TypeDefinition board = pm.GetType("PassiveTree.Gems.GemBoard"), text = pm.GetType("PassiveTree.Gems.GemText");
        TypeDefinition spells = pm.GetType("PassiveTree.Gems.SpellGems"), node = pm.GetType("PassiveTree.Gems.Node");
        MethodDefinition incM = M(board, "SupportReserveInc"), reserveOf = M(board, "ReserveOf");
        MethodDefinition cardM = text == null ? null : text.Methods.FirstOrDefault(x => x.Name == "Card" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "ItemData");
        bool newRule = incM != null, hasCard = cardM != null;
        bool caster = spells != null && spells.Methods.Any(x => x.Name == "Caster");
        Console.WriteLine("Card236Test: GE " + ver + " gegen PoV " + povVer + " (Reserve: " + (newRule ? "Anteil je Support" : "+5 je Support") +
                          ", Gem-Karte: " + (hasCard ? "ja" : "nein") + ", SpellGems.Caster: " + (caster ? "ja" : "nein") + ")");
        TypeDefinition gp = gm.GetType(Plugin);

        // ---------------------------------------------------------------- (1) Aura-Reserve
        Console.WriteLine("(1) Aura-Reserve");
        List<string> ro = Tok(reserveOf);
        Ok(reserveOf != null && Seq(ro, "str:reserve-share", "call:GemDef::P", "call:Mathf::Max", "mul"), "PoV: ReserveOf beginnt mit Anteil x max(0, volles Eitr)");
        if (newRule)
        {
            List<string> it = Tok(incM);
            Ok(Seq(it, "ld:Gifts", "str:gem.board.support-reserve-inc", "call:Tunables::Of", "call:Mathf::Max", "ld:Supports", "call:List`1::get_Count", "mul"),
               "PoV: SupportReserveInc = max(0, Regler gem.board.support-reserve-inc) x Zahl der Supports, Gifts = 0");
            Ok(Run(ro, "r4:1", "ldarg.0", "call:GemBoard::SupportReserveInc", "add", "mul"), "PoV: ReserveOf rechnet x (1 + SupportReserveInc)");
            Ok(!ro.Contains("str:gem.board.support-reserve"), "PoV: der alte Regler gem.board.support-reserve (+5 Eitr) steht nicht mehr in ReserveOf");
        }
        else
        {
            Ok(ro.Contains("str:gem.board.support-reserve"), "PoV (bis 7.2): ReserveOf rechnet + Regler gem.board.support-reserve je Support");
            Ok(!ro.Any(x => x.Contains("SupportReserveInc")), "PoV (bis 7.2): kein SupportReserveInc");
        }
        Ok(Seq(ro, "ld:Mods", "ld:CostMore", "mul") && Seq(ro, "r4:0.1", "r4:1"), "PoV: danach x CostMore x max(0,1; 1 - Effizienz)");

        // GEs Zuschlag gegen beide Formeln: (fixed + 5n) bzw. fixed x (1 + 0,2n), jeweils x CostMore x Effizienz-Faktor
        float[][] rows =
        {
            //          fixed share  full  supports costMore eff
            new float[] { 30f, 0.25f, 200f, 0f, 1f,   0f },
            new float[] { 30f, 0.25f, 200f, 2f, 1f,   0f },
            new float[] { 30f, 0.25f, 400f, 3f, 1.2f, 0.3f },
            new float[] { 25f, 0f,    200f, 1f, 1f,   0f },   // eigene Aura: Anteil 0
            new float[] { 25f, 0f,    150f, 4f, 1.5f, 0.95f } // Effizienz-Deckel 0,1
        };
        bool allNew = true, allOld = true;
        foreach (float[] r in rows)
        {
            float fixedVal = r[0], share = r[1], full = r[2], n = r[3], cm = r[4], eff = Math.Max(0.1f, 1f - r[5]);
            float inc = 0.2f * n;
            float povNew = share * full * (1f + inc) * cm * eff;
            float geNew = povNew + (float)Call("ReserveAdd", fixedVal, share, full, inc) * cm * eff;
            if (!Near(geNew, fixedVal * (1f + inc) * cm * eff)) allNew = false;
            float povOld = (share * full + 5f * n) * cm * eff;
            float geOld = povOld + (float)Call("ReserveAdd", fixedVal, share, full, 0f) * cm * eff;
            if (!Near(geOld, (fixedVal + 5f * n) * cm * eff)) allOld = false;
        }
        Ok(allNew, "neue Regel: PoV + GE-Zuschlag = fester Wert x (1 + 0,2 x Supports) x CostMore x Effizienz (" + rows.Length + " Faelle, auch eigene Auren mit Anteil 0)");
        Ok(allOld, "alte Regel (Anteil 0): PoV + GE-Zuschlag = (fester Wert + 5 x Supports) x CostMore x Effizienz, wie bis 2.3.5");
        Ok(Near((float)Call("ReserveAdd", 30f, 0.25f, 200f, 0.4f), (30f - 50f) * 1.4f), "ReserveAdd(30; 25 % von 200; +40 %) = -28");
        Ok(Near((float)Call("ReserveAdd", 30f, 0.25f, -5f, 0f), 30f) && Near((float)Call("ReserveAdd", 30f, 0f, 200f, -1f), 30f), "ReserveAdd klemmt volles Eitr und Anteil bei 0");
        // Gifts: PoV liefert Anteil 0 und rechnet + per-support x Supports selbst; GE ersetzt nur den Grundwert
        Ok(Near(0.25f * 200f + 8f * 2f + (float)Call("ReserveAdd", 30f, 0.25f, 200f, 0f), 30f + 16f), "Gifts (Anteil 0): fester Wert + PoVs eigener Zuschlag je Support");

        List<string> rp = Tok(M(gp, "ReservePostfix")), bindAll = gp.Methods.SelectMany(Tok).ToList();
        Ok(Seq(rp, "call:PoVGemLevelsPlugin::ReserveInc", "call:PoVGemLevelsPlugin::ReserveAdd"), "GE: ReservePostfix rechnet mit ReserveInc und ReserveAdd");
        Ok(Seq(Tok(M(gp, "ReserveInc")), "ld:mReserveInc", "call:MethodBase::Invoke"), "GE: ReserveInc fragt PoVs SupportReserveInc (Regler und Gifts-Ausnahme kommen von PoV)");
        Ok(bindAll.Contains("str:SupportReserveInc"), "GE: bindet GemBoard.SupportReserveInc optional (fehlt unter PoV 7.2.1 -> Anteil 0)");
        // ausgefuehrt: ohne gebundene Methode ist der Anteil 0, die Regel die alte
        Set("mReserveInc", null);
        Ok(!(bool)p.GetProperty("ReserveNewRule", S).GetValue(null, null) && Near((float)Call("ReserveInc", new object()), 0f), "ohne SupportReserveInc: ReserveNewRule = nein, Anteil 0");

        // ---------------------------------------------------------------- (2) Gem-Karte
        Console.WriteLine("(2) Gem-Karte");
        if (hasCard)
        {
            List<string> ct = Tok(cardM);
            Ok(ct.Count(x => x == "call:GemItems::RankOf") == 1, "PoV: GemText.Card hat genau eine Rang-Stelle (GemItems.RankOf)");
            Ok(Seq(ct, "call:GemItems::RankOf", "st:Rank", "call:GemLevels::Working", "st:Title", "call:GemText::Metrics", "st:Description", "st:DamageTypes", "st:Tags"),
               "PoV: Card rechnet Rang -> Working -> Titel, Kennzahlen, Beschreibung, Damage types, Tags");
            TypeDefinition gc = text.NestedTypes.FirstOrDefault(x => x.Name == "GemCard");
            Func<string, string> ft = delegate(string n) { FieldDefinition f = gc == null ? null : gc.Fields.FirstOrDefault(x => x.Name == n); return f == null ? null : f.FieldType.FullName; };
            Ok(gc != null && ft("Node") == "PassiveTree.Gems.Node" && ft("Description") == "System.String" && ft("DamageTypes") == "System.String" && ft("Tags") == "System.String",
               "PoV: GemCard.Node, Description, DamageTypes, Tags");
            Ok(gc != null && ft("Metrics") != null && ft("Metrics").Contains("List`1<System.Collections.Generic.KeyValuePair`2<System.String,System.String>>") &&
               ft("Rows") != null && ft("Rows").Contains("List`1<System.String>"), "PoV: GemCard.Metrics = Liste (Name, Wert), Rows = Liste von Texten");
            FieldDefinition nr = node == null ? null : node.Fields.FirstOrDefault(x => x.Name == "Reserve");
            Ok(nr != null && nr.FieldType.FullName == "System.Single", "PoV: Node.Reserve (was die Aura gerade reserviert)");
            List<string> mt = Tok(M(text, "Metrics"));
            Ok(Seq(mt, "str:gem.card.reserve", "str:Eitr reserve", "call:GemBoard::ReserveShare", "call:GemText::Pct", "str:gem:reserve", "call:GemText::M"),
               "PoV: Kennzahl 'Eitr reserve' = Anteil in Prozent, Name ueber Wiki-Begriff gem:reserve");
            TypeDefinition tip = pm.GetType("PassiveTree.UI.ItemTooltip");
            List<string> gb = Tok(M(tip, "GemBody"));
            Ok(Seq(gb, "ld:Metrics", "ld:Description", "ld:Rows", "call:ItemTooltip::get_Details", "ld:Requires", "ld:DamageTypes", "ld:Tags", "ld:Warning"),
               "PoV: Tooltip zeigt Kennzahlen, Beschreibung, Zeilen; Requires, Damage types und Tags nur mit Alt (Details)");
        }
        else Ok(text != null && M(text, "Rows") != null && !text.NestedTypes.Any(x => x.Name == "GemCard"), "PoV (bis 7.2): keine Gem-Karte, Tooltip ueber GemText.Rows");

        bool patches = gp.Methods.Concat(gp.NestedTypes.SelectMany(x => x.Methods)).Any(x => Seq(Tok(x), "ld:mCard", "str:CardPostfix", "str:CardTranspiler"));
        Ok(Seq(Tok(M(gp, "InitCard")), "str:Card", "call:PoVGemLevelsPlugin::CardMissing") && patches, "GE: InitCard bindet GemText.Card und patcht Postfix und Transpiler");
        Ok(Seq(Tok(M(gp, "CardPostfix")), "call:PoVGemLevelsPlugin::CardNow", "call:PoVGemLevelsPlugin::FireRows", "call:PoVGemLevelsPlugin::LevelLine", "call:PoVGemLevelsPlugin::CardReserve", "call:PoVGemLevelsPlugin::CardDetails"),
           "GE: CardPostfix -> wirkende Werte, Feuer-Aura, Level-Zeile, Reserve, Alt-Zeilen");
        Ok(Seq(Tok(M(gp, "CardNow")), "ld:fCardDescription", "call:PoVGemLevelsPlugin::AddNow"), "GE: wirkende Werte arbeiten auf der Beschreibung der Karte");
        Ok(Seq(Tok(M(gp, "CardReserve")), "ld:reserveById", "ld:fCardNode", "call:PoVGemLevelsPlugin::ReserveInc", "ld:fNodeReserve", "call:PoVGemLevelsPlugin::ReserveText", "call:PoVGemLevelsPlugin::ReserveMetric"),
           "GE: Reserve-Kennzahl aus festem Wert, PoVs Anteil und Node.Reserve");
        Ok(Seq(Tok(M(gp, "CardDetails")), "call:PoVGemLevelsPlugin::SupportedByCard", "ld:fCardTags", "call:PoVGemLevelsPlugin::SpellRestNote", "ld:fCardDamageTypes"),
           "GE: Alt-Zeilen: Compatible supports unter Tags, rest as hinter Damage types");
        Ok(Seq(Tok(M(gp, "RowsPostfix")), "call:PoVGemLevelsPlugin::AddNow", "call:PoVGemLevelsPlugin::AddSupportedBy", "call:PoVGemLevelsPlugin::LevelLine"),
           "GE: der alte Tooltip (GemText.Rows) nimmt dieselbe Level-Zeile");
        MethodDefinition ctM = gp.NestedTypes.SelectMany(x => x.Methods).FirstOrDefault(x => x.DeclaringType.Name.Contains("CardTranspiler") && x.Name == "MoveNext");
        Ok(ctM != null && Seq(Tok(ctM), "str:RankOf", "ld:mItemOf") && Tok(ctM).Any(x => x == "st:cardSites" || x == "ld:cardSites"), "GE: CardTranspiler ersetzt GemItems.RankOf und zaehlt die Stelle");

        // ausgefuehrt: Text und Stelle der Kennzahl, Anhaengen
        Ok((string)Call("ReserveText", 30f, 0f, 1f, -1f) == "30", "Karte ohne Board: fester Wert '30'");
        Ok((string)Call("ReserveText", 30f, 0.4f, 1f, -1f) == "42 (+40%)", "Karte, Board noch ohne Wert: 30 x 1,4 = '42 (+40%)'");
        Ok((string)Call("ReserveText", 30f, 0.4f, 1.25f, -1f) == "52.5 (+40%)", "mit CostMore 1,25: '52.5 (+40%)'");
        Ok((string)Call("ReserveText", 30f, 0.2f, 1f, 33.333f) == "33.3 (+20%)", "auf dem Board: Node.Reserve gerundet '33.3 (+20%)' (dieselbe Zahl summiert Gem Rows)");
        Ok((string)Call("ReserveText", 30f, 0f, 1f, 18f) == "18", "auf dem Board ohne Supports (z. B. mit Effizienz): '18'");
        var metrics = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Radius", "8m"), new KeyValuePair<string, string>("<link=\"gem:reserve\">Eitr-Reserve</link>", "25%") };
        Ok((int)Call("ReserveMetric", metrics, "Eitr reserve") == 1, "Kennzahl ueber den Wiki-Begriff gem:reserve gefunden (auch uebersetzt)");
        metrics[1] = new KeyValuePair<string, string>("Eitr reserve", "25%");
        Ok((int)Call("ReserveMetric", metrics, "Eitr reserve") == 1 && (int)Call("ReserveMetric", metrics.GetRange(0, 1), "Eitr reserve") == -1, "Kennzahl ueber den Namen gefunden; fehlt sie, -1 (GE haengt sie an)");
        Ok((string)Call("JoinDetail", "Aura, Area", "Compatible supports (2): A, B", "\n") == "Aura, Area\nCompatible supports (2): A, B", "Alt: Compatible supports als zweite Zeile unter Tags");
        Ok((string)Call("JoinDetail", null, "X", "\n") == "X" && (string)Call("JoinDetail", "T; rest as fire", "rest as fire", "; ") == "T; rest as fire" && (string)Call("JoinDetail", "T", null, "; ") == "T",
           "Anhaengen: leer -> nur Zusatz, nie doppelt, ohne Zusatz unveraendert");

        // ausgefuehrt mit PoVs GemInstance und GemDef: Rang ueber 5 an einem Gem mit Hoechstrang 5 bleibt das Level
        Type tDef = pov.GetType("PassiveTree.Gems.GemDef", true), tGi = pov.GetType("PassiveTree.Gems.GemInstance", true);
        MethodInfo getter = p.GetMethods(S).First(x => x.Name == "Getter" && x.IsGenericMethodDefinition && x.GetParameters().Length == 1);
        MethodInfo povField = p.GetMethod("PovField", S);
        Func<Type, string, object> pf = delegate(Type t, string n) { return povField.Invoke(null, new object[] { t, n }); };
        Set("giRank", getter.MakeGenericMethod(typeof(int)).Invoke(null, new[] { pf(tGi, "Rank") }));
        Set("giDef", getter.MakeGenericMethod(typeof(object)).Invoke(null, new[] { pf(tGi, "Def") }));
        Set("giIid", getter.MakeGenericMethod(typeof(string)).Invoke(null, new[] { pf(tGi, "Iid") }));
        Set("mDefTopRank", tDef.GetProperty("TopRank", I).GetGetMethod(true));
        Set("gemOn", true);
        FieldInfo fRole = tDef.GetField("Role");
        Func<int, int, object> gi = delegate(int role, int rank)
        {
            object d = Activator.CreateInstance(tDef);
            tDef.GetField("Id").SetValue(d, "test-" + role);
            fRole.SetValue(d, Enum.ToObject(fRole.FieldType, role));
            object g = Activator.CreateInstance(tGi);
            tGi.GetField("Def").SetValue(g, d);
            tGi.GetField("Rank").SetValue(g, rank);
            return g;
        };
        object aura13 = gi(3, 13), skill13 = gi(1, 13);
        int top = (int)tDef.GetProperty("TopRank", I).GetValue(tGi.GetField("Def").GetValue(aura13), null);
        Ok(top == 5 && (int)tDef.GetProperty("TopRank", I).GetValue(tGi.GetField("Def").GetValue(skill13), null) == 15, "PoV: Hoechstrang Aura 5, Skill-Gem 15");
        Ok((int)Call("EffRank", aura13) == 13, "EffRank: Aura mit Rang 13 (aus EffRankOfItem, ohne Iid) bleibt 13 (vor 2.3.6: 5, Titel und Text der Karte standen auf Level 5)");
        Ok((int)Call("EffRank", skill13) == 13, "EffRank: Skill-Gem behaelt PoVs Rang 13");
        Ok(!logged.Any(x => x.StartsWith("Warning") || x.StartsWith("Error")), "keine Warnung dabei" + (logged.Count > 0 ? " (" + logged[0] + ")" : ""));

        // ---------------------------------------------------------------- (3) Zepter
        Console.WriteLine("(3) Zepter im Schleiffenster");
        Type pick = pl.GetType("Senfdeckel.PoVGemLevels.CutPick", true);
        int sc = (int)pick.GetField("WeaponScepters", S).GetRawConstantValue();
        var words = (string[])pick.GetField("WeaponWords", S).GetValue(null);
        Ok(words[sc] == "Scepters" && (int)pick.GetMethod("WeaponBit", S).Invoke(null, new object[] { "Scepters" }) == sc, "Kaestchen 'Scepters' = WeaponKind Scepters (Bit " + sc + ")");
        Ok((bool)Call("CwHasCaster", pov.GetType("PassiveTree.Gems.SpellGems", true)) == caster && !(bool)Call("CwHasCaster", new object[] { null }),
           "CwHasCaster: " + (caster ? "PoV hat SpellGems.Caster (Stab oder Zepter)" : "PoV ohne SpellGems.Caster (nur Stab)"));
        if (caster)
        {
            List<string> may = Tok(M(spells, "MayCast")), cs = Tok(M(spells, "Caster"));
            Ok(Seq(may, "call:SpellGems::AnyWeapon", "call:SpellGems::Caster") && Seq(cs, "call:SpellGems::Staff", "call:SpellGems::Sceptre"), "PoV: MayCast = jede Waffe oder Caster (Stab oder Zepter)");
        }
        List<string> wo = Tok(M(gp, "CwWeaponsOf"));
        Ok(Seq(wo, "ld:mCwAnyWeapon", "ld:cwCasterSceptre", "ld:fCwDefCastWith"), "GE: CwWeaponsOf setzt das Zepter-Kaestchen nur mit SpellGems.Caster und nur bei Zaubern, die nicht mit jeder Waffe gehen");

        // ---------------------------------------------------------------- (4) Alt/Pin der Bridge
        Console.WriteLine("(4) Alt/Pin-Tooltip der Bridge im Schleiffenster");
        Ok(!(bool)Call("HoldAllowed", true, true) && (bool)Call("HoldAllowed", true, false) && !(bool)Call("HoldAllowed", false, false) && !(bool)Call("HoldAllowed", false, true),
           "HoldAllowed: gehalten wird nur, wenn das Schleiffenster zu ist");
        Ok(Seq(Tok(M(gp, "SenHoldingPostfix")), "ld:senHoldOk", "ld:cwActive", "call:PoVGemLevelsPlugin::HoldAllowed"), "GE: Postfix auf Holding fragt cwActive");
        Ok(Seq(Tok(M(gp, "SenBindHold")), "str:SeneaLUI.PovSkills.TooltipLinks", "str:get_Holding", "ld:povHarmony", "str:SenHoldingPostfix"), "GE: bindet TooltipLinks.get_Holding beim ersten Oeffnen des Schleiffensters");
        Ok(Seq(Tok(M(gp, "SenBind")), "call:PoVGemLevelsPlugin::SenBindHold"), "GE: SenBind ruft SenBindHold");
        string bridge = args.Length > 2 ? args[2] : "-";
        if (bridge != "-" && File.Exists(bridge))
        {
            ModuleDefinition bm = ModuleDefinition.ReadModule(bridge);
            TypeDefinition tl = bm.GetType("SeneaLUI.PovSkills.TooltipLinks");
            if (tl == null) Ok(true, "Bridge " + Path.GetFileName(Path.GetDirectoryName(bridge)) + ": ohne TooltipLinks (kein Alt/Pin), nichts zu binden");
            else
            {
                MethodDefinition h = M(tl, "get_Holding");
                Ok(h != null && h.IsStatic && h.ReturnType.FullName == "System.Boolean" && h.Parameters.Count == 0, "Bridge: static bool TooltipLinks.get_Holding()");
                Ok(h != null && h.Body.CodeSize > 20, "Bridge: get_Holding ist zu gross zum Einbetten (" + (h != null ? h.Body.CodeSize : 0) + " Bytes IL, Mono bettet bis 20 ein): der Patch greift auch bei schon uebersetzten Aufrufern");
                // Alles Halten haengt an Holding: Pin() wird nur vom Tick nach Holding und vom Neuaufbau eines schon gepinnten Tooltips gerufen
                var all = tl.Methods.Concat(tl.NestedTypes.SelectMany(x => x.Methods)).ToList();
                var pinCallers = all.Where(x => Tok(x).Contains("call:TooltipLinks::Pin")).ToList();
                var tick = all.FirstOrDefault(x => Run(Tok(x), "call:TooltipLinks::get_Holding", "stloc.0"));
                Ok(tick != null && Seq(Tok(tick), "call:TooltipLinks::get_Holding", "ld:_pinned", "call:TooltipLinks::Pin", "ld:_pinned", "call:TooltipLinks::Unpin"),
                   "Bridge: der Tick pinnt, wenn Holding ja sagt, und loest, wenn Holding nein sagt");
                Ok(pinCallers.Count > 0 && pinCallers.All(x => x == tick || Tok(x).Contains("ld:_pinned")), "Bridge: Pin() nur aus dem Tick oder beim Neuaufbau eines schon gepinnten Tooltips (" + pinCallers.Count + " Stellen)");
                Ok(Seq(Tok(M(tl, "ShowPrefix")), "call:TooltipLinks::get_Holding") && Seq(Tok(M(tl, "ExitPrefix")), "call:TooltipLinks::get_Holding"), "Bridge: Show und Exit fragen Holding");
                var blockers = all.Where(x => { List<string> t = Tok(x); return Run(t, "ldc.i4.1", "call:CanvasGroup::set_blocksRaycasts"); }).Select(x => x.Name).ToList();
                Ok(blockers.Count > 0 && blockers.All(x => x == "Pin" || x.Contains("b__")), "Bridge: Klicks nimmt der Tooltip nur gepinnt an (" + string.Join(", ", blockers.ToArray()) + ")");
            }
        }
        else Console.WriteLine("  --   keine Bridge-DLL uebergeben, Bridge-Teil ausgelassen");

        Console.WriteLine(bad == 0 ? "Card236Test: alle " + cases + " Faelle ok" : "Card236Test: " + bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }
}

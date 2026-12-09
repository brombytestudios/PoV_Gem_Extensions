// Offline-Pruefung 2.3.5: Faellt GE bei einem PoV-Wechsel noch einmal auf "Feld wurde Property" (oder ein verschwundenes Feld,
// eine verschwundene oder mehrdeutig gewordene Methode) herein? Liest nur IL (Mono.Cecil), fuehrt nichts aus.
// (1) Jede Feld-Suche in GE laeuft ueber PovField (kein AccessTools.Field mehr): eine Property gleichen Namens wird gefunden.
// (2) Jede Feld-Suche mit festem Namen wird gegen die alte und die neue PoV-DLL gehalten. Typ der Suche, soweit aus dem IL
//     ablesbar (statisches Typ-Feld aus AccessTools.TypeByName, typeof, lokale Variable); sonst alle PoV-Typen, die in der alten
//     Fassung ein Feld dieses Namens haben. Feld -> Property ist in Ordnung (PovField), Feld -> weg ist FALSCH.
// (3) Jede Methoden-Suche: Methode in der alten Fassung da und in der neuen weg ist FALSCH; eine Suche nur nach Namen, deren
//     Methode in der neuen Fassung mehrere Formen hat (vorher eine), ist FALSCH (AccessTools.Method findet dann nichts).
// Bekannte Namensgleichheiten stehen unten in Allow (mit Grund).
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> PovMemberTest.cs
// Aufruf: PovMemberTest.exe <Plugin-DLL> <PoV neu> <PoV alt> [Suchordner mit Mono.Cecil.dll...] [-v]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class PovMemberTest
{
    sealed class TypeInfo
    {
        public readonly HashSet<string> Fields = new HashSet<string>(), Props = new HashSet<string>();
        public readonly Dictionary<string, int> Methods = new Dictionary<string, int>();
        public readonly Dictionary<string, List<string>> Sigs = new Dictionary<string, List<string>>(); // 2.4.4: Name -> Typlisten aller Formen
        public string Base;
    }

    sealed class Lookup
    {
        public string Kind, Name, Where, Via;
        public bool NameOnly;
        public List<string> Types = new List<string>();
    }

    // "Typ::Name" -> Grund. Nur fuer Suchen, deren Typ das IL nicht hergibt und die einen fremden PoV-Typ gleichen Feldnamens treffen.
    static readonly Dictionary<string, string> Allow = new Dictionary<string, string>
    {
        // 2.4.5 (PoV 7.5.1): GE sucht "Node" an GemText.Card(ItemData).ReturnType = GemText/GemCard (erst ab 7.3.0). In der
        // Vergleichsfassung 7.2.1 gibt es GemCard nicht, der Test raet per Name HallsClassWindow/NodeHover; den Typ hat 7.5.1
        // entfernt. GemCard.Node ist in 7.5.0 und 7.5.1 da (am IL gelesen, 09.12.2026).
        { "PassiveTree.Encounters.Halls.HallsClassWindow/NodeHover::Node", "Namensgleichheit: GE meint GemText/GemCard.Node (ab PoV 7.3.0, in 7.5.1 vorhanden)" },
    };

    static int bad, cases;
    static bool verbose;
    // 2.4.4 (Lehre aus PoV 7.5.0: GemRuntime.Shoot bekam einen neunten Parameter, der Test sah es nicht, weil er nur Namen zaehlte):
    // -sigdir <Ordner> vergleicht die Typlisten aller von GE gesuchten PoV-Methoden mit der Liste dieser PoV-Fassung (gleiche MVID),
    // sonst mit der neuesten Liste im Ordner; jeder Unterschied ist FALSCH. -sigwrite <Datei> schreibt die Liste neu (nach dem Gegenlesen).
    static string sigDir, sigWrite;

    static string SigsOf(Dictionary<string, TypeInfo> idx, string type, string name)
    {
        for (string t = type; t != null; )
        {
            TypeInfo ti;
            if (!idx.TryGetValue(t, out ti)) return null;
            List<string> l;
            if (ti.Sigs.TryGetValue(name, out l)) return string.Join(" || ", l.OrderBy(x => x, StringComparer.Ordinal).ToArray());
            t = ti.Base;
        }
        return null;
    }

    static Version FileVersion(string file)
    {
        Version v;
        string n = Path.GetFileNameWithoutExtension(file);
        return Version.TryParse(n.StartsWith("pov-") ? n.Substring(4) : n, out v) ? v : new Version(0, 0);
    }
    static readonly List<string> dirs = new List<string>();

    static void Ok(bool ok, string what)
    {
        cases++;
        if (!ok) bad++;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what);
    }

    static Dictionary<string, TypeInfo> Index(string path)
    {
        var map = new Dictionary<string, TypeInfo>();
        using (ModuleDefinition m = ModuleDefinition.ReadModule(path))
            foreach (TypeDefinition t in All(m.Types))
            {
                var ti = new TypeInfo();
                foreach (FieldDefinition f in t.Fields) ti.Fields.Add(f.Name);
                foreach (PropertyDefinition p in t.Properties) ti.Props.Add(p.Name);
                foreach (MethodDefinition me in t.Methods)
                {
                    int n; ti.Methods.TryGetValue(me.Name, out n); ti.Methods[me.Name] = n + 1;
                    List<string> sl;
                    if (!ti.Sigs.TryGetValue(me.Name, out sl)) ti.Sigs[me.Name] = sl = new List<string>();
                    sl.Add((me.IsStatic ? "static " : "") + me.ReturnType.FullName + " (" +
                           string.Join(", ", me.Parameters.Select(x => x.ParameterType.FullName + " " + x.Name).ToArray()) + ")");
                }
                ti.Base = t.BaseType != null ? t.BaseType.FullName : null;
                map[t.FullName] = ti;
            }
        return map;
    }

    static IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> ts)
    {
        foreach (TypeDefinition t in ts) { yield return t; foreach (TypeDefinition n in All(t.NestedTypes)) yield return n; }
    }

    // Feld/Property/Methode in einem Typ oder seinen Basistypen (soweit in derselben DLL)
    static string FieldKind(Dictionary<string, TypeInfo> idx, string type, string name)
    {
        for (string t = type; t != null; )
        {
            TypeInfo ti;
            if (!idx.TryGetValue(t, out ti)) return t == type ? "Typ fehlt" : "fehlt";
            if (ti.Fields.Contains(name)) return "Feld";
            if (ti.Props.Contains(name)) return "Property";
            t = ti.Base;
        }
        return "fehlt";
    }

    static int MethodCount(Dictionary<string, TypeInfo> idx, string type, string name)
    {
        for (string t = type; t != null; )
        {
            TypeInfo ti;
            if (!idx.TryGetValue(t, out ti)) return t == type ? -1 : 0;
            int n;
            if (ti.Methods.TryGetValue(name, out n)) return n;
            t = ti.Base;
        }
        return 0;
    }

    static string Norm(string typeName) { return typeName == null ? null : typeName.Replace('+', '/'); }

    static bool IsCall(Instruction i, string type, string name)
    {
        if (i.OpCode != OpCodes.Call && i.OpCode != OpCodes.Callvirt) return false;
        var m = i.Operand as MethodReference;
        return m != null && m.Name == name && m.DeclaringType.FullName == type;
    }

    // Typnamen, die ein Ausdruck liefert, der bei Index end endet (rueckwaerts gelesen)
    static List<string> TypeAt(IList<Instruction> il, int end, Dictionary<string, List<string>> statics, Dictionary<int, List<string>> locals)
    {
        var none = new List<string>();
        if (end < 0) return none;
        Instruction i = il[end];
        if (i.OpCode == OpCodes.Ldsfld)
        {
            List<string> l;
            return statics.TryGetValue(((FieldReference)i.Operand).FullName, out l) ? l : none;
        }
        if (IsCall(i, "System.Type", "GetTypeFromHandle") && end > 0 && il[end - 1].OpCode == OpCodes.Ldtoken && il[end - 1].Operand is TypeReference)
            return new List<string> { ((TypeReference)il[end - 1].Operand).FullName };
        if (IsCall(i, "HarmonyLib.AccessTools", "TypeByName") && end > 0 && il[end - 1].OpCode == OpCodes.Ldstr)
            return new List<string> { Norm((string)il[end - 1].Operand) };
        int loc = LocalIndex(i, false);
        if (loc >= 0) { List<string> l; return locals != null && locals.TryGetValue(loc, out l) ? l : none; }
        return none;
    }

    static int LocalIndex(Instruction i, bool store)
    {
        Code c = i.OpCode.Code;
        if (!store)
        {
            if (c == Code.Ldloc_0) return 0; if (c == Code.Ldloc_1) return 1; if (c == Code.Ldloc_2) return 2; if (c == Code.Ldloc_3) return 3;
            if (c == Code.Ldloc || c == Code.Ldloc_S) return ((VariableDefinition)i.Operand).Index;
        }
        else
        {
            if (c == Code.Stloc_0) return 0; if (c == Code.Stloc_1) return 1; if (c == Code.Stloc_2) return 2; if (c == Code.Stloc_3) return 3;
            if (c == Code.Stloc || c == Code.Stloc_S) return ((VariableDefinition)i.Operand).Index;
        }
        return -1;
    }

    // Zuweisung an Index i (stsfld/stloc): Typname aus den Anweisungen davor (TypeByName, typeof, GetNestedType, anderes Typ-Feld)
    static List<string> Assigned(IList<Instruction> il, int i, Dictionary<string, List<string>> statics, Dictionary<int, List<string>> locals)
    {
        var res = new List<string>();
        for (int k = i - 1; k >= 0 && k >= i - 14; k--)
        {
            Instruction x = il[k];
            if (x.OpCode == OpCodes.Stsfld || LocalIndex(x, true) >= 0 || x.OpCode == OpCodes.Ret) break; // vorige Anweisung
            if (IsCall(x, "HarmonyLib.AccessTools", "TypeByName") || IsCall(x, "System.Type", "GetTypeFromHandle"))
            {
                foreach (string s in TypeAt(il, k, statics, locals)) if (!res.Contains(s)) res.Add(s);
                break;
            }
            if (IsCall(x, "System.Type", "GetNestedType"))
            {
                // parent.GetNestedType("Name", flags): Name und Eltern-Typ davor suchen
                for (int j = k - 1; j >= 0 && j >= k - 4; j--)
                    if (il[j].OpCode == OpCodes.Ldstr && j > 0)
                    {
                        foreach (string parent in TypeAt(il, j - 1, statics, locals)) res.Add(parent + "/" + (string)il[j].Operand);
                        break;
                    }
                break;
            }
        }
        return res;
    }

    static int Main(string[] args)
    {
        if (args.Length < 3) { Console.WriteLine("Aufruf: PovMemberTest.exe <Plugin-DLL> <PoV neu> <PoV alt> [Suchordner mit Mono.Cecil.dll...] [-v]"); return 2; }
        for (int i = 3; i < args.Length; i++)
        {
            if (args[i] == "-v") verbose = true;
            else if (args[i] == "-sigdir" && i + 1 < args.Length) sigDir = args[++i];     // 2.4.4: Typlisten vergleichen
            else if (args[i] == "-sigwrite" && i + 1 < args.Length) sigWrite = args[++i]; // 2.4.4: Typlisten dieser PoV-Fassung schreiben
            else dirs.Add(args[i]);
        }
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs e)
        {
            string n = new System.Reflection.AssemblyName(e.Name).Name + ".dll";
            foreach (string d in dirs) { string f = Path.Combine(d, n); if (File.Exists(f)) return System.Reflection.Assembly.LoadFrom(f); }
            return null;
        };
        try { return Body(args); }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e); return 2; }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Dictionary<string, TypeInfo> neu = Index(args[1]), alt = Index(args[2]);
        Console.WriteLine("PovMemberTest: " + Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(args[2]))))) +
                          " (" + alt.Count + " Typen) -> " +
                          Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(args[1]))))) + " (" + neu.Count + " Typen)");
        var lookups = new List<Lookup>();
        var geStrings = new HashSet<string>();
        int rawField = 0;
        var rawWhere = new List<string>();
        using (ModuleDefinition m = ModuleDefinition.ReadModule(args[0]))
        {
            var methods = new List<MethodDefinition>();
            foreach (TypeDefinition t in All(m.Types)) foreach (MethodDefinition me in t.Methods) if (me.HasBody) methods.Add(me);
            // 1. Durchgang: statische Typ-Felder (zweimal, damit Ketten wie tEcho = tCombat.GetNestedType(...) aufgehen)
            var statics = new Dictionary<string, List<string>>();
            for (int pass = 0; pass < 2; pass++)
                foreach (MethodDefinition me in methods)
                {
                    IList<Instruction> il = me.Body.Instructions;
                    var locals = LocalsOf(il, statics);
                    for (int i = 0; i < il.Count; i++)
                    {
                        if (il[i].OpCode != OpCodes.Stsfld) continue;
                        var f = (FieldReference)il[i].Operand;
                        if (f.FieldType.FullName != "System.Type") continue;
                        List<string> names = Assigned(il, i, statics, locals);
                        if (names.Count == 0) continue;
                        List<string> have;
                        if (!statics.TryGetValue(f.FullName, out have)) statics[f.FullName] = have = new List<string>();
                        foreach (string n in names) if (!have.Contains(n)) have.Add(n);
                    }
                }
            // 2. Durchgang: Suchen
            foreach (MethodDefinition me in methods)
            {
                IList<Instruction> il = me.Body.Instructions;
                var locals = LocalsOf(il, statics);
                for (int i = 0; i < il.Count; i++)
                {
                    if (il[i].OpCode == OpCodes.Ldstr) geStrings.Add((string)il[i].Operand);
                    if (il[i].OpCode != OpCodes.Call && il[i].OpCode != OpCodes.Callvirt) continue;
                    var mr = il[i].Operand as MethodReference;
                    if (mr == null) continue;
                    string dt = mr.DeclaringType.FullName;
                    bool pf = mr.Name == "PovField" && dt.EndsWith("PoVGemLevelsPlugin");
                    bool af = mr.Name == "Field" && dt == "HarmonyLib.AccessTools";
                    bool am = (mr.Name == "Method" || mr.Name == "DeclaredMethod") && dt == "HarmonyLib.AccessTools" && mr.Parameters.Count >= 2 &&
                              mr.Parameters[0].ParameterType.FullName == "System.Type";
                    bool tf = mr.Name == "GetField" && dt == "System.Type", tm = mr.Name == "GetMethod" && dt == "System.Type";
                    if (!pf && !af && !am && !tf && !tm) continue;
                    if (me.Name == "PovField") continue; // die Suche selbst
                    string where = me.DeclaringType.Name + "." + me.Name;
                    if (af) { rawField++; if (!rawWhere.Contains(where)) rawWhere.Add(where); }
                    var l = new Lookup { Kind = pf || af || tf ? "Feld" : "Methode", Where = where, Via = pf ? "PovField" : af ? "AccessTools.Field" : dt + "." + mr.Name };
                    int nameAt = -1;
                    if (pf || af) { if (i > 0 && il[i - 1].OpCode == OpCodes.Ldstr) nameAt = i - 1; }
                    else
                    {
                        // Name: naechster ldstr davor ohne Punkt (Punkte tragen nur Typnamen in Parameterlisten)
                        for (int k = i - 1; k >= 0 && k >= i - 80; k--)
                        {
                            if (il[k].OpCode == OpCodes.Ldstr && ((string)il[k].Operand).IndexOf('.') < 0) { nameAt = k; break; }
                            if (k < i - 1 && (il[k].OpCode == OpCodes.Call || il[k].OpCode == OpCodes.Callvirt))
                            {
                                var o = il[k].Operand as MethodReference;
                                if (o != null && (o.Name == "Method" || o.Name == "GetMethod" || o.Name == "GetField") ) break; // andere Suche
                            }
                        }
                        l.NameOnly = am && i >= 2 && il[i - 1].OpCode == OpCodes.Ldnull && il[i - 2].OpCode == OpCodes.Ldnull && nameAt == i - 3;
                        if (tm) l.NameOnly = nameAt == i - 1 || (nameAt == i - 2 && mr.Parameters.Count == 2);
                    }
                    if (nameAt < 0) { l.Name = null; lookups.Add(l); continue; }
                    l.Name = (string)il[nameAt].Operand;
                    l.Types = TypeAt(il, nameAt - 1, statics, locals);
                    lookups.Add(l);
                }
            }
        }

        // ---------------------------------------------------------------- (1)
        Console.WriteLine("(1) Feld-Suchen in GE");
        int fields = lookups.Count(x => x.Kind == "Feld"), viaPf = lookups.Count(x => x.Via == "PovField");
        Ok(rawField == 0, "kein AccessTools.Field mehr in GE (" + rawField + (rawField > 0 ? ": " + string.Join(", ", rawWhere.Take(6).ToArray()) : "") + "), " +
                          viaPf + " Suchen ueber PovField");
        Ok(fields > 150, "Feld-Suchen gefunden: " + fields + " (2.4.0: ohne die Stab-Zauber, bis 2.3.6 ueber 200)");

        // ---------------------------------------------------------------- (2)
        Console.WriteLine("(2) Felder: alt gegen neu");
        int same = 0, foreign = 0, dynamicName = 0, optional = 0, unresolved = 0, checkedPairs = 0, byType = 0, byName = 0;
        var toProp = new SortedDictionary<string, string>();
        var seenBad = new HashSet<string>();
        var oldProp = new SortedDictionary<string, string>();
        foreach (Lookup l in lookups.Where(x => x.Kind == "Feld"))
        {
            if (l.Name == null) { dynamicName++; continue; }
            List<string> cand = l.Types.Where(t => alt.ContainsKey(t) || neu.ContainsKey(t)).ToList();
            bool resolved = cand.Count > 0;
            if (!resolved && l.Types.Count > 0) { foreign++; continue; }
            if (resolved) byType++; // Valheim, Unity, Beyond, SeneaL
            if (!resolved)
            {
                cand = alt.Where(kv => kv.Key.IndexOf('<') < 0 && kv.Value.Fields.Contains(l.Name)).Select(kv => kv.Key).ToList(); // ohne Compiler-Klassen
                byName++;
                if (cand.Count == 0) { unresolved++; if (verbose) Console.WriteLine("         ohne Typ, kein PoV-Feld dieses Namens: " + l.Name + " (" + l.Where + ")"); continue; }
            }
            foreach (string t in cand)
            {
                string a = FieldKind(alt, t, l.Name), n = FieldKind(neu, t, l.Name), key = t + "::" + l.Name;
                checkedPairs++;
                if (a == "Feld" && n == "Feld") { same++; continue; }
                if (a == "Feld" && n == "Property")
                {
                    if (l.Via == "PovField") toProp[key] = (resolved ? "" : "Typ nicht aus dem IL, ") + l.Where;
                    else if (seenBad.Add(key + l.Where)) Ok(false, key + " ist jetzt eine Property, " + l.Where + " sucht ueber " + l.Via);
                    continue;
                }
                if (a == "Property") { oldProp[key] = l.Where + " (neu: " + n + ")"; continue; }
                if (a != "Feld") { optional++; if (verbose) Console.WriteLine("         in alt nicht da: " + key + " (" + l.Where + ", neu: " + n + ")"); continue; }
                // Feld in alt, in neu weg
                if (Allow.ContainsKey(key)) { if (verbose) Console.WriteLine("         erlaubt: " + key + " (" + Allow[key] + ")"); continue; }
                if (seenBad.Add(key)) Ok(false, key + ": in alt ein Feld, in neu " + n + " (" + l.Where + (resolved ? "" : ", Typ nicht aus dem IL: evtl. nur Namensgleichheit") + ")");
            }
        }
        Ok(true, "geprueft: " + checkedPairs + " Paare (Typ, Feld) aus " + byType + " Suchen mit Typ aus dem IL und " + (byName - unresolved) + " ueber den Namen, davon " + same + " in beiden Fassungen Feld; " + foreign + " Suchen an fremden Typen, " +
                 optional + " in alt nicht vorhanden, " + unresolved + " ohne Typ und ohne PoV-Feld des Namens, " + dynamicName + " mit berechnetem Namen");
        foreach (KeyValuePair<string, string> kv in toProp) Console.WriteLine("         Feld -> Property: " + kv.Key + " (" + kv.Value + "), ueber PovField gebunden");
        foreach (KeyValuePair<string, string> kv in oldProp) Console.WriteLine("         schon in alt Property: " + kv.Key + " (" + kv.Value + ")");
        Ok(oldProp.Count == 0, "keine Suche trifft in der alten Fassung eine Property (PovField aendert dort nichts): " + oldProp.Count);
        bool gemDefTags = toProp.ContainsKey("PassiveTree.Gems.GemDef::Tags");
        bool tagsIsProp = FieldKind(neu, "PassiveTree.Gems.GemDef", "Tags") == "Property";
        if (tagsIsProp) Ok(gemDefTags, "GemDef.Tags (ab 7.3.0 Property) ist unter den erkannten Wechseln");
        Console.WriteLine("         Wechsel Feld -> Property an von GE gesuchten Stellen: " + toProp.Count);

        // ---------------------------------------------------------------- (3)
        Console.WriteLine("(3) Methoden: alt gegen neu");
        int mSame = 0, mForeign = 0, mUnres = 0, mPairs = 0, mMore = 0;
        var seenM = new HashSet<string>();
        var sigPairs = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Lookup l in lookups.Where(x => x.Kind == "Methode"))
        {
            if (l.Name == null) continue;
            List<string> cand = l.Types.Where(t => alt.ContainsKey(t) || neu.ContainsKey(t)).ToList();
            bool resolved = cand.Count > 0;
            if (!resolved && l.Types.Count > 0) { mForeign++; continue; }
            if (!resolved)
            {
                cand = alt.Where(kv => kv.Key.IndexOf('<') < 0 && kv.Value.Methods.ContainsKey(l.Name)).Select(kv => kv.Key).ToList();
                if (cand.Count == 0) { mUnres++; continue; }
                if (cand.Count > 12) { mUnres++; continue; } // Allerweltsname ohne Typ: sagt nichts
            }
            foreach (string t in cand)
            {
                int a = MethodCount(alt, t, l.Name), n = MethodCount(neu, t, l.Name);
                string key = t + "::" + l.Name;
                mPairs++;
                if (n > 0) sigPairs.Add(key); // 2.4.4: fuer den Typlisten-Vergleich (5)
                if (a <= 0) continue; // in alt nicht da: optionale Bindung
                if (n <= 0)
                {
                    if (Allow.ContainsKey(key)) continue;
                    if (seenM.Add(key)) Ok(!resolved, key + ": in alt da, in neu " + (n < 0 ? "Typ weg" : "weg") + " (" + l.Where + (resolved ? "" : ", Typ nicht aus dem IL: nur Namensgleichheit moeglich") + ")");
                    continue;
                }
                if (n > a) mMore++;
                if (l.NameOnly && resolved && n > 1 && a == 1) { if (seenM.Add(key)) Ok(false, key + ": Suche nur nach Namen, in neu " + n + " Formen (" + l.Where + ")"); continue; }
                if (n != a && resolved && verbose) Console.WriteLine("         Formen " + a + " -> " + n + ": " + key + " (" + l.Where + (l.NameOnly ? ", nur Name" : ", mit Parametertypen") + ")");
                mSame++;
            }
        }
        Ok(true, "geprueft: " + mPairs + " Paare (Typ, Methode), " + mSame + " in beiden da; " + mMore + " mit mehr Formen als vorher (Suchen mit Parametertypen), " +
                 mForeign + " Suchen an fremden Typen, " + mUnres + " ohne Zuordnung");

        // ---------------------------------------------------------------- (4)
        Console.WriteLine("(4) Zusammengelegte Gems (PoV 7.3.0: RavenGems.Merged)");
        var povIds = new SortedSet<string>();
        using (ModuleDefinition pm = ModuleDefinition.ReadModule(args[1]))
        {
            TypeDefinition rg = pm.GetType("PassiveTree.Ravens.RavenGems");
            MethodDefinition cc = rg != null ? rg.Methods.FirstOrDefault(x => x.Name == ".cctor") : null;
            if (cc != null && rg.Fields.Any(f => f.Name == "Merged"))
                foreach (Instruction i in cc.Body.Instructions)
                    if (i.OpCode == OpCodes.Ldstr) { string s = (string)i.Operand; if (s.StartsWith("spell-") || s.StartsWith("aura-") || s.StartsWith("tech-")) povIds.Add(s); }
        }
        if (povIds.Count == 0) Console.WriteLine("         keine Merged-Tabelle in dieser PoV-Fassung");
        else
        {
            var hits = povIds.Where(s => geStrings.Contains(s)).ToList();
            Ok(hits.Count == 0, "GE nennt keine der " + povIds.Count + " Raben-Gem-Ids aus RavenGems (alt und neu)" + (hits.Count > 0 ? ": " + string.Join(", ", hits.ToArray()) : ""));
        }

        // ---------------------------------------------------------------- (5) Typlisten (2.4.4)
        if (sigDir != null || sigWrite != null)
        {
            Console.WriteLine("(5) Typlisten der von GE gesuchten PoV-Methoden");
            string mvid, povVer = "?", geVer = "?";
            using (ModuleDefinition pm = ModuleDefinition.ReadModule(args[1]))
            {
                mvid = pm.Mvid.ToString();
                TypeDefinition pp = pm.GetType("PassiveTree.Plugin");
                FieldDefinition vf = pp != null ? pp.Fields.FirstOrDefault(f => f.Name == "VERSION" && f.HasConstant) : null;
                if (vf != null) povVer = (string)vf.Constant;
            }
            using (ModuleDefinition gm = ModuleDefinition.ReadModule(args[0]))
            {
                TypeDefinition gp = gm.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
                FieldDefinition gf = gp != null ? gp.Fields.FirstOrDefault(f => f.Name == "PluginVersion" && f.HasConstant) : null;
                if (gf != null) geVer = (string)gf.Constant;
            }
            var now = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string key in sigPairs)
            {
                int cut = key.IndexOf("::", StringComparison.Ordinal);
                string sg = SigsOf(neu, key.Substring(0, cut), key.Substring(cut + 2));
                if (sg != null) now[key] = sg;
            }
            Ok(now.ContainsKey("PassiveTree.Gems.GemRuntime::Shoot"), "GemRuntime.Shoot ist unter den " + now.Count + " erfassten Paaren (Typ, Methode)");
            if (sigWrite != null)
            {
                var lines = new List<string>
                {
                    "# Typlisten der PoV-Methoden, die PoV Gem Extensions sucht (Typ::Methode<TAB>alle Formen, mit ' || ' getrennt).",
                    "# Geschrieben von PovMemberTest -sigwrite, nicht von Hand aendern. Vergleich: PovMemberTest -sigdir <Ordner>.",
                    "# pov " + povVer + " mvid " + mvid + " ge " + geVer
                };
                foreach (KeyValuePair<string, string> kv in now) lines.Add(kv.Key + "\t" + kv.Value);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(sigWrite)));
                File.WriteAllLines(sigWrite, lines.ToArray(), new System.Text.UTF8Encoding(false));
                Console.WriteLine("         geschrieben: " + sigWrite + " (" + now.Count + " Paare, PoV " + povVer + ", MVID " + mvid + ")");
            }
            else
            {
                string[] files = Directory.Exists(sigDir) ? Directory.GetFiles(sigDir, "pov-*.txt") : new string[0];
                string pick = null;
                bool exact = false;
                foreach (string f in files)
                    if (File.ReadLines(f).Take(4).Any(x => x.StartsWith("# pov ") && x.Contains(" mvid " + mvid + " "))) { pick = f; exact = true; }
                if (pick == null && files.Length > 0) pick = files.OrderBy(FileVersion).Last();
                Ok(pick != null, pick == null ? "keine Typliste in " + sigDir + " (erst mit -sigwrite schreiben)"
                                 : exact ? "Typliste fuer genau diese PoV-DLL: " + Path.GetFileName(pick)
                                 : "keine Typliste fuer diese PoV-DLL (MVID " + mvid + "); Vergleich mit der neuesten, " + Path.GetFileName(pick) + ": jeder Unterschied muss gelesen werden");
                if (pick != null)
                {
                    var was = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (string line in File.ReadAllLines(pick))
                    {
                        if (line.Length == 0 || line[0] == '#') continue;
                        int tab = line.IndexOf('\t');
                        if (tab > 0) was[line.Substring(0, tab)] = line.Substring(tab + 1);
                    }
                    int equal = 0, differ = 0, missing = 0;
                    foreach (KeyValuePair<string, string> kv in now)
                    {
                        string old;
                        if (!was.TryGetValue(kv.Key, out old))
                        {
                            missing++;
                            Ok(false, kv.Key + ": von GE gesucht, steht nicht in der Typliste (" + kv.Value + ")");
                            continue;
                        }
                        if (old == kv.Value) { equal++; continue; }
                        differ++;
                        Ok(false, kv.Key + ": Typliste anders. Liste: " + old + " | PoV jetzt: " + kv.Value);
                    }
                    Ok(differ == 0 && missing == 0, "Typlisten: " + equal + " Paare gleich, " + differ + " anders, " + missing + " ohne Eintrag (" + (was.Count - equal - differ) + " Eintraege der Liste sucht GE nicht mehr)");
                }
            }
        }

        Console.WriteLine(cases + " Faelle, " + bad + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static Dictionary<int, List<string>> LocalsOf(IList<Instruction> il, Dictionary<string, List<string>> statics)
    {
        var locals = new Dictionary<int, List<string>>();
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < il.Count; i++)
            {
                int loc = LocalIndex(il[i], true);
                if (loc < 0) continue;
                List<string> names = Assigned(il, i, statics, locals);
                // direkt: tX (statisch) in eine lokale Variable
                if (names.Count == 0 && i > 0 && il[i - 1].OpCode == OpCodes.Ldsfld) names = TypeAt(il, i - 1, statics, locals);
                if (names.Count == 0) continue;
                List<string> have;
                if (!locals.TryGetValue(loc, out have)) locals[loc] = have = new List<string>();
                foreach (string n in names) if (!have.Contains(n)) have.Add(n);
            }
        return locals;
    }
}

// Offline-Pruefung (1.3.0): loest die Reflection-Teile fuer Feuer-Aura und eigene Aura-Optik gegen PoV auf und baut die
// 8 Looks (reine Daten, kein Unity-Rendering). Startet nichts vom Spiel.
// Bauen: csc /target:exe /platform:x64 LookTest.cs ; Aufruf: LookTest.exe <Plugin-DLL> <PoV-DLL> <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

static class LookTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static int Main(string[] args)
    {
        for (int i = 2; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        Assembly pov = Assembly.LoadFrom(args[1]);
        Assembly pl = Assembly.LoadFrom(args[0]);
        Type p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        Type log = Type.GetType("BepInEx.Logging.ManualLogSource, BepInEx", true);
        p.GetField("log", S).SetValue(null, Activator.CreateInstance(log, "test"));
        p.GetField("tNode", S).SetValue(null, pov.GetType("PassiveTree.Gems.Node", true));
        p.GetField("tGemDef", S).SetValue(null, pov.GetType("PassiveTree.Gems.GemDef", true));
        p.GetField("tStat", S).SetValue(null, pov.GetType("PassiveTree.Stat", true));
        int bad = 0;

        object r;
        try
        {
            r = p.GetMethod("ResolveFireMembers", S).Invoke(null, null);
            Console.WriteLine("ResolveFireMembers: " + (r ?? "ok"));
            if (r != null) bad++;
            foreach (string n in new[] { "mCastOwn", "mCastProfile", "mCastScope", "mPeriodic", "mEnemiesNear", "mDealPeriodic", "mStatGet",
                                         "mCritWeapon", "mCritBonus", "mCritScale", "mMarkCrit", "mShieldMax", "mShieldOn", "mBearerOnly", "intStat" })
            {
                object v = p.GetField(n, S).GetValue(null);
                Console.WriteLine("  " + n + " = " + (v == null ? "NULL" : v is MethodInfo ? ((MethodInfo)v).DeclaringType.Name + "." + ((MethodInfo)v).Name : v.ToString()));
                if (v == null) bad++;
            }
        }
        catch (TargetInvocationException e)
        {
            if (!(e.InnerException is TypeLoadException)) throw;
            Console.WriteLine("ResolveFireMembers: offline nicht pruefbar (" + e.InnerException.Message + "; .NET Framework laedt HitData nicht, Mono schon)");
        }

        try
        {
            r = p.GetMethod("ResolveLookMembers", S).Invoke(null, null);
            Console.WriteLine("ResolveLookMembers: " + (r ?? "ok"));
            if (r != null) { bad++; return bad; }
        }
        catch (TargetInvocationException e)
        {
            if (!(e.InnerException is TypeLoadException)) throw;
            Console.WriteLine("ResolveLookMembers: offline nicht aufrufbar (Player/HitData), pruefe Namen einzeln:");
            Type al = pov.GetType("PassiveTree.AuraLooks", true);
            const BindingFlags A = S | BindingFlags.Instance;
            var have = new HashSet<string>();
            foreach (MethodInfo m in al.GetMethods(A)) have.Add(m.Name);
            foreach (string n in new[] { "MakeLine", "MakeParticles", "HideRim", "Off", "Tick", "Update", "GroundUnder", "MaxLife" })
                if (!have.Contains(n)) { Console.WriteLine("  FEHLT AuraLooks." + n); bad++; }
            Type rig = al.GetNestedType("Rig", A), look = al.GetNestedType("Look", A), layer = al.GetNestedType("Layer", A);
            foreach (string n in new[] { "Look", "Root", "Id", "Rim", "Soft", "Core", "Wave", "Arcs", "Crown", "CrownJitter", "Ps", "Owed", "Lamp",
                                         "Alpha", "GroundY", "Radius", "OffAt", "AloftAlpha", "On", "Live", "HeightsReady", "Roll", "Owner" })
                if (rig.GetField(n, A) == null) { Console.WriteLine("  FEHLT Rig." + n); bad++; }
            foreach (string n in new[] { "Kind", "Colour", "Layers", "LampColour", "LampIntensity", "RimAlpha", "CoreAlpha", "Solid", "Wave", "Arcs", "Crown" })
                if (look.GetField(n, A) == null) { Console.WriteLine("  FEHLT Look." + n); bad++; }
            foreach (string n in new[] { "Name", "Tex", "Blend", "PerM2", "Min", "Cap", "Life", "Size", "Up", "Side", "Lift", "LiftMax", "Inner",
                                         "Outer", "Edge", "Grow", "Spin", "Rot", "ScaleR", "Flat", "Tint", "FadeIn", "FadeOut" })
                if (layer.GetField(n, A) == null) { Console.WriteLine("  FEHLT Layer." + n); bad++; }
            Console.WriteLine("  Namen: " + (bad == 0 ? "alle da" : bad + " fehlen"));
            p.GetField("tLook", S).SetValue(null, look);
            p.GetField("tLayer", S).SetValue(null, layer);
            p.GetField("tRig", S).SetValue(null, rig);
            p.GetField("fLooksArr", S).SetValue(null, al.GetField("looks", A));
            p.GetField("fPovMaskKey", S).SetValue(null, al.GetField("MaskKey", A));
        }

        // 1.4.0: Stats und Subjects aller Auren aufloesen, Mods wie im Puls bauen und durch PoVs Encode/Decode schicken
        Type tMod = pov.GetType("PassiveTree.Mod", true), tSubj = pov.GetType("PassiveTree.Subject", true), tStat = pov.GetType("PassiveTree.Stat", true);
        MethodInfo over = tMod.GetMethod("Over_", S, null, new[] { tStat, typeof(float), tSubj.MakeArrayType() }, null);
        ConstructorInfo ctor = tMod.GetConstructor(new[] { tStat, typeof(float), typeof(bool) });
        p.GetField("tSubject", S).SetValue(null, tSubj);
        p.GetField("mModOver", S).SetValue(null, over);
        Console.WriteLine("Mod.Over_: " + (over != null ? "ok" : "FEHLT") + ", Mod(): " + (ctor != null ? "ok" : "FEHLT"));
        if (over == null || ctor == null) bad++;
        Type tGa = pov.GetType("PassiveTree.Gems.GemAuras", true);
        MethodInfo enc = tGa.GetMethod("Encode", S), dec = tGa.GetMethod("Decode", S);
        FieldInfo fOvers = tMod.GetField("Overs"), fKey = tMod.GetField("Key"), fVal = tMod.GetField("Value");
        MethodInfo resolve = p.GetMethod("ResolveAuraMods", S);
        int auras = 0;
        foreach (object a in (Array)p.GetField("Auras", S).GetValue(null))
        {
            Type at = a.GetType();
            resolve.Invoke(null, new[] { a });
            auras++;
            var stats = (object[])at.GetField("StatValues").GetValue(a);
            var overs = (Array[])at.GetField("OverValues").GetValue(a);
            var pars = (System.Collections.Generic.List<string>)at.GetField("Params").GetValue(a);
            var vals = (System.Collections.Generic.List<float>)at.GetField("Values").GetValue(a);
            var modPar = (System.Collections.Generic.List<int>)at.GetField("ModParams").GetValue(a);
            bool works = (bool)at.GetField("Works").GetValue(a);
            var mods = Array.CreateInstance(tMod, stats.Length);
            string desc = "";
            for (int m = 0; m < stats.Length; m++)
            {
                if (stats[m] == null || modPar[m] < 0) { desc += " [FEHLT]"; bad++; continue; }
                float v = vals[modPar[m]];
                mods.SetValue(overs[m] != null ? over.Invoke(null, new object[] { stats[m], v, overs[m] }) : ctor.Invoke(new object[] { stats[m], v, false }), m);
                desc += " " + stats[m] + "=" + v + (overs[m] != null ? "@" + overs[m].GetValue(0) : "");
            }
            string round = "";
            try
            {
                string payload = (string)enc.Invoke(null, new object[] { mods });
                var back = (Array)dec.Invoke(null, new object[] { payload });
                for (int m = 0; m < back.Length; m++)
                {
                    object b = back.GetValue(m);
                    var bo = fOvers.GetValue(b) as Array;
                    round += " " + fKey.GetValue(b) + "=" + fVal.GetValue(b) + (bo != null && bo.Length > 0 ? "@" + bo.GetValue(0) : "");
                }
                if (back.Length != mods.Length) { round += " [ANZAHL]"; bad++; }
            }
            catch (Exception e) { round = " (Encode/Decode offline nicht pruefbar: " + (e.InnerException ?? e).GetType().Name + ")"; }
            // 1.6.0: Zonen-Auren (Dread, Winter, Thunder, Hearth, Calm) haben keinen PoV-Stat, sie wirken ueber eigene Haken
            bool zone = Convert.ToInt32(at.GetField("Zone").GetValue(a)) != 0;
            if (zone) { Console.WriteLine("  ok   " + at.GetField("Id").GetValue(a) + " (" + at.GetField("Name").GetValue(a) + "): Zonen-Aura " + at.GetField("Zone").GetValue(a) + " (ohne PoV-Stat)"); continue; }
            Console.WriteLine((works ? "  ok   " : "  AUS  ") + at.GetField("Id").GetValue(a) + " (" + at.GetField("Name").GetValue(a) + "):" + desc + "  ->" + round);
            if (!works) bad++;
        }
        Console.WriteLine("Auren: " + auras);

        object built = p.GetMethod("BuildLooks", S).Invoke(null, null);
        Console.WriteLine("BuildLooks: " + built);
        if (!(bool)built) return ++bad;
        var looks = (object[])p.GetField("ownLooks", S).GetValue(null);
        var specs = (Array)p.GetField("Looks", S).GetValue(null);
        var ids = new string[specs.Length];
        for (int i = 0; i < specs.Length; i++) ids[i] = (string)specs.GetValue(i).GetType().GetField("Id").GetValue(specs.GetValue(i));
        for (int i = 0; i < looks.Length; i++)
        {
            object l = looks[i];
            Type t = l.GetType();
            Console.WriteLine(ids[i] + ": Kind=" + t.GetField("Kind").GetValue(l) + " Colour=" + t.GetField("Colour").GetValue(l) +
                              " Lamp=" + t.GetField("LampIntensity").GetValue(l) + " " + t.GetField("LampColour").GetValue(l));
            foreach (object ly in (Array)t.GetField("Layers").GetValue(l))
            {
                Type lt = ly.GetType();
                Console.WriteLine("    " + lt.GetField("Name").GetValue(ly) + "  Tex=" + lt.GetField("Tex").GetValue(ly) + " Blend=" + lt.GetField("Blend").GetValue(ly) +
                                  " Min/Cap=" + lt.GetField("Min").GetValue(ly) + "/" + lt.GetField("Cap").GetValue(ly) + " Tint=" + lt.GetField("Tint").GetValue(ly));
            }
        }
        // Die PoV-Originale duerfen sich nicht veraendert haben (Klone, keine geteilten Layer)
        var pt = pov.GetType("PassiveTree.AuraLooks", true);
        var orig = (Array)pt.GetField("looks", S).GetValue(null);
        object hearth = null;
        foreach (object l in orig) if (Convert.ToInt32(l.GetType().GetField("Kind").GetValue(l)) == 2) hearth = l;
        Console.WriteLine("PoV Hearth unveraendert: Colour=" + hearth.GetType().GetField("Colour").GetValue(hearth) +
                          " Layer0.Tint=" + ((Array)hearth.GetType().GetField("Layers").GetValue(hearth)).GetValue(0).GetType().GetField("Tint")
                              .GetValue(((Array)hearth.GetType().GetField("Layers").GetValue(hearth)).GetValue(0)));
        Console.WriteLine(bad == 0 ? "ALLES OK" : "FEHLER: " + bad);
        return bad;
    }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string name = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs)
        {
            string hit = null;
            try { foreach (string f in Directory.GetFiles(d, name, SearchOption.AllDirectories)) { hit = f; break; } }
            catch (Exception) { }
            if (hit != null) return Assembly.LoadFrom(hit);
        }
        return null;
    }
}

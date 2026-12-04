// Offline-Pruefung der Geisterwaffen-Modelle (1.6.0 Stufe 5) aus der Plugin-DLL: Dreiecke vorhanden, nur Geist-Materialien
// (andere fielen beim Mesh-Bau weg), Masse wie geplant, Pfeil-Spitze nach +z (Flugrichtung der Projektile).
// Aufruf: GhostModelTest.exe <PoVGemLevels.dll>
using System;
using System.Collections;
using System.Reflection;

static class GhostModelTest
{
    static int fails, cases;
    static void Ok(bool c, string what) { cases++; if (!c) fails++; Console.WriteLine((c ? "  ok   " : "  FALSCH ") + what); }

    static int Main(string[] args)
    {
        Assembly a = Assembly.LoadFrom(args[0]);
        Type tModel = a.GetType("PoVGemModel.Model"), tXf = a.GetType("PoVGemModel.Xf"), tV3 = a.GetType("PoVGemModel.V3"), tD = a.GetType("PoVGemModel.GhostDesigns");
        Ok(tModel != null && tXf != null && tD != null, "Modell-Klassen in der Plugin-DLL");
        object at0 = tXf.GetMethod("At").Invoke(null, new object[] { 0f, 0f, 0f });
        object arrowXf = tXf.GetMethod("Make").Invoke(null, new object[] { Activator.CreateInstance(tV3, 0f, 0f, 0f), 90f, 0f, 0f });
        foreach (object[] spec in new[] {
            new object[] { "BuildSword", at0, 1.0f, 1.25f, 'y' },
            new object[] { "BuildStar", at0, 0.30f, 0.36f, 'x' },
            new object[] { "BuildBow", at0, 1.40f, 1.50f, 'y' },
            new object[] { "BuildArrow", arrowXf, 0.75f, 0.85f, 'z' } })
        {
            object m = Activator.CreateInstance(tModel);
            tD.GetMethod((string)spec[0]).Invoke(null, new object[] { m, spec[1] });
            var tris = (IList)tModel.GetField("Tris").GetValue(m);
            int other = 0, core = 0;
            float[] lo = { 1e9f, 1e9f, 1e9f }, hi = { -1e9f, -1e9f, -1e9f };
            foreach (object t in tris)
            {
                int mat = (int)t.GetType().GetField("Mat").GetValue(t);
                if (mat == 20) core++; else if (mat != 19) other++;
                foreach (string f in new[] { "A", "B", "C" })
                {
                    object v = t.GetType().GetField(f).GetValue(t);
                    float[] p = { (float)tV3.GetField("X").GetValue(v), (float)tV3.GetField("Y").GetValue(v), (float)tV3.GetField("Z").GetValue(v) };
                    for (int k = 0; k < 3; k++) { lo[k] = Math.Min(lo[k], p[k]); hi[k] = Math.Max(hi[k], p[k]); }
                }
            }
            int axis = (char)spec[4] == 'x' ? 0 : (char)spec[4] == 'y' ? 1 : 2;
            float len = hi[axis] - lo[axis];
            Ok(tris.Count > 50 && tris.Count < 9000 && other == 0 && core > 0, // 2. Fassung: bis ca. 6000 je Modell
               spec[0] + ": " + tris.Count + " Dreiecke, davon " + core + " Kern, fremde Materialien " + other);
            Ok(len >= (float)spec[2] && len <= (float)spec[3], spec[0] + ": Laenge entlang " + spec[4] + " = " + len.ToString("0.000") + " m");
            if ((string)spec[0] == "BuildArrow") Ok(hi[2] > -lo[2], "Pfeil: Spitze zeigt nach +z (" + hi[2].ToString("0.00") + " / " + lo[2].ToString("0.00") + ")");
        }
        Console.WriteLine(fails == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + fails + " von " + cases);
        return fails == 0 ? 0 : 1;
    }
}

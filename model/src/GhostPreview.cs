// Vorschau der Geisterwaffen (nur Vorschau, nicht Teil des Plugins). Aufruf: GhostPreview.exe <Ausgabeordner>
// 2. Fassung: naehere Einstellungen (Griff im Detail, Pfeil), Uebersicht 3 x 2.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace PoVGemModel
{
    static class GhostPreview
    {
        static V3 P(float x, float y, float z) { return new V3(x, y, z); }

        static Bitmap Shot(Model m, V3 eye, V3 target, float fov, string file, string outDir)
        {
            m.Ground(3f);
            var r = new Renderer { W = 700, H = 700, Eye = eye, Target = target, Fov = fov };
            Bitmap b = r.Render(m);
            b.Save(Path.Combine(outDir, file), ImageFormat.Png);
            Console.WriteLine(file + ": " + m.Tris.Count + " Dreiecke");
            return b;
        }

        static int Main(string[] a)
        {
            string outDir = a.Length > 0 ? a[0] : "preview";
            Directory.CreateDirectory(outDir);
            V3 glow = P(0.45f, 0.75f, 1.0f);
            var shots = new List<KeyValuePair<string, Bitmap>>();

            // 1) Schwert einzeln, schraeg schwebend, ganz im Bild
            var s1 = new Model { Name = "s1" };
            GhostDesigns.BuildSword(s1, Xf.Make(P(0, 0.62f, 0), 0, 35, -14));
            s1.Glow(P(0.15f, 0.9f, 0.3f), glow, 1.0f);
            shots.Add(new KeyValuePair<string, Bitmap>("Geisterschwert (E3), einzeln",
                Shot(s1, P(-0.75f, 1.15f, 1.65f), P(0.06f, 0.93f, 0), 40f, "e3_schwert_einzeln.png", outDir)));

            // 2) Griff, Parierstange und Klingenansatz im Detail
            var s3 = new Model { Name = "s3" };
            GhostDesigns.BuildSword(s3, Xf.Make(P(0, 0.9f, 0), 0, 30, -10));
            s3.Glow(P(0.1f, 0.95f, 0.25f), glow, 0.6f);
            shots.Add(new KeyValuePair<string, Bitmap>("Geisterschwert: Griff und Runen",
                Shot(s3, P(-0.2f, 0.98f, 0.62f), P(0.02f, 0.86f, 0), 34f, "e3_schwert_griff.png", outDir)));

            // 3) Schwertpaar, wie es um den Traeger kreist
            var s2 = new Model { Name = "s2" };
            GhostDesigns.BuildSword(s2, Xf.Make(P(-0.36f, 0.95f, 0.05f), 0, 20, 62));
            GhostDesigns.BuildSword(s2, Xf.Make(P(0.36f, 1.05f, -0.05f), 0, -20, -62));
            s2.Glow(P(0, 1.1f, 0.3f), glow, 1.6f);
            shots.Add(new KeyValuePair<string, Bitmap>("Geisterschwerter (E3), Paar",
                Shot(s2, P(-0.6f, 1.45f, 2.2f), P(0, 1.0f, 0), 42f, "e3_schwert_paar.png", outDir)));

            // 4) Wurfstern: flach schraeg von oben und gekippt im Flug
            var st = new Model { Name = "st" };
            GhostDesigns.BuildStar(st, Xf.Make(P(-0.15f, 0.92f, 0), 50, 0, 8));
            GhostDesigns.BuildStar(st, Xf.Make(P(0.2f, 1.02f, -0.06f), 15, 30, -40));
            st.Glow(P(0, 1.1f, 0.3f), glow, 0.9f);
            shots.Add(new KeyValuePair<string, Bitmap>("Wraith Stars: Geister-Wurfstern",
                Shot(st, P(-0.32f, 1.3f, 0.86f), P(-0.01f, 0.96f, 0), 40f, "wraith_star.png", outDir)));

            // 5) Bogen, leicht gedreht, mit aufgelegtem Geisterpfeil
            var bw = new Model { Name = "bw" };
            GhostDesigns.BuildBow(bw, Xf.Make(P(-0.1f, 1.0f, 0), 0, -18, 0));
            bw.Glow(P(0.1f, 1.1f, 0.4f), glow, 1.6f);
            shots.Add(new KeyValuePair<string, Bitmap>("Phantom Bows: Geisterbogen",
                Shot(bw, P(-0.35f, 1.2f, 1.95f), P(0.05f, 1.0f, 0), 44f, "phantom_bow.png", outDir)));

            // 6) Geisterpfeil: Spitze und Federn
            var ar = new Model { Name = "ar" };
            GhostDesigns.BuildArrow(ar, Xf.Make(P(0, 0.95f, 0), 0, 25, -70));
            ar.Glow(P(0, 1.05f, 0.2f), glow, 0.6f);
            shots.Add(new KeyValuePair<string, Bitmap>("Phantom Bows: Geisterpfeil",
                Shot(ar, P(-0.1f, 1.12f, 0.75f), P(0.0f, 0.96f, 0), 44f, "phantom_arrow.png", outDir)));

            // Uebersicht 3 x 2
            int tw = 460, cols = 3, rows = (shots.Count + cols - 1) / cols;
            using (var sheet = new Bitmap(tw * cols + 20 * (cols + 1), rows * (tw + 46) + 20))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var f = new Font("Segoe UI", 12, FontStyle.Bold))
            using (Brush txt = new SolidBrush(Color.FromArgb(235, 225, 205)))
            {
                g.Clear(Color.FromArgb(24, 24, 28));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int i = 0; i < shots.Count; i++)
                {
                    int x = 20 + (i % cols) * (tw + 20), y = (i / cols) * (tw + 46);
                    g.DrawImage(shots[i].Value, new Rectangle(x, y + 46, tw, tw));
                    g.DrawString(shots[i].Key, f, txt, x, y + 14);
                }
                sheet.Save(Path.Combine(outDir, "_geisterwaffen.png"), ImageFormat.Png);
            }
            foreach (var kv in shots) kv.Value.Dispose();
            return 0;
        }
    }
}

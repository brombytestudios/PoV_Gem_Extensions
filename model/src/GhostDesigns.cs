// PoV Gem Extensions 1.6.0: Modelle der Geisterwaffen (E3 Geisterschwert, Wraith Stars, Phantom Bows) als Code.
// Gleiche Geometrie fuer Vorschau (PreviewKit.cs, nur hier) und Plugin (als UnityEngine.Mesh, PoVGemLevels.Ghosts.cs).
// Masse in Metern; jedes Modell um seinen Drehpunkt im Ursprung gebaut (Schwert: Parierstange, Stern: Mitte, Bogen: Griff,
// Pfeil: Mitte). Achsen: Schwert und Pfeil mit der Spitze nach +y, Stern in der x-z-Ebene, Bogen in der x-y-Ebene (Pfeil nach +x).
// 2. Fassung (Wunsch des Nutzers 03.12.2026 "Modelle bitte hochwertiger"): Klinge mit Hohlkehle, leuchtenden Schneiden und
// eingelegten Runen; geschwungene Parierstange mit Steinen; Griff mit Drahtwicklung; Knauf aus drei Bogen. Wurfstern mit
// gebogenen Klingen, geschliffenen Fasen und Nabe mit Loch. Bogen mit glatten Wurfarmen, Griffwicklung, Leuchtader und
// Kristallspitzen. Pfeil mit Jagdspitze, geformten Federn und Nocke. Glatte Normalen, wo es rund ist; Kanten, wo es scharf ist.
using System;
using System.Collections.Generic;

namespace PoVGemModel
{
    public static class GhostDesigns
    {
        static V3 P(float x, float y, float z) { return new V3(x, y, z); }
        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        static float Smooth(float a, float b, float v) { float t = Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
        static readonly V3 Zero = new V3(0, 0, 0);

        // ------------------------------------------------------------ Bausteine

        public const int Flat = 0, Soft = 1, CreaseRing = 2, CreaseBand = 3;

        // Alte Form (flache Normalen, ein Material).
        public static void Loft(Model m, List<V3[]> sec, int mat, bool capStart, bool capEnd)
        {
            Loft(m, sec, new[] { mat }, Flat, capStart, capEnd, false, Zero);
        }

        // Schlauch aus gleich gebauten Querschnitten (gleiche Punktzahl, gleicher Umlauf, Punkte schon in Weltlage).
        // mode: Flat = flach je Viereck; Soft = ganz glatt; CreaseRing = glatt entlang des Schlauchs, Kante an jedem
        // Querschnittspunkt (Klingen); CreaseBand = glatt entlang des Querschnitts, Kante zwischen den Querschnitten (Fasen).
        // stripMat: Material je Streifen i (Punkt i bis i+1); Laenge 1 = alle gleich. hasInside: eigener Bezugspunkt "innen"
        // fuer die Normalenrichtung (sonst die Mitte der beiden Querschnitte).
        public static void Loft(Model m, List<V3[]> sec, int[] stripMat, int mode, bool capStart, bool capEnd, bool hasInside, V3 inside)
        {
            int S = sec.Count, n = sec[0].Length;
            m.Begin("loft", capStart && capEnd);
            var fn = new V3[S - 1, n];
            for (int s = 0; s + 1 < S; s++)
            {
                V3 mid = hasInside ? inside : (Centre(sec[s]) + Centre(sec[s + 1])) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    V3 a = sec[s][i], b = sec[s][j], c = sec[s + 1][j], d = sec[s + 1][i];
                    V3 nr = V3.Cross(c - a, d - b);
                    if (nr.Len < 1e-14f) { fn[s, i] = Zero; continue; }
                    if (V3.Dot(nr, (a + b + c + d) * 0.25f - mid) < 0) nr = -nr;
                    fn[s, i] = nr.N;
                }
            }
            for (int s = 0; s + 1 < S; s++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, mat = stripMat[stripMat.Length == 1 ? 0 : i];
                    V3 a = sec[s][i], b = sec[s][j], c = sec[s + 1][j], d = sec[s + 1][i];
                    V3 na, nb, nc, nd;
                    if (mode == Soft) { na = Vn(fn, s, i, S, n); nb = Vn(fn, s, j, S, n); nc = Vn(fn, s + 1, j, S, n); nd = Vn(fn, s + 1, i, S, n); }
                    else if (mode == CreaseRing) { na = nb = Avg(F(fn, s - 1, i, S, n), fn[s, i]); nc = nd = Avg(fn[s, i], F(fn, s + 1, i, S, n)); }
                    else if (mode == CreaseBand) { na = nd = Avg(F(fn, s, i - 1, S, n), fn[s, i]); nb = nc = Avg(fn[s, i], F(fn, s, i + 1, S, n)); }
                    else { na = nb = nc = nd = fn[s, i]; }
                    Tri3(m, a, b, c, na, nb, nc, mat, fn[s, i]);
                    Tri3(m, a, c, d, na, nc, nd, mat, fn[s, i]);
                }
            if (capStart) Cap(m, sec[0], S > 1 ? Centre(sec[1]) : Centre(sec[0]), stripMat[0]);
            if (capEnd) Cap(m, sec[S - 1], S > 1 ? Centre(sec[S - 2]) : Centre(sec[0]), stripMat[0]);
        }

        static V3 F(V3[,] fn, int s, int i, int S, int n) { return s < 0 || s > S - 2 ? Zero : fn[s, ((i % n) + n) % n]; }
        static V3 Vn(V3[,] fn, int s, int i, int S, int n) { return Avg(Avg(F(fn, s - 1, i - 1, S, n), F(fn, s - 1, i, S, n)), Avg(F(fn, s, i - 1, S, n), F(fn, s, i, S, n))); }
        static V3 Avg(V3 a, V3 b) { V3 c = a + b; return c.Len < 1e-9f ? (a.Len > 0 ? a : b) : c.N; }

        static void Tri3(Model m, V3 a, V3 b, V3 c, V3 na, V3 nb, V3 nc, int mat, V3 face)
        {
            V3 f = V3.Cross(b - a, c - a);
            if (f.Len < 1e-14f) return;
            if (face.Len < 0.5f) face = f.N;
            if (na.Len < 0.5f) na = face;
            if (nb.Len < 0.5f) nb = face;
            if (nc.Len < 0.5f) nc = face;
            m.AddTri(a, b, c, na, nb, nc, mat, 1);
        }

        static V3 Centre(V3[] p) { V3 c = Zero; foreach (V3 q in p) c = c + q; return c * (1f / p.Length); }

        static void Tri(Model m, V3 a, V3 b, V3 c, V3 inside, int mat)
        {
            V3 n = V3.Cross(b - a, c - a);
            if (n.Len < 1e-14f) return;
            n = n.N;
            if (V3.Dot(n, (a + b + c) * (1f / 3f) - inside) < 0) n = -n;
            m.AddTri(a, b, c, n, n, n, mat, 1);
        }

        static void Cap(Model m, V3[] p, V3 inside, int mat)
        {
            V3 c = Centre(p);
            for (int i = 0; i < p.Length; i++) Tri(m, c, p[i], p[(i + 1) % p.Length], inside, mat);
        }

        // Rohr entlang eines Pfads (glatt), Rahmen per Paralleltransport. closedLoop: Pfad ist ein Ring.
        public static void Tube(Model m, List<V3> path, float r, int seg, int mat, bool closedLoop)
        {
            int n = path.Count;
            var sec = new List<V3[]>();
            V3 prev = Zero;
            for (int k = 0; k < n; k++)
            {
                V3 t = closedLoop ? (path[(k + 1) % n] - path[(k - 1 + n) % n]).N : (path[Math.Min(n - 1, k + 1)] - path[Math.Max(0, k - 1)]).N;
                V3 nn;
                if (k == 0) nn = V3.Cross(Math.Abs(t.Y) < 0.9f ? P(0, 1, 0) : P(1, 0, 0), t).N;
                else nn = (prev - t * V3.Dot(prev, t)).N;
                prev = nn;
                V3 bn = V3.Cross(t, nn);
                var ring = new V3[seg];
                for (int i = 0; i < seg; i++)
                {
                    double a = 2 * Math.PI * i / seg;
                    ring[i] = path[k] + nn * (r * (float)Math.Cos(a)) + bn * (r * (float)Math.Sin(a));
                }
                sec.Add(ring);
            }
            if (closedLoop) sec.Add(sec[0]);
            Loft(m, sec, new[] { mat }, Soft, !closedLoop, !closedLoop, false, Zero);
        }

        static List<V3> Circle(Xf at, float r, float y, int n)
        {
            var l = new List<V3>();
            for (int i = 0; i < n; i++) { double a = 2 * Math.PI * i / n; l.Add(at.Pt(P(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a)))); }
            return l;
        }

        // Ellipsoid um den Ursprung von at, Halbachsen rx, ry, rz, mit genauen Normalen.
        public static void Ellipsoid(Model m, Xf at, float rx, float ry, float rz, int seg, int rings, int mat)
        {
            m.Begin("ellipsoid", true);
            for (int a = 0; a < rings; a++)
            {
                double p0 = -Math.PI / 2 + Math.PI * a / rings, p1 = -Math.PI / 2 + Math.PI * (a + 1) / rings;
                for (int b = 0; b < seg; b++)
                {
                    double u0 = 2 * Math.PI * b / seg, u1 = 2 * Math.PI * (b + 1) / seg;
                    V3 v00 = Ep(rx, ry, rz, p0, u0), v01 = Ep(rx, ry, rz, p0, u1), v10 = Ep(rx, ry, rz, p1, u0), v11 = Ep(rx, ry, rz, p1, u1);
                    V3 n00 = En(rx, ry, rz, v00, at), n01 = En(rx, ry, rz, v01, at), n10 = En(rx, ry, rz, v10, at), n11 = En(rx, ry, rz, v11, at);
                    Tri3(m, at.Pt(v00), at.Pt(v10), at.Pt(v11), n00, n10, n11, mat, Zero);
                    Tri3(m, at.Pt(v00), at.Pt(v11), at.Pt(v01), n00, n11, n01, mat, Zero);
                }
            }
        }

        static V3 Ep(float rx, float ry, float rz, double phi, double u)
        {
            float c = (float)Math.Cos(phi);
            return P(rx * c * (float)Math.Cos(u), ry * (float)Math.Sin(phi), rz * c * (float)Math.Sin(u));
        }

        static V3 En(float rx, float ry, float rz, V3 v, Xf at) { return at.Dir(P(v.X / (rx * rx), v.Y / (ry * ry), v.Z / (rz * rz)).N).N; }

        // Runen (nordisch, eigene Strichfolgen; x in -0.5..0.5, y in 0..1, je vier Zahlen ein Strich)
        static readonly float[][] Runes =
        {
            new float[] { -0.25f, 0, -0.25f, 1, -0.25f, 0.55f, 0.3f, 0.85f, -0.25f, 0.25f, 0.3f, 0.55f },
            new float[] { 0, 0, 0, 1, 0, 1, -0.35f, 0.65f, 0, 1, 0.35f, 0.65f },
            new float[] { 0, 0, 0, 1, 0, 0.5f, -0.35f, 0.88f, 0, 0.5f, 0.35f, 0.88f },
            new float[] { 0.25f, 1, -0.25f, 0.62f, -0.25f, 0.62f, 0.25f, 0.38f, 0.25f, 0.38f, -0.25f, 0 },
            new float[] { 0.3f, 1, -0.28f, 0.5f, -0.28f, 0.5f, 0.3f, 0 },
            new float[] { 0, 1, 0.3f, 0.5f, 0.3f, 0.5f, 0, 0, 0, 0, -0.3f, 0.5f, -0.3f, 0.5f, 0, 1 },
            new float[] { -0.25f, 0, -0.25f, 1, -0.25f, 1, 0.25f, 0.75f, 0.25f, 0.75f, -0.25f, 0.5f, -0.25f, 0.5f, 0.25f, 0 },
        };

        // Rune in der lokalen x-y-Ebene von at (Fuss bei y = 0, Hoehe h, Breite w), Dicke d entlang z, Strichbreite st.
        public static void Rune(Model m, Xf at, int kind, float h, float w, float d, float st, int mat)
        {
            float[] s = Runes[kind % Runes.Length];
            for (int k = 0; k + 3 < s.Length; k += 4)
            {
                float x0 = s[k] * w, y0 = s[k + 1] * h, x1 = s[k + 2] * w, y1 = s[k + 3] * h;
                float dx = x1 - x0, dy = y1 - y0, len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-6f) continue;
                float az = (float)(Math.Atan2(-dx, dy) * 180 / Math.PI);
                m.Box(Xf.Make(P((x0 + x1) / 2, (y0 + y1) / 2, 0), 0, 0, az).Then(at), P(st, len + st * 0.8f, d), mat);
            }
        }

        // ------------------------------------------------------------ E3: Geisterschwert (Spitze +y, Parierstange im Ursprung)

        public static Model GhostSword()
        {
            var m = new Model { Name = "Geisterschwert", Title = "E3 Geisterschwert" };
            BuildSword(m, Xf.At(0, 0, 0));
            return m;
        }

        const float BladeTip = 0.885f;

        // Klingenmasse bei Hoehe y: halbe Breite w, halbe Dicke t, halbe Breite der Hohlkehle fw, deren Tiefe fd (Blattform)
        static void BladeDims(float y, out float w, out float t, out float fw, out float fd)
        {
            w = y <= 0.55f ? 0.031f - 0.004f * (Math.Max(0f, y) / 0.55f) : 0.027f * (float)Math.Sqrt(Math.Max(0f, (BladeTip - y) / (BladeTip - 0.55f)));
            t = (0.0075f - 0.003f * Math.Max(0f, y) / BladeTip) * Math.Min(1f, w / 0.018f);
            float f = Clamp01(y / 0.05f) * Clamp01((0.66f - y) / 0.16f);
            fw = 0.016f * f;
            fd = 0.0026f * f;
        }

        // Querschnitt: Schneide (leuchtend) - Fase - Hohlkehle - Fase - Schneide, oben und unten (14 Punkte)
        static V3[] BladeSection(Xf at, float y)
        {
            float w, t, fw, fd;
            BladeDims(y, out w, out t, out fw, out fd);
            float e = Math.Min(0.0045f, w * 0.3f), te = t * 0.3f, fi = fw * 0.6f, tf = t - fd;
            V3[] p =
            {
                P(w, y, 0), P(w - e, y, te), P(fw, y, t), P(fi, y, tf), P(-fi, y, tf), P(-fw, y, t), P(-(w - e), y, te),
                P(-w, y, 0), P(-(w - e), y, -te), P(-fw, y, -t), P(-fi, y, -tf), P(fi, y, -tf), P(fw, y, -t), P(w - e, y, -te)
            };
            for (int i = 0; i < p.Length; i++) p[i] = at.Pt(p[i]);
            return p;
        }

        // Quer-Stange entlang x (Parierstange, Knaufstange): Ellipsen-Querschnitte, Enden aufgebogen und verdickt
        static void Bar(Model m, Xf at, float half, float yc, float bend, float hy, float hz, float taper, float flare, int mat)
        {
            var sec = new List<V3[]>();
            const int rp = 14, steps = 18;
            for (int k = 0; k <= steps; k++)
            {
                float x = -half + 2f * half * k / steps, u = Math.Abs(x) / half, fl = Smooth(0.78f, 1f, u) * flare;
                float y = yc + bend * u * u, ry = hy * (1f - taper * u) + hy * fl, rz = hz * (1f - taper * u) + hz * fl;
                var ring = new V3[rp];
                for (int i = 0; i < rp; i++) { double a = 2 * Math.PI * i / rp; ring[i] = at.Pt(P(x, y + ry * (float)Math.Cos(a), rz * (float)Math.Sin(a))); }
                sec.Add(ring);
            }
            Loft(m, sec, new[] { mat }, Soft, true, true, false, Zero);
        }

        public static void BuildSword(Model m, Xf at)
        {
            int G = M.Ghost, C = M.GhostCore;
            // Klinge
            float[] ys = { -0.006f, 0.0f, 0.02f, 0.05f, 0.10f, 0.18f, 0.26f, 0.34f, 0.42f, 0.50f, 0.56f, 0.62f, 0.68f, 0.73f, 0.77f, 0.81f, 0.84f, 0.86f, 0.875f };
            var sec = new List<V3[]>();
            foreach (float y in ys) sec.Add(BladeSection(at, y));
            V3 tip = at.Pt(P(0, BladeTip, 0));
            var tipRing = new V3[14];
            for (int i = 0; i < tipRing.Length; i++) tipRing[i] = tip;
            sec.Add(tipRing);
            Loft(m, sec, new[] { C, G, G, G, G, G, C, C, G, G, G, G, G, C }, CreaseRing, true, false, false, Zero);
            // eingelegte Runen in der Hohlkehle, beide Seiten
            for (int k = 0; k < 7; k++)
            {
                float y0 = 0.07f + k * 0.068f, w, t, fw, fd;
                BladeDims(y0 + 0.021f, out w, out t, out fw, out fd);
                float z = t - fd + 0.0004f;
                Rune(m, Xf.At(0, y0, z).Then(at), k, 0.042f, 0.012f, 0.0016f, 0.0026f, C);
                Rune(m, Xf.Make(P(0, y0, -z), 0, 180, 0).Then(at), k + 3, 0.042f, 0.012f, 0.0016f, 0.0026f, C);
            }
            // Parierstange: geschwungen, Enden verdickt, leuchtende Endknaeufe und Steine vorn und hinten
            Bar(m, at, 0.118f, -0.017f, 0.009f, 0.0105f, 0.021f, 0.42f, 0.30f, G);
            foreach (float sx in new[] { -1f, 1f })
            {
                Ellipsoid(m, Xf.At(sx * 0.121f, -0.008f, 0).Then(at), 0.0085f, 0.0125f, 0.018f, 14, 8, G);
                m.Gem(Xf.Make(P(sx * 0.1275f, -0.008f, 0), 0, 0, sx * -90f).Then(at), 0.0055f, 0.001f, 0.0065f, 0.002f, 8, C);
                // leuchtende Einlage entlang der Stange, vorn und hinten
                var inlay = new List<V3>();
                for (int k = 0; k <= 20; k++)
                {
                    float x = -0.1f + 0.2f * k / 20f, u = Math.Abs(x) / 0.118f, fl = Smooth(0.78f, 1f, u) * 0.30f;
                    inlay.Add(at.Pt(P(x, -0.017f + 0.009f * u * u, sx * (0.021f * (1f - 0.42f * u) + 0.021f * fl + 0.0002f))));
                }
                Tube(m, inlay, 0.0016f, 6, C, false);
            }
            m.Gem(Xf.Make(P(0, -0.017f, 0.019f), 90, 0, 0).Then(at), 0.0075f, 0.0015f, 0.006f, 0.004f, 8, C);
            m.Gem(Xf.Make(P(0, -0.017f, -0.019f), -90, 0, 0).Then(at), 0.0075f, 0.0015f, 0.006f, 0.004f, 8, C);
            // Griff: leicht bauchig, oval
            var grip = new List<V3[]>();
            for (int k = 0; k <= 12; k++)
            {
                float v = k / 12f, y = -0.024f - 0.17f * v, r = GripR(v);
                var ring = new V3[16];
                for (int i = 0; i < 16; i++) { double a = 2 * Math.PI * i / 16; ring[i] = at.Pt(P(r * (float)Math.Cos(a), y, r * 0.88f * (float)Math.Sin(a))); }
                grip.Add(ring);
            }
            Loft(m, grip, new[] { G }, Soft, true, true, false, Zero);
            // Drahtwicklung (5 Windungen) und Ringe oben und unten
            var wire = new List<V3>();
            for (int k = 0; k <= 64; k++)
            {
                float v = k / 64f, y = -0.031f - 0.156f * v, gv = (-0.024f - y) / 0.17f, r = GripR(gv) + 0.0006f;
                double a = 5 * 2 * Math.PI * v;
                wire.Add(at.Pt(P(r * (float)Math.Cos(a), y, r * 0.88f * (float)Math.Sin(a))));
            }
            Tube(m, wire, 0.0016f, 6, C, false);
            Tube(m, Circle(at, GripR(0.04f) + 0.0012f, -0.031f, 20), 0.0026f, 8, C, true);
            Tube(m, Circle(at, GripR(0.96f) + 0.0012f, -0.189f, 20), 0.0026f, 8, C, true);
            // Knaufstange und Knauf aus drei Bogen, Steine vorn und hinten
            Bar(m, at, 0.042f, -0.203f, 0f, 0.0085f, 0.0175f, 0.25f, 0.15f, G);
            Ellipsoid(m, Xf.At(0, -0.226f, 0).Then(at), 0.016f, 0.021f, 0.0145f, 16, 10, G);
            foreach (float sx in new[] { -1f, 1f })
                Ellipsoid(m, Xf.Make(P(sx * 0.025f, -0.222f, 0), 0, 0, sx * -20f).Then(at), 0.013f, 0.016f, 0.013f, 14, 8, G);
            m.Gem(Xf.Make(P(0, -0.226f, 0.0135f), 90, 0, 0).Then(at), 0.0055f, 0.001f, 0.0045f, 0.003f, 8, C);
            m.Gem(Xf.Make(P(0, -0.226f, -0.0135f), -90, 0, 0).Then(at), 0.0055f, 0.001f, 0.0045f, 0.003f, 8, C);
        }

        static float GripR(float v) { return 0.0142f + 0.0032f * (float)Math.Sin(Math.PI * Clamp01(v)); }

        // ------------------------------------------------------------ Wraith Stars: Wurfstern (Ebene x-z, Mitte im Ursprung)

        public static Model WraithStar()
        {
            var m = new Model { Name = "Geisterstern", Title = "Wraith Stars: Geister-Wurfstern" };
            BuildStar(m, Xf.At(0, 0, 0));
            return m;
        }

        static V3 Pol(float r, double a) { return P(r * (float)Math.Cos(a), 0, r * (float)Math.Sin(a)); }
        static V3 Bez(V3 a, V3 c, V3 b, float t) { float u = 1f - t; return a * (u * u) + c * (2f * u * t) + b * (t * t); }

        public static void BuildStar(Model m, Xf at)
        {
            const float rOut = 0.16f, rIn = 0.05f, h = 0.0062f, eW = 0.0032f, eH = 0.0016f, bevel = 0.008f, hub = 0.030f;
            const double tw = 0.25;
            // Umriss: vier Klingen, Vorderkante gewoelbt, Hinterkante als Haken (Windrad), 80 Punkte
            var ol = new List<V3>();
            for (int k = 0; k < 4; k++)
            {
                double th = Math.PI / 2 * k;
                V3 vPrev = Pol(rIn, th - Math.PI / 4 + tw), tip = Pol(rOut, th), vNext = Pol(rIn, th + Math.PI / 4 + tw);
                V3 cLead = Pol(rOut * 0.74f, th - 0.20), cTrail = Pol(rOut * 0.42f, th + 0.30);
                for (int i = 0; i < 10; i++) ol.Add(Bez(vPrev, cLead, tip, i / 10f));
                for (int i = 0; i < 10; i++) ol.Add(Bez(tip, cTrail, vNext, i / 10f));
            }
            int n = ol.Count;
            // Ringe nach innen: entlang des Strahls zur Mitte (bleibt sternfoermig, kreuzt sich nie), Breite quer zur Kante
            V3[] edge = new V3[n], edgeIn = new V3[n], flatIn = new V3[n], hubR = new V3[n];
            for (int i = 0; i < n; i++)
            {
                V3 p = ol[i], tg = (ol[(i + 1) % n] - ol[(i - 1 + n) % n]).N, nrm = P(tg.Z, 0, -tg.X);
                float r = p.Len;
                V3 dir = p * (1f / r);
                float d = Math.Max(0.25f, V3.Dot(nrm, dir));
                edge[i] = p;
                edgeIn[i] = dir * (r - eW / d);
                flatIn[i] = dir * Math.Max(hub + 0.006f, r - bevel / d);
                hubR[i] = dir * hub;
            }
            foreach (float side in new[] { 1f, -1f })
            {
                V3 inside = at.Pt(P(0, -0.05f * side, 0));
                var r0 = new V3[n]; var r1 = new V3[n]; var r2 = new V3[n]; var r3 = new V3[n];
                for (int i = 0; i < n; i++)
                {
                    r0[i] = at.Pt(edge[i]);
                    r1[i] = at.Pt(edgeIn[i] + P(0, eH * side, 0));
                    r2[i] = at.Pt(flatIn[i] + P(0, h * side, 0));
                    r3[i] = at.Pt(hubR[i] + P(0, h * side, 0));
                }
                Loft(m, new List<V3[]> { r0, r1 }, new[] { M.GhostCore }, CreaseBand, false, false, true, inside); // leuchtende Schneide
                Loft(m, new List<V3[]> { r1, r2 }, new[] { M.Ghost }, CreaseBand, false, false, true, inside);     // Fase
                Loft(m, new List<V3[]> { r2, r3 }, new[] { M.Ghost }, CreaseBand, false, false, true, inside);     // Flaeche
                // leuchtende Mittellinie je Klinge
                for (int k = 0; k < 4; k++)
                {
                    double th = Math.PI / 2 * k;
                    V3 c = Pol(0.075f, th) + P(0, (h + 0.0004f) * side, 0);
                    m.Box(Xf.Make(c, 0, (float)(-th * 180 / Math.PI), 0).Then(at), P(0.05f, 0.0012f, 0.0028f), M.GhostCore);
                }
            }
            // Nabe mit Loch und feiner Leuchtring
            m.Ring(Xf.At(0, 0, 0).Then(at), 0.036f, 0.019f, 0.017f, 32, M.GhostCore);
            m.Ring(Xf.At(0, 0, 0).Then(at), 0.047f, 0.043f, 0.0136f, 40, M.GhostCore);
        }

        // ------------------------------------------------------------ Geisterpfeil (Spitze +y, Mitte im Ursprung), 0,8 m

        public static void BuildArrow(Model m, Xf at)
        {
            int G = M.Ghost, C = M.GhostCore;
            m.Cyl(Xf.At(0, -0.005f, 0).Then(at), 0.0052f, 0.67f, 10, G);
            m.Cyl(Xf.At(0, 0.338f, 0).Then(at), 0.0056f, 0.018f, 10, G, true, true, 0.0066f);
            // Jagdspitze: flach, leuchtende Schneiden
            float[] ys = { 0.346f, 0.36f, 0.378f, 0.398f, 0.418f, 0.432f };
            float[] ws = { 0.009f, 0.0175f, 0.0185f, 0.013f, 0.0065f, 0.0025f };
            float[] ts = { 0.0035f, 0.003f, 0.0028f, 0.0022f, 0.0015f, 0.001f };
            var sec = new List<V3[]>();
            for (int k = 0; k < ys.Length; k++)
            {
                float w = ws[k], t = ts[k], y = ys[k], e = Math.Min(0.003f, w * 0.3f), te = t * 0.35f;
                V3[] p = { P(w, y, 0), P(w - e, y, te), P(0, y, t), P(-(w - e), y, te), P(-w, y, 0), P(-(w - e), y, -te), P(0, y, -t), P(w - e, y, -te) };
                for (int i = 0; i < p.Length; i++) p[i] = at.Pt(p[i]);
                sec.Add(p);
            }
            V3 tip = at.Pt(P(0, 0.445f, 0));
            sec.Add(new[] { tip, tip, tip, tip, tip, tip, tip, tip });
            Loft(m, sec, new[] { C, G, G, C, C, G, G, C }, CreaseRing, true, false, false, Zero);
            // drei geformte Federn (leuchtend)
            V3[] vane = { P(0.0048f, -0.330f, 0), P(0.0048f, -0.205f, 0), P(0.010f, -0.215f, 0), P(0.017f, -0.245f, 0), P(0.0215f, -0.285f, 0), P(0.022f, -0.318f, 0), P(0.016f, -0.336f, 0) };
            foreach (float ang in new[] { 0f, 120f, 240f })
            {
                Xf vx = Xf.Make(Zero, 0, ang, 0).Then(at);
                var back = new V3[vane.Length]; var front = new V3[vane.Length];
                for (int i = 0; i < vane.Length; i++) { back[i] = vx.Pt(vane[i] + P(0, 0, -0.00055f)); front[i] = vx.Pt(vane[i] + P(0, 0, 0.00055f)); }
                Loft(m, new List<V3[]> { back, front }, new[] { C }, Flat, true, true, false, Zero);
            }
            // leuchtende Ringe vor den Federn
            foreach (float y in new[] { -0.186f, -0.173f }) Tube(m, Circle(at, 0.0055f, y, 12), 0.0011f, 6, C, true);
            // Nocke
            m.Cyl(Xf.At(0, -0.343f, 0).Then(at), 0.0062f, 0.016f, 10, C);
        }

        // ------------------------------------------------------------ Phantom Bows: Langbogen (Ebene x-y, Griff im Ursprung, Sehne bei x ~ 0)

        public static Model PhantomBow()
        {
            var m = new Model { Name = "Geisterbogen", Title = "Phantom Bows: Geisterbogen" };
            BuildBow(m, Xf.At(0, 0, 0));
            return m;
        }

        static V3 BowCurve(float s) // s = -1 (unten) .. 1 (oben)
        {
            float a = Math.Abs(s);
            float x = 0.15f * (1f - s * s);
            if (a > 0.84f) { float k = (a - 0.84f) / 0.16f; x -= 0.045f * k * k; } // Recurve an den Spitzen
            return P(x, 0.72f * s, 0);
        }

        static V3 BowTan(float s) { return (BowCurve(Math.Min(1f, s + 0.01f)) - BowCurve(Math.Max(-1f, s - 0.01f))).N; }

        // Dicke in der Bogenebene (th) und Breite quer (w) bei s; Griffstueck in der Mitte kraeftiger
        static void BowDims(float s, out float th, out float w)
        {
            float a = Math.Abs(s), riser = 1f - Smooth(0.10f, 0.24f, a);
            th = (0.032f - 0.017f * a) * (1f - riser) + 0.052f * riser;
            w = (0.038f - 0.020f * a) * (1f - riser) + 0.040f * riser;
        }

        static float Sp(float v, float e) { return Math.Sign(v) * (float)Math.Pow(Math.Abs(v), e); }

        // Flosse auf dem Ruecken eines Arms (sg = +1 oben, -1 unten): flach (4 mm), zur Armspitze hin geschwungen, Rand leuchtend
        static void Fin(Model m, Xf at, float sg, float s0, float len, float height, int body, int edge)
        {
            const int n = 12;
            const float half = 0.002f;
            var bases = new V3[n + 1];
            var outs = new V3[n + 1];
            for (int j = 0; j <= n; j++)
            {
                float t = j / (float)n, s = sg * (s0 + len * t), th, w;
                BowDims(s, out th, out w);
                V3 tan = BowTan(s) * sg, nx = V3.Cross(BowTan(s), P(0, 0, 1)).N;
                float hgt = t < 0.85f ? height * (float)Math.Pow(t / 0.85f, 1.3) : height * (1f - t) / 0.15f; // Klingenprofil, Spitze bei 85 %
                bases[j] = BowCurve(s) + nx * (th * 0.35f);
                outs[j] = bases[j] + nx * hgt + tan * (hgt * 0.6f); // zur Armspitze geneigt
            }
            foreach (float zs in new[] { 1f, -1f })
            {
                V3 dz = P(0, 0, half * zs), inside = at.Pt(BowCurve(sg * (s0 + len * 0.5f)) - P(0, 0, zs * 0.05f));
                for (int j = 0; j < n; j++)
                {
                    V3 a = at.Pt(bases[j] + dz), b = at.Pt(bases[j + 1] + dz), c = at.Pt(outs[j + 1] + dz), d = at.Pt(outs[j] + dz);
                    Tri(m, a, b, c, inside, body);
                    Tri(m, a, c, d, inside, body);
                }
            }
            var rim = new List<V3>();
            for (int j = 0; j <= n; j++) rim.Add(at.Pt(outs[j]));
            Tube(m, rim, 0.003f, 6, edge, false);
        }

        public static void BuildBow(Model m, Xf at)
        {
            int G = M.Ghost, C = M.GhostCore;
            V3 z = P(0, 0, 1);
            // Wurfarme und Griffstueck: abgerundet-flacher Querschnitt, glatt
            var sec = new List<V3[]>();
            const int steps = 48, rp = 12;
            for (int k = 0; k <= steps; k++)
            {
                float s = -1f + 2f * k / steps, th, w;
                BowDims(s, out th, out w);
                V3 c = BowCurve(s), nx = V3.Cross(BowTan(s), z).N;
                var ring = new V3[rp];
                for (int i = 0; i < rp; i++)
                {
                    double a = 2 * Math.PI * i / rp;
                    ring[i] = at.Pt(c + nx * (th * 0.5f * Sp((float)Math.Cos(a), 0.7f)) + z * (w * 0.5f * Sp((float)Math.Sin(a), 0.7f)));
                }
                sec.Add(ring);
            }
            Loft(m, sec, new[] { G }, Soft, true, true, false, Zero);
            // Griffwicklung (5 Windungen) unter der Pfeilauflage
            var wrap = new List<V3>();
            for (int k = 0; k <= 60; k++)
            {
                float v = k / 60f, s = -0.135f + 0.11f * v, th, w;
                BowDims(s, out th, out w);
                double a = 5 * 2 * Math.PI * v;
                V3 c = BowCurve(s), nx = V3.Cross(BowTan(s), z).N;
                wrap.Add(at.Pt(c + nx * ((th * 0.5f + 0.0013f) * (float)Math.Cos(a)) + z * ((w * 0.5f + 0.0013f) * (float)Math.Sin(a))));
            }
            Tube(m, wrap, 0.0018f, 6, C, false);
            // Leuchtadern auf beiden Seitenflaechen der Arme (von der Seite sichtbar) und Kristallnieten auf dem Ruecken
            foreach (float sg in new[] { 1f, -1f })
            {
                foreach (float sz in new[] { 1f, -1f })
                {
                    var vein = new List<V3>();
                    for (int k = 0; k <= 30; k++)
                    {
                        float s = sg * (0.2f + 0.68f * k / 30f), th, w;
                        BowDims(s, out th, out w);
                        vein.Add(at.Pt(BowCurve(s) + z * (sz * (w * 0.5f + 0.0004f))));
                    }
                    Tube(m, vein, 0.0027f, 6, C, false);
                }
                foreach (float s0 in new[] { 0.32f, 0.56f })
                {
                    float s = sg * s0, th, w;
                    BowDims(s, out th, out w);
                    V3 t = BowTan(s), nx = V3.Cross(t, z).N;
                    m.Gem(Xf.FromAxes(BowCurve(s) + nx * (th * 0.5f), t, nx, V3.Cross(t, nx)).Then(at), 0.0065f, 0.001f, 0.0055f, 0.003f, 6, C);
                }
                // Kristallspitze in Verlaengerung des Arms
                V3 tt = BowTan(sg) * sg, nn = V3.Cross(BowTan(sg), z).N;
                m.Gem(Xf.FromAxes(BowCurve(sg), nn, tt, V3.Cross(nn, tt)).Then(at), 0.0075f, 0.0015f, 0.02f, 0.006f, 6, C);
            }
            // Steine ueber der Pfeilauflage, beide Seiten
            {
                float th0, w0;
                BowDims(0.07f, out th0, out w0);
                V3 g0 = BowCurve(0.07f);
                m.Gem(Xf.Make(g0 + P(0, 0, w0 * 0.5f - 0.002f), 90, 0, 0).Then(at), 0.009f, 0.0015f, 0.007f, 0.004f, 8, C);
                m.Gem(Xf.Make(g0 - P(0, 0, w0 * 0.5f - 0.002f), -90, 0, 0).Then(at), 0.009f, 0.0015f, 0.007f, 0.004f, 8, C);
            }
            // geschwungene Geisterflossen auf dem Ruecken beider Arme, leuchtende Aussenkante
            foreach (float sg in new[] { 1f, -1f })
            {
                Fin(m, at, sg, 0.17f, 0.24f, 0.05f, G, C);
                Fin(m, at, sg, 0.43f, 0.18f, 0.034f, G, C);
            }
            // Sehne mit Wicklung in der Mitte
            V3 top = BowCurve(0.97f), bot = BowCurve(-0.97f);
            Tube(m, new List<V3> { at.Pt(bot), at.Pt((top + bot) * 0.5f), at.Pt(top) }, 0.0016f, 6, C, false);
            V3 mid = (top + bot) * 0.5f;
            Tube(m, new List<V3> { at.Pt(mid - P(0, 0.035f, 0)), at.Pt(mid + P(0, 0.035f, 0)) }, 0.003f, 8, C, false);
            // aufgelegter Geisterpfeil (Nocke an der Sehne, seitlich am Griff vorbei)
            BuildArrow(m, Xf.Make(P(mid.X + 0.352f, 0, 0.028f), 0, 0, -90).Then(at));
        }
    }
}

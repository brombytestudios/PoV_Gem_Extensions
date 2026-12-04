// Kopie aus ToolsPoVRecyclermodel (03.12.2026) fuer PoV Gem Extensions 1.6.0. Recycler-Modell: Vorschau-Renderer (nur Vorschau, kein Teil des Plugins). Geometrie: Geometry.cs.
// Die Geometrie (Kasten mit Fase, Zylinder, Zahnrad, Trichter, Kuppel) ist so gebaut, dass sie spaeter 1:1 als
// UnityEngine.Mesh im Plugin erzeugt werden kann; im Spiel kommen dann Valheims eigene Materialien darauf.
// Der Renderer ist ein Software-Rasterer (Z-Puffer, Schattenkarte mit PCF, Supersampling, prozedurale Oberflaechen).
// C# 5, .NET Framework 4, System.Drawing. Keine fremden Grafiken.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PoVGemModel
{
    public sealed class Material { public V3 Base; public float Spec, Shine, Emit; public Material(V3 b, float spec, float shine, float emit) { Base = b; Spec = spec; Shine = shine; Emit = emit; } }

    public sealed class Renderer
    {
        public int W = 1000, H = 760, SS = 2;
        public V3 Eye = new V3(-3.4f, 2.6f, 4.4f), Target = new V3(0, 0.95f, 0);
        // true = "Ingame"-Ansicht: Farbe (und ab TexVersion 2 Normalen) aus den gebackenen Kacheln mit den UVs des Plugins
        // statt der prozeduralen 3D-Oberflaechen. TexVersion 1 = Plugin 1.1.0 (SurfacesV1), 2 = ab 1.2.0 (Surfaces).
        public bool Textured;
        public int TexVersion = 2;
        // Roentgen: keine Rueckseiten-Auslese; was nach Unitys Regel (Wicklung) eine Rueckseite ist, wird magenta.
        public bool XRay;
        public int LastBackPixels;
        static readonly Dictionary<int, byte[]> bakedRgb = new Dictionary<int, byte[]>(), bakedNrm = new Dictionary<int, byte[]>();

        V3 Sample(Tri t, V3 p, ref V3 n)
        {
            V3 fn = t.NA + t.NB + t.NC;
            byte[] rgb, nrm;
            float u, v;
            if (TexVersion == 1)
            {
                if (!bakedRgb.TryGetValue(1000 + t.Mat, out rgb)) { rgb = SurfacesV1.Bake(t.Mat); bakedRgb[1000 + t.Mat] = rgb; }
                SurfacesV1.UV(p, fn, t.Grain, t.Mat, out u, out v);
                return Bilinear(rgb, SurfacesV1.Size, u, v);
            }
            if (!bakedRgb.TryGetValue(2000 + t.Mat, out rgb)) { Surfaces.Bake(t.Mat, out rgb, out nrm); bakedRgb[2000 + t.Mat] = rgb; bakedNrm[2000 + t.Mat] = nrm; }
            nrm = bakedNrm[2000 + t.Mat];
            int size = Surfaces.SizeOf(t.Mat);
            Surfaces.UV(p, fn, t.Grain, t.Mat, t.Prim, out u, out v);
            V3 tn = Bilinear(nrm, size, u, v) * 2f - new V3(1, 1, 1);
            int a1, a2;
            Surfaces.Axes(fn, t.Grain, t.Mat, out a1, out a2);
            V3 T = Surfaces.AxisDir(a1), Bt = Surfaces.AxisDir(a2);
            T = (T - n * V3.Dot(n, T)).N;
            Bt = (Bt - n * V3.Dot(n, Bt) - T * V3.Dot(T, Bt)).N;
            n = (T * tn.X + Bt * tn.Y + n * tn.Z).N;
            return Bilinear(rgb, size, u, v);
        }

        static V3 Bilinear(byte[] px, int n, float u, float v)
        {
            float x = u * n - 0.5f, y = v * n - 0.5f;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            V3 c00 = Px(px, n, x0, y0), c10 = Px(px, n, x0 + 1, y0), c01 = Px(px, n, x0, y0 + 1), c11 = Px(px, n, x0 + 1, y0 + 1);
            return (c00 * (1 - fx) + c10 * fx) * (1 - fy) + (c01 * (1 - fx) + c11 * fx) * fy;
        }

        static V3 Px(byte[] px, int n, int x, int y)
        {
            x = ((x % n) + n) % n; y = ((y % n) + n) % n;
            int i = (y * n + x) * 3;
            return new V3(px[i] / 255f, px[i + 1] / 255f, px[i + 2] / 255f);
        }
        public float Fov = 34f;
        public V3 KeyDir = new V3(0.50f, -1.0f, -0.55f).N; // Lichtrichtung (vom Licht weg)
        public V3 KeyCol = new V3(1.0f, 0.92f, 0.80f) * 1.35f;
        public V3 FillDir = new V3(-0.8f, -0.35f, -0.3f).N;
        public V3 FillCol = new V3(0.32f, 0.40f, 0.55f) * 0.55f;
        public V3 Sky = new V3(0.30f, 0.34f, 0.42f), Gnd = new V3(0.18f, 0.15f, 0.12f);

        static readonly Dictionary<int, Material> Mats = new Dictionary<int, Material>
        {
            { M.Wood,    new Material(new V3(0.45f, 0.30f, 0.18f), 0.05f, 8, 0) },
            { M.Beam,    new Material(new V3(0.38f, 0.25f, 0.15f), 0.05f, 8, 0) },
            { M.Stone,   new Material(new V3(0.46f, 0.45f, 0.42f), 0.04f, 6, 0) },
            { M.Iron,    new Material(new V3(0.17f, 0.17f, 0.19f), 0.32f, 28, 0) },
            { M.Bronze,  new Material(new V3(0.60f, 0.40f, 0.18f), 0.60f, 40, 0) },
            { M.Leather, new Material(new V3(0.42f, 0.27f, 0.16f), 0.10f, 10, 0) },
            { M.Ember,   new Material(new V3(1.00f, 0.36f, 0.08f), 0.00f, 1, 1.0f) },
            { M.Azure,   new Material(new V3(0.30f, 0.62f, 1.00f), 0.00f, 1, 1.7f) },
            { M.Coal,    new Material(new V3(0.08f, 0.07f, 0.07f), 0.15f, 12, 0) },
            { M.Ground,  new Material(new V3(0.26f, 0.24f, 0.17f), 0.02f, 4, 0) },
            { M.Rope,    new Material(new V3(0.55f, 0.47f, 0.30f), 0.02f, 4, 0) },
            { M.Dust,    new Material(new V3(0.35f, 0.62f, 0.95f), 0.20f, 16, 0.55f) },
            { M.Scrap,   new Material(new V3(0.24f, 0.23f, 0.23f), 0.35f, 24, 0) },
            { M.Rock,    new Material(new V3(0.50f, 0.49f, 0.46f), 0.04f, 6, 0) },
            { M.Marble,  new Material(new V3(0.13f, 0.13f, 0.15f), 0.45f, 40, 0) },
            { M.Silver,  new Material(new V3(0.56f, 0.57f, 0.60f), 0.75f, 45, 0) },
            { M.Amethyst, new Material(new V3(0.58f, 0.32f, 0.95f), 1.0f, 60, 0.75f) },
            { M.Mirror,  new Material(new V3(0.22f, 0.10f, 0.38f), 1.4f, 90, 0.35f) },
            { M.Violet,  new Material(new V3(0.60f, 0.30f, 1.00f), 0.0f, 1, 1.1f) },
            { M.Ghost,   new Material(new V3(0.36f, 0.58f, 0.92f), 1.2f, 70, 0.20f) },
            { M.GhostCore, new Material(new V3(0.70f, 0.92f, 1.00f), 0.0f, 1, 1.6f) },
        };

        float[] shadow; int SM = 2048; V3 lr, lu; float lmin, lsize;

        static V3 Lin(V3 c) { return new V3((float)Math.Pow(c.X, 2.2), (float)Math.Pow(c.Y, 2.2), (float)Math.Pow(c.Z, 2.2)); }

        public Bitmap Render(Model m)
        {
            int w = W * SS, h = H * SS;
            float[] zb = new float[w * h];
            bool[] backPx = new bool[w * h];
            V3[] col = new V3[w * h];
            for (int i = 0; i < zb.Length; i++) zb[i] = float.MaxValue;
            // Hintergrund: Verlauf
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)h;
                V3 c = new V3(0.20f, 0.22f, 0.27f) * (1 - t) + new V3(0.09f, 0.10f, 0.12f) * t;
                for (int x = 0; x < w; x++) col[y * w + x] = Lin(c);
            }
            BuildShadow(m);

            V3 f = (Target - Eye).N, r = V3.Cross(f, V3.Up).N, u = V3.Cross(r, f);
            float focal = (h / 2f) / (float)Math.Tan(Fov * Math.PI / 360);
            foreach (Tri t in m.Tris)
            {
                V3 avgN = (t.NA + t.NB + t.NC).N;
                V3 cen = (t.A + t.B + t.C) * (1f / 3);
                V3 gN = V3.Cross(t.B - t.A, t.C - t.A);
                if (V3.Dot(gN, avgN) < 0) gN = -gN;
                bool back = V3.Dot(gN, cen - Eye) > 0; // Unity-Regel: Wicklung (das Plugin dreht sie nach der Normalen)
                if (!XRay && V3.Dot(avgN, cen - Eye) > 0.02f * (cen - Eye).Len) continue; // Rueckseite
                V3[] p = { t.A, t.B, t.C };
                float[] sx = new float[3], sy = new float[3], iz = new float[3];
                bool bad = false;
                for (int k = 0; k < 3; k++)
                {
                    V3 d = p[k] - Eye;
                    float vz = V3.Dot(d, f);
                    if (vz < 0.05f) { bad = true; break; }
                    sx[k] = w / 2f + V3.Dot(d, r) / vz * focal;
                    sy[k] = h / 2f - V3.Dot(d, u) / vz * focal;
                    iz[k] = 1f / vz;
                }
                if (bad) continue;
                float area = (sx[1] - sx[0]) * (sy[2] - sy[0]) - (sx[2] - sx[0]) * (sy[1] - sy[0]);
                if (Math.Abs(area) < 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Floor(Math.Min(sx[0], Math.Min(sx[1], sx[2])))), x1 = Math.Min(w - 1, (int)Math.Ceiling(Math.Max(sx[0], Math.Max(sx[1], sx[2]))));
                int y0 = Math.Max(0, (int)Math.Floor(Math.Min(sy[0], Math.Min(sy[1], sy[2])))), y1 = Math.Min(h - 1, (int)Math.Ceiling(Math.Max(sy[0], Math.Max(sy[1], sy[2]))));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float w0 = ((sx[1] - px) * (sy[2] - py) - (sx[2] - px) * (sy[1] - py)) / area;
                        float w1 = ((sx[2] - px) * (sy[0] - py) - (sx[0] - px) * (sy[2] - py)) / area;
                        float w2 = 1 - w0 - w1;
                        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                        float izp = w0 * iz[0] + w1 * iz[1] + w2 * iz[2];
                        float z = 1f / izp;
                        int idx = y * w + x;
                        float zt = XRay && back ? z + 0.002f : z; // Roentgen: Rueckseite zaehlt erst, wenn sie 2 mm vor allem anderen liegt
                        if (zt >= zb[idx]) continue;
                        zb[idx] = zt;
                        float b0 = w0 * iz[0] * z, b1 = w1 * iz[1] * z, b2 = w2 * iz[2] * z;
                        V3 wp = t.A * b0 + t.B * b1 + t.C * b2;
                        V3 wn = (t.NA * b0 + t.NB * b1 + t.NC * b2).N;
                        backPx[idx] = XRay && back;
                        col[idx] = XRay && back ? new V3(1.4f, 0f, 1.4f) : Shade(m, t, wp, wn);
                    }
            }

            LastBackPixels = 0;
            foreach (bool bp in backPx) if (bp) LastBackPixels++;
            // Nebel ueber Distanz fuer den Boden, dann herunterrechnen.
            Bitmap bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] buf = new byte[bd.Stride * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    V3 s = new V3(0, 0, 0);
                    for (int yy = 0; yy < SS; yy++) for (int xx = 0; xx < SS; xx++) s = s + col[(y * SS + yy) * w + x * SS + xx];
                    s = s * (1f / (SS * SS));
                    // Tonemapping + Gamma
                    V3 tm = new V3(1 - (float)Math.Exp(-s.X * 1.6), 1 - (float)Math.Exp(-s.Y * 1.6), 1 - (float)Math.Exp(-s.Z * 1.6));
                    int o = y * bd.Stride + x * 3;
                    buf[o + 2] = ToByte(Math.Pow(tm.X, 1 / 2.2)); buf[o + 1] = ToByte(Math.Pow(tm.Y, 1 / 2.2)); buf[o] = ToByte(Math.Pow(tm.Z, 1 / 2.2));
                }
            Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }

        static byte ToByte(double v) { return (byte)Math.Max(0, Math.Min(255, (int)(v * 255 + 0.5))); }

        V3 Shade(Model m, Tri t, V3 p, V3 n)
        {
            Material mat = Mats[t.Mat];
            bool tex = Textured && t.Mat != M.Ground && t.Mat != M.Ember && (t.Mat != M.Dust || TexVersion >= 2);
            V3 baseC = Lin(tex ? Sample(t, p, ref n) : Surface(t, p, n, mat.Base));
            if (t.Mat == M.Ember)
            {
                float cr = Tex.Fbm(p, 9f, 4);
                float hot = Math.Max(0f, Math.Min(1f, (cr - 0.42f) * 4f));
                V3 crust = Lin(new V3(0.10f, 0.05f, 0.03f));
                V3 glow = Lin(new V3(1.0f, 0.30f + 0.35f * hot, 0.06f)) * (0.6f + 2.4f * hot);
                return crust * (1 - hot) + glow * hot + Lin(new V3(0.35f, 0.08f, 0.02f)) * 0.5f;
            }
            bool litEmit = t.Mat == M.Dust || t.Mat == M.Amethyst || t.Mat == M.Mirror || t.Mat == M.Ghost; // beleuchtet + Eigenleuchten (Geist wie im Spiel)
            if (mat.Emit > 0 && !litEmit)
            {
                float flick = 0.8f + 0.4f * Tex.Fbm(p, 7f, 3);
                return baseC * (mat.Emit * flick * 2.0f);
            }
            V3 view = (Eye - p).N;
            float sh = ShadowAt(p, n);
            V3 L = -KeyDir;
            float ndl = Math.Max(0, V3.Dot(n, L));
            V3 hk = (L + view).N;
            float spec = mat.Spec * (float)Math.Pow(Math.Max(0, V3.Dot(n, hk)), mat.Shine) * ndl;
            V3 diff = KeyCol * (ndl * sh);
            V3 specC = KeyCol * (spec * sh);
            float ndf = Math.Max(0, V3.Dot(n, -FillDir));
            diff = diff + FillCol * ndf;
            float hemi = n.Y * 0.5f + 0.5f;
            V3 amb = Lin(Sky) * hemi + Lin(Gnd) * (1 - hemi);
            // grobe Umgebungsverdeckung nahe am Boden
            float ao = Math.Min(1f, 0.55f + p.Y * 0.9f);
            if (t.Mat == M.Ground) ao = 1f;
            diff = diff + amb * (1.35f * ao);
            foreach (Light l in m.Lights)
            {
                V3 d = l.Pos - p; float dist = d.Len;
                if (dist > l.Radius) continue;
                float fall = (1 - dist / l.Radius); fall *= fall;
                float nl = Math.Max(0, V3.Dot(n, d * (1f / dist)));
                diff = diff + Lin(l.Col) * (nl * fall * 2.2f);
            }
            V3 c = V3.Mul(baseC, diff) + specC;
            if (t.Mat == M.Dust) c = c + baseC * (mat.Emit * (0.6f + 0.8f * Tex.Fbm(p, 9f, 2)));
            else if (litEmit) c = c + baseC * mat.Emit;
            if (t.Mat == M.Ground)
            {
                float d = (p - Eye).Len, d0 = (Target - Eye).Len;
                float fog = Math.Min(1f, Math.Max(0f, (d - d0 - 1.2f) / 4.5f));
                c = c * (1 - fog) + Lin(new V3(0.12f, 0.13f, 0.16f)) * fog;
            }
            return c;
        }

        // Oberflaechenfarbe je Material (prozedural, weltfest).
        static V3 Surface(Tri t, V3 p, V3 n, V3 b)
        {
            float ax = Math.Abs(n.X), ay = Math.Abs(n.Y), az = Math.Abs(n.Z);
            switch (t.Mat)
            {
                case M.Wood:
                case M.Beam:
                {
                    // Bretter: quer zur Faser, Fugen, Maserung
                    int g = t.Grain;
                    float along = g == 0 ? p.X : (g == 1 ? p.Y : p.Z);
                    float across;
                    if (g == 1) across = ax > az ? p.Z : p.X;
                    else if (g == 0) across = ay > az ? p.Z : p.Y;
                    else across = ay > ax ? p.X : p.Y;
                    float plankW = t.Mat == M.Wood ? 0.16f : 10f;
                    float pc = across / plankW;
                    int pi = (int)Math.Floor(pc);
                    float fr = pc - pi;
                    float tone = 0.80f + 0.32f * Tex.Hash(pi, g, 7);
                    float grain = 0.86f + 0.14f * (float)Math.Sin(along * 9f + Tex.Fbm(new V3(along * 0.6f, across * 6f, pi), 1.3f, 3) * 9f);
                    float knot = Tex.Fbm(new V3(along * 2.5f, across * 2.5f, pi * 3.1f), 1f, 2) > 0.72f ? 0.75f : 1f;
                    float seam = t.Mat == M.Wood && (fr < 0.05f || fr > 0.97f) ? 0.45f : 1f;
                    bool endGrain = (g == 0 && ax > 0.7f) || (g == 1 && ay > 0.7f) || (g == 2 && az > 0.7f);
                    if (endGrain) { grain = 0.82f + 0.14f * (float)Math.Sin((float)Math.Sqrt(across * across + along * along) * 40f); seam = 1f; }
                    return b * (tone * grain * knot * seam);
                }
                case M.Stone:
                {
                    float rowH = 0.22f;
                    float u = ax > az ? p.Z : p.X;
                    if (ay > 0.7f) { u = p.X; }
                    float v = ay > 0.7f ? p.Z : p.Y;
                    int row = (int)Math.Floor(v / rowH);
                    float bw = 0.42f;
                    float uu = u / bw + (row % 2 == 0 ? 0 : 0.5f);
                    int col = (int)Math.Floor(uu);
                    float fu = uu - col, fv = v / rowH - row;
                    float mortar = (fu < 0.05f || fu > 0.95f || fv < 0.08f || fv > 0.94f) ? 0.55f : 1f;
                    float tone = 0.82f + 0.3f * Tex.Hash(col, row, 3);
                    float sp = 0.85f + 0.3f * Tex.Fbm(p, 6f, 3);
                    return b * (tone * sp * mortar);
                }
                case M.Iron:
                case M.Scrap:
                {
                    float v = 0.78f + 0.4f * Tex.Fbm(p, 5f, 4);
                    float rust = Tex.Fbm(p + new V3(5, 2, 1), 3f, 3);
                    V3 c = b * v;
                    if (rust > 0.62f) c = c * 0.7f + new V3(0.32f, 0.17f, 0.08f) * 0.3f;
                    return c;
                }
                case M.Rock:
                {
                    float v = 0.78f + 0.36f * Tex.Fbm(p, 4f, 4);
                    float sp = Tex.Fbm(p, 22f, 2) > 0.66f ? 0.82f : 1f;
                    return b * (v * sp);
                }
                case M.Bronze:
                    return b * (0.85f + 0.3f * Tex.Fbm(p, 6f, 3));
                case M.Leather:
                    return b * (0.8f + 0.35f * Tex.Fbm(p, 8f, 4));
                case M.Rope:
                    return b * (0.75f + 0.25f * (float)Math.Abs(Math.Sin((p.X + p.Y + p.Z) * 60f)));
                case M.Ground:
                {
                    float g = Tex.Fbm(p, 1.2f, 4);
                    V3 grass = new V3(0.22f, 0.26f, 0.13f), dirt = new V3(0.30f, 0.25f, 0.17f);
                    return (grass * g + dirt * (1 - g)) * (0.85f + 0.3f * Tex.Fbm(p, 9f, 2));
                }
                default:
                    return b * (0.85f + 0.3f * Tex.Fbm(p, 6f, 2));
            }
        }

        void BuildShadow(Model m)
        {
            shadow = new float[SM * SM];
            for (int i = 0; i < shadow.Length; i++) shadow[i] = float.MaxValue;
            V3 lf = KeyDir;
            lr = V3.Cross(lf, new V3(0, 0, 1)).N; if (lr.Len < 0.1f) lr = V3.Cross(lf, V3.Up).N;
            lu = V3.Cross(lr, lf).N;
            lmin = -4.5f; lsize = 9f;
            foreach (Tri t in m.Tris)
            {
                if (t.Mat == M.Ground) continue;
                V3[] p = { t.A, t.B, t.C };
                float[] sx = new float[3], sy = new float[3], d = new float[3];
                for (int k = 0; k < 3; k++)
                {
                    sx[k] = (V3.Dot(p[k], lr) - lmin) / lsize * SM;
                    sy[k] = (V3.Dot(p[k], lu) - lmin) / lsize * SM;
                    d[k] = V3.Dot(p[k], lf);
                }
                float area = (sx[1] - sx[0]) * (sy[2] - sy[0]) - (sx[2] - sx[0]) * (sy[1] - sy[0]);
                if (Math.Abs(area) < 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Floor(Math.Min(sx[0], Math.Min(sx[1], sx[2])))), x1 = Math.Min(SM - 1, (int)Math.Ceiling(Math.Max(sx[0], Math.Max(sx[1], sx[2]))));
                int y0 = Math.Max(0, (int)Math.Floor(Math.Min(sy[0], Math.Min(sy[1], sy[2])))), y1 = Math.Min(SM - 1, (int)Math.Ceiling(Math.Max(sy[0], Math.Max(sy[1], sy[2]))));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float w0 = ((sx[1] - px) * (sy[2] - py) - (sx[2] - px) * (sy[1] - py)) / area;
                        float w1 = ((sx[2] - px) * (sy[0] - py) - (sx[0] - px) * (sy[2] - py)) / area;
                        float w2 = 1 - w0 - w1;
                        if (w0 < -0.01f || w1 < -0.01f || w2 < -0.01f) continue;
                        float z = w0 * d[0] + w1 * d[1] + w2 * d[2];
                        int i = y * SM + x;
                        if (z < shadow[i]) shadow[i] = z;
                    }
            }
        }

        float ShadowAt(V3 p, V3 n)
        {
            V3 q = p + n * 0.02f;
            float fx = (V3.Dot(q, lr) - lmin) / lsize * SM, fy = (V3.Dot(q, lu) - lmin) / lsize * SM;
            float d = V3.Dot(q, KeyDir) - 0.015f;
            int lit = 0, tot = 0;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = (int)fx + ox, y = (int)fy + oy;
                    tot++;
                    if (x < 0 || y < 0 || x >= SM || y >= SM) { lit++; continue; }
                    if (d <= shadow[y * SM + x]) lit++;
                }
            return lit / (float)tot;
        }
    }
}

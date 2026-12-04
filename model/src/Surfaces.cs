// Oberflaechen des eingebauten Recycler-Modells (ab Plugin 1.2.0): kachelbare Farb- und Normal-Texturen je Material
// und Box-UVs. Ohne Unity/Drawing: das Plugin backt daraus Texture2D (RecyclerTextures.cs) und setzt die UVs
// (RecyclerMesh.cs); die Vorschau rendert damit die "Ingame"-Ansicht (dieselben Texturen, UVs und Normalen).
// Bretter und Steine sind seit 1.2.0 echte Geometrie: die Texturen tragen nur noch Maserung, Risse, Flechten, Rost,
// Dellen - keine aufgemalten Fugen. Farben sRGB 0..1, gedeckt und verwittert (Valheim-Palette).
// UV = Meter / Kachelgroesse + Versatz je Grundkoerper; Projektion nach der staerksten Normalenachse;
// bei Holz laeuft u entlang der Faser. Normalen: Tangentenraum, x = +u, y = +v (wie Unitys RecalculateTangents).
using System;

namespace PoVGemModel
{
    public static class Surfaces
    {
        public static int SizeOf(int mat)
        {
            return mat == M.Wood || mat == M.Beam || mat == M.Stone || mat == M.Rock || mat == M.Marble ? 512 : 256;
        }

        public static float TileU(int mat)
        {
            switch (mat)
            {
                case M.Wood: case M.Beam: return 1.2f;
                case M.Stone: case M.Rock: return 0.9f;
                case M.Marble: return 1.1f;
                case M.Mirror: return 0.8f;
                case M.Amethyst: return 0.3f;
                case M.Iron: case M.Scrap: case M.Bronze: return 0.5f;
                default: return 0.6f;
            }
        }

        public static float TileV(int mat) { return mat == M.Wood || mat == M.Beam ? 0.6f : TileU(mat); }

        // Staerke der Normalen aus dem Hoehenbild.
        static float Bump(int mat)
        {
            switch (mat)
            {
                case M.Wood: case M.Beam: return 3.0f;
                case M.Stone: case M.Rock: return 3.0f;
                case M.Iron: case M.Scrap: return 2.2f;
                case M.Bronze: return 1.4f;
                case M.Marble: return 0.9f;
                case M.Silver: return 0.8f;
                case M.Mirror: return 2.2f;
                case M.Amethyst: return 1.0f;
                case M.Leather: return 2.0f;
                case M.Dust: case M.Coal: return 2.5f;
                default: return 0.6f;
            }
        }

        public static V3 Base(int mat)
        {
            switch (mat)
            {
                case M.Wood: return new V3(0.47f, 0.34f, 0.22f);
                case M.Beam: return new V3(0.35f, 0.24f, 0.16f);
                case M.Stone: return new V3(0.44f, 0.43f, 0.40f);
                case M.Rock: return new V3(0.33f, 0.33f, 0.31f);
                case M.Iron: return new V3(0.16f, 0.16f, 0.17f);
                case M.Scrap: return new V3(0.27f, 0.26f, 0.25f);
                case M.Bronze: return new V3(0.48f, 0.32f, 0.17f);
                case M.Leather: return new V3(0.36f, 0.23f, 0.14f);
                case M.Coal: return new V3(0.07f, 0.06f, 0.055f);
                case M.Azure: return new V3(0.30f, 0.62f, 1.00f);
                case M.Dust: return new V3(0.32f, 0.58f, 0.95f);
                case M.Ember: return new V3(1.00f, 0.36f, 0.08f);
                case M.Rope: return new V3(0.55f, 0.47f, 0.30f);
                case M.Marble: return new V3(0.13f, 0.13f, 0.15f);
                case M.Silver: return new V3(0.56f, 0.57f, 0.60f);
                case M.Amethyst: return new V3(0.58f, 0.32f, 0.95f);
                case M.Mirror: return new V3(0.22f, 0.10f, 0.38f);
                case M.Violet: return new V3(0.60f, 0.30f, 1.00f);
                default: return new V3(0.5f, 0.5f, 0.5f);
            }
        }

        public static string Name(int mat)
        {
            switch (mat)
            {
                case M.Wood: return "wood";
                case M.Beam: return "beam";
                case M.Stone: return "stone";
                case M.Iron: return "iron";
                case M.Bronze: return "bronze";
                case M.Leather: return "leather";
                case M.Ember: return "ember";
                case M.Azure: return "azure";
                case M.Coal: return "coal";
                case M.Rope: return "rope";
                case M.Dust: return "dust";
                case M.Scrap: return "scrap";
                case M.Rock: return "rock";
                case M.Marble: return "marble";
                case M.Silver: return "silver";
                case M.Amethyst: return "amethyst";
                case M.Mirror: return "mirror";
                case M.Violet: return "violet";
                default: return "mat" + mat;
            }
        }

        // Farbe (rgb) und Normale (nrm: x, y, z je als Byte, 128 = 0) einer ganzen Kachel, Zeilen ab v = 0.
        public static void Bake(int mat, out byte[] rgb, out byte[] nrm)
        {
            int n = SizeOf(mat);
            float[] h = new float[n * n];
            rgb = new byte[n * n * 3];
            nrm = new byte[n * n * 3];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float hh;
                    V3 c = Pixel(mat, (x + 0.5f) / n, (y + 0.5f) / n, out hh);
                    int i = y * n + x;
                    h[i] = hh;
                    rgb[i * 3] = B8(c.X); rgb[i * 3 + 1] = B8(c.Y); rgb[i * 3 + 2] = B8(c.Z);
                }
            float s = Bump(mat) * n / 256f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n];
                    float dy = h[((y + 1) % n) * n + x] - h[((y + n - 1) % n) * n + x];
                    V3 nn = new V3(-dx * s, -dy * s, 1f).N;
                    int i = (y * n + x) * 3;
                    nrm[i] = B8(nn.X * 0.5f + 0.5f); nrm[i + 1] = B8(nn.Y * 0.5f + 0.5f); nrm[i + 2] = B8(nn.Z * 0.5f + 0.5f);
                }
        }

        static byte B8(float v) { int i = (int)Math.Round(v * 255f); return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i)); }

        static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static V3 Mix(V3 a, V3 b, float t) { return a * (1 - t) + b * t; }

        // Farbe und Hoehe (0..1) an u, v in [0,1) innerhalb einer Kachel.
        public static V3 Pixel(int mat, float u, float v, out float h)
        {
            V3 b = Base(mat);
            switch (mat)
            {
                case M.Wood:
                case M.Beam:
                {
                    // Feine, fast gerade Jahresringe quer zur Faser; Fasern; seltene feine Risse; kleine Aeste; leichte Vergrauung.
                    float warp = Fbm(u, v, 2, 3, 3, 11) * 1.2f + Fbm(u, v, 1, 6, 2, 12) * 0.5f;
                    float ring = Frac(v * 38f + warp * 2.2f);
                    float line = Smooth(0.82f, 0.94f, ring) * (1 - Smooth(0.94f, 1f, ring));
                    float fibre = Fbm(u, v, 3, 120, 2, 13);
                    float crack = Smooth(0.90f, 0.96f, Fbm(u, v, 3, 48, 2, 14)) * Smooth(0.6f, 0.8f, Fbm(u, v, 4, 2, 2, 15));
                    float knotN = Fbm(u, v, 5, 9, 2, 16);
                    float knot = Smooth(0.80f, 0.84f, knotN), knotRing = Smooth(0.76f, 0.80f, knotN) - knot;
                    float tone = 0.80f + 0.30f * Fbm(u, v, 3, 2, 3, 17);
                    float grey = mat == M.Wood ? 0.18f * Smooth(0.5f, 0.75f, Fbm(u, v, 2, 2, 3, 18)) : 0.06f * Smooth(0.5f, 0.8f, Fbm(u, v, 2, 2, 3, 18));
                    V3 c = b * (tone * (1 - 0.17f * line) * (0.93f + 0.10f * fibre));
                    c = Mix(c, new V3(0.47f, 0.43f, 0.38f) * (0.85f + 0.25f * fibre), grey);
                    c = c * (1 - 0.35f * knot) * (1 - 0.15f * knotRing) * (1 - 0.35f * crack);
                    h = 0.55f - 0.16f * line + 0.10f * fibre - 0.40f * crack + 0.15f * knotRing - 0.08f * knot;
                    return c;
                }
                case M.Stone:
                case M.Rock:
                {
                    float big = Fbm(u, v, 4, 4, 5, 21), fine = Fbm(u, v, 18, 18, 3, 22);
                    float ridge = 1f - Math.Abs(2f * Fbm(u, v, 5, 5, 3, 23) - 1f);
                    float crack = Smooth(0.975f, 0.995f, ridge);
                    float tone = 0.80f + 0.36f * big;
                    V3 c = b * (tone * (0.92f + 0.14f * fine)) * (1 - 0.12f * crack);
                    float lichen = Smooth(0.66f, 0.74f, Fbm(u, v, 3, 3, 3, 24)) * Smooth(0.4f, 0.6f, Fbm(u, v, 24, 24, 2, 25));
                    if (mat == M.Stone) c = Mix(c, new V3(0.43f, 0.44f, 0.34f), 0.35f * lichen);
                    float speck = Smooth(0.80f, 0.86f, Fbm(u, v, 40, 40, 1, 26));
                    c = Mix(c, new V3(0.58f, 0.57f, 0.54f), 0.25f * speck);
                    h = 0.35f + 0.40f * big + 0.18f * fine - 0.10f * crack;
                    return c;
                }
                case M.Iron:
                case M.Scrap:
                {
                    float dent = Fbm(u, v, 7, 7, 2, 31), grain = Fbm(u, v, 40, 40, 2, 32);
                    float rust = Smooth(0.66f, 0.76f, Fbm(u, v, 3, 3, 4, 33 + mat));
                    float worn = Smooth(0.62f, 0.75f, Fbm(u, v, 5, 5, 3, 34));
                    V3 c = b * (0.84f + 0.30f * dent) * (0.95f + 0.1f * grain);
                    c = Mix(c, new V3(0.29f, 0.29f, 0.30f), 0.35f * worn);
                    c = Mix(c, new V3(0.30f, 0.19f, 0.12f) * (0.8f + 0.4f * grain), 0.35f * rust);
                    h = 0.5f + 0.35f * dent + 0.1f * grain + 0.05f * rust;
                    return c;
                }
                case M.Bronze:
                {
                    float n1 = Fbm(u, v, 6, 6, 3, 41);
                    float patina = Smooth(0.60f, 0.72f, Fbm(u, v, 3, 3, 3, 42));
                    V3 c = Mix(b * (0.85f + 0.3f * n1), new V3(0.30f, 0.45f, 0.38f), 0.5f * patina);
                    h = 0.5f + 0.3f * n1 + 0.1f * patina;
                    return c;
                }
                case M.Leather:
                {
                    float n1 = Fbm(u, v, 8, 8, 4, 43), pore = Fbm(u, v, 48, 48, 1, 44);
                    h = 0.5f + 0.3f * n1 - 0.2f * Smooth(0.6f, 0.8f, pore);
                    return b * (0.8f + 0.35f * n1);
                }
                case M.Marble:
                {
                    // schwarzer Marmor: dunkel, leicht blaeulich, wenige feine graue Adern, poliert (wenig Relief)
                    float cloud = Fbm(u, v, 3, 3, 4, 51);
                    float vr = 1f - Math.Abs(2f * Fbm(u, v, 2, 3, 4, 52) - 1f);
                    float vein = Smooth(0.965f, 0.995f, vr), vein2 = Smooth(0.975f, 0.997f, 1f - Math.Abs(2f * Fbm(u, v, 5, 4, 3, 53) - 1f));
                    V3 c = b * (0.88f + 0.24f * cloud);
                    c = Mix(c, new V3(0.42f, 0.42f, 0.46f), 0.45f * vein + 0.18f * vein2);
                    h = 0.5f + 0.1f * cloud - 0.06f * vein;
                    return c;
                }
                case M.Silver:
                {
                    float brush = Fbm(u, v, 2, 90, 2, 54), tarnish = Smooth(0.6f, 0.75f, Fbm(u, v, 3, 3, 3, 55));
                    V3 c = b * (0.9f + 0.18f * brush);
                    c = Mix(c, new V3(0.36f, 0.35f, 0.34f), 0.35f * tarnish);
                    h = 0.5f + 0.2f * brush;
                    return c;
                }
                case M.Amethyst:
                {
                    float streak = Fbm(u, v, 2, 14, 3, 56), cloud = Fbm(u, v, 4, 4, 3, 57);
                    V3 c = Mix(b * (0.75f + 0.4f * cloud), new V3(0.88f, 0.74f, 1.0f), 0.45f * Smooth(0.55f, 0.8f, streak));
                    h = 0.5f + 0.3f * streak;
                    return c;
                }
                case M.Mirror:
                {
                    // tiefviolettes Spiegelwasser: weiche Lichtbaender, vereinzelte Funken; Relief = sanfte Wellen
                    float w1 = Fbm(u, v, 2, 2, 3, 58), w2 = Fbm(u, v, 4, 4, 2, 59);
                    float band = Smooth(0.55f, 0.75f, w1) * (1f - Smooth(0.75f, 0.9f, w1));
                    float spark = Smooth(0.85f, 0.91f, Fbm(u, v, 48, 48, 1, 61)) * Smooth(0.55f, 0.72f, w2);
                    V3 c = b * (0.85f + 0.3f * w2);
                    c = Mix(c, new V3(0.42f, 0.24f, 0.70f), 0.45f * band);
                    c = Mix(c, new V3(0.85f, 0.75f, 1.0f), 0.6f * spark);
                    h = 0.5f + 0.25f * w1 + 0.1f * w2;
                    return c;
                }
                case M.Violet:
                {
                    float n1 = Fbm(u, v, 6, 6, 2, 60);
                    h = 0.5f;
                    return b * (0.9f + 0.2f * n1);
                }
                case M.Dust:
                {
                    float g = Fbm(u, v, 32, 32, 2, 45), spark = Smooth(0.78f, 0.86f, Fbm(u, v, 64, 64, 1, 46));
                    h = g;
                    return Mix(b * (0.7f + 0.5f * g), new V3(0.85f, 0.95f, 1f), 0.6f * spark);
                }
                default:
                {
                    float n1 = Fbm(u, v, 6, 6, 2, 45 + mat);
                    h = 0.5f + 0.2f * n1;
                    return b * (0.88f + 0.24f * n1);
                }
            }
        }

        // Projektionsachsen (0 = x, 1 = y, 2 = z) fuer eine Flaeche mit Normale n: u laeuft entlang a1, v entlang a2.
        public static void Axes(V3 n, int grain, int mat, out int a1, out int a2)
        {
            float ax = Math.Abs(n.X), ay = Math.Abs(n.Y), az = Math.Abs(n.Z);
            if (ay >= ax && ay >= az) { a1 = 0; a2 = 2; }
            else if (ax >= az) { a1 = 2; a2 = 1; }
            else { a1 = 0; a2 = 1; }
            if ((mat == M.Wood || mat == M.Beam) && grain == a2) { int s = a1; a1 = a2; a2 = s; }
        }

        // UV eines Punkts p (Modellraum) auf einem Dreieck mit Normale n; prim = Nummer des Grundkoerpers (Versatz,
        // damit nicht jedes Brett dieselbe Maserung zeigt).
        public static void UV(V3 p, V3 n, int grain, int mat, int prim, out float u, out float v)
        {
            int a1, a2;
            Axes(n, grain, mat, out a1, out a2);
            u = Axis(p, a1) / TileU(mat) + 7.31f * Tex.Hash(prim, 1, 91);
            v = Axis(p, a2) / TileV(mat) + 5.17f * Tex.Hash(prim, 2, 93);
        }

        public static V3 AxisDir(int a) { return a == 0 ? new V3(1, 0, 0) : (a == 1 ? new V3(0, 1, 0) : new V3(0, 0, 1)); }

        static float Axis(V3 p, int a) { return a == 0 ? p.X : (a == 1 ? p.Y : p.Z); }

        static float Frac(float x) { return x - (float)Math.Floor(x); }

        static int Wrap(int i, int p) { int r = i % p; return r < 0 ? r + p : r; }

        // Wert-Rauschen mit Periode px x py Zellen (kachelbar).
        static float Noise(float x, float y, int px, int py, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = Wrap(xi, px), x1 = Wrap(xi + 1, px), y0 = Wrap(yi, py), y1 = Wrap(yi + 1, py);
            float a = Tex.Hash(x0, y0, seed), b = Tex.Hash(x1, y0, seed), c = Tex.Hash(x0, y1, seed), d = Tex.Hash(x1, y1, seed);
            float top = a + (b - a) * fx, bot = c + (d - c) * fx;
            return top + (bot - top) * fy;
        }

        // Fraktales Rauschen ueber die Kachel: cu x cv Zellen in der ersten Oktave, jede Oktave doppelt so fein.
        static float Fbm(float u, float v, int cu, int cv, int oct, int seed)
        {
            float s = 0, a = 0.5f, t = 0;
            for (int i = 0; i < oct; i++)
            {
                s += a * Noise(u * cu, v * cv, cu, cv, seed + i * 17);
                t += a; a *= 0.5f; cu *= 2; cv *= 2;
            }
            return s / t;
        }
    }
}

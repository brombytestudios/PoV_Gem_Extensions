// Oberflaechen von Plugin 1.1.0 (eingefroren, nur Vorschau: Vergleich alt/neu). Aktuell: Surfaces.cs.
// Frueher: Oberflaechen des eingebauten Recycler-Modells: kachelbare Texturen (Pixel je Material) und Box-UVs.
// Ohne Unity/Drawing: das Plugin backt daraus Texture2D (RecyclerTextures.cs) und setzt die UVs (RecyclerMesh.cs);
// die Vorschau (Make-Previews.ps1) rendert damit die "Ingame"-Ansicht und zeigt so dieselben Texturen und UVs.
// Farben und Muster wie die prozeduralen Oberflaechen der Vorschau (PreviewKit.cs, Surface), Werte sRGB 0..1.
// UV = Meter / Kachelgroesse; Projektion nach der staerksten Normalenachse; bei Holz laeuft u entlang der Faser.
using System;

namespace PoVGemModel
{
    public static class SurfacesV1
    {
        public const int Size = 256;
        const float PlankW = 0.16f, BrickW = 0.42f, RowH = 0.22f;

        public static float TileU(int mat) { return mat == M.Stone ? 4 * BrickW : (mat == M.Wood || mat == M.Beam ? 1.28f : 1f); }
        public static float TileV(int mat) { return mat == M.Stone ? 6 * RowH : (mat == M.Wood || mat == M.Beam ? 8 * PlankW : 1f); }

        public static V3 Base(int mat)
        {
            switch (mat)
            {
                case M.Wood: return new V3(0.45f, 0.30f, 0.18f);
                case M.Beam: return new V3(0.38f, 0.25f, 0.15f);
                case M.Stone: return new V3(0.46f, 0.45f, 0.42f);
                case M.Iron: return new V3(0.17f, 0.17f, 0.19f);
                case M.Bronze: return new V3(0.60f, 0.40f, 0.18f);
                case M.Leather: return new V3(0.42f, 0.27f, 0.16f);
                case M.Ember: return new V3(1.00f, 0.36f, 0.08f);
                case M.Azure: return new V3(0.30f, 0.62f, 1.00f);
                case M.Coal: return new V3(0.08f, 0.07f, 0.07f);
                case M.Rope: return new V3(0.55f, 0.47f, 0.30f);
                case M.Dust: return new V3(0.35f, 0.62f, 0.95f);
                case M.Scrap: return new V3(0.24f, 0.23f, 0.23f);
                case M.Rock: return new V3(0.50f, 0.49f, 0.46f);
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
                default: return "mat" + mat;
            }
        }

        // Ganze Kachel, Zeile fuer Zeile von v = 0 an (Unity-Reihenfolge), je Pixel R, G, B als Byte.
        public static byte[] Bake(int mat)
        {
            byte[] rgb = new byte[Size * Size * 3];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    V3 c = Pixel(mat, (x + 0.5f) / Size, (y + 0.5f) / Size);
                    int i = (y * Size + x) * 3;
                    rgb[i] = B8(c.X); rgb[i + 1] = B8(c.Y); rgb[i + 2] = B8(c.Z);
                }
            return rgb;
        }

        static byte B8(float v) { int i = (int)Math.Round(v * 255f); return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i)); }

        // u, v in [0,1) innerhalb einer Kachel.
        public static V3 Pixel(int mat, float u, float v)
        {
            V3 b = Base(mat);
            switch (mat)
            {
                case M.Wood:
                case M.Beam:
                {
                    float across = v * TileV(mat);
                    float pc = across / PlankW;
                    int pi = (int)Math.Floor(pc);
                    float fr = pc - pi;
                    pi = Wrap(pi, 8);
                    bool wood = mat == M.Wood;
                    float tone = wood ? 0.80f + 0.32f * Tex.Hash(pi, 0, 7) : 0.96f;
                    float warp = Fbm(u, v, 1, 10, 3, 31 + (wood ? pi : 0));
                    float grain = 0.86f + 0.14f * (float)Math.Sin(u * Math.PI * 2 * 2 + warp * 9f);
                    float fibre = 0.93f + 0.07f * Fbm(u, v, 3, 48, 2, 77);
                    float knot = Fbm(u, v, 3, 3, 2, 50 + pi) > 0.72f ? 0.75f : 1f;
                    float seam = wood && (fr < 0.05f || fr > 0.97f) ? 0.45f : 1f;
                    return b * (tone * grain * fibre * knot * seam);
                }
                case M.Stone:
                {
                    float um = u * TileU(mat), vm = v * TileV(mat);
                    int row = (int)Math.Floor(vm / RowH);
                    float uu = um / BrickW + (row % 2 == 0 ? 0f : 0.5f);
                    int col = (int)Math.Floor(uu);
                    float fu = uu - col, fv = vm / RowH - row;
                    float mortar = (fu < 0.05f || fu > 0.95f || fv < 0.08f || fv > 0.94f) ? 0.55f : 1f;
                    float tone = 0.82f + 0.3f * Tex.Hash(Wrap(col, 4), Wrap(row, 6), 3);
                    float sp = 0.85f + 0.3f * Fbm(u, v, 10, 8, 3, 9);
                    return b * (tone * sp * mortar);
                }
                case M.Iron:
                case M.Scrap:
                {
                    float k = 0.78f + 0.4f * Fbm(u, v, 5, 5, 4, mat * 13);
                    float rust = Fbm(u, v, 3, 3, 3, 100 + mat);
                    V3 c = b * k;
                    if (rust > 0.62f) c = c * 0.7f + new V3(0.32f, 0.17f, 0.08f) * 0.3f;
                    return c;
                }
                case M.Rock:
                {
                    float k = 0.78f + 0.36f * Fbm(u, v, 4, 4, 4, 21);
                    float sp = Fbm(u, v, 22, 22, 2, 22) > 0.66f ? 0.82f : 1f;
                    return b * (k * sp);
                }
                case M.Bronze: return b * (0.85f + 0.3f * Fbm(u, v, 6, 6, 3, 41));
                case M.Leather: return b * (0.8f + 0.35f * Fbm(u, v, 8, 8, 4, 43));
                default: return b * (0.85f + 0.3f * Fbm(u, v, 6, 6, 2, 45 + mat));
            }
        }

        // UV eines Punkts p (Modellraum) auf einem Dreieck mit Normale n.
        public static void UV(V3 p, V3 n, int grain, int mat, out float u, out float v)
        {
            float ax = Math.Abs(n.X), ay = Math.Abs(n.Y), az = Math.Abs(n.Z);
            int a1, a2;
            if (ay >= ax && ay >= az) { a1 = 0; a2 = 2; }
            else if (ax >= az) { a1 = 2; a2 = 1; }
            else { a1 = 0; a2 = 1; }
            if ((mat == M.Wood || mat == M.Beam) && grain == a2) { int s = a1; a1 = a2; a2 = s; }
            u = Axis(p, a1) / TileU(mat);
            v = Axis(p, a2) / TileV(mat);
        }

        static float Axis(V3 p, int a) { return a == 0 ? p.X : (a == 1 ? p.Y : p.Z); }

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

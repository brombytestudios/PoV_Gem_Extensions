// Recycler-Modell: Geometrie-Baukasten (Kasten mit Fase, Zylinder, Ring, Zahnrad, Trichter, Kuppel) und Rauschen.
// Reine Mathematik ohne Unity oder System.Drawing: wird von der Vorschau (PreviewKit.cs) UND vom Plugin (als UnityEngine.Mesh)
// benutzt. Koordinaten in Metern, Boden y = 0, Vorderseite +z (rechtshaendig; das Plugin spiegelt x fuer Unity).
// C# 5.
using System;
using System.Collections.Generic;

namespace PoVGemModel
{
    public struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator -(V3 a) { return new V3(-a.X, -a.Y, -a.Z); }
        public static V3 operator *(V3 a, float s) { return new V3(a.X * s, a.Y * s, a.Z * s); }
        public static V3 operator *(float s, V3 a) { return new V3(a.X * s, a.Y * s, a.Z * s); }
        public static V3 Mul(V3 a, V3 b) { return new V3(a.X * b.X, a.Y * b.Y, a.Z * b.Z); }
        public static float Dot(V3 a, V3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public float Len { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public V3 N { get { float l = Len; return l > 1e-9f ? this * (1f / l) : new V3(0, 1, 0); } }
        public static readonly V3 Up = new V3(0, 1, 0);
    }

    // Drehung (Euler in Grad, Reihenfolge Z, X, Y wie Unity) + Verschiebung.
    public struct Xf
    {
        public V3 R0, R1, R2, T;
        public static Xf At(float x, float y, float z) { return Make(new V3(x, y, z), 0, 0, 0); }
        public static Xf Make(V3 t, float ax, float ay, float az)
        {
            double x = ax * Math.PI / 180, y = ay * Math.PI / 180, z = az * Math.PI / 180;
            float cx = (float)Math.Cos(x), sx = (float)Math.Sin(x), cy = (float)Math.Cos(y), sy = (float)Math.Sin(y), cz = (float)Math.Cos(z), sz = (float)Math.Sin(z);
            // R = Ry * Rx * Rz
            Xf r = new Xf();
            r.R0 = new V3(cy * cz + sy * sx * sz, -cy * sz + sy * sx * cz, sy * cx);
            r.R1 = new V3(cx * sz, cx * cz, -sx);
            r.R2 = new V3(-sy * cz + cy * sx * sz, sy * sz + cy * sx * cz, cy * cx);
            r.T = t;
            return r;
        }
        // Lokale Achsen x, y, z werden zu den Weltrichtungen ax, ay, az (orthonormal), Ursprung o.
        public static Xf FromAxes(V3 o, V3 ax, V3 ay, V3 az)
        {
            Xf r = new Xf();
            r.R0 = new V3(ax.X, ay.X, az.X); r.R1 = new V3(ax.Y, ay.Y, az.Y); r.R2 = new V3(ax.Z, ay.Z, az.Z);
            r.T = o;
            return r;
        }
        public V3 Dir(V3 v) { return new V3(V3.Dot(R0, v), V3.Dot(R1, v), V3.Dot(R2, v)); }
        public V3 Pt(V3 v) { return Dir(v) + T; }
        public Xf Then(Xf outer) // erst this, dann outer
        {
            Xf r = new Xf();
            V3 c0 = outer.Dir(new V3(R0.X, R1.X, R2.X)), c1 = outer.Dir(new V3(R0.Y, R1.Y, R2.Y)), c2 = outer.Dir(new V3(R0.Z, R1.Z, R2.Z));
            r.R0 = new V3(c0.X, c1.X, c2.X); r.R1 = new V3(c0.Y, c1.Y, c2.Y); r.R2 = new V3(c0.Z, c1.Z, c2.Z);
            r.T = outer.Pt(T);
            return r;
        }
    }

    public struct Tri
    {
        public V3 A, B, C, NA, NB, NC;
        public int Mat, Grain; // Grain: Faserrichtung 0=x 1=y 2=z (Holz)
        public int Part;       // 0 = fest, sonst bewegliches Teil (eigenes Objekt mit Drehpunkt)
        public int Prim;       // laufende Nummer des Grundkoerpers (Huellenpruefung, Textur-Versatz)
    }

    // Ein Grundkoerper (Box, Zylinder ...): Dreiecke Start .. Start+Count-1. Closed = soll eine geschlossene Huelle sein.
    public sealed class Prim { public string Kind; public int Start, Count; public bool Closed; }

    public static class M
    {
        public const int Wood = 0, Beam = 1, Stone = 2, Iron = 3, Bronze = 4, Leather = 5, Ember = 6, Azure = 7, Coal = 8, Ground = 9, Rope = 10, Dust = 11, Scrap = 12, Rock = 13,
            // Spiegelbrunnen (ab Mirror Well 1.1.0): schwarzer Marmor, Silber, Amethyst (Kristall), Spiegelwasser, Runenleuchten
            Marble = 14, Silver = 15, Amethyst = 16, Mirror = 17, Violet = 18,
            // PoV Gem Extensions 1.6.0 (Kopie): Geisterwaffen
            Ghost = 19, GhostCore = 20;
    }

    public sealed class Light { public V3 Pos; public V3 Col; public float Radius; }

    public sealed class Model
    {
        public string Name, Title;
        public readonly List<Tri> Tris = new List<Tri>();
        public readonly List<Light> Lights = new List<Light>();
        public int Part; // Kennung fuer die naechsten Dreiecke
        public readonly List<Prim> Prims = new List<Prim>();

        // Beginnt einen Grundkoerper; alle folgenden Dreiecke gehoeren dazu.
        public void Begin(string kind, bool closed)
        {
            Prim p = new Prim { Kind = kind, Start = Tris.Count, Closed = closed };
            Prims.Add(p);
        }

        // Einzelnes Dreieck (fuer eigene Grundkoerper; vorher Begin aufrufen).
        public void AddTri(V3 a, V3 b, V3 c, V3 na, V3 nb, V3 nc, int mat, int grain) { Add(a, b, c, na, nb, nc, mat, grain); }

        void Add(V3 a, V3 b, V3 c, V3 na, V3 nb, V3 nc, int mat, int grain)
        {
            Tri t = new Tri(); t.A = a; t.B = b; t.C = c; t.NA = na; t.NB = nb; t.NC = nc; t.Mat = mat; t.Grain = grain; t.Part = Part;
            if (Prims.Count == 0) Begin("lose", false);
            t.Prim = Prims.Count - 1;
            Prims[Prims.Count - 1].Count++;
            Tris.Add(t);
        }

        // Flaches Polygon (konvex, Punkte im Umlauf) mit fester Normale.
        void Poly(Xf xf, V3[] p, V3 n, int mat, int grain)
        {
            V3 wn = xf.Dir(n).N;
            for (int i = 1; i + 1 < p.Length; i++) Add(xf.Pt(p[0]), xf.Pt(p[i]), xf.Pt(p[i + 1]), wn, wn, wn, mat, grain);
        }

        // Normale eines Polygons, nach aussen (weg von "inside") gedreht.
        static V3 FaceN(V3[] p, V3 inside)
        {
            V3 n = V3.Cross(p[1] - p[0], p[2] - p[0]).N;
            V3 c = new V3(0, 0, 0); foreach (V3 q in p) c = c + q; c = c * (1f / p.Length);
            if (V3.Dot(n, c - inside) < 0) n = -n;
            return n;
        }

        // Kasten (Mitte, Groesse) mit Fase; Faser entlang der laengsten Kante, wenn grain < 0.
        public void Box(Xf xf, V3 size, int mat, float bevel = 0f, int grain = -1)
        {
            Begin("box", true);
            float hx = size.X / 2, hy = size.Y / 2, hz = size.Z / 2;
            if (grain < 0) grain = size.X >= size.Y && size.X >= size.Z ? 0 : (size.Y >= size.Z ? 1 : 2);
            float c = Math.Min(bevel, Math.Min(hx, Math.Min(hy, hz)) * 0.45f);
            V3 o = new V3(0, 0, 0);
            if (c <= 0f)
            {
                float[] s = { -1, 1 };
                foreach (float sx in s) Poly(xf, new[] { new V3(sx * hx, -hy, -hz), new V3(sx * hx, hy, -hz), new V3(sx * hx, hy, hz), new V3(sx * hx, -hy, hz) }, new V3(sx, 0, 0), mat, grain);
                foreach (float sy in s) Poly(xf, new[] { new V3(-hx, sy * hy, -hz), new V3(hx, sy * hy, -hz), new V3(hx, sy * hy, hz), new V3(-hx, sy * hy, hz) }, new V3(0, sy, 0), mat, grain);
                foreach (float sz in s) Poly(xf, new[] { new V3(-hx, -hy, sz * hz), new V3(hx, -hy, sz * hz), new V3(hx, hy, sz * hz), new V3(-hx, hy, sz * hz) }, new V3(0, 0, sz), mat, grain);
                return;
            }
            float ax = hx - c, ay = hy - c, az = hz - c;
            List<V3[]> faces = new List<V3[]>();
            float[] sg = { -1, 1 };
            foreach (float s in sg)
            {
                faces.Add(new[] { new V3(s * hx, -ay, -az), new V3(s * hx, ay, -az), new V3(s * hx, ay, az), new V3(s * hx, -ay, az) });
                faces.Add(new[] { new V3(-ax, s * hy, -az), new V3(ax, s * hy, -az), new V3(ax, s * hy, az), new V3(-ax, s * hy, az) });
                faces.Add(new[] { new V3(-ax, -ay, s * hz), new V3(ax, -ay, s * hz), new V3(ax, ay, s * hz), new V3(-ax, ay, s * hz) });
            }
            foreach (float s1 in sg) foreach (float s2 in sg)
            {
                faces.Add(new[] { new V3(s1 * hx, s2 * ay, -az), new V3(s1 * ax, s2 * hy, -az), new V3(s1 * ax, s2 * hy, az), new V3(s1 * hx, s2 * ay, az) }); // x-y Kante
                faces.Add(new[] { new V3(s1 * hx, -ay, s2 * az), new V3(s1 * ax, -ay, s2 * hz), new V3(s1 * ax, ay, s2 * hz), new V3(s1 * hx, ay, s2 * az) }); // x-z Kante
                faces.Add(new[] { new V3(-ax, s1 * hy, s2 * az), new V3(-ax, s1 * ay, s2 * hz), new V3(ax, s1 * ay, s2 * hz), new V3(ax, s1 * hy, s2 * az) }); // y-z Kante
            }
            foreach (float sx in sg) foreach (float sy in sg) foreach (float sz in sg)
                faces.Add(new[] { new V3(sx * hx, sy * ay, sz * az), new V3(sx * ax, sy * hy, sz * az), new V3(sx * ax, sy * ay, sz * hz) });
            foreach (V3[] f in faces) Poly(xf, f, FaceN(f, o), mat, grain);
        }

        // Zylinder entlang der lokalen Y-Achse, Mitte im Ursprung von xf.
        public void Cyl(Xf xf, float r, float h, int seg, int mat, bool caps = true, bool smooth = true, float r2 = -1f)
        {
            Begin("cyl", caps);
            if (r2 < 0) r2 = r;
            float hy = h / 2;
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                V3 d0 = new V3((float)Math.Cos(a0), 0, (float)Math.Sin(a0)), d1 = new V3((float)Math.Cos(a1), 0, (float)Math.Sin(a1));
                V3 b0 = d0 * r + new V3(0, -hy, 0), b1 = d1 * r + new V3(0, -hy, 0), t0 = d0 * r2 + new V3(0, hy, 0), t1 = d1 * r2 + new V3(0, hy, 0);
                float slope = (r - r2) / h;
                V3 n0 = (d0 + new V3(0, slope, 0)).N, n1 = (d1 + new V3(0, slope, 0)).N;
                if (!smooth) { V3 nm = ((d0 + d1) * 0.5f + new V3(0, slope, 0)).N; n0 = nm; n1 = nm; }
                V3 w0 = xf.Dir(n0).N, w1 = xf.Dir(n1).N;
                Add(xf.Pt(b0), xf.Pt(b1), xf.Pt(t1), w0, w1, w1, mat, 1);
                Add(xf.Pt(b0), xf.Pt(t1), xf.Pt(t0), w0, w1, w0, mat, 1);
                if (caps)
                {
                    V3 up = xf.Dir(V3.Up).N;
                    Add(xf.Pt(new V3(0, hy, 0)), xf.Pt(t0), xf.Pt(t1), up, up, up, mat, 1);
                    Add(xf.Pt(new V3(0, -hy, 0)), xf.Pt(b1), xf.Pt(b0), -up, -up, -up, mat, 1);
                }
            }
        }

        // Rohr/Reif: Ring mit Wandstaerke entlang Y.
        public void Ring(Xf xf, float rOut, float rIn, float h, int seg, int mat)
        {
            Begin("ring", true);
            float hy = h / 2;
            V3 up = xf.Dir(V3.Up).N;
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                V3 d0 = new V3((float)Math.Cos(a0), 0, (float)Math.Sin(a0)), d1 = new V3((float)Math.Cos(a1), 0, (float)Math.Sin(a1));
                V3 o0b = d0 * rOut + new V3(0, -hy, 0), o1b = d1 * rOut + new V3(0, -hy, 0), o0t = d0 * rOut + new V3(0, hy, 0), o1t = d1 * rOut + new V3(0, hy, 0);
                V3 i0b = d0 * rIn + new V3(0, -hy, 0), i1b = d1 * rIn + new V3(0, -hy, 0), i0t = d0 * rIn + new V3(0, hy, 0), i1t = d1 * rIn + new V3(0, hy, 0);
                V3 n0 = xf.Dir(d0).N, n1 = xf.Dir(d1).N;
                Add(xf.Pt(o0b), xf.Pt(o1b), xf.Pt(o1t), n0, n1, n1, mat, 1); Add(xf.Pt(o0b), xf.Pt(o1t), xf.Pt(o0t), n0, n1, n0, mat, 1);
                Add(xf.Pt(i0b), xf.Pt(i1t), xf.Pt(i1b), -n0, -n1, -n1, mat, 1); Add(xf.Pt(i0b), xf.Pt(i0t), xf.Pt(i1t), -n0, -n0, -n1, mat, 1);
                Add(xf.Pt(o0t), xf.Pt(o1t), xf.Pt(i1t), up, up, up, mat, 1); Add(xf.Pt(o0t), xf.Pt(i1t), xf.Pt(i0t), up, up, up, mat, 1);
                Add(xf.Pt(o0b), xf.Pt(i1b), xf.Pt(o1b), -up, -up, -up, mat, 1); Add(xf.Pt(o0b), xf.Pt(i0b), xf.Pt(i1b), -up, -up, -up, mat, 1);
            }
        }

        // Zahnrad entlang Y (Dicke), Zaehne aussen; Nabe extra mit Cyl.
        public void Gear(Xf xf, float rRoot, float rTip, int teeth, float thick, int mat)
        {
            Begin("gear", true);
            List<V3> outline = new List<V3>();
            for (int i = 0; i < teeth; i++)
            {
                double a = 2 * Math.PI * i / teeth, w = 2 * Math.PI / teeth;
                double[] f = { 0.0, 0.18, 0.32, 0.68, 0.82 };
                float[] rr = { rRoot, rTip, rTip, rRoot, rRoot };
                for (int k = 0; k < f.Length; k++)
                {
                    double aa = a + f[k] * w;
                    outline.Add(new V3((float)Math.Cos(aa) * rr[k], 0, (float)Math.Sin(aa) * rr[k]));
                }
            }
            float hy = thick / 2;
            V3 up = xf.Dir(V3.Up).N;
            int n = outline.Count;
            for (int i = 0; i < n; i++)
            {
                V3 p0 = outline[i], p1 = outline[(i + 1) % n];
                V3 e = p1 - p0;
                V3 nn = new V3(e.Z, 0, -e.X).N; // Umlauf gegen den Uhrzeigersinn in x-z -> aussen
                if (V3.Dot(nn, (p0 + p1) * 0.5f) < 0) nn = -nn;
                V3 wn = xf.Dir(nn).N;
                V3 a = p0 + new V3(0, -hy, 0), b = p1 + new V3(0, -hy, 0), c = p1 + new V3(0, hy, 0), d = p0 + new V3(0, hy, 0);
                Add(xf.Pt(a), xf.Pt(b), xf.Pt(c), wn, wn, wn, mat, 1); Add(xf.Pt(a), xf.Pt(c), xf.Pt(d), wn, wn, wn, mat, 1);
                Add(xf.Pt(new V3(0, hy, 0)), xf.Pt(p0 + new V3(0, hy, 0)), xf.Pt(p1 + new V3(0, hy, 0)), up, up, up, mat, 1);
                Add(xf.Pt(new V3(0, -hy, 0)), xf.Pt(p1 + new V3(0, -hy, 0)), xf.Pt(p0 + new V3(0, -hy, 0)), -up, -up, -up, mat, 1);
            }
        }

        // Offener Trichter (unten bx*bz, oben tx*tz, Hoehe h) mit Wandstaerke; Mitte unten im Ursprung.
        public void Hopper(Xf xf, float bx, float bz, float tx, float tz, float h, float wall, int mat)
        {
            Begin("hopper", true);
            V3[] ob = { new V3(-bx / 2, 0, -bz / 2), new V3(bx / 2, 0, -bz / 2), new V3(bx / 2, 0, bz / 2), new V3(-bx / 2, 0, bz / 2) };
            V3[] ot = { new V3(-tx / 2, h, -tz / 2), new V3(tx / 2, h, -tz / 2), new V3(tx / 2, h, tz / 2), new V3(-tx / 2, h, tz / 2) };
            float ix = tx / 2 - wall, iz = tz / 2 - wall, jx = bx / 2 - wall, jz = bz / 2 - wall;
            V3[] it = { new V3(-ix, h, -iz), new V3(ix, h, -iz), new V3(ix, h, iz), new V3(-ix, h, iz) };
            V3[] ib = { new V3(-jx, wall, -jz), new V3(jx, wall, -jz), new V3(jx, wall, jz), new V3(-jx, wall, jz) };
            V3 mid = new V3(0, h / 2, 0);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                V3[] outer = { ob[i], ob[j], ot[j], ot[i] };
                Poly(xf, outer, FaceN(outer, mid), mat, i % 2 == 0 ? 0 : 2);
                V3[] inner = { ib[i], ib[j], it[j], it[i] };
                Poly(xf, inner, -FaceN(inner, mid), mat, i % 2 == 0 ? 0 : 2);
                V3[] rim = { ot[i], ot[j], it[j], it[i] };
                Poly(xf, rim, V3.Up, mat, i % 2 == 0 ? 0 : 2);
            }
            Poly(xf, new[] { ob[0], ob[1], ob[2], ob[3] }, new V3(0, -1, 0), mat, 0);
            Poly(xf, new[] { ib[0], ib[1], ib[2], ib[3] }, V3.Up, mat, 0);
        }

        // Kuppel/Haufen: Halbkugel mit Radius r, Hoehe h, auf y=0.
        // cap = Boden schliessen (geschlossene Huelle); ohne: offen nach unten, liegt auf einer Flaeche.
        public void Dome(Xf xf, float r, float h, int seg, int mat, float wobble = 0f, int seed = 1, bool cap = false)
        {
            Begin("dome", cap);
            int rings = Math.Max(3, seg / 3);
            Func<int, int, V3> P = (ri, si) =>
            {
                double th = Math.PI / 2 * ri / rings, ph = 2 * Math.PI * si / seg;
                float rr = (float)Math.Cos(th) * r, yy = (float)Math.Sin(th) * h;
                float wb = 1f + wobble * (Tex.Hash(si % seg, ri, seed) - 0.5f) * (ri < rings ? 1f : 0f);
                return new V3((float)Math.Cos(ph) * rr * wb, yy, (float)Math.Sin(ph) * rr * wb);
            };
            Func<V3, V3> Nm = p => new V3(p.X / (r * r), p.Y / (h * h), p.Z / (r * r)).N;
            for (int ri = 0; ri < rings; ri++)
                for (int si = 0; si < seg; si++)
                {
                    V3 a = P(ri, si), b = P(ri, si + 1), c = P(ri + 1, si + 1), d = P(ri + 1, si);
                    Add(xf.Pt(a), xf.Pt(b), xf.Pt(c), xf.Dir(Nm(a)).N, xf.Dir(Nm(b)).N, xf.Dir(Nm(c)).N, mat, 1);
                    if (ri + 1 < rings) Add(xf.Pt(a), xf.Pt(c), xf.Pt(d), xf.Dir(Nm(a)).N, xf.Dir(Nm(c)).N, xf.Dir(Nm(d)).N, mat, 1);
                }
            if (cap)
            {
                V3 dn = xf.Dir(new V3(0, -1, 0)).N;
                for (int si = 0; si < seg; si++) Add(xf.Pt(new V3(0, 0, 0)), xf.Pt(P(0, si + 1)), xf.Pt(P(0, si)), dn, dn, dn, mat, 1);
            }
        }

        public void Glow(V3 pos, V3 col, float radius) { Lights.Add(new Light { Pos = pos, Col = col, Radius = radius }); }

        // Drehkoerper um die lokale y-Achse: profile = r0, y0, r1, y1, ... (r = Eckradius), sides Ecken ab Winkel start (Grad).
        // Normale je Flaeche = Laufrichtung im (r, y)-Profil um -90 Grad gedreht (Koerper links der Laufrichtung).
        // closedProfile: erster = letzter Punkt -> geschlossener Ring (Huelle zu); sonst offene Flaeche.
        public void Lathe(Xf xf, float[] profile, int sides, float start, int mat, bool closedProfile)
        {
            Begin("lathe", closedProfile);
            int n = profile.Length / 2;
            for (int i = 0; i + 1 < n; i++)
            {
                float r0 = profile[2 * i], y0 = profile[2 * i + 1], r1 = profile[2 * i + 2], y1 = profile[2 * i + 3];
                float dr = r1 - r0, dy = y1 - y0, len = (float)Math.Sqrt(dr * dr + dy * dy);
                if (len < 1e-5f) continue;
                float nr = dy / len, ny = -dr / len;
                for (int j = 0; j < sides; j++)
                {
                    double a0 = (start + j * 360.0 / sides) * Math.PI / 180, a1 = (start + (j + 1) * 360.0 / sides) * Math.PI / 180, am = (a0 + a1) / 2;
                    V3 nn = xf.Dir(new V3(nr * (float)Math.Cos(am), ny, nr * (float)Math.Sin(am))).N;
                    V3 p00 = xf.Pt(RingPt(r0, y0, a0)), p01 = xf.Pt(RingPt(r0, y0, a1)), p10 = xf.Pt(RingPt(r1, y1, a0)), p11 = xf.Pt(RingPt(r1, y1, a1));
                    if (r0 > 1e-5f) Add(p00, p01, p11, nn, nn, nn, mat, 1);
                    if (r1 > 1e-5f) Add(p00, p11, p10, nn, nn, nn, mat, 1);
                }
            }
        }

        static V3 RingPt(float r, float y, double a) { return new V3(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a)); }

        // Facettierter Kristall entlang der lokalen y-Achse: Spitze oben (hTop), unten (-hBottom), dazwischen zwei Ringe
        // (Radius r bei +hBand und -hBand), der obere um eine halbe Teilung verdreht -> Dreiecksfacetten.
        public void Gem(Xf xf, float r, float hBand, float hTop, float hBottom, int sides, int mat)
        {
            Begin("gem", true);
            V3 top = new V3(0, hTop, 0), bot = new V3(0, -hBottom, 0);
            V3[] up = new V3[sides], lo = new V3[sides];
            for (int i = 0; i < sides; i++)
            {
                double a = 2 * Math.PI * i / sides, b = a + Math.PI / sides;
                lo[i] = new V3(r * (float)Math.Cos(a), -hBand, r * (float)Math.Sin(a));
                up[i] = new V3(r * (float)Math.Cos(b), hBand, r * (float)Math.Sin(b));
            }
            V3 c = new V3(0, (hTop - hBottom) * 0.25f, 0);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Facet(xf, top, up[j], up[i], c, mat);
                Facet(xf, bot, lo[i], lo[j], c, mat);
                Facet(xf, lo[i], up[i], lo[j], c, mat);
                Facet(xf, lo[j], up[i], up[j], c, mat);
            }
        }

        void Facet(Xf xf, V3 a, V3 b, V3 cc, V3 inside, int mat)
        {
            V3 n = V3.Cross(b - a, cc - a).N;
            if (V3.Dot(n, (a + b + cc) * (1f / 3) - inside) < 0) n = -n;
            V3 wn = xf.Dir(n).N;
            Add(xf.Pt(a), xf.Pt(b), xf.Pt(cc), wn, wn, wn, mat, 1);
        }
        // Verformt die Dreiecke ab Index "from" mit einem glatten Zufallsfeld (Steine, Bretter): gleiche Punkte bleiben gleich,
        // die Huelle bleibt also geschlossen. Danach flache Normalen, nach aussen wie vorher.
        public void Displace(int from, float amount, float freq, int seed)
        {
            for (int i = from; i < Tris.Count; i++)
            {
                Tri t = Tris[i];
                V3 n0 = t.NA + t.NB + t.NC;
                t.A = Shift(t.A, amount, freq, seed); t.B = Shift(t.B, amount, freq, seed); t.C = Shift(t.C, amount, freq, seed);
                V3 n = V3.Cross(t.B - t.A, t.C - t.A).N;
                if (V3.Dot(n, n0) < 0) n = -n;
                t.NA = n; t.NB = n; t.NC = n;
                Tris[i] = t;
            }
        }

        static V3 Shift(V3 p, float amount, float freq, int seed)
        {
            float o = seed * 17.31f;
            V3 q = p * freq;
            return p + new V3(Tex.Noise(q.X + o, q.Y, q.Z) - 0.5f, Tex.Noise(q.X, q.Y + o + 31.7f, q.Z) - 0.5f, Tex.Noise(q.X, q.Y, q.Z + o + 63.1f) - 0.5f) * (2f * amount);
        }
        // Boden als Raster (grosse Dreiecke hinter der Kamera wuerden sonst ganz wegfallen).
        public void Ground(float half)
        {
            Begin("ground", false);
            V3 up = V3.Up;
            const float cell = 0.5f;
            for (float x = -half; x < half - 1e-3f; x += cell)
                for (float z = -half; z < half - 1e-3f; z += cell)
                {
                    V3 a = new V3(x, 0, z), b = new V3(x + cell, 0, z), c = new V3(x + cell, 0, z + cell), d = new V3(x, 0, z + cell);
                    Add(a, c, b, up, up, up, M.Ground, 0); Add(a, d, c, up, up, up, M.Ground, 0);
                }
        }
    }

    // Prozedurale Oberflaechen (Wert-Rauschen, Bretter, Mauerwerk).
    public static class Tex
    {
        public static float Hash(int x, int y, int z)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 1274126177;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static float Smooth(float t) { return t * t * (3 - 2 * t); }

        public static float Noise(float x, float y, float z)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y), zi = (int)Math.Floor(z);
            float xf = Smooth(x - xi), yf = Smooth(y - yi), zf = Smooth(z - zi);
            float c000 = Hash(xi, yi, zi), c100 = Hash(xi + 1, yi, zi), c010 = Hash(xi, yi + 1, zi), c110 = Hash(xi + 1, yi + 1, zi);
            float c001 = Hash(xi, yi, zi + 1), c101 = Hash(xi + 1, yi, zi + 1), c011 = Hash(xi, yi + 1, zi + 1), c111 = Hash(xi + 1, yi + 1, zi + 1);
            float x00 = c000 + (c100 - c000) * xf, x10 = c010 + (c110 - c010) * xf, x01 = c001 + (c101 - c001) * xf, x11 = c011 + (c111 - c011) * xf;
            float y0 = x00 + (x10 - x00) * yf, y1 = x01 + (x11 - x01) * yf;
            return y0 + (y1 - y0) * zf;
        }

        public static float Fbm(V3 p, float f, int oct)
        {
            float s = 0, a = 0.5f, t = 0;
            for (int i = 0; i < oct; i++) { s += a * Noise(p.X * f, p.Y * f, p.Z * f); t += a; f *= 2.03f; a *= 0.5f; }
            return s / t;
        }
    }
}

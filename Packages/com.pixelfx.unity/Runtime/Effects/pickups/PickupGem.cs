using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/_lib.js. Sprite Fusion pickup and ice, MIT, copyright (c) 2026 Hugo Duprez.
    // See NOTICE.txt.
    internal sealed class PickupGem
    {
        internal readonly struct Plane
        {
            internal readonly double X, Y, Z, Distance;
            internal readonly int Kind;

            internal Plane(double x, double y, double z, double distance, int kind)
            {
                X = x;
                Y = y;
                Z = z;
                Distance = distance;
                Kind = kind;
            }
        }

        private struct Face
        {
            internal double X, Y, Z, Dot, Brightness, Specular;
            internal bool Pavilion;
        }

        private readonly Plane[] planes;
        private readonly Face[] faces;
        private readonly int[] ids;
        private readonly int radius, top, bottom, stride;
        internal readonly PickupLayer Layer;

        internal PickupGem(Plane[] planes, double radius, double top, double bottom)
        {
            this.planes = planes;
            faces = new Face[planes.Length];
            this.radius = (int)Ceiling(radius) + 2;
            this.top = (int)Ceiling(top + 2);
            this.bottom = (int)Ceiling(bottom + 2);
            stride = this.radius * 2 + 1;
            ids = new int[stride * (this.top + this.bottom + 1)];
            Layer = new PickupLayer(32, Max(32, this.top + this.bottom + 1));
        }

        // Rotate each plane once, including its light and view terms. Pavilion facets
        // reflect light from inside the stone and use an inverted vertical normal.
        private void Prepare(double spin, double ct, double st, double gain)
        {
            const double lx = -0.55, ly = 0.72, lz = 0.42;
            double cs = Cos(spin), sn = Sin(spin);
            double h = Length(lx, ly + st, lz + ct), hx = lx / h, hy = (ly + st) / h, hz = (lz + ct) / h;
            for (int i = 0; i < planes.Length; i++)
            {
                ref readonly var plane = ref planes[i];
                ref var f = ref faces[i];
                int kind = plane.Kind;
                f.X = plane.X * cs - plane.Z * sn;
                f.Y = plane.Y;
                f.Z = plane.X * sn + plane.Z * cs;
                f.Dot = f.Y * -st + f.Z * -ct;
                f.Pavilion = kind == 4 || kind == 5 || kind == 8;
                double y = f.Pavilion ? -f.Y * 0.6 : f.Y, length = Length(f.X, y, f.Z);
                double lambert = Max(0, (f.X * lx + y * ly + f.Z * lz) / length);
                f.Specular = Pow(Max(0, (f.X * hx + y * hy + f.Z * hz) / length), 18);
                double b;
                switch (kind)
                {
                    case 3: b = 0.12 + 0.4 * lambert; break;
                    case 6: b = 0.16 + 0.66 * Pow(Max(0, (f.X * lx + f.Z * lz) / Sqrt(lx * lx + lz * lz)), 1.3); break;
                    case 7: b = 0.22 + 0.62 * Pow(lambert, 1.2); break;
                    case 9: b = 0.62 + 0.25 * lambert; break;
                    case 10: b = 0.3 + 0.5 * lambert; break;
                    default: b = f.Pavilion ? 0.02 + 0.72 * Pow(lambert, 2.4) : 0.04 + 0.66 * Pow(lambert, 1.8); break;
                }
                f.Brightness = (kind == 9 || kind == 10 ? b : b * gain) - (kind == 0 ? 0.04 : 0);
            }
        }

        internal static double Length(double x, double y, double z) => Sqrt(x * x + y * y + z * z);

        // Intersect a parallel viewing ray with all half-spaces of the convex cut.
        private int Intersect(double x, double y, double z)
        {
            double enter = -1e9, exit = 1e9;
            int hit = -1;
            for (int i = 0; i < faces.Length; i++)
            {
                ref var f = ref faces[i];
                double gap = planes[i].Distance - (f.X * x + f.Y * y + f.Z * z);
                if (Abs(f.Dot) < 1e-6)
                {
                    if (gap < 0) return -1;
                    continue;
                }
                double t = gap / f.Dot;
                if (f.Dot < 0)
                {
                    if (t > enter)
                    {
                        enter = t;
                        hit = i;
                    }
                }
                else if (t < exit) exit = t;
                if (enter > exit) return -1;
            }
            return hit;
        }

        internal void Draw(PixelPainter p, uint[] c, double y, double spin, double tilt, double gain = 1)
        {
            double ct = Cos(tilt), st = Sin(tilt);
            Prepare(spin, ct, st, gain);
            int cy = (int)Floor(y + 0.5);
            Layer.Begin(-radius, cy - top);
            for (int j = -top, k = 0; j <= bottom; j++)
            for (int i = -radius; i <= radius; i++, k++)
            {
                double sy = -(j + 0.5);
                int id = ids[k] = Intersect(i + 0.5, sy * ct, -sy * st);
                if (id < 0) continue;
                ref var f = ref faces[id];
                double brightness = f.Brightness;
                if (planes[id].Kind == 10) brightness = (brightness + (PixelFxRandom.At(i, j, 43) - 0.5) * 0.08) * gain;
                double s = brightness + f.Specular * 0.6;
                Layer[i, cy + j] = f.Specular > 0.8 ? (f.Pavilion ? c[6] : White) :
                    c[Max(1, Min(6, (int)Floor(1 + s * 5.6 + 0.5)))];
            }
            // Compare only the right and bottom neighbours so a ridge stays one pixel wide.
            for (int j = -top, k = 0; j <= bottom; j++)
            for (int i = -radius; i <= radius; i++, k++)
            {
                int id = ids[k];
                if (id < 0) continue;
                bool ridge = (i < radius && ids[k + 1] >= 0 && ids[k + 1] != id) ||
                    (j < bottom && ids[k + stride] >= 0 && ids[k + stride] != id);
                if (!ridge) continue;
                int index = Array.IndexOf(c, Layer[i, cy + j]);
                if (index > 0) Layer[i, cy + j] = c[faces[id].Pavilion ? Max(1, index - 1) : Min(7, index + 1)];
            }
            Layer.Outline(c[0]);
            Layer.Draw(p);
        }
    }
}

using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/force-field.js. See NOTICE.txt.
    internal sealed partial class ForceFieldEffect
    {
        private const double Tilt = 0.13, Grid = 6.3, Stretch = 1.12;
        private static readonly double CosTilt = Sqrt(1 - Tilt * Tilt), Root3 = Sqrt(3);

        private struct ShellPixel
        {
            internal int X, Y, Q, R;
            internal double Latitude, Phase, RimSquared, Opacity, Lighting, HeavyDistance, LightDistance;
            internal bool Seam, Bevel, Silhouette, Corner;
        }

        // The shape and the two impact directions are independent of seed, time and palette.
        // Share the most recent radius between passes and instances without retaining every slider value.
        private sealed class Shell
        {
            internal readonly int Radius;
            internal readonly ShellPixel[] Front, Back;

            internal Shell(int radius)
            {
                Radius = radius;
                Front = Build(1);
                Back = Build(-1);
            }

            private ShellPixel[] Build(int side)
            {
                int n = Radius + 1, stride = 2 * n + 1, last = (int)Ceiling(Radius * Tilt) + 1;
                var ids = new int[stride * (n + last + 1)];
                var pixels = new List<ShellPixel>(Radius * Radius * 2);
                int Index(int x, int y) => (y + n) * stride + x + n;
                for (int y = -n; y <= last; y++)
                for (int x = -n; x <= n; x++)
                {
                    double u = (x + 0.5) / Radius, v = -(y + 0.5) / Radius;
                    double d = u * u + v * v;
                    if (d > 1) continue;
                    double depth = Sqrt(1 - d);
                    double up = v * CosTilt + side * depth * Tilt, z = -v * Tilt + side * depth * CosTilt;
                    if (up < 0) continue;
                    // Keep the front longitude in the principal range. Half-angle reduction
                    // between 30 and 45 degrees preserves the upstream plate opacity at rounding ties.
                    double lon = z > 0 ? Atan(u / z) : Atan2(u, z);
                    double lat = up > 0.5 && up < Sqrt(0.5)
                        ? 2 * Atan(up / (1 + Sqrt(1 - up * up)))
                        : Asin(Min(1, up));
                    var pixel = Cell(lon * Grid, lat * Grid * Stretch);
                    pixel.X = x;
                    pixel.Y = y;
                    pixel.Latitude = lat;
                    pixel.Phase = lon * 2.3 + lat * 3;
                    pixel.Lighting = -u * 0.55 + up * 0.85;
                    pixel.Silhouette = (1 - Sqrt(d)) * Radius < 1.15;
                    double rim = 1 - depth;
                    pixel.RimSquared = rim * rim;
                    pixel.Opacity += 0.05 + 0.34 * pixel.RimSquared * rim;
                    pixel.HeavyDistance = Heavy.Distance(u, up, z);
                    pixel.LightDistance = Light.Distance(u, up, z);
                    // Reserve zero for pixels outside the hemisphere.
                    ids[Index(x, y)] = (pixel.Q + 32) * 1000 + pixel.R;
                    pixels.Add(pixel);
                }

                bool Different(int i, int id) => ids[i] != 0 && ids[i] != id;
                var result = pixels.ToArray();
                for (int i = 0; i < result.Length; i++)
                {
                    ref var p = ref result[i];
                    int at = Index(p.X, p.Y), id = ids[at];
                    p.Seam = Different(at + 1, id) || Different(at + stride, id);
                    p.Bevel = !p.Seam && (Different(at - 1, id) || Different(at - stride, id));
                    if (p.Bevel) p.Opacity += 0.12 + 0.2 * p.RimSquared;
                }
                return result;
            }

            private static int Nearest(double x) => (int)Floor(x + 0.5);

            private static ShellPixel Cell(double x, double y)
            {
                // Round axial coordinates in cube space to keep the six edges symmetric.
                double fq = Root3 / 3 * x - y / 3, fr = 2.0 / 3 * y, fs = -fq - fr;
                int q = Nearest(fq), r = Nearest(fr), s = Nearest(fs);
                double dq = Abs(q - fq), dr = Abs(r - fr), ds = Abs(s - fs);
                if (dq > dr && dq > ds) q = -r - s;
                else if (dr > ds) r = -q - s;
                double dx = x - Root3 * (q + r / 2.0), dy = y - 1.5 * r, ax = Abs(dx);
                double edge = Max(ax, (ax + Abs(dy) * Root3) / 2) / (Root3 / 2);
                int corner = Nearest((Atan2(dy, dx) - PI / 6) / (PI / 3));
                double a = PI / 6 + corner * PI / 3;
                dx -= Cos(a);
                dy -= Sin(a);
                return new ShellPixel
                {
                    Q = q, R = r, Corner = dx * dx + dy * dy < 0.32 * 0.32, Opacity = 0.1 * Pow(edge, 4)
                };
            }
        }

        private static Shell cachedShell;
        private readonly Shell shell;

        private static double Gaussian(double x) => Exp(-x * x);

        private static double Ripple(double age, double distance, bool heavy, out double hot)
        {
            hot = 0;
            if (age >= 1) return 0;
            double front = 0.06 + 3.1 * age, k = (1 - age) * (heavy ? 1 : 0.7);
            double spot = heavy ? 0.3 : 0.17;
            if (age < 0.55 && distance < spot)
                hot = age < 0.07 && distance < spot * 0.75 ? 2 :
                    Pow(1 - age / 0.55, 1.5) * (1.1 - 0.6 * distance / spot);
            return Max(Gaussian((distance - front) / 0.15) * k,
                distance < front ? 0.22 * k * k * (1 - distance / front) : 0);
        }

        private void DrawShell(double t, bool near)
        {
            double phase = t / Period, scan = Clamp((phase - 0.72) / 0.26);
            double scanLat = -0.2 + scan * 2, scanPower = Sin(PI * scan);
            double heavyAge = Since(t, Heavy.Time), lightAge = Since(t, Light.Time);
            var pixels = near ? shell.Front : shell.Back;
            for (int i = 0; i < pixels.Length; i++)
            {
                ref readonly var p = ref pixels[i];
                double ripple = Max(Ripple(heavyAge, p.HeavyDistance, true, out double h1),
                    Ripple(lightAge, p.LightDistance, false, out double h2));
                double hot = Max(h1, h2);
                double sc = scanPower > 0 ? scanPower * Gaussian((p.Latitude - scanLat) / 0.09) : 0;
                double ff = p.RimSquared;
                if (!near)
                {
                    if (p.Seam) painter.BlendPixel(p.X, p.Y, ripple > 0.3 ? colors[5] : colors[3],
                        Clamp(0.18 + 0.25 * ff + 0.6 * ripple + 0.3 * sc));
                    else painter.BlendPixel(p.X, p.Y, colors[2], 0.04 + 0.06 * ff + 0.15 * ripple);
                    continue;
                }
                if (p.Silhouette)
                {
                    painter.Dot(p.X, p.Y, ripple > 0.4 || p.Lighting > 0.8 ? White : p.Lighting > 0.3 ? colors[6] : colors[5]);
                    painter.Light(p.X, p.Y, colors[4], 0.3);
                    continue;
                }
                if (hot >= 2)
                {
                    painter.Dot(p.X, p.Y, p.Seam ? colors[6] : White);
                    continue;
                }

                double glint = 0;
                if (full && Glints(p.Q, p.R))
                    glint = Max(0, 1 - Since(t, GlintTime(p.Q, p.R)) / 0.45);
                if (p.Seam)
                {
                    double intensity = 0.12 + 0.5 * ff + 0.08 * Sin(p.Phase - phase * Tau)
                        + (p.Corner ? 0.18 : 0) + 0.9 * glint + 0.7 * sc + 1.3 * ripple + hot;
                    uint ink = glint > 0.6 || ripple > 0.55 || hot > 0.5 ? White :
                        intensity > 0.8 ? colors[6] : intensity > 0.55 ? colors[5] : colors[4];
                    if (intensity > 0.36) painter.Dot(p.X, p.Y, ink);
                    else painter.BlendPixel(p.X, p.Y, ink, 0.3 + intensity);
                    painter.Light(p.X, p.Y, colors[4], 0.04 + 0.08 * intensity);
                }
                else
                {
                    double alpha = p.Opacity + 0.35 * glint + 0.1 * sc + 0.3 * ripple + 0.6 * hot;
                    uint ink = hot > 0.6 ? White : hot > 0.3 || glint > 0.5 ? colors[6] :
                        ripple > 0.4 || p.Bevel ? colors[5] : ff > 0.5 ? colors[4] : colors[3];
                    painter.BlendPixel(p.X, p.Y, ink, Clamp(alpha));
                    if (ripple > 0.1 || hot > 0 || glint > 0)
                        painter.Light(p.X, p.Y, colors[4], 0.06 * (ripple + hot + glint));
                }
            }
        }
    }
}

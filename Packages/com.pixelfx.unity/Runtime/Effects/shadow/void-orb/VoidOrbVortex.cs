using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/void-orb.js and core/math.js. See NOTICE.txt.
    internal sealed partial class VoidOrbEffect
    {
        private const int Gap = Radius + 9;
        private static readonly VortexCell[] Cells = BuildVortex();
        private static readonly (int X, int Y, int Distance, int Turns, double Phase, double Size, double ScaleY)[] Sources =
        {
            (0, 0, 6, 1, 0, 2.6, 0.75), (1, -1, 8, -1, 2.2, 2, 0.6),
            (18, -6, 24, 1, 0.4, 2.4, 0.7), (-26, 10, 30, 1, 2.6, 2, 0.55),
            (8, 22, 20, 2, 4.1, 1.6, 0.8), (-12, -26, 34, 1, 5.3, 1.8, 0.6),
            (34, 18, 16, 2, 1.2, 1.4, 0.9)
        };

        private struct VortexCell
        {
            internal int X, Y;
            internal double Phase, Filament, Dash, Noise, Envelope, Heat;
        }

        private static double Smooth(double a, double b, double x)
        {
            double u = Max(0, Min(1, (x - a) / (b - a)));
            return u * u * (3 - 2 * u);
        }

        private static double Turbulence(double x, double y)
        {
            double sum = 0, weight = 0.5;
            for (int octave = 0; octave < 3; octave++)
            {
                sum += SciFiNoise.TileNoise(x, y, 0, 0, 17 + octave * 101) * weight;
                x *= 2.03;
                y *= 2.03;
                weight *= 0.5;
            }
            return sum / 0.875;
        }

        // Share the stationary field across instances. Match the JS Float32Array samples
        // before evaluating the animation with double precision.
        private static VortexCell[] BuildVortex()
        {
            var cells = new List<VortexCell>(6000);
            for (int row = -Reach; row < Reach; row++)
            for (int col = -Reach; col < Reach; col++)
            {
                double x = col + 0.5, y = row + 0.5, distance = Sqrt(x * x + y * y);
                double r = (float)distance;
                if (r < Gap || r > Reach) continue;
                double envelope = Smooth(Reach, Reach * 0.42, r) * Smooth(Gap, Gap + 4, r);
                if (envelope * 1.4 < 0.16) continue;
                double a = Atan2(y, x), l = Log(distance);
                double angle = (float)a, logRadius = (float)l;
                cells.Add(new VortexCell
                {
                    X = col, Y = CenterY + row,
                    Phase = 3 * angle + 7 * logRadius,
                    Filament = 12 * angle + 28 * logRadius,
                    Dash = 9 * logRadius * 2.2 + 2.2 * angle,
                    Noise = (float)Turbulence(Cos(a) * 2.5 + l * 2.4, Sin(a) * 2.5 + l * 2.4),
                    Envelope = envelope, Heat = 1 - Smooth(Gap, Gap + 16, r)
                });
            }
            return cells.ToArray();
        }

        private void DrawVortex(double t, double pulse)
        {
            const double wind = Tau * 2 / Cycle, flow = Tau * 12 / Cycle;
            foreach (var cell in Cells)
            {
                double phase = cell.Phase + wind * t + cell.Noise * 2.6;
                double density = (0.5 + 0.5 * Cos(phase)) * cell.Envelope * (1 + 0.4 * pulse);
                if (density < 0.16) continue;
                double filament = Cos(cell.Filament + flow * t + cell.Noise * 1.6);
                double dash = Cos(cell.Dash + flow * 0.75 * t);
                if (filament > 0.86 && density > 0.3 && dash > -0.55)
                {
                    uint ink = colors[cell.Heat > 0.6 ? 7 : (cell.Heat > 0.25 || filament > 0.97) && dash > 0 ? 6 : 5];
                    painter.Dot(cell.X, cell.Y, ink);
                    painter.Light(cell.X, cell.Y, ink, 0.1 + 0.2 * cell.Heat);
                }
                else if (density > 0.36 && density < 0.46 && Sin(phase) > 0)
                    painter.Dot(cell.X, cell.Y, colors[cell.Heat > 0.4 ? 6 : 4]);
                else
                    painter.BlendPixel(cell.X, cell.Y, colors[density > 0.6 ? 3 : 2], Min(0.75, (density - 0.16) * 1.4));
            }
        }

        private void DrawLensing(double t, double pulse)
        {
            for (double angle = 0; angle < Tau; angle += 0.7 / LensRadius)
            {
                double light = 0.5 + 0.5 * Cos(5 * angle - Tau * 2 * t / Cycle) + 0.5 * pulse;
                painter.Dot(Cos(angle) * LensRadius, CenterY + Sin(angle) * LensRadius,
                    colors[light > 0.85 ? 5 : light > 0.45 ? 4 : 3]);
            }
            foreach (var source in Sources)
            {
                double phase = Tau * source.Turns * t / Cycle + source.Phase;
                double x = source.X + source.Distance * Cos(phase);
                double y = source.Y + source.Distance * Sin(phase) * source.ScaleY;
                double distance = Max(0.3, Sqrt(x * x + y * y)), angle = Atan2(y, x);
                double root = Sqrt(distance * distance + 4 * LensRadius * LensRadius);
                double half = Min(PI, source.Size * 1.6 / (2 * distance));
                DrawArc((distance + root) / 2, angle, half, distance, 1);
                DrawArc((root - distance) / 2, angle + PI, half, distance, 0.55);
            }
        }

        private void DrawArc(double radius, double center, double half, double distance, double weight)
        {
            if (radius < Radius + 1.5) return;
            double magnification = radius / distance * weight;
            for (double a = center - half; a <= center + half + 1e-6; a += 0.6 / radius)
            {
                double u = Abs(a - center) / half, dx = Cos(a), dy = Sin(a);
                double x = dx * radius, y = CenterY + dy * radius;
                uint ink = u < 0.3 && magnification > 0.8 ? White : colors[u < 0.65 ? 7 : 5];
                painter.Dot(x, y, ink, Min(1, magnification * 1.4) * (1.15 - u));
                if (magnification > 1.2 && u < 0.6) painter.Dot(x + dx, y + dy, colors[6], 0.8);
            }
            painter.Glow(Cos(center) * radius, CenterY + Sin(center) * radius, 4 + Min(10, half * radius),
                colors[6], Min(0.5, 0.18 * magnification));
        }
    }
}

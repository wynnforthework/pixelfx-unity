using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class LaserGridEffect
    {
        private readonly struct Beam
        {
            internal readonly double X0, Y0, X1, Y1, Dx, Dy, LengthSquared;

            internal Beam(double x0, double y0, double x1, double y1)
            {
                X0 = x0;
                Y0 = y0;
                X1 = x1;
                Y1 = y1;
                Dx = x1 - x0;
                Dy = y1 - y0;
                LengthSquared = Dx * Dx + Dy * Dy;
            }

            internal static Beam Horizontal(double y) => new Beam(-Inner, y, Inner, y);

            internal double DistanceSquared(double x, double y)
            {
                double u = Max(0, Min(1, ((x - X0) * Dx + (y - Y0) * Dy) / LengthSquared));
                double ex = X0 + Dx * u - x, ey = Y0 + Dy * u - y;
                return ex * ex + ey * ey;
            }
        }

        private double NearestBeam(double x, double y)
        {
            // The haze is between the posts. Dust can drift past the ends of the rails.
            double d = Min(Abs(y - beams[0].Y0), Min(Abs(y - beams[1].Y0), Abs(y - beams[2].Y0)));
            if (Abs(x) > Inner) d = Sqrt(d * d + (Abs(x) - Inner) * (Abs(x) - Inner));
            double diagonal = Min(beams[3].DistanceSquared(x, y), beams[4].DistanceSquared(x, y));
            return diagonal < d * d ? Sqrt(diagonal) : d;
        }

        private void DrawHaze(double phase)
        {
            double drift = 0.4 * Sin(Tau * phase);
            for (int y = -60; y < 0; y++)
            {
                double low = 0.35 + 0.65 * Min(1, (y + 60) / 50.0);
                for (int x = -Inner + 1; x < Inner; x++)
                {
                    double distance = NearestBeam(x + 0.5, y + 0.5);
                    if (distance > 11) continue;
                    double noise = 0.5 + 0.5 * SciFiNoise.TileFbm((x + 0.5) / 18 + phase * 3,
                        (y + 0.5) / 7 + drift, 3, 0, unchecked(seed + 7), 2);
                    double density = Min(1, (noise - 0.42) * 2.2) * low;
                    if (density <= 0.02) continue;
                    double lit = Exp(-distance / 4.5);
                    painter.BlendPixel(x + 0.5, y + 0.5, colors[lit > 0.5 ? 4 : lit > 0.15 ? 3 : 1],
                        density * 0.8 * lit);
                }
            }
        }

        private void DrawBeam(Beam b, double t)
        {
            bool steep = Abs(b.Dy) > Abs(b.Dx);
            int ox = steep ? 1 : 0, oy = steep ? 0 : 1;
            painter.Line(b.X0 - ox, b.Y0 - oy, b.X1 - ox, b.Y1 - oy, colors[4]);
            painter.Line(b.X0 + ox, b.Y0 + oy, b.X1 + ox, b.Y1 + oy, colors[3]);
            painter.Line(b.X0, b.Y0, b.X1, b.Y1, (t, ink: colors[6]),
                static (u, s) => (((u * 5 - s.t * 3) % 1 + 1) % 1 < 0.12 ? s.ink : White, 1));
            double length = Sqrt(b.LengthSquared);
            for (double d = 0; d <= length; d += 5)
            {
                double u = d / length, x = b.X0 + b.Dx * u, y = b.Y0 + b.Dy * u;
                double haze = 0.5 + 0.5 * SciFiNoise.TileFbm(x / 14 + t / Period * 4, y / 10, 4, 0, seed, 3);
                painter.Glow(x, y, 6 + 4 * haze, colors[3], 0.14 + 0.3 * haze * haze);
            }
        }

        private void DrawDust(double phase)
        {
            for (int i = 0; i < 90; i++)
            {
                double x = (PixelFxRandom.At(seed, i) * 2 - 1) * (Inner - 3) + 4 * Sin(Tau * phase + i);
                double y = -2 - PixelFxRandom.At(seed, i, 1) * 62 + 3 * Sin(Tau * 2 * phase + i * 1.7);
                double d = NearestBeam(x, y);
                if (d >= 1.6) continue;
                painter.Dot(x, y, d < 0.9 ? White : colors[6]);
                painter.Glow(x, y, 3, colors[5], 0.45);
            }
        }

        private void DrawCrossing(Beam a, Beam b)
        {
            double det = a.Dx * b.Dy - a.Dy * b.Dx;
            if (Abs(det) < 1e-6) return;
            double dx = b.X0 - a.X0, dy = b.Y0 - a.Y0;
            double u = (dx * b.Dy - dy * b.Dx) / det, v = (dx * a.Dy - dy * a.Dx) / det;
            if (u < 0 || u > 1 || v < 0 || v > 1) return;
            double x = a.X0 + u * a.Dx, y = a.Y0 + u * a.Dy;
            painter.Glow(x, y, 9, colors[5], 0.4);
            ExplosionDrawing.Sparkle(painter, x, y, 2, colors[6], colors[5], 0.3);
        }
    }
}

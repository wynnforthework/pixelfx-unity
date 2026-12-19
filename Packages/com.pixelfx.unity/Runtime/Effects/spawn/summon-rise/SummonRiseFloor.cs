using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SummonRiseEffect
    {
        private const double Outer = 36, Inner = 27, Squash = 0.3;
        private readonly List<(double X, double Y)>[] cracks = new List<(double, double)>[7];

        // Strokes in tangent/radial coordinates, projected into the floor plane.
        private static readonly (double U0, double V0, double U1, double V1)[][] Glyphs =
        {
            new (double, double, double, double)[] { (0, -2, 0, 2), (-1.5, -1, 1.5, 1) },
            new (double, double, double, double)[] { (-1.5, 2, 0, -2), (0, -2, 1.5, 2), (-0.8, 0.4, 0.8, 0.4) },
            new (double, double, double, double)[] { (-1.5, -2, -1.5, 2), (-1.5, 2, 1.5, 2), (0, -2, 1.5, -0.5) },
            new (double, double, double, double)[] { (0, -2, 0, 2), (0, -2, 1.6, -0.6), (1.6, -0.6, 0, 0.6) },
            new (double, double, double, double)[] { (-1.5, -2, 1.5, 2), (1.5, -2, -1.5, 2), (-1.5, 0, 1.5, 0) },
            new (double, double, double, double)[] { (-1.4, -2, 1.4, -2), (1.4, -2, -1.4, 2), (-1.4, 2, 1.4, 2) },
        };

        private void BuildCracks()
        {
            for (int i = 0; i < cracks.Length; i++)
            {
                var points = cracks[i] = new List<(double, double)>(14) { (0, 0) };
                double a = (double)i / cracks.Length * Tau + random.Range(-0.25, 0.25);
                double r = 3, length = random.Range(Inner * 0.6, Inner * 1.05);
                while (r < length)
                {
                    r += random.Range(2, 4);
                    a += random.Range(-0.3, 0.3);
                    points.Add((Cos(a) * r, Sin(a) * r * Squash));
                }
            }
        }

        private static double ArcDistance(double angle) => Abs((angle - PI / 2 + PI * 3) % Tau - PI);

        private void DrawFloor(double heat)
        {
            painter.Glow(0, -2, 52, colors[4], 0.28 * heat);
            painter.Glow(0, -22, 72, colors[4], 0.1 * heat);
            painter.Glow(0, -1, 22, colors[5], 0.2 * heat);
            double progress = Smooth(Runes, Break) * (1 - Smooth(Fade, Fade + 0.7));
            if (progress > 0)
            {
                double cool = Smooth(Break + 0.1, Break + 1.1);
                foreach (var points in cracks)
                for (int i = 1; i < points.Count; i++)
                {
                    double u = (double)i / points.Count;
                    if (u > progress * 1.1) break;
                    var a = points[i - 1];
                    var b = points[i];
                    painter.Line(a.X, a.Y, b.X, b.Y, colors[Max(2, Min(6, Round(6 - u * 2 - cool * 2.6)))]);
                }
            }

            double arc = Clamp(time / Ignite) * PI, innerAlpha = Smooth(Runes - 0.15, Runes + 0.05);
            for (int j = 0; j < 220; j++)
            {
                double a = j / 220.0 * Tau, d = ArcDistance(a);
                if (d > arc) continue;
                bool fresh = arc - d < 0.25 && time < Ignite + 0.1;
                double f = FireDrawing.Noise(a * 6 + time * 5, 4) * 0.5 + 0.5, k = heat * (0.7 + 0.5 * f);
                double c = Cos(a), s = Sin(a);
                painter.Dot(c * Outer, s * Outer * Squash, fresh ? White : colors[k > 0.95 ? 6 : k > 0.6 ? 5 : k > 0.35 ? 4 : 3]);
                painter.Dot(c * (Outer + 2.2), s * (Outer + 2.2) * Squash, colors[k > 0.8 ? 4 : 3], 0.9);
                if (innerAlpha > 0) painter.Dot(c * Inner, s * Inner * Squash, colors[k > 0.9 ? 5 : k > 0.5 ? 4 : 3], innerAlpha);
                if (j % 11 == 0) painter.Glow(c * Outer, s * Outer * Squash, 9, colors[4], 0.22 * k);
            }
            DrawRunes(heat);
            double hole = Smooth(Break - 0.05, Break + 0.15) * (1 - Smooth(Break + 0.95, Break + 1.5));
            if (hole <= 0) return;
            double half = 15 * hole;
            painter.Shade(-half - 1, -1, half + 1, 4, (half, colors), static (x, y, state) =>
            {
                double u = x / state.half, v = (y - 0.5) / 3.2, d = Sqrt(u * u + v * v);
                return d > 1 ? default : (state.colors[d > 0.86 ? 4 : d > 0.62 ? 1 : 0], 1.0);
            });
            painter.Glow(0, 0, 24, colors[5], 0.3 * hole * heat);
        }

        private void DrawRunes(double heat)
        {
            double alpha = Smooth(Runes - 0.1, Runes + 0.15);
            if (alpha <= 0) return;
            const double mid = (Outer + Inner) / 2 + 0.5;
            for (int i = 0; i < 12; i++)
            {
                double a = i / 12.0 * Tau + 0.13, c = Cos(a), s = Sin(a);
                double k = heat * alpha * (0.75 + 0.35 * FireDrawing.Noise(time * 4 + a * 5, 8));
                (double X, double Y) Project(double u, double v) =>
                    (c * mid - s * u * 1.1 + c * v, (s * mid + c * u * 1.1 + s * v) * Squash);
                foreach (var stroke in Glyphs[(i * 5 + 2) % Glyphs.Length])
                {
                    var from = Project(stroke.U0, stroke.V0);
                    var to = Project(stroke.U1, stroke.V1);
                    painter.Line(from.X, from.Y, to.X, to.Y, colors[k > 0.9 ? 6 : k > 0.55 ? 5 : 4], Min(1, k * 1.5));
                }
            }
        }
    }
}

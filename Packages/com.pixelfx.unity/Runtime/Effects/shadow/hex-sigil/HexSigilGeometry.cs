using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/hex-sigil.js. See NOTICE.txt.
    internal sealed partial class HexSigilEffect
    {
        private struct Point
        {
            internal double X, Y, Time;
        }

        private struct Glyph
        {
            internal double X, Y, Time;
            internal (int X0, int Y0, int X1, int Y1)[] Lines;
        }

        // All seeds share the same pen motion. Fragments also use these half-pixel samples.
        private static readonly (Point[] Points, double End) Path = BuildPath();

        private static (Point[], double) BuildPath()
        {
            var points = new List<Point>(1500);
            double t = Start;
            Circle(Outer, -PI / 2, 420);
            Trace(7, 700, i => Polar(Inner, -PI / 2 + (i * 3 % 7) * (Tau / 7)));
            Circle(Inner, -PI / 2, 550);
            Circle(6, PI / 2, 380);
            var diamond = new (double, double)[]
            {
                (0, CenterY - 3.5), (2, CenterY), (0, CenterY + 3.5), (-2, CenterY), (0, CenterY - 3.5)
            };
            Trace(4, 300, i => diamond[i]);
            return (points.ToArray(), t);

            static (double, double) Polar(double radius, double angle) =>
                (Cos(angle) * radius, CenterY + Sin(angle) * radius);

            void Circle(double radius, double angle, double speed)
            {
                int n = (int)Ceiling(radius * Tau);
                Trace(n, speed, i => Polar(radius, angle + (double)i / n * Tau));
            }

            void Trace(int n, double speed, Func<int, (double, double)> vertex)
            {
                var (x, y) = vertex(0);
                for (int i = 1; i <= n; i++)
                {
                    var (endX, endY) = vertex(i);
                    double dx = endX - x, dy = endY - y, length = Sqrt(dx * dx + dy * dy);
                    for (double d = 0; d < length; d += 0.5)
                        points.Add(new Point { X = x + dx * d / length, Y = y + dy * d / length, Time = t + d / speed });
                    t += length / speed;
                    x = endX;
                    y = endY;
                }
                t += 0.04;
            }
        }

        private static Glyph[] BuildGlyphs(int seed)
        {
            var result = new Glyph[7];
            var lines = new List<(int, int, int, int)>(4);
            for (int i = 0; i < result.Length; i++)
            {
                var rng = new PixelFxRandom(seed, i, 31);
                lines.Clear();
                lines.Add((1, 0, 1, 2));
                // The source samples the loop limit on every iteration, before choosing the next branch.
                for (int k = 0; k < 2 + (rng.Range(0, 1) < 0.5 ? 1 : 0); k++)
                {
                    int x = (int)rng.Range(0, 3), y = (int)rng.Range(0, 3);
                    int endX = Max(0, Min(2, x + (int)rng.Range(0, 3) - 1));
                    int endY = Max(0, Min(2, y + (int)rng.Range(0, 3) - 1));
                    if (x != endX || y != endY) lines.Add((x, y, endX, endY));
                }
                double angle = -PI / 2 + i * Tau / 7 + PI / 7, radius = (Outer + Inner) / 2;
                result[i] = new Glyph
                {
                    X = Cos(angle) * radius, Y = CenterY + Sin(angle) * radius,
                    Time = GlyphStart + i * 0.07, Lines = lines.ToArray()
                };
            }
            return result;
        }

        private void DrawSigil()
        {
            double hold = time > Path.End ? 0.5 + 0.5 * Sin((time - Path.End) * 9) : 0;
            for (int i = 0; i <= pen; i++)
            {
                var point = Path.Points[i];
                double age = time - point.Time;
                if (age < 0) break;
                uint ink = flared || age < 0.05 ? White : colors[age < 0.15 ? 7 : age < 0.35 || hold > 0.75 ? 6 : 5];
                painter.Dot(point.X, point.Y, ink);
                if (flared && (int)(point.X * 2) % 3 == 0) painter.Light(point.X, point.Y, colors[6], 0.5);
            }
            for (int i = 0; i < activeGlyphs; i++)
            {
                var glyph = glyphs[i];
                double age = time - glyph.Time;
                uint ink = flared || age < 0.06 ? White : colors[age < 0.2 || hold > 0.75 ? 7 : 6];
                foreach (var line in glyph.Lines)
                    painter.Line(glyph.X - 2 + line.X0 * 2, glyph.Y - 2 + line.Y0 * 2,
                        glyph.X - 2 + line.X1 * 2, glyph.Y - 2 + line.Y1 * 2, ink);
                if (age < 0.18) DrawRing(glyph.X, glyph.Y, 2 + 4 * (age / 0.18), 1, colors[age < 0.09 ? 7 : 5]);
                painter.Glow(glyph.X, glyph.Y, 6, colors[5], 0.25);
            }
            if (time > Start && time < Path.End + 0.05)
            {
                var point = Path.Points[pen];
                ExplosionDrawing.Sparkle(painter, point.X, point.Y, 3 + Sin(time * 60), colors[7], colors[6], 0.6);
                painter.Glow(point.X, point.Y, 16, colors[6], 0.55);
            }
        }

        private void DrawRing(double x, double y, double r, double width, uint ink)
        {
            double inner = Max(0, r - width);
            painter.Shade(x - r, y - r, x + r, y + r, (x, y, inner, r, ink),
                static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y, d2 = dx * dx + dy * dy;
                    return d2 < s.r * s.r && d2 >= s.inner * s.inner ? (s.ink, 1.0) : default;
                });
        }
    }
}

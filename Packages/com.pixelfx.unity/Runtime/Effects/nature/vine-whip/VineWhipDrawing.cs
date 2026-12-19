using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/vine-whip.js. See NOTICE.txt.
    internal sealed partial class VineWhipEffect
    {
        private static void Pose(double t, (double x, double y)[] points)
        {
            double withdraw = Unit((t - 1) / 0.3);
            double grow = Cubic(Unit(t / 0.14)) * (1 - withdraw * withdraw * withdraw);
            double rear = Smooth(0.1, Lash, t), relax = Smooth(0.82, 1, t);
            points[0] = (0, (1 - grow) * (Segments * Length + 6));
            for (int i = 0; i < Segments; i++)
            {
                double s = (double)i / Segments, stand = -PI / 2 + 0.25 * Sin(s * 3 + t * 7) * s;
                double back = -PI / 2 - 0.3 - 1.65 * Pow(s, 1.3), forward = -1 + 0.9 * Pow(s, 0.6);
                double u = t - Lash - Lag * i;
                double spring = u <= 0 ? 0 : 1 - Exp(-u / Decay) * (Cos(Omega * u) + Sin(Omega * u) / (Omega * Decay));
                double angle = Lerp(Lerp(Lerp(stand, back, rear), forward, spring), stand, relax);
                points[i + 1] = (points[i].x + Cos(angle) * Length, points[i].y + Sin(angle) * Length);
            }
        }

        private static double HalfWidth(int index) => (1.2 + 4.8 * Pow(1 - (double)index / Segments, 0.7)) / 2;

        private void Stem((double x, double y)[] points)
        {
            for (int i = 0; i < Segments; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                double dx = b.x - a.x, dy = b.y - a.y, length = Sqrt(dx * dx + dy * dy);
                double nx = -dy / length, ny = dx / length, w0 = HalfWidth(i), w1 = HalfWidth(i + 1);
                double up = nx * -0.6 + ny * -0.8 > 0 ? 1 : -1;
                int x0 = (int)Floor(Min(a.x, b.x) - 4), x1 = (int)Ceiling(Max(a.x, b.x) + 4);
                int y0 = (int)Floor(Min(a.y, b.y) - 4), y1 = Min(0, (int)Ceiling(Max(a.y, b.y) + 4));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double px = x + 0.5 - a.x, py = y + 0.5 - a.y, u = (px * dx + py * dy) / (length * length);
                    if (u < -0.15 || u > 1.15) continue;
                    double d = px * nx + py * ny, w = Lerp(w0, w1, Unit(u)) + 0.35;
                    if (Abs(d) > w) continue;
                    bool lit = d * up > 0;
                    double q = Abs(d) / w, arc = (i + u) * Length;
                    int shade = q > 0.8 ? (lit ? 5 : 1) : lit ? (q > 0.35 ? 4 : 3) : q > 0.4 ? 2 : 3;
                    if (w > 1.6 && Abs((arc + d * 0.8) % 5 - 2.5) < 0.45 && q < 0.8) shade = 2;
                    painter.Dot(x, y, colors[shade]);
                }
            }
            for (int i = 2; i < Segments - 1; i += 2)
            {
                var a = points[i];
                double dx = points[i + 1].x - a.x, dy = points[i + 1].y - a.y, length = Sqrt(dx * dx + dy * dy);
                double side = i / 2 % 2 == 1 ? 1 : -1, tx = dx / length, ty = dy / length;
                double nx = -ty * side, ny = tx * side, len = 1.8 + 2.4 * (1 - (double)i / Segments);
                double x = a.x + nx * (HalfWidth(i) - 0.5), y = a.y + ny * (HalfWidth(i) - 0.5);
                if (y > 0) continue;
                double tipX = x + nx * len - tx * len * 0.7, tipY = y + ny * len - ty * len * 0.7;
                painter.Triangle((x - tx * 1.6, y - ty * 1.6), (x + tx * 1.4, y + ty * 1.4), (tipX, tipY), colors[9]);
                painter.Line(x + tx * 0.8, y + ty * 0.8, tipX, tipY, colors[10]);
                painter.Dot(tipX, tipY, colors[11]);
            }
            foreach (int i in LeafIndices)
            {
                var a = points[i];
                if (a.y > -2) continue;
                double angle = Atan2(points[i + 1].y - a.y, points[i + 1].x - a.x)
                    + (i % 2 == 1 ? 1 : -1) * 1.1 + Sin(time * 9 + i) * 0.2;
                NatureLeaf.Draw(painter, a.x + Cos(angle) * 4, a.y + Sin(angle) * 4, 7, 2.2, angle,
                    0.3 + Sin(time * 5 + i) * 0.4, (colors[1], colors[3], colors[5], colors[6]));
            }
        }

        private void Smear()
        {
            double age = Unit((time - Crack + 0.02) / 0.12);
            for (int i = 1; i < history.Length; i++) Pose(time - i * 0.0045, history[i]);
            for (int i = 0; i < 6; i++)
            {
                quad[0] = history[i][Segments];
                quad[1] = history[i + 1][Segments];
                quad[2] = history[i + 1][Segments - 12];
                quad[3] = history[i][Segments - 12];
                Haze(colors[i < 2 ? 6 : 5], 0.4 * (1 - i / 6.0) * (1 - age));
            }
            for (int i = Segments - 12; i <= Segments; i += 2)
            {
                double q = (Segments - i) / 12.0;
                uint ink = q < 0.1 ? White : colors[q < 0.3 ? 7 : q < 0.55 ? 6 : q < 0.8 ? 5 : 4];
                int count = Round(11 * (1 - q * 0.6));
                for (int j = 0; j < count; j++)
                {
                    var a = history[j][i];
                    var b = history[j + 1][i];
                    painter.Line(a.x, a.y, b.x, b.y, ink, (1 - age) * (j < count * 0.5 ? 1 : 2 * (1 - (double)j / count)));
                }
            }
            var tip = history[0][Segments];
            var old = history[6][Segments];
            painter.GlowLine(tip.x, tip.y, old.x, old.y, 14, colors[5], 0.35 * (1 - age));
        }

        private void Haze(uint ink, double alpha)
        {
            double left = quad[0].x, right = left, top = quad[0].y, bottom = top;
            foreach (var p in quad)
            {
                left = Min(left, p.x);
                right = Max(right, p.x);
                top = Min(top, p.y);
                bottom = Max(bottom, p.y);
            }
            for (int y = (int)Floor(top); y <= Ceiling(bottom); y++)
            for (int x = (int)Floor(left); x <= Ceiling(right); x++)
            {
                bool inside = false;
                for (int i = 0, previous = 3; i < 4; previous = i++)
                {
                    var a = quad[i];
                    var b = quad[previous];
                    if ((a.y > y + 0.5) != (b.y > y + 0.5) &&
                        x + 0.5 < (b.x - a.x) * (y + 0.5 - a.y) / (b.y - a.y) + a.x) inside = !inside;
                }
                if (inside) painter.BlendPixel(x, y, ink, alpha);
            }
        }
    }
}

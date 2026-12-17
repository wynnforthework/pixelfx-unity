using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class HammerSmashEffect
    {
        private void DrawSwing()
        {
            double after = Smooth(Drop, Drop + 0.07, time);
            if (after >= 1) return;
            double t = Clamp((time + 0.03) / (Drop + 0.03), 0, 1);
            double h = 0.28 * t + 0.72 * t * t, head = span * h;
            double lag = Max(0, head - (0.3 + 1.05 * h));
            double tail = lag + (head - lag) * after * 0.8;
            if (head - tail < 0.03) return;
            double length = (head - tail) * MidRadius;
            painter.Shade(-29, -59, 39, 9, (head, tail, length, after, colors), static (x, y, s) =>
            {
                double dx = x - 5, dy = y + 25;
                double r = Sqrt(dx * dx + dy * dy);
                if (r < Radius - HeadWidth - 2 || r > Radius + 1) return default;
                double u = Atan2(dy, dx) - First;
                if (u < s.tail || u > s.head) return default;
                double lead = (s.head - u) * MidRadius;
                double width = HeadWidth * (lead < 3 ? 1 : Pow(1 - (lead - 3) / Max(1, s.length - 3), 0.85))
                    * (1 - s.after * 0.5);
                double off = (r - MidRadius) / (width / 2 + 0.01);
                if (width < 0.6 || Abs(off) > 1) return default;
                int shade = lead < 2 ? 0 : Round(1 + lead / s.length * 3.4 + Abs(off) * 1.4
                    - (off > 0.55 ? 1 : 0) + s.after * 3);
                return shade > 5 ? default : (s.colors[7 - Max(0, shade)], 1.0);
            });
            if (after < 0.6)
            {
                SpeedLine(head, after, 17, 3, 26);
                SpeedLine(head, after, 14, 9, 16);
                SpeedLine(head, after, 34, 2, 30);
                SpeedLine(head, after, 37, 8, 18);
                SpeedLine(head, after, MidRadius - 1, length + 2, 14);
                SpeedLine(head, after, MidRadius + 3, length + 4, 9);
            }
            painter.Glow(5 + Cos(First + head) * MidRadius, -25 + Sin(First + head) * MidRadius,
                34, colors[4], 0.5 * (1 - Smooth(Drop - 0.03, Drop, time)));
        }

        private void SpeedLine(double head, double after, double radius, double start, double length)
        {
            for (double d = start; d < start + length * (1 - after); d += 0.5)
            {
                double u = head - d / radius, k = (d - start) / length;
                if (u < 0) break;
                painter.Dot(5 + Cos(First + u) * radius, -25 + Sin(First + u) * radius,
                    colors[k < 0.25 ? 6 : k < 0.6 ? 5 : 4], (1 - k) * (1 - after));
            }
        }

        private void DrawDent(double fade)
        {
            if (fade <= 0) return;
            uint dark = Scale(stone.Body, 0.42);
            for (int x = -11; x <= 11; x++)
            {
                double u = x / 10.0;
                int depth = Abs(x) > 10 ? 0 : Round(3.2 * (1 - u * u) + (PixelFxRandom.At(x, 4) - 0.5) * 0.8);
                for (int y = 0; y < depth; y++)
                    painter.Dot(impactX + x, y, y == 0 ? ImpactCracks.Soot : dark, fade);
                if (depth > 0) painter.Dot(impactX + x, depth, Abs(x) < 7 ? stone.Light : stone.Body, fade);
                if (Abs(x) >= 8) painter.Dot(impactX + x, -1, Abs(x) >= 10 ? stone.Body : stone.Light, fade);
                if (Abs(x) == 9 && PixelFxRandom.At(x, 7) < 0.7) painter.Dot(impactX + x, -2, stone.Body, fade);
            }
        }

        private static double OutCubic(double t) => 1 - Pow(1 - t, 3);

        private void DrawCracks(double age, double fade)
        {
            if (fade <= 0) return;
            uint ink = age < 0.05 ? White : age < 0.12 ? colors[5] : ImpactCracks.Soot;
            foreach (var crack in cracks)
            {
                double reach = 30 * OutCubic(Clamp((age - crack.Delay) / 0.08, 0, 1)) * (crack.Fork ? 0.3 : 1);
                double distance = 0;
                for (int i = 1; i < crack.Points.Count && distance < reach; i++)
                {
                    var a = crack.Points[i - 1];
                    var b = crack.Points[i];
                    double dx = b.X - a.X, dy = b.Y - a.Y;
                    double length = Sqrt(dx * dx + dy * dy);
                    double f = Min(1, (reach - distance) / length);
                    double x = a.X + dx * f, y = a.Y + dy * f;
                    if (age >= 0.12) painter.Line(a.X, a.Y + 3, x, y + 3, stone.Shade, fade);
                    painter.Line(a.X, a.Y + 2, x, y + 2, ink, fade);
                    distance += length;
                }
            }
        }

        private void DrawImpact(double age)
        {
            double d = (age - 0.045) / 0.4;
            if (d >= 0 && d < 1) DrawDome(d);
            if (age < 0.2)
            {
                foreach (var ray in rays)
                {
                    double end = ray.Length * OutCubic(Min(1, age / 0.05));
                    double start = ray.Length * Smooth(0.04, 0.2, age);
                    if (end - start < 1) continue;
                    double x = Cos(ray.Angle), y = Sin(ray.Angle);
                    painter.Line(impactX + x * (2 + start), -1 + y * (2 + start),
                        impactX + x * end, -1 + y * end, colors,
                        static (u, c) => (u < 0.5 ? White : u < 0.8 ? c[6] : c[5], 1.0));
                    painter.GlowLine(impactX + x * start, -1 + y * start, impactX + x * end, -1 + y * end,
                        4, colors[5], 0.18 * (1 - age / 0.2));
                }
                if (age < 0.07)
                {
                    bool hot = age < 0.035;
                    int rx = hot ? 16 : 12, ry = hot ? 3 : 2;
                    Ellipse(rx + 2, ry + 1, hot ? colors[6] : colors[5]);
                    Ellipse(rx, ry, hot ? White : colors[7]);
                }
                painter.Glow(impactX, -5, 26, colors[5], 0.3 * Exp(-age / 0.05));
            }
            painter.Glow(impactX, -1, 16, Coals[2], 0.28 * Exp(-age / 0.35));
        }

        private void Ellipse(double rx, double ry, uint ink)
        {
            painter.Shade(impactX - rx, -ry, impactX + rx, ry, (impactX, rx, ry, ink), static (x, y, s) =>
            {
                double dx = (x - s.impactX) / s.rx, dy = y / s.ry;
                return dx * dx + dy * dy <= 1 ? (s.ink, 1.0) : default;
            });
        }

        private void DrawDome(double d)
        {
            double r = 12 + 30 * OutCubic(d), thickness = Max(1, 3.6 * Pow(1 - d, 0.8));
            double alpha = d < 0.6 ? 1 : (1 - d) / 0.4;
            painter.Shade(impactX - r - 1, -r - 1, impactX + r + 1, 0,
                (impactX, d, r, thickness, alpha, colors), static (x, y, s) =>
                {
                    double dx = x - s.impactX;
                    double depth = s.r - Sqrt(dx * dx + y * y);
                    if (depth < 0 || depth > s.thickness || y > -0.5) return default;
                    double u = depth / s.thickness;
                    uint ink = s.d < 0.1 ? (u < 0.6 ? White : s.colors[6])
                        : u < 0.34 ? (s.d < 0.45 ? White : s.colors[6]) : u < 0.67 ? s.colors[5] : s.colors[4];
                    return (ink, s.alpha);
                });
            for (int i = 0; i < 7; i++)
            {
                double a = -PI * (0.08 + i / 6.0 * 0.84);
                painter.Glow(impactX + Cos(a) * r, Sin(a) * r, 14, colors[4], 0.36 * (1 - d));
            }
        }
    }
}

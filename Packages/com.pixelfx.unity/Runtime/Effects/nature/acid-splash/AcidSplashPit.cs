using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/acid-splash.js. See NOTICE.txt.
    internal sealed partial class AcidSplashEffect
    {
        private double PitWidth => 30 * Cubic(Unit((time - Hit) / 0.4)) * 1.02;
        private double PitDepth => 5 * Cubic(Unit((time - Hit) / 1.1));
        private double Level => time < Hit ? 0 : -1.6 + 6.6 * Sq(Smooth(0.7, Gone, time));

        private double PoolWidth(double level) =>
            level <= 0 ? PitWidth : PitWidth * Sqrt(Max(0, 1 - Sq(level / Max(0.1, PitDepth))));

        private double Depth(double x)
        {
            double d = Abs(x) / Max(1, PitWidth);
            return d >= 1 ? -1 : PitDepth * Sqrt(1 - d * d) + roughness[(Round(x) + 200) % 80] * 0.9;
        }

        private void FloorPass()
        {
            double fade = 1 - Smooth(Period - 0.6, Period - 0.08, time);
            double heat = Smooth(Hit, Hit + 0.3, time) * (1 - Smooth(Gone - 0.3, Gone + 0.25, time));
            double w = PitWidth, level = Level;
            foreach (var s in stains)
            {
                double age = time - s.start, k = 1 - Smooth(1, 1.8, age);
                uint c = age < 0.15 ? colors[7] : age < 0.5 ? colors[6] : age < 0.9 ? colors[4] : burnt;
                for (int x = (int)Floor(s.x - s.width); x <= Ceiling(s.x + s.width); x++)
                    painter.Dot(x, 0, Abs(x - s.x) < s.width * 0.5 ? scorch : c, k * fade);
                if (age < 0.5) painter.Glow(s.x, -1, 5, colors[5], 0.3 * (1 - age / 0.5));
            }
            Crown(true);
            if (time <= Hit || w <= 1) return;
            for (int x = (int)Floor(-w) - 1; x <= Ceiling(w) + 1; x++)
            {
                double dp = Depth(x + 0.5);
                if (dp < 0) continue;
                int bottom = Max(0, Round(dp));
                uint lip = heat > 0.5 ? colors[6] : heat > 0.15 ? colors[4] : burnt;
                for (int y = 0; y <= bottom; y++) painter.Dot(x, y, y == bottom ? lip : scorch, fade);
                painter.Dot(x, bottom + 1, heat > 0.5 ? colors[5] : heat > 0.15 ? colors[3] : scorch, fade * 0.8);
                if (Abs(x + 0.5) / w > 0.88)
                    painter.Dot(x, -1, heat > 0.4 ? colors[7] : heat > 0.1 ? colors[5] : burnt, fade);
            }
            for (int side = -1; side <= 1; side += 2) painter.Glow(side * w, -1, 8, colors[6], 0.45 * heat);
            if (time < Gone)
            {
                for (int x = (int)Floor(-w); x <= Ceiling(w); x++)
                {
                    double dp = Depth(x + 0.5);
                    if (dp < 0) continue;
                    double d = Abs(x + 0.5) / w;
                    int top = level < 0 ? Round(level * Sqrt(Max(0, 1 - d * d))) : Round(level), bottom = Round(dp);
                    if (top > bottom) continue;
                    double n = FireDrawing.Noise(x * 0.25 - time * 2.4, 3) + FireDrawing.Noise(x * 0.1 + time * 1.4, 5) * 0.6;
                    for (int y = top; y <= bottom; y++)
                    {
                        int tone = y == top ? (n > 0.7 ? 7 : 6) : y == top + 1 ? (n > 0.2 ? 5 : 4) : y >= bottom ? 3 : 4;
                        painter.Dot(x, y, colors[tone]);
                    }
                }
            }
            painter.Glow(0, -6, w * 1.4 + 10, colors[4], 0.3 * heat * (0.85 + 0.15 * Sin(time * 9)));
            painter.Glow(0, 1, w * 0.9, colors[6], 0.2 * heat);
        }

        private double Radius => 4 + 11 * Cubic(Unit((time - Hit) / 0.16));
        private double Wall => 5 * Sin(PI * Unit((time - Hit) / 0.26));

        private (double bx, double by, double tx, double ty) Tip(Spike spike)
        {
            double radius = Radius * spike.Radius, sn = Sin(spike.Angle), cs = Cos(spike.Angle);
            double rise = spike.Height * Sin(PI * Pow(Unit((time - Hit - 0.015) / 0.26), 0.6));
            double x = cs * radius, y = sn * radius * 0.3 - Wall * (0.75 + 0.25 * Abs(sn));
            return (x, y, x + cs * rise * 0.55, y - rise);
        }

        private void Crown(bool back)
        {
            if (time < Hit || time > Hit + 0.27) return;
            double radius = Radius, h = Wall, ry = radius * 0.3;
            for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
            {
                double c = (x + 0.5) / radius;
                if (Abs(c) > 1) continue;
                double e = Sqrt(1 - c * c), bottom = (back ? -ry : ry) * e;
                int top = (int)Floor(bottom - h * (0.75 + 0.25 * e));
                painter.Dot(x, top, colors[back ? 5 : c < 0.1 ? 7 : 6]);
                int tone = (c < -0.25 ? 5 : c > 0.45 ? 3 : 4) - (back ? 1 : 0);
                for (int y = top + 1; y <= Round(bottom); y++)
                    painter.BlendPixel(x, y, colors[tone], back ? 0.55 : 0.7);
            }
            foreach (var s in spikes)
            {
                if ((Sin(s.Angle) < 0) != back) continue;
                var (bx, by, tx, ty) = Tip(s);
                painter.Line(bx, by, tx, ty, colors[back ? 4 : 6]);
                painter.Line(bx + 1, by, (bx + tx) / 2 + 0.5, (by + ty) / 2, colors[back ? 3 : 5]);
                if (s.Shed) continue;
                painter.Dot(tx, ty - 1, colors[back ? 5 : 7]);
                painter.Dot(tx + 1, ty - 1, colors[5]);
            }
        }
    }
}

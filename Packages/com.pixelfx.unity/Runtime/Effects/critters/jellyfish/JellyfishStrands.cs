using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/jellyfish.js. See NOTICE.txt.
    internal sealed partial class JellyfishEffect
    {
        private readonly CritterGrid arms = new CritterGrid(-40, -40, 80, 100);
        private static readonly double[] ArmRoots = { -0.32, -0.1, 0.12, 0.3 };
        private readonly (double x, double y)[] strand = new (double, double)[34];

        private int Strand(double t, Bell root, double offset, double length, double phase, bool arm)
        {
            double ox = arm ? offset * root.width * 0.5 : offset * root.Half(0.5);
            double step = arm ? 1 : 1.5, lag = arm ? 0.03 : 0.022, sway = arm ? 0.06 : 0.065, pull = arm ? 0.4 : 1;
            int count = 0;
            for (double s = 0; s <= length; s += step)
            {
                var b = new Bell(t - s * lag);
                double relax = 1 - Unit(b.squeeze);
                double dx = Lerp(ox, arm ? offset * b.width * 0.5 : offset * b.Half(0.5), 0.4);
                double w = (0.3 + s * sway) * (0.55 + 0.65 * relax) * Sin(t / Period * Tau * 2 - s * 0.11 + phase);
                strand[count++] = (b.x + dx + w + dx * s * (0.009 * relax - 0.005 * pull * b.squeeze),
                    b.y + (arm ? -1 : 0.5) + s * (0.88 + 0.05 * b.squeeze));
            }
            return count;
        }

        private void Tentacles(double t, Bell b, bool back)
        {
            for (int i = back ? 1 : 0; i < 9; i += 2)
            {
                var r = new PixelFxRandom(seed, i, 4);
                double q = -0.88 + 1.76 * i / 8 + r.Range(-0.05, 0.05);
                int n = Strand(t, b, q, r.Range(36, 50), r.Range(0, Tau), false);
                for (int k = 1; k < n; k++)
                {
                    double u = (double)k / (n - 1);
                    var a = strand[k - 1];
                    var end = strand[k];
                    int tone = back ? (u < 0.3 ? 3 : u < 0.7 ? 2 : 1) :
                        u < 0.2 ? 5 : u < 0.45 ? 4 : u < 0.78 ? 3 : 2;
                    painter.Line(a.x, a.y, end.x, end.y, colors[tone]);
                }
                if (back) continue;
                for (int k = 3; k < n; k += 4)
                {
                    double twinkle = Sin(t / Period * Tau * 2 - k * 0.5 + i * 1.7);
                    if (twinkle < 0.3) continue;
                    var p = strand[k];
                    painter.Dot(p.x, p.y, colors[twinkle > 0.8 ? 11 : 10]);
                    painter.Glow(p.x, p.y, 3.5, colors[10], 0.35 * twinkle);
                }
            }
        }

        private void Arms(double t, Bell b, bool back)
        {
            arms.Clear();
            double alpha = back ? 0.6 : 0.88;
            for (int i = 0; i < ArmRoots.Length; i++)
            {
                if ((i == 1 || i == 2) != back) continue;
                var r = new PixelFxRandom(seed, i, 9);
                int n = Strand(t, b, ArmRoots[i], r.Range(20, 27), r.Range(0, Tau) + i, true);
                int last = int.MinValue;
                for (int k = 1; k < n; k++)
                {
                    var a = strand[k - 1];
                    var end = strand[k];
                    int steps = Max(1, (int)Ceiling(Abs(end.y - a.y) * 2));
                    for (int j = 0; j < steps; j++)
                    {
                        double q = (double)j / steps, x = Lerp(a.x, end.x, q), y = Lerp(a.y, end.y, q);
                        double u = (k - 1 + q) / (n - 1), width = Lerp(2.2, 0.6, u);
                        for (int dx = -(int)Ceiling(width); dx <= Ceiling(width); dx++)
                        {
                            if (Abs(dx) > width + 0.2) continue;
                            arms.Set(x + dx, y, colors[(back ? 3 : 5) - Sign(dx)], alpha);
                        }
                        int row = (int)Floor(y);
                        if (row != last && row % 3 == 0 && u < 0.85)
                            arms.Set(x + (row / 3 % 2 != 0 ? -width - 1.2 : width + 1.2), y, colors[back ? 4 : 6], alpha);
                        last = row;
                    }
                }
            }
            arms.Draw(painter);
        }
    }
}

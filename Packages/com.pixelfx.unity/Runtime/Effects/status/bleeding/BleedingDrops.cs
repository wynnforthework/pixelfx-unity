using static System.Math;

namespace PixelFx
{
    internal sealed partial class BleedingEffect
    {
        // Drop age is sampled directly so the same draw works across the loop seam and on backward seeks.
        private void DrawWound(Wound w, double time)
        {
            painter.Dot(w.X, w.Start - 1, colors[1]);
            painter.Dot(w.X - w.Side, w.Start - 1, colors[0]);
            painter.Dot(w.X - w.Side, w.Start, colors[2]);
            for (int y = w.Start; y < w.End; y++)
                painter.Dot(w.X, y, colors[y == w.Start ? 4 : y == w.End - 1 ? 3 : 2]);

            double period = Period / w.Drops, swell = period * 0.62;
            double fall = Sqrt(2 * Max(1, -1 - w.End) / Gravity);
            for (int k = 0; k < w.Drops; k++)
            {
                double born = w.Phase * period + k * period, age = Wrap(time - born, Period);
                bool big = (k + w.Column) % 2 == 0;
                if (age < swell)
                {
                    double u = age / swell;
                    int length = u < 0.35 ? 1 : u < 0.75 ? 2 : 3;
                    for (int j = 0; j < length; j++)
                        painter.Dot(w.X, w.End + j, colors[j == length - 1 ? 2 : 3]);
                    if (length == 3) painter.Dot(w.X - 1, w.End + 2, colors[1]);
                    painter.Dot(w.X, w.End + length - 2, colors[u > 0.5 ? 5 : 4]);
                }
                else if (age < swell + fall)
                {
                    double t = age - swell;
                    DrawDrop(w.X, w.End + 2 + 0.5 * Gravity * t * t, Gravity * t, big);
                }
                else DrawSplat(w.X, age - swell - fall, big, unchecked(w.Column * 31 + k + seedOffset));
            }
        }

        private void DrawDrop(double x, double y, double speed, bool big)
        {
            double tail = Min(5, speed * 0.012);
            if (tail >= 1) painter.Line(x, y - tail, x, y - 1, colors[big ? 3 : 2]);
            painter.Dot(x, y, colors[big ? 5 : 4]);
            if (!big) return;
            painter.Dot(x + 1, y, colors[4]);
            painter.Dot(x, y + 1, colors[3]);
            painter.Dot(x + 1, y + 1, colors[2]);
        }

        private static double Smooth(double start, double end, double age)
        {
            double u = Max(0, Min(1, (age - start) / (end - start)));
            return u * u * (3 - 2 * u);
        }

        private void DrawSplat(double x, double age, bool big, int seed)
        {
            const double life = Period * 0.85;
            if (age < 0 || age > life) return;
            double half = (big ? 2.2 : 1.4) * (0.5 + 0.5 * Smooth(0, 0.1, age));
            double fade = 1 - Smooth(life - 0.5, life, age);
            int dry = age < 0.35 ? 4 : age < 1 ? 3 : 2;
            for (int px = (int)Floor(x - half); px <= Ceiling(x + half); px++)
                painter.Dot(px, -1, colors[Abs(px + 0.5 - x) > half * 0.75 ? dry - 1 : dry], fade);
            if (age < 0.3) painter.Dot(x - 0.5, -1, colors[5]);
            if (!full || age >= 0.4) return;
            for (int j = 0; j < (big ? 3 : 2); j++)
            {
                double vx = (j % 2 == 0 ? -1 : 1) * (18 + 24 * PixelFxRandom.At(seed, j, 1));
                double vy = -(40 + 40 * PixelFxRandom.At(seed, j, 2));
                double dy = vy * age + 0.5 * Gravity * age * age;
                if (dy <= 0) painter.Dot(x + vx * age, -1 + dy, colors[j == 0 ? 4 : 3]);
            }
        }

        // Exact displacement under constant acceleration and linear drag (status/_lib.js).
        private static double Travel(double speed, double gravity, double drag, double t) =>
            gravity / drag * t + (speed - gravity / drag) * (1 - Exp(-drag * t)) / drag;

        private void DrawSpray(Wound w, double phase)
        {
            for (int j = 0; j < 7; j++)
            {
                double t = phase - j * 0.012;
                if (t <= 0) continue;
                int stream = unchecked(j + seedOffset);
                double vx = w.Side * (18 + 42 * PixelFxRandom.At(stream, 7));
                double vy = -(15 + 50 * PixelFxRandom.At(stream, 8));
                double y = w.Start + Travel(vy, Gravity * 0.8, 0.6, t);
                if (y >= -1) continue;
                double x = w.X + Travel(vx, 0, 1.2, t);
                painter.Line(w.X + Travel(vx, 0, 1.2, t - 0.02), w.Start + Travel(vy, Gravity * 0.8, 0.6, t - 0.02),
                    x, y, colors[j % 3 == 0 ? 2 : 3]);
                painter.Dot(x, y, colors[j % 2 == 0 ? 4 : 5]);
            }
        }
    }
}

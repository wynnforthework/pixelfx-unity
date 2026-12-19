using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/waterfall.js. See NOTICE.txt.
    internal sealed partial class WaterfallEffect
    {
        private static double Rise(double t) => 1 - MistPower(1 - t, 3);

        private void Churn(double t, double phase)
        {
            double radius = width + 10;
            painter.Shade(-radius, -13, radius + 1, 4, (radius, phase, seed, colors), static (x, y, s) =>
            {
                double ax = Abs(x);
                double lump = Noise(x * 0.22, s.phase * 6, s.seed + 7, periodY: 6) * 3
                    + Noise(x * 0.55 + 9, s.phase * 12, s.seed + 8, periodY: 12) * 1.5;
                double top = -8 + lump + Pow(ax / s.radius, 2) * 7;
                if (ax > s.radius - Max(0, -y - 1) * 0.6 || y < top) return default;
                double u = y - top, n = Noise(x * 0.5, u * 0.5 - s.phase * 10, s.seed + 9, periodY: 10);
                if (y > 1) return (s.colors[n > 0 ? 5 : 4], 1);
                if (u < 1.2) return (White, 1);
                double boil = Noise(x * 0.42 + 3, y * 0.42 - s.phase * 8, s.seed + 12, periodY: 8);
                if (boil < -0.3) return (s.colors[u > 4 ? 4 : 5], 1);
                return (boil < -0.05 || n <= -0.2 ? s.colors[6] : White, 1);
            });
            if (!full) return;
            for (int i = 0; i < 30; i++)
            {
                var timing = new PixelFxRandom(seed + 10, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 0.7) continue;
                var rng = new PixelFxRandom(seed + 10, i);
                double k = age / 0.7, side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double x0 = rng.Range(-width, width) * 0.9, speed = rng.Range(2, 8), up = rng.Range(2, 8);
                double x = x0 + side * Rise(k) * speed, y = -rng.Range(2, 5) - Rise(k) * up;
                double r = rng.Range(1.4, 3) * Pow(Sin(PI * k), 0.7);
                if (r > 0.6) Billow(x, y, r);
            }
            for (int i = 0; i < 18; i++)
            {
                var timing = new PixelFxRandom(seed + 11, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 1) continue;
                var rng = new PixelFxRandom(seed + 11, i);
                int side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double x0 = side * rng.Range(2, width + 4), vx = side * rng.Range(12, 60), vy = -rng.Range(70, 150);
                double land = rng.Range(-3, 9) * Sy, flight = (-vy + Sqrt(vy * vy + 2 * Gravity * (land + 5))) / Gravity;
                if (age < flight)
                    Bead(x0 + vx * age, -5 + vy * age + 0.5 * Gravity * age * age, vx, vy + Gravity * age,
                        rng.Range(0, 1) < 0.3 ? 2 : 1);
                else if (age < flight + 0.35)
                    Ring(x0 + vx * flight, land, 1 + (age - flight) * 12, Sy, 1 - (age - flight) / 0.35, 1);
            }
        }

        private void Mist(double t, int count, int stream)
        {
            for (int i = 0; i < count; i++)
            {
                var timing = new PixelFxRandom(seed + stream, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1.8, 2.8);
                // A puff from the previous cycle may still be visible.
                for (; age < life; age += Period)
                {
                    var rng = new PixelFxRandom(seed + stream, i);
                    double k = age / life, side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                    double x = side * (rng.Range(3, 12) + Rise(k) * rng.Range(24, 48)), y = -rng.Range(2, 7) - k * rng.Range(3, 12);
                    double r = rng.Range(4, 6) + k * rng.Range(5, 9), a = rng.Range(0.2, 0.3) * Min(1, k / 0.12) * MistPower(1 - k, 1.7);
                    // Evaluate the gradient in local space before adding the canvas pivot.
                    for (int row = (int)Floor(y - r); row < y + r; row++)
                    for (int col = (int)Floor(x - r); col < x + r; col++)
                    {
                        double dx = col + 0.5 - x, dy = row + 0.5 - y, d2 = dx * dx + dy * dy;
                        if (d2 > r * r) continue;
                        double d = Sqrt(d2) / r;
                        painter.BlendPixel(col, row, colors[6], a * (1 - d * d));
                    }
                    if (a > 0.05) painter.Glow(x, y, r * 1.2, colors[4], 0.35 * a);
                }
            }
        }

        private void Cross(double x, double y, int r, uint ink)
        {
            painter.Dot(x + r, y, ink);
            painter.Dot(x - r, y, ink);
            painter.Dot(x, y + r, ink);
            painter.Dot(x, y - r, ink);
        }

        private void FineSpray(double t)
        {
            for (int i = 0; i < 12; i++)
            {
                var timing = new PixelFxRandom(seed + 50, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.2, 0.4);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 50, i);
                double k = Sin(PI * age / life);
                bool low = rng.Range(0, 1) < 0.45;
                double d = low ? height - rng.Range(4, 16) : rng.Range(12, height - 16);
                double x = low ? rng.Range(-width - 10, width + 10) : rng.Range(-0.8, 0.8) * HalfWidth(d);
                double y = -height + d - age / life * (low ? 6 : -10);
                painter.Dot(x, y, White);
                if (k > 0.55) Cross(x, y, 1, colors[6]);
                if (k > 0.85 && rng.Range(0, 1) < 0.5) Cross(x, y, 2, colors[5]);
                painter.Glow(x, y, 5, colors[5], 0.35 * k);
            }
            for (int i = 0; i < 34; i++)
            {
                var timing = new PixelFxRandom(seed + 51, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.9, 1.6);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 51, i);
                double k = age / life, side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double x = side * (rng.Range(0, width + 6) + k * rng.Range(6, 22)) + Sin(age * 5 + rng.Range(0, Tau)) * 1.2;
                double y = -rng.Range(3, 10) - k * rng.Range(10, 34);
                if (k > 0.7 && rng.Range(0, 1) < (k - 0.7) * 3.3) continue;
                painter.Dot(x, y, k < 0.4 && rng.Range(0, 1) < 0.5 ? White : colors[6]);
            }
        }
    }
}

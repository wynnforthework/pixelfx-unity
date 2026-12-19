using static System.Math;

namespace PixelFx
{
    internal sealed partial class BurningEffect
    {
        private static double Travel(double v, double g, double drag, double t) =>
            g / drag * t + (v - g / drag) * (1 - Exp(-drag * t)) / drag;

        private void DrawSmoke(double time)
        {
            uint tint = PixelPainter.Mix(colors[12], heat[6], 0.2);
            for (int i = 0; i < 16; i++)
            {
                var phase = new PixelFxRandom(seed + 4, i, 911);
                double age = (time - phase.Range(0, Period) + Period) % Period;
                double life = phase.Range(0.8, 1.2);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 4, i);
                var spot = spots[i % spots.Length];
                double x = spot.X + Travel(Wind * 0.6, Wind * 0.5, 0.8, age) + Sin(age * 4 + i) * 1.2;
                double y = spot.Y - 3 - Travel(18, 6, 1, age);
                double u = age / life;
                if (Min(1, u * 12) * Min(1, (1 - u) * 2.4) * 0.58 * 0.9 > 0.01)
                    FireDrawing.SmokePuff(painter, x, y, 1 - u, r.Range(1.1, 1.9), tint, false, 0.9);
            }
        }

        private void DrawSparks(double t, double phase, int tick)
        {
            for (int i = 0; i < 20; i++)
            {
                var lifeRandom = new PixelFxRandom(seed + 6, i, 911);
                double age = (t - lifeRandom.Range(0, Period) + Period) % Period;
                double life = lifeRandom.Range(0.5, 0.9);
                if (age >= life) continue;
                var spot = spots[i % spots.Length];
                var r = new PixelFxRandom(seed + 6, i);
                double x = spot.X + r.Range(-1.5, 1.5) + Travel(Wind + r.Range(-10, 6), Wind * 0.6, 1.2, age)
                    + Sin(age * 9 + i) * 1.2 * age;
                double y = spot.Y - 2 + Travel(-r.Range(25, 55), -18, 1.4, age);
                double k = 1 - age / life;
                if (k < 0.22 && Sin((age + i) * 40) < 0) continue;
                uint color = heat[k > 0.5 ? (Sin((age + i) * 22) > -0.2 ? 1 : 3) : k > 0.22 ? 3 : 5];
                painter.Dot(x, y, color);
                painter.Glow(x, y, 3, color, 0.32 * k);
            }
            if (phase >= 0.3) return;
            for (int i = 0; i < spots.Length; i++)
            for (int j = 0; j < 4; j++)
            {
                double a = -PI / 2 + (PixelFxRandom.At(i, j, tick) - 0.5) * 2.2;
                double d = Travel(50 + 50 * PixelFxRandom.At(i, j, 2), 0, 3, phase);
                double x = spots[i].X + Cos(a) * d, y = spots[i].Y - 2 + Sin(a) * d + 60 * phase * phase;
                painter.Dot(x, y, heat[phase < 0.12 ? 1 : 3]);
                painter.Light(x, y, heat[3], 0.4 * (1 - phase / 0.3));
            }
        }
    }
}

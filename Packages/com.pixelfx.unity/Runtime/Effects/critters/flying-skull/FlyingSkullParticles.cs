using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/flying-skull.js. See NOTICE.txt.
    internal sealed partial class FlyingSkullEffect
    {
        private void Breath(double t)
        {
            for (int i = 0; i < 9; i++)
            {
                var r = new PixelFxRandom(seed, i, 21);
                double born = 1.98 + i * 0.03, age = Wrap(t - born, Period), life = r.Range(0.25, 0.45);
                if (age >= life) continue;
                var start = At(born);
                var (x, y) = CritterMotion.Fly(start.x + r.Range(-3, 3), start.y + 11,
                    r.Range(-22, 22), r.Range(40, 75), age, -70, 3.5);
                FireDrawing.Puff(painter, x, y, 1 - age / life, r.Range(1.1, 2), r.Range(0, 100), heat);
            }
        }

        private void Smoke(double t)
        {
            int key = unchecked(seed * 7 + 1);
            swarm.Begin(t);
            for (int i = 0; i < 15; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1.7, 2.5);
                // The oldest puff can outlive one loop.
                for (; age < life; age += Period)
                {
                    var start = At(Wrap(t - age, Period));
                    var r = new PixelFxRandom(key, i);
                    var (x, y) = CritterMotion.Fly(start.x + r.Range(-6, 6), start.y - 22 - r.Range(0, 8),
                        r.Range(-5, 5), -r.Range(16, 26), age, -12, 1.2);
                    swarm.Smoke(x + Sin(age * 1.3 + r.Range(0, 6)) * 3 * age, y, age, life,
                        Mix(Hex(0x5b5566), colors[2], 0.3), r.Range(2.8, 4.4));
                }
            }
            swarm.Draw(painter);
        }

        private void Puffs(double t)
        {
            int key = unchecked(seed * 7 + 2);
            for (int i = 0; i < 40; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.18, 0.36);
                if (age >= life) continue;
                var start = At(Wrap(t - age, Period));
                var r = new PixelFxRandom(key, i);
                bool side = r.Range(0, 1) < 0.3;
                double a = side ? (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(0.9, 1.45) : r.Range(-0.8, 0.8);
                double x0 = start.x + Sin(a) * 10.5, y0 = start.y - 6 - Cos(a) * 10 - (side ? 0 : r.Range(2, 10));
                var (x, y) = CritterMotion.Fly(x0, y0, r.Range(-6, 6) + Sin(a) * 6, -r.Range(18, 34), age, -95, 3.2);
                FireDrawing.Puff(painter, x + Sin(age * 17 + r.Range(0, 6)) * 0.8, y,
                    1 - age / life, r.Range(1, 2.2), r.Range(0, 100), heat);
            }
            key = unchecked(seed * 7 + 3);
            for (int i = 0; i < 18; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 0.26) continue;
                var start = At(Wrap(t - age, Period));
                var r = new PixelFxRandom(key, i);
                double offset = r.Range(-10, 10), y0 = start.y + Top(offset) - r.Range(4, 16) * (1 - Abs(offset) / 14);
                double k = 1 - age / 0.26, x = start.x + offset + r.Range(-3, 3) * age, y = y0 - r.Range(12, 20) * age;
                double radius = r.Range(0.9, 1.7) * (0.4 + 0.6 * k);
                painter.Circle(x, y, radius + 0.6, heat[k > 0.5 ? 5 : 6]);
                if (k > 0.35) painter.Circle(x, y - 0.3, radius * 0.6, heat[k > 0.7 ? 2 : 4]);
            }
        }

        private void Embers(double t)
        {
            swarm.Begin(t);
            int key = unchecked(seed * 7 + 4);
            for (int i = 0; i < 24; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1, 2.4);
                if (age >= life) continue;
                var start = At(Wrap(t - age, Period));
                var r = new PixelFxRandom(key, i);
                double x0 = start.x + r.Range(-11, 11), y0 = start.y - r.Range(6, 24), phase = r.Range(0, 100);
                var (x, y) = CritterMotion.Fly(x0, y0, r.Range(-22, 22), -r.Range(25, 70), age, -20, 1.6);
                swarm.Ember(x + Sin(age * 2.3 + phase) * 4 * Min(1, age), y, age, life, colors[4],
                    r.Range(0, 1) < 0.3 ? 2 : 1, phase);
            }
            key = unchecked(seed * 7 + 5);
            for (int i = 0; floor && i < 5; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.9, 1.4);
                if (age >= life) continue;
                var start = At(Wrap(t - age, Period));
                var r = new PixelFxRandom(key, i);
                var b = CritterMotion.Bounce(start.x + r.Range(-6, 6), start.y - r.Range(10, 18),
                    r.Range(-28, 28), -r.Range(50, 110), age, 430, -0.5, 0.42);
                swarm.Spark(b.x, b.y, b.rest ? 0.1 : b.vx, b.rest ? 0 : b.vy, age, life, r.Range(0, 100));
            }
            swarm.Draw(painter);
        }
    }
}

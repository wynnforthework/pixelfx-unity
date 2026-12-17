using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class LightningStrikeEffect
    {
        private static readonly uint[] Stone = { Hex(0x655b7a), Hex(0x4a4263), Hex(0x342d45) };
        private readonly LightningImpact.HotSparks hot;
        private readonly PixelFxRandom emissionSeed;
        private readonly double[] elapsed = new double[Strikes.Length];
        private int struck;

        protected override void ResetEmission()
        {
            struck = -1;
            random = emissionSeed;
            Array.Clear(elapsed, 0, elapsed.Length);
            hot?.Advance(0);
        }

        protected override void Emit()
        {
            while (struck + 1 < Strikes.Length && time >= Strikes[struck + 1].Start)
            {
                struck++;
                if (hot != null) Burst(Strikes[struck].Power);
            }
            for (int i = 0; i <= struck; i++) elapsed[i] += Step;
            if (hot == null) return;
            if (struck >= 0 && time < 1.7 && Chance(6 * Step))
                Spawn(Kind.Smoke, random.Range(-8, 8), -2, random.Range(-4, 4), -random.Range(9, 17),
                    random.Range(1, 1.3), 0, random.Range(2, 3.5));
            var end = channels[channels.Length - 1];
            for (int i = 0; i < gone.Length - 1; i++)
            {
                if (gone[i] > time || gone[i] <= time - Step || PixelFxRandom.At(effectSeed, i, 6) >= 0.5) continue;
                Spawn(Kind.Mote, end[i].X, end[i].Y, random.Range(-8, 8), random.Range(6, 22),
                    random.Range(0.4, 0.8), Chance(0.5) ? colors[5] : colors[4], random.Range(0.5, 0.9));
            }
            hot.Advance(time);
        }

        private void Burst(double power)
        {
            for (int i = 0; i < Round(44 * power); i++)
            {
                double a = -PI / 2 + random.Range(-1.3, 1.3), speed = random.Range(110, 320) * (0.65 + 0.35 * power);
                Spawn(Kind.Spark, random.Range(-1.5, 1.5), -2, Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.55));
            }
            for (int i = 0; i < Round(12 * power); i++)
            {
                double a = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(70, 220);
                hot.Add(ref random, random.Range(-2, 2), -1, Cos(a) * speed, Sin(a) * speed, random.Range(0.5, 1));
            }
            for (int i = 0; i < Round(5 * power); i++)
                hot.Add(ref random, random.Range(-4, 4), -2, random.Range(-25, 25), -random.Range(30, 80),
                    random.Range(0.8, 1.5), ember: true);
            for (int i = 0; i < Round(18 * power); i++)
            {
                double a = -PI / 2 + random.Range(-1.1, 1.1), speed = random.Range(50, 190);
                Spawn(Kind.Grit, random.Range(-3, 3), -1, Cos(a) * speed, Sin(a) * speed,
                    random.Range(1, 1.5), Stone[(int)random.Range(0, Stone.Length)], Chance(0.35) ? 2 : 1);
            }
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Dust, random.Range(-3, 3), -1, Side() * random.Range(30, 110), -random.Range(4, 24),
                    random.Range(0.4, 0.8), Hex(0x6e6382), random.Range(1.5, 3));
            for (int i = 0; i < Round(4 * power); i++)
                Spawn(Kind.Smoke, random.Range(-8, 8), -4, random.Range(-10, 10), -random.Range(10, 25),
                    random.Range(1.1, 1.6), Mix(Hex(0x5b5566), colors[2], 0.3), random.Range(3, 6), random.Range(0.05, 0.25));
        }

        private void DrawLights()
        {
            for (int i = 0; i <= struck; i++)
            {
                double power = Strikes[i].Power;
                double k = 1 - elapsed[i] / 0.4;
                if (k > 0) painter.Glow(0, -50, 120 * (0.55 + 0.45 * k), colors[4], 0.55 * power * k * k);
                k = 1 - elapsed[i] / 0.1;
                if (k > 0) painter.Glow(0, -3, 24 * (0.55 + 0.45 * k), White, 0.5 * power * k * k);
            }
        }
    }
}

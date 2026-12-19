using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/spore-burst.js. See NOTICE.txt.
    internal sealed partial class SporeBurstEffect
    {
        private readonly NatureGas gas = new NatureGas(36);
        private bool grown, puffed;

        protected override void ResetEmission()
        {
            grown = puffed = false;
            lights.Reset();
            gas.Reset();
        }

        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        protected override void Emit()
        {
            if (!grown && full)
            {
                grown = true;
                for (int i = 0; i < 10; i++)
                    Spawn(Kind.Grit, Range(-4, 4), -1, Range(-50, 50), -Range(40, 120), Range(0.5, 0.8),
                        colors[Chance(0.5) ? 15 : 16]);
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Dust, Range(-4, 4), -1, Side() * Range(10, 40), -Range(4, 12), Range(0.4, 0.7),
                        colors[15], Range(2, 3));
            }
            if (full && time > Grow && time < Puff - 0.05 && Chance(0.25))
            {
                double a = Range(PI * 1.05, PI * 1.95), d = Range(20, 38), x = Cos(a) * d, y = -18 + Sin(a) * d * 0.7;
                Spawn(Kind.Streak, x, y, -x * 3, (-18 - y) * 3, Range(0.2, 0.3), colors[6]);
            }
            if (!puffed && time >= Puff)
            {
                puffed = true;
                lights.Add(0, -22, 30, White, 0.6, 0.1);
                lights.Add(0, -28, 70, colors[5], 0.55, 0.9);
                for (int i = 0; i < 30; i++)
                {
                    double a = -PI / 2 + Range(-1.1, 1.1), speed = Range(15, 95);
                    gas.Add(time, Range(-8, 8), -20 + Range(-3, 3), Cos(a) * speed * 1.3, Sin(a) * speed - 10,
                        Range(3, 5), Range(8, 14), time + Range(1.6, 2.2), Range(5, 10));
                }
                for (int i = 0; i < 6; i++)
                {
                    int side = Side();
                    gas.Add(time, side * Range(6, 12), -5, side * Range(30, 70), -Range(2, 14),
                        Range(2, 3), Range(4, 6), time + Range(0.8, 1.1), Range(4, 8));
                }
                if (full) Scatter();
            }
            if (full && puffed && time < 2.6 && Chance(0.12))
                Spawn(Kind.Flake, Range(-40, 40), -Range(30, 70), Range(-8, 8), Range(4, 14),
                    Min(Range(0.9, 1.5), Period - 0.05 - time), colors[Chance(0.5) ? 7 : 6], Range(0.6, 1.5));
            if (full && time > Sink && time < Sink + 0.4 && Chance(0.15))
                Spawn(Kind.Dust, Range(-5, 5), -1, Side() * Range(10, 30), -Range(2, 8),
                    Range(0.3, 0.5), colors[15], Range(1.5, 2.5));
            gas.Prune(time);
        }

        private void Scatter()
        {
            for (int i = 0; i < 40; i++)
            {
                double a = -PI / 2 + Range(-1.4, 1.4), speed = Range(40, 160);
                bool mote = Chance(0.5);
                double k = mote ? 0.35 : 0.7;
                Spawn(mote ? Kind.Mote : Kind.Flake, Range(-5, 5), -20, Cos(a) * speed * k, Sin(a) * speed * k,
                    Range(1, 2), colors[Integer(0, 3) switch { 0 => 7, 3 => 5, _ => 6 }], Range(0.6, 1.6));
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Star, Range(-20, 20), -Range(12, 40), 0, -6, Range(0.3, 0.6), colors[7],
                    Range(1, 2.4), Range(0.05, 0.4));
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Dust, Side() * Range(4, 10), -1, Side() * Range(30, 90), -Range(2, 10),
                    Range(0.5, 0.9), colors[3], Range(2, 3.5));
        }
    }
}

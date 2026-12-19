using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/blink-out.js. See NOTICE.txt.
    internal sealed partial class BlinkOutEffect
    {
        private sealed class Simulation : BlinkSimulation
        {
            private bool flashed, popped;

            internal Simulation(int seed, uint[] colors, bool full) : base(seed, colors, full) { }

            protected override void ResetEmission()
            {
                lights.Reset();
                flashed = popped = false;
            }

            protected override void Emit()
            {
                if (detailed && time < Flash - 0.04 && Chance(0.7)) Gather();
                if (!flashed && time >= Flash)
                {
                    flashed = true;
                    lights.Add(mx, my - 6, 54, palette[5], 0.9, 0.3);
                    lights.Add(mx, my, 26, White, 0.8, 0.1);
                }
                if (popped || time < Pop) return;
                popped = true;
                lights.Add(mx, my - 6, 58, palette[5], 0.9, 0.35);
                lights.Add(mx, my, 24, White, 0.9, 0.08);
                if (!detailed) return;
                for (int i = 0; i < 110; i++)
                {
                    double y = top + random.Range(2, height - 2);
                    int side = Side();
                    Spawn(Kind.Ember, mx + random.Range(-1, 1), y, side * random.Range(25, 105), random.Range(-70, 10),
                        random.Range(0.5, 0.95), PickColor(), Chance(0.3) ? 2 : 1);
                }
                for (int i = 0; i < 18; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(80, 240);
                    Spawn(Kind.Spark, mx, my, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.2, 0.5));
                }
                for (int i = 0; i < 14; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(20, 110), life = random.Range(0.4, 0.9);
                    int index = (int)random.Range(0, 3);
                    Spawn(i % 2 == 1 ? Kind.Star : Kind.Mote, mx, my, Cos(a) * speed, Sin(a) * speed * 0.8 - 20,
                        life, index == 0 ? White : palette[7 - index], random.Range(0.8, 1.8));
                }
            }
        }
    }
}

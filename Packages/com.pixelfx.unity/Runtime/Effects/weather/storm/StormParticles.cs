using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/storm.js and weather/_lib.js.
    // Sprite Fusion lightning and rain, MIT, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormEffect
    {
        private sealed class StormParticles : ExplosionParticles
        {
            private const int Ground = 4;
            private readonly PixelPainter surface;
            private readonly uint steam, haze;
            private bool second;

            internal StormParticles(int seed, PixelPainter painter, uint[] colors, uint[] bolt)
                : base(unchecked(seed * 13 + 5), default, 0, (White, bolt[4], bolt[3], bolt[2]))
            {
                surface = painter.Offset(0, Ground);
                steam = Mix(colors[4], bolt[3], 0.3);
                haze = bolt[2];
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                second = false;
                Burst(48, 1);
            }

            protected override void Emit()
            {
                if (second || time - Step < Second - First) return;
                second = true;
                Burst(16, 0.7);
            }

            private void Burst(int count, double power)
            {
                for (int i = 0; i < count; i++)
                {
                    double angle = -PI / 2 + random.Range(-1.35, 1.35), speed = random.Range(110, 420) * power;
                    Spawn(Kind.Spark, HitX, HitY - 1 - Ground, Cos(angle) * speed, Sin(angle) * speed,
                        random.Range(0.18, 0.6));
                }
                for (int i = 0; i < 6 * power; i++)
                {
                    int side = base.Side();
                    Spawn(Kind.Vapour, HitX + side * random.Range(2, 8), HitY - random.Range(1, 3) - Ground,
                        side * random.Range(30, 90), -random.Range(4, 16), random.Range(0.6, 1.2), steam,
                        random.Range(2.5, 4.5), random.Range(0, 0.08));
                }
            }

            internal void Draw(double age)
            {
                // Match the JS accumulated-time comparison, including its rounding at exact frame boundaries.
                int ticks = 0;
                for (double elapsed = 0; elapsed + Step <= age; elapsed += Step) ticks++;
                Advance(ticks * Step);
                DrawParticles(surface, haze: haze);
            }
        }
    }
}

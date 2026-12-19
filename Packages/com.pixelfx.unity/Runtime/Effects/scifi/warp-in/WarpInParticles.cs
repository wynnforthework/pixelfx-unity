using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/warp-in.js. Particle motion and lights derive from
    // Sprite Fusion VFX, MIT, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class WarpInEffect
    {
        private WarpInParticles particleSystem;

        private void ResetParticles()
        {
            particleSystem ??= new WarpInParticles(this);
            particleSystem.Advance(0);
        }

        private void DrawParticles(bool back) => particleSystem.Draw(back);

        private sealed class WarpInParticles : ExplosionParticles
        {
            private readonly WarpInEffect effect;
            private readonly uint[] colors;
            private int lastRow;
            private double slamLight, slamFlash, snapLight, snapFlash;

            internal WarpInParticles(WarpInEffect effect)
                : base(effect.seed, default, 0, (White, effect.colors[6], effect.colors[5], effect.colors[3]))
            {
                this.effect = effect;
                colors = effect.colors;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                lastRow = effect.bodyTop - 3;
                slamLight = slamFlash = snapLight = snapFlash = 0;
            }

            protected override void Emit()
            {
                // Spawn consumes the same RNG as emission. Preserve the order within each step.
                if (time < Slam - 0.04) Gather();
                if (time >= Slam && time - Step < Slam) Land();
                if (time >= Slam && time < Close) Fall();
                if (effect.bodyCount > 0)
                {
                    if (time > Scan0 && time < Scan1) ScanEdges();
                    if (time >= Done && time - Step < Done) Reveal();
                }
                if (time >= Snap && time - Step < Snap) Collapse();
            }

            private void Gather()
            {
                if (Chance(0.8))
                {
                    double angle = random.Range(-PI * 0.95, -PI * 0.05), distance = random.Range(30, 64);
                    double life = random.Range(0.18, 0.28), speed = distance * 3 / (Exp(3 * life) - 1);
                    double x = Cos(angle) * distance, y = Sin(angle) * distance * 0.8 - 2;
                    double length = Sqrt(x * x + (y + 2) * (y + 2));
                    Spawn(Kind.Streak, x, y, -x / length * speed, -(y + 2) / length * speed,
                        life, Chance(0.5) ? colors[6] : colors[5]);
                }
                if (Chance(0.12))
                {
                    int side = Side();
                    Spawn(Kind.Vapour, side * random.Range(30, 56), -random.Range(0, 2), -side * random.Range(40, 70),
                        -random.Range(0, 4), random.Range(0.3, 0.45), colors[5], random.Range(2, 3));
                }
            }

            private void Land()
            {
                slamLight = 0.55;
                slamFlash = 0.14;
                double w = effect.width;
                for (int i = 0; i < 34; i++)
                {
                    double angle = -PI / 2 + Side() * random.Range(0.35, 1.45), speed = random.Range(110, 270);
                    Spawn(Kind.Spark, random.Range(-w, w) * 0.6, -1, Cos(angle) * speed, Sin(angle) * speed,
                        random.Range(0.25, 0.75));
                }
                for (int i = 0; i < 18; i++)
                {
                    int side = Side();
                    Spawn(Kind.Vapour, side * random.Range(4, 18), -random.Range(0, 4), side * random.Range(40, 150),
                        -random.Range(2, 18), random.Range(0.5, 0.95), Chance(0.6) ? colors[6] : colors[5], random.Range(3, 6));
                }
                for (int i = 0; i < 10; i++)
                    Spawn(Kind.Star, random.Range(-w, w) * 1.3, -random.Range(2, 40), random.Range(-20, 20),
                        -random.Range(10, 40), random.Range(0.4, 0.8), Chance(0.5) ? White : colors[6], random.Range(1, 2.2));
            }

            private void Fall()
            {
                double w = effect.WidthAt(time);
                if (Chance(0.5))
                    Spawn(Kind.Streak, random.Range(-0.8, 0.8) * w, Top + random.Range(9, 36), 0,
                        random.Range(60, 110), random.Range(0.3, 0.45), Chance(0.5) ? White : colors[6]);
                if (Chance(0.18))
                    Spawn(Kind.Star, Side() * w * random.Range(0.8, 1.3), -random.Range(4, 70), 0,
                        -random.Range(5, 20), random.Range(0.3, 0.6), colors[6], random.Range(0.6, 1.8));
                if (Chance(0.1))
                {
                    int side = Side();
                    Spawn(Kind.Vapour, side * random.Range(8, 16), -random.Range(0, 3), side * random.Range(20, 50),
                        -random.Range(2, 8), random.Range(0.5, 0.8), colors[5], random.Range(2.5, 4));
                }
            }

            private void ScanEdges()
            {
                int y = effect.ScanRow(time);
                if (y == lastRow) return;
                lastRow = y;
                if (!effect.TryRow(y, out int left, out int right) || !Chance(0.7)) return;
                for (int side = -1; side <= 1; side += 2)
                    if (Chance(0.6))
                        Spawn(Kind.Mote, side < 0 ? left : right + 1, y, side * random.Range(40, 90),
                            random.Range(-20, 10), random.Range(0.15, 0.3), Chance(0.5) ? White : colors[6], 0.6);
            }

            private void Reveal()
            {
                for (int i = 0; i < 6; i++)
                {
                    var pixel = effect.body[(int)random.Range(0, effect.bodyCount)];
                    Spawn(Kind.Star, pixel.X + 0.5, pixel.Y + 0.5, random.Range(-6, 6), -random.Range(6, 20),
                        random.Range(0.4, 0.8), Chance(0.5) ? White : colors[6], random.Range(1, 2));
                }
            }

            private void Collapse()
            {
                snapLight = 0.25;
                snapFlash = 0.08;
                for (int i = 0; i < 22; i++)
                {
                    double angle = -PI / 2 + random.Range(-1.4, 1.4), speed = random.Range(90, 260);
                    Spawn(Kind.Spark, random.Range(-2, 2), -1, Cos(angle) * speed, Sin(angle) * speed,
                        random.Range(0.2, 0.6));
                }
                for (int i = 0; i < 12; i++)
                    Spawn(Kind.Star, random.Range(-16, 16), -random.Range(0, 46), random.Range(-10, 10),
                        -random.Range(8, 26), random.Range(0.5, 0.9), Chance(0.5) ? White : colors[6], random.Range(0.6, 1.8));
                for (int i = 0; i < 18; i++)
                    Spawn(Chance(0.6) ? Kind.Star : Kind.Mote, random.Range(-6, 6), -random.Range(10, 100),
                        random.Range(-6, 6), -random.Range(14, 40), random.Range(0.5, 0.75),
                        Chance(0.4) ? White : Chance(0.5) ? colors[6] : colors[5], random.Range(0.5, 1.4), random.Range(0, 0.25));
            }

            protected override void AfterParticles()
            {
                slamLight -= Step;
                slamFlash -= Step;
                snapLight -= Step;
                snapFlash -= Step;
            }

            internal void Draw(bool back)
            {
                DrawParticles(effect.painter, back, haze: colors[5]);
                if (back) return;
                Light(-40, 120, colors[4], 1, slamLight / 0.55);
                Light(-10, 44, White, 0.9, slamFlash / 0.14);
                Light(-1, 32, colors[4], 0.5, snapLight / 0.25);
                Light(-1, 10, White, 0.5, snapFlash / 0.08);
            }

            private void Light(double y, double radius, uint color, double strength, double remaining)
            {
                if (remaining > 0)
                    effect.painter.Glow(0, y, radius * (0.55 + 0.45 * remaining), color, strength * remaining * remaining);
            }
        }
    }
}

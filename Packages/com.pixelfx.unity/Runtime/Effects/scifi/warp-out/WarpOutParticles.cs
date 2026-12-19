using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class WarpOutEffect
    {
        private sealed partial class Simulation
        {
            private double flashLight, flashCore, liftLight;

            protected override void Emit()
            {
                // Simplified skips the decorative particles but consumes their random draws.
                // Otherwise the same actor would break up differently across quality levels.
                if (time < Flash - 0.05 && Chance(0.7))
                {
                    double a = random.Range(0, Tau), d = random.Range(26, 48), life = random.Range(0.16, 0.26);
                    double speed = d * 3 / (Exp(3 * life) - 1);
                    uint ink = Chance(0.5) ? colors[6] : colors[5];
                    if (full)
                        Spawn(Kind.Streak, Cos(a) * d, -19 + Sin(a) * d * 0.8, -Cos(a) * speed, -Sin(a) * speed * 0.8, life, ink);
                    else random.Range(0, 1);
                }
                if (time >= Flash && time - Step < Flash)
                {
                    flashLight = 0.5;
                    flashCore = 0.12;
                    for (int i = 0; i < 14; i++)
                    {
                        double x = random.Range(-14, 14), y = -random.Range(2, 40);
                        double vx = random.Range(-20, 20), vy = -random.Range(10, 40), life = random.Range(0.3, 0.6);
                        uint ink = Chance(0.5) ? White : colors[6];
                        double size = random.Range(0.8, 1.8);
                        if (full) Spawn(Kind.Star, x, y, vx, vy, life, ink, size);
                        else random.Range(0, 1);
                    }
                }
                if (time >= BreakStart && remaining > 0) UpdateFragments();
                if (time >= Lift && time - Step < Lift)
                {
                    liftLight = 0.3;
                    if (!full) return;
                    for (int i = 0; i < 22; i++)
                    {
                        double angle = -PI / 2 + random.Range(-1.4, 1.4), speed = random.Range(80, 220);
                        Spawn(Kind.Spark, random.Range(-3, 3), -1, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.2, 0.55));
                    }
                    for (int i = 0; i < 16; i++)
                        Spawn(Kind.Star, random.Range(-10, 10), -random.Range(4, 70), random.Range(-6, 6),
                            -random.Range(10, 30), random.Range(0.5, 0.95), Chance(0.4) ? White : colors[6],
                            random.Range(0.6, 1.6), random.Range(0, 0.3));
                }
            }

            protected override void AfterParticles()
            {
                flashLight -= Step;
                flashCore -= Step;
                liftLight -= Step;
            }

            internal void Draw()
            {
                if (time < Flash) DrawCharge();
                else if (remaining > 0) DrawBreakup();
                if (time >= Flash && time < Flash + 0.12)
                    ExplosionDrawing.Sparkle(painter, 0, -20, 10 * (1 - (time - Flash) / 0.12), colors[6], colors[5], 0.6);
                if (full) DrawParticles(painter, false);
                Light(-20, 80, colors[4], 0.9, flashLight / 0.5);
                Light(-20, 30, White, 0.8, flashCore / 0.12);
                Light(-2, 40, colors[4], 0.7, liftLight / 0.3);
            }

            private void Light(double y, double radius, uint ink, double power, double k)
            {
                if (k > 0) painter.Glow(0, y, radius * (0.55 + 0.45 * k), ink, power * k * k);
            }
        }
    }
}

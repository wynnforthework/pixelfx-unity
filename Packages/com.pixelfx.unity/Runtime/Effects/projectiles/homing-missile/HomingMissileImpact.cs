using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class HomingMissileEffect
    {
        private void Blast()
        {
            const double y = -6;
            for (int i = 0; i < 26; i++)
            {
                double a = random.Range(0, Tau), d = random.Range(0, 6), speed = random.Range(30, 170);
                Spawn(Kind.Fire, Cos(a) * d, y + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.75 - 40,
                    random.Range(0.45, 0.95), size: random.Range(3.2, 6.5));
            }
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Fire, random.Range(-3, 3), y, random.Range(-10, 10), -random.Range(90, 150),
                    random.Range(0.7, 1.1), 0, random.Range(4, 5.5), random.Range(0, 0.08));
            for (int i = 0; i < 70; i++)
            {
                double a = random.Range(PI + 0.12, Tau - 0.12), speed = random.Range(110, 280);
                Spawn(Kind.Spark, 0, y, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.2, 0.65));
            }
            for (int i = 0; i < 22; i++)
            {
                double a = random.Range(PI, Tau), speed = random.Range(30, 110);
                Spawn(Kind.Ember, Cos(a) * 4, y + Sin(a) * 4, Cos(a) * speed, Sin(a) * speed - 50,
                    random.Range(0.9, 1.6), fire[4]);
            }
            for (int i = 0; i < rocks.Length; i++)
                rocks[i] = new Rock
                {
                    X = random.Range(-5, 5), Y = -2, Vx = random.Range(-110, 110), Vy = -random.Range(140, 290),
                    Life = random.Range(1.5, 2.2), Angle = random.Range(0, Tau), Spin = random.Range(-16, 16),
                    Size = Floor(random.Range(1, 3))
                };
            for (int i = 0; i < 60; i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.55;
                double speed = random.Range(80, 220) * (1 - 0.4 * Abs(u)), life = random.Range(1, 1.8);
                int shade = (int)random.Range(0, 4);
                Spawn(Kind.Grit, u * 4, -1, Cos(a) * speed, Sin(a) * speed, life,
                    shade == 0 ? stone.Light : shade == 3 ? stone.Shade : stone.Body, Chance(0.4) ? 2 : 1);
            }
            smoke.Blast(ref random);
        }

        protected override void AdvanceRocks()
        {
            if (!hit) return;
            // The missile emits dust from chunks that came to rest on the previous tick.
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var rock = ref rocks[i];
                if (rock.Rest && !rock.Dusted)
                {
                    rock.Dusted = true;
                    for (int j = 0; j < 2; j++)
                        Spawn(Kind.Dust, rock.X + random.Range(-1, 1), -0.5, Side() * random.Range(8, 30),
                            -random.Range(2, 14), random.Range(0.3, 0.6), stone.Dust, random.Range(1.2, 2.2));
                }
                AdvanceRock(ref rock, 0.4, 0.3);
            }
        }

        private void Scorch(double age)
        {
            double u = Clamp((age + Flight - 2.8) / 0.8, 0, 1);
            double fade = 1 - u * u * (3 - 2 * u);
            if (fade <= 0) return;
            double radius = 16 * Min(1, age / 0.06), cooling = Pow(Max(0, 1 - age / 1.4), 1.4);
            for (int y = 0; y <= 2; y++)
            for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
            {
                double dx = (x + 0.5) / radius, dy = (y + 0.5) / 4;
                double d = Sqrt(dx * dx + dy * dy);
                if (d > 1) continue;
                double heat = cooling * (1.25 - d) - PixelFxRandom.At(x * 31 + y, 3) * 0.35;
                uint ink = heat > 0.06 ? fire[Clamp(Round(heat * 8), 1, 8)] : Hex(d < 0.5 ? 0x0d0a12u : 0x17121du);
                painter.Dot(x, y, ink, fade);
            }
        }

        private void Wave(double age, bool back) =>
            ExplosionDrawing.Wave(painter, age / 0.45, 60, 4, (stone.Body, stone.Light, fire[4], fire[7]), 1.15, back);

        private void Flash(double age)
        {
            if (age < 0.07)
            {
                double r = 14 * (0.8 + 0.2 * (1 - age / 0.07));
                painter.Circle(0, -6, r + 1.2, fire[3]);
                painter.Circle(0, -6, r, age < 0.035 ? fire[7] : fire[6]);
                painter.Circle(0, -6, r * 0.6, age < 0.035 ? White : fire[7]);
            }
            if (age >= 0.3) return;
            double k = 1 - age / 0.3, radius = 8 + 30 * (1 - Pow(k, 3));
            double inner = radius - Max(1, 2.5 * k + 0.4);
            painter.Shade(-radius, -6 - radius, radius, -6 + radius,
                (radius, low: inner * inner, ink: fire[5], alpha: Min(1, k * 1.6)), static (x, y, s) =>
                {
                    double dy = y + 6, d = x * x + dy * dy;
                    if (d < s.low || d > s.radius * s.radius || dy * s.radius > 6 * Sqrt(d)) return default;
                    return (s.ink, s.alpha);
                });
        }
    }
}

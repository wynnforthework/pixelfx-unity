using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/thorns.js. See NOTICE.txt.
    internal sealed partial class ThornsEffect
    {
        protected override void ResetEmission()
        {
            lights.Reset();
            chipCount = 0;
            for (int i = 0; i < thorns.Length; i++)
            {
                double k = (double)i / (thorns.Length - 1), h = 12 + 36 * k + Range(-1.5, 1.5);
                thorns[i] = new Thorn {
                    X = 10 + i * (104.0 / (thorns.Length - 1)) + Range(-3, 3), Height = h, Width = 6 + 9 * k,
                    Lean = Range(-1, 1.5) + k * 2, Hook = h * Range(0.14, 0.22), At = 0.12 + i * 0.075,
                    Sink = 1.45 + i * 0.06, Seed = Integer(1, 999)
                };
            }
        }

        private void Scatter(double x, double scale, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double a = -PI / 2 + Range(-1.1, 1.1), v = Range(60, 210) * scale;
                ref var chip = ref rocks[chipCount];
                chip = new Rock { X = x + Range(-3, 3), Y = -1, Vx = Cos(a) * v, Vy = Sin(a) * v,
                    Angle = Range(0, Tau), Spin = Range(-15, 15), Size = Range(1.3, 2.6) * Sqrt(scale) };
                corners[chipCount] = NatureStone.Shape(ref random, shapes[chipCount]);
                chip.Life = Min(Range(0.7, 1.1), Period - 0.05 - time);
                chipCount++;
            }
        }

        protected override void Emit()
        {
            for (int i = 0; i < thorns.Length; i++)
            {
                ref var s = ref thorns[i];
                double k = s.Height / 48;
                if (!s.Up && time >= s.At)
                {
                    s.Up = true;
                    lights.Add(s.X, -s.Height * 0.5, 18 + 18 * k, White, 0.45, 0.08);
                    lights.Add(s.X, -s.Height * 0.4, 26 + 26 * k, colors[10], 0.45, 0.4);
                    if (full) Emerge(s, k);
                }
                if (!full) continue;
                if (!s.Down && time >= s.Sink)
                {
                    s.Down = true;
                    Scatter(s.X, 0.35, 2 + Round(2 * k));
                    for (int j = 0; j < 3 + 3 * k; j++)
                        Spawn(Kind.Dust, s.X + Range(-s.Width / 2, s.Width / 2), -Range(0, 3),
                            Side() * Range(15, 50), -Range(2, 10), Min(Range(0.4, 0.7), Period - 0.05 - time),
                            soil[5], Range(2, 4));
                }
                if (s.Up && !s.Down && time > s.At + 0.2 && Chance(0.05))
                    Spawn(Kind.Star, s.X + s.Lean * 0.5 - s.Width * 0.15, -s.Height * Range(0.3, 0.8), 0, -3,
                        Range(0.25, 0.45), colors[7], Range(0.8, 1.8));
            }
        }

        private void Emerge(Thorn s, double k)
        {
            Scatter(s.X, 0.6 + 0.6 * k, 3 + Round(5 * k));
            for (int i = 0; i < 10 + 18 * k; i++)
            {
                double a = -PI / 2 + Range(-1, 1), v = Range(60, 230) * (0.6 + 0.6 * k);
                Spawn(Kind.Grit, s.X + Range(-s.Width / 3, s.Width / 3), -1, Cos(a) * v, Sin(a) * v,
                    Range(0.6, 1.1), soil[5 - Integer(0, 2)], Chance(0.3) ? 2 : 1);
            }
            for (int i = 0; i < 3 + 5 * k; i++)
                Spawn(Kind.Smoke, s.X + Range(-4, 4), -Range(1, 4), Side() * Range(20, 80),
                    -Range(5, 25), Range(0.7, 1.2), soil[5], Range(3, 5.5) * (0.6 + 0.5 * k));
            for (int i = 0; i < 2 + 3 * k; i++)
                Spawn(Kind.Star, s.X + s.Hook * 0.8 + Range(-3, 3), -s.Height * Range(0.5, 1),
                    Range(-10, 10), -Range(5, 20), Range(0.3, 0.6), colors[11], Range(0.8, 2), Range(0, 0.12));
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Mote, s.X + Range(-3, 3), -Range(2, s.Height * 0.6), Range(-20, 20),
                    -Range(30, 70), Range(0.4, 0.8), colors[11], 0.7);
        }

        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        protected override void AdvanceRocks()
        {
            for (int i = 0; i < chipCount; i++)
            {
                ref var c = ref rocks[i];
                if (c.Life <= 0 || (c.Life -= Step) <= 0) continue;
                c.Vy += Gravity * Step;
                c.X += c.Vx * Step;
                c.Y += c.Vy * Step;
                c.Angle += c.Spin * Step;
                if (c.Y <= 0 || c.Vy <= 0) continue;
                c.Y = 0;
                if (c.Vy > 120)
                {
                    c.Vy *= -0.3;
                    c.Vx *= 0.6;
                    c.Spin *= 0.5;
                }
                else c.Vx = c.Vy = c.Spin = 0;
            }
        }
    }
}

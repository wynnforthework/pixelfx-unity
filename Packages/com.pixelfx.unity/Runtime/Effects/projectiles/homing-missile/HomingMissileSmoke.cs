using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class HomingMissileEffect
    {
        // Merge the delayed blast column, ground dust and suspended exhaust before shading.
        private sealed class MissileSmoke
        {
            private struct Puff
            {
                internal double X, Y, Vx, Vy, StartRadius, EndRadius, Life, Age, Seed, Delay;
                internal double Alpha, Brightness, Warm, RiseSpeed, Drag, Grow;
            }

            // The flight path is bounded by its control polygon, plus 36 launch and blast puffs.
            private const int Capacity = 256;
            private readonly Puff[] puffs = new Puff[Capacity];
            private readonly ProjectileSmokeCloud cloud = new ProjectileSmokeCloud(Capacity);
            private readonly uint[] smoke, warm;
            private int count;

            internal MissileSmoke(uint[] fire, uint[] smoke)
            {
                this.smoke = smoke;
                warm = new[] { smoke[0], Mix(fire[1], smoke[1], 0.5), Mix(fire[2], smoke[2], 0.4),
                    fire[3], fire[4], fire[6], fire[7] };
            }

            private void Add(ref PixelFxRandom rng, double x, double y, double vx, double vy,
                double start, double end, double life, double warmth, double rise,
                double alpha = 0.5, double brightness = 0.85, double drag = 2.5, double grow = 2, double delay = 0)
            {
                puffs[count++] = new Puff
                {
                    X = x, Y = y, Vx = vx, Vy = vy, StartRadius = start, EndRadius = end, Life = life,
                    Warm = warmth, RiseSpeed = rise, Alpha = alpha, Brightness = brightness,
                    Drag = drag, Grow = grow, Delay = delay, Seed = rng.Range(0, 100)
                };
            }

            internal void Launch(ref PixelFxRandom rng)
            {
                count = 0;
                for (int i = 0; i < 6; i++)
                    Add(ref rng, -128, -20, rng.Range(-30, 20), rng.Range(-10, 15),
                        2, rng.Range(5, 7.5), rng.Range(1.2, 1.8), 1, 8, alpha: 0.6);
            }

            internal void Trail(ref PixelFxRandom rng, double x, double y, double cx, double cy) =>
                Add(ref rng, x - cx * 7 + rng.Range(-0.6, 0.6), y - cy * 7 + rng.Range(-0.6, 0.6),
                    -cx * rng.Range(10, 30) + rng.Range(-6, 6), -cy * rng.Range(10, 30) + rng.Range(-6, 6),
                    1.4, rng.Range(3.5, 6), rng.Range(1.5, 2.3), 0.8, 4, brightness: 0.9, drag: 3, grow: 1.2);

            internal void Blast(ref PixelFxRandom rng)
            {
                for (int i = 0; i < 18; i++)
                {
                    double a = rng.Range(PI * 1.15, PI * 1.85), speed = rng.Range(20, 90);
                    Add(ref rng, Cos(a) * 4, -6 + Sin(a) * 4, Cos(a) * speed * 0.7, Sin(a) * speed - 45 * (i / 18.0),
                        3, rng.Range(8, 14), rng.Range(1.7, 2.2), 1, 30 + i * 2, alpha: 0.62,
                        brightness: 0.88, drag: 1.8, delay: rng.Range(0.05, 0.35));
                }
                for (int i = 0; i < 12; i++)
                {
                    int side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                    Add(ref rng, side * rng.Range(0, 6), -3, side * rng.Range(60, 150), -rng.Range(3, 12),
                        2.5, rng.Range(6, 9), rng.Range(1.1, 1.7), 0.3, 6, brightness: 0.75, drag: 3);
                }
            }

            internal void Advance(double time)
            {
                for (int i = 0; i < count; i++)
                {
                    ref var p = ref puffs[i];
                    if (p.Delay > 0) { p.Delay -= Step; continue; }
                    if ((p.Age += Step) >= p.Life) continue;
                    p.Vy -= p.RiseSpeed * Step;
                    p.Vx += Sin(time * 1.3 + p.Seed) * 8 * Step;
                    p.Vx -= p.Vx * p.Drag * Step;
                    p.Vy -= p.Vy * p.Drag * Step;
                    p.X += p.Vx * Step;
                    p.Y += p.Vy * Step;
                }
            }

            internal void Draw(PixelPainter painter)
            {
                cloud.Clear();
                for (int i = 0; i < count; i++)
                {
                    ref readonly var p = ref puffs[i];
                    if (p.Delay > 0 || p.Age >= p.Life) continue;
                    double k = p.Age / p.Life, warmth = p.Warm * Exp(-p.Age * 5);
                    cloud.Add(p.X, p.Y, p.StartRadius + (p.EndRadius - p.StartRadius) * (1 - Exp(-p.Grow * p.Age)),
                        p.Alpha * Min(1, p.Age * 30) * Pow(1 - k, 1.3), p.Brightness * (1 - k * 0.5), warmth);
                }
                cloud.Draw(painter, smoke, warm, 1.4, 0.82, 1.4);
            }
        }
    }
}

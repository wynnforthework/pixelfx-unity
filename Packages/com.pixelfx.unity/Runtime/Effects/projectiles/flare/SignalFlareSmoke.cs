using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SignalFlareEffect
    {
        // The rising trail and the suspended star share a single smoke volume.
        private sealed class FlareSmoke
        {
            private struct Puff
            {
                internal double X, Y, Vx, Vy, StartRadius, EndRadius, Life, Age, Seed;
                internal double Alpha, Brightness, Warm, RiseSpeed, Drag, Grow;
            }

            // Up to 5 launch + 124 trail + 10 burst + one per burn tick (372).
            private const int Capacity = 512;
            private readonly Puff[] puffs = new Puff[Capacity];
            private readonly ProjectileSmokeCloud cloud = new ProjectileSmokeCloud(Capacity);
            private readonly uint[] smoke, warm;
            private int count;

            internal FlareSmoke(uint[] fire, uint[] smoke)
            {
                this.smoke = smoke;
                warm = new[] { fire[0], fire[1], Mix(fire[2], smoke[2], 0.45), Mix(fire[3], smoke[3], 0.35),
                    fire[4], fire[5], fire[6] };
            }

            private void Add(ref PixelFxRandom rng, double x, double y, double vx, double vy,
                double start, double end, double life, double warmth, double rise,
                double alpha = 0.5, double brightness = 0.85, double drag = 2.5, double grow = 2)
            {
                puffs[count++] = new Puff
                {
                    X = x, Y = y, Vx = vx, Vy = vy, StartRadius = start, EndRadius = end, Life = life,
                    Warm = warmth, RiseSpeed = rise, Alpha = alpha, Brightness = brightness,
                    Drag = drag, Grow = grow, Seed = rng.Range(0, 100)
                };
            }

            internal void Launch(ref PixelFxRandom rng)
            {
                count = 0;
                for (int i = 0; i < 5; i++)
                    Add(ref rng, rng.Range(-3, 3), -2, rng.Range(-25, 25), -rng.Range(5, 20),
                        2, rng.Range(4, 6), rng.Range(1, 1.6), 0.8, 6);
            }

            internal void Trail(ref PixelFxRandom rng, double x, double y) =>
                Add(ref rng, x + rng.Range(-0.6, 0.6), y + 4, rng.Range(-6, 6), rng.Range(0, 8),
                    1.3, rng.Range(3, 4.8), rng.Range(1.4, 2.1), 0.9, 3, brightness: 0.95, drag: 2, grow: 1.4);

            internal void Burst(ref PixelFxRandom rng, double x, double y)
            {
                for (int i = 0; i < 10; i++)
                    Add(ref rng, x + rng.Range(-3, 3), y + rng.Range(-3, 3), rng.Range(-40, 40), rng.Range(-40, 10),
                        2.5, rng.Range(6, 9), rng.Range(1.6, 2.4), 1, 10, alpha: 0.55);
            }

            internal void Plume(ref PixelFxRandom rng, double x, double y, double k) =>
                Add(ref rng, x + rng.Range(-1.5, 1.5), y - 2, rng.Range(-8, 8), -rng.Range(15, 30),
                    2, rng.Range(6, 10), rng.Range(1.6, 2.4) * (1 - 0.4 * k), 1, 14, drag: 1.6, grow: 1.2);

            internal void Advance(double time)
            {
                for (int i = 0; i < count; i++)
                {
                    ref var p = ref puffs[i];
                    if ((p.Age += Step) >= p.Life) continue;
                    p.Vy -= p.RiseSpeed * Step;
                    p.Vx += Sin(time * 1.3 + p.Seed) * 8 * Step;
                    p.Vx -= p.Vx * p.Drag * Step;
                    p.Vy -= p.Vy * p.Drag * Step;
                    p.X += p.Vx * Step;
                    p.Y += p.Vy * Step;
                }
            }

            internal void Draw(PixelPainter painter, double x, double y, double light)
            {
                cloud.Clear();
                for (int i = 0; i < count; i++)
                {
                    ref readonly var p = ref puffs[i];
                    if (p.Age >= p.Life) continue;
                    double k = p.Age / p.Life, warmth = p.Warm * Exp(-p.Age * 5);
                    if (light > 0)
                    {
                        double dx = p.X - x, dy = p.Y - y;
                        warmth = Max(warmth, light * Exp(-Sqrt(dx * dx + dy * dy) / 26));
                    }
                    cloud.Add(p.X, p.Y, p.StartRadius + (p.EndRadius - p.StartRadius) * (1 - Exp(-p.Grow * p.Age)),
                        p.Alpha * Min(1, p.Age * 30) * Pow(1 - k, 1.3), p.Brightness * (1 - k * 0.5), warmth);
                }
                cloud.Draw(painter, smoke, warm, 1.4, 0.8, 1.3);
            }
        }
    }
}

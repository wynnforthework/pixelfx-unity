using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class CannonShotEffect
    {
        // Patch PixelFX projectiles/_lib.js Smoke. Merge the muzzle cloud and the
        // finer trail before shading so the two plumes share a single silhouette.
        private sealed class GunSmoke
        {
            private struct Puff
            {
                internal double X, Y, Vx, Vy, StartRadius, EndRadius, Life, Age, Delay, Seed;
                internal double Alpha, Brightness, Drag, Rise, Grow, Curl, Warm;
            }

            private readonly ProjectileSmokeCloud cloud = new ProjectileSmokeCloud();
            private readonly uint[] smoke, warm;
            // 34 muzzle puffs plus one wisp per two pixels along the fixed arc.
            private readonly Puff[] puffs = new Puff[112];
            private int count;

            internal GunSmoke(uint[] fire, uint[] smoke)
            {
                this.smoke = smoke;
                warm = new[] { smoke[0], Mix(fire[1], smoke[1], 0.5), Mix(fire[2], smoke[2], 0.45),
                    fire[3], fire[4], fire[6], fire[7] };
            }

            internal void Reset(ref PixelFxRandom rng, double muzzleY)
            {
                count = 34;
                for (int i = 0; i < count; i++)
                {
                    double a = Angle + rng.Range(-0.4, 0.35), speed = rng.Range(40, 260) * (i < 12 ? 1.1 : 0.75);
                    puffs[i] = new Puff
                    {
                        X = 6 + rng.Range(0, 6), Y = muzzleY + rng.Range(-2, 2),
                        Vx = Cos(a) * speed, Vy = Sin(a) * speed,
                        StartRadius = rng.Range(3, 4.5), EndRadius = rng.Range(9, 16),
                        Life = rng.Range(2.7, 3.5), Alpha = rng.Range(0.6, 0.75), Brightness = rng.Range(0.9, 1),
                        Drag = rng.Range(2.2, 3.2), Rise = rng.Range(7, 13), Grow = rng.Range(1.5, 2.4),
                        Curl = rng.Range(-1.2, 0.4), Warm = 1, Delay = rng.Range(0, 0.05), Seed = rng.Range(0, 100)
                    };
                }
            }

            internal void AddTrail(ref PixelFxRandom rng, double x, double y, double vy, double t)
            {
                puffs[count++] = new Puff
                {
                    X = x, Y = y, Vx = -VelocityX * 0.04, Vy = -vy * 0.04,
                    StartRadius = 1, EndRadius = rng.Range(2.5, 3.6) * (1 - t), Life = rng.Range(0.7, 1.1),
                    Alpha = 0.5 * (1 - t), Brightness = 0.95, Drag = 2, Rise = 5, Grow = 2, Seed = rng.Range(0, 100)
                };
            }

            internal void Advance(double time)
            {
                for (int i = 0; i < count; i++)
                {
                    ref var p = ref puffs[i];
                    if (p.Delay > 0) { p.Delay -= Step; continue; }
                    if ((p.Age += Step) >= p.Life) continue;
                    if (p.Curl != 0)
                    {
                        double c = Cos(p.Curl * Step), s = Sin(p.Curl * Step), vx = p.Vx;
                        p.Vx = vx * c - p.Vy * s;
                        p.Vy = vx * s + p.Vy * c;
                    }
                    p.Vy -= p.Rise * Step;
                    p.Vx += Sin(time * 1.3 + p.Seed) * 8 * Step;
                    p.Vx -= p.Vx * p.Drag * Step;
                    p.Vy -= p.Vy * p.Drag * Step;
                    p.X += p.Vx * Step;
                    p.Y += p.Vy * Step;
                }
            }

            internal void Draw(PixelPainter painter, double pop)
            {
                cloud.Clear();
                for (int i = 0; i < count; i++)
                {
                    ref readonly var p = ref puffs[i];
                    if (p.Delay > 0 || p.Age >= p.Life) continue;
                    double k = p.Age / p.Life;
                    cloud.Add(p.X, p.Y, p.StartRadius + (p.EndRadius - p.StartRadius) * (1 - Exp(-p.Grow * p.Age)),
                        p.Alpha * Min(1, p.Age * 30) * Pow(1 - k, 1.3), p.Brightness * (1 - k * 0.5),
                        p.Warm * Exp(-p.Age * 5) * (0.2 + pop * 1.3));
                }
                cloud.Draw(painter, smoke, warm, 1.35, 0.86, 1.3);
            }
        }
    }
}

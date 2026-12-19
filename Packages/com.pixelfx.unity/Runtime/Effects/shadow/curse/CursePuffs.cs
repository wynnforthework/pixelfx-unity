using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/_lib.js. Pull and flames adapted from Sprite Fusion
    // black-hole, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CurseEffect
    {
        private sealed partial class CurseParticles
        {
            private static void Attract(List<Particle> list, double force, double reach, double swirl,
                double inner, double limit)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var q = list[i];
                    double dx = -q.X, dy = SkullY - q.Y, d2 = dx * dx + dy * dy;
                    if (d2 > reach * reach) continue;
                    double distance = Sqrt(d2);
                    if (distance < inner)
                    {
                        list.RemoveAt(i);
                        continue;
                    }
                    double acceleration = force / (d2 + inner * inner) * Min(1, (reach - distance) / (reach * 0.25)) * Step;
                    double ux = dx / distance, uy = dy / distance;
                    q.Vx += (ux - uy * swirl) * acceleration;
                    q.Vy += (uy + ux * swirl) * acceleration;
                    double drag = Min(0.2, (1 - distance / reach) * 1.6 * Step);
                    q.Vx -= q.Vx * drag;
                    q.Vy -= q.Vy * drag;
                    double speed = Sqrt(q.Vx * q.Vx + q.Vy * q.Vy);
                    if (speed > limit)
                    {
                        q.Vx *= limit / speed;
                        q.Vy *= limit / speed;
                    }
                    list[i] = q;
                }
            }

            private void Puff(Kind kind, double x, double y, double vx, double vy, double life, double size,
                double delay = 0)
            {
                puffs.Add(new Particle
                {
                    Kind = kind, X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life,
                    Size = size, Delay = delay, Seed = random.Range(0, 100)
                });
            }

            protected override void AfterParticles()
            {
                for (int i = puffs.Count - 1; i >= 0; i--)
                {
                    var q = puffs[i];
                    if (q.Delay > 0)
                    {
                        q.Delay -= Step;
                        puffs[i] = q;
                        continue;
                    }
                    if ((q.Life -= Step) <= 0)
                    {
                        puffs.RemoveAt(i);
                        continue;
                    }
                    bool fire = q.Kind == Kind.Fire;
                    q.Vy -= (fire ? 95 : 18) * Step;
                    q.Vx += Sin(time * (fire ? 17 : 1.3) + q.Seed) * (fire ? 30 : 8) * Step;
                    q.Vx -= q.Vx * (fire ? 5 : 1.6) * Step;
                    q.Vy -= q.Vy * (fire ? 3.2 : 1.3) * Step;
                    q.X += q.Vx * Step;
                    q.Y += q.Vy * Step;
                    if (!fire && q.Y > -q.Size * 0.6)
                    {
                        q.Y = -q.Size * 0.6;
                        q.Vy = Min(0, q.Vy);
                        q.Vx *= 1 - 2 * Step;
                    }
                    puffs[i] = q;
                }
            }

            private void DrawSoot(PixelPainter p, bool dust)
            {
                Kind kind = dust ? Kind.Dust : Kind.Smoke;
                uint fresh = dust ? Mix(bones[2], bones[1], 0.4) : Mix(colors[3], colors[2], 0.5);
                uint old = dust ? Mix(bones[1], bones[0], 0.5) : Mix(colors[1], colors[0], 0.3);
                uint cap = dust ? bones[3] : Mix(colors[4], colors[2], 0.5);
                double light = dust ? 0 : stamped && !broken ? 0.8 : 0.3;
                foreach (var q in puffs)
                {
                    if (q.Kind != kind || q.Delay > 0) continue;
                    double k = q.Life / q.MaxLife, age = 1 - k;
                    double r = q.Size * (0.65 + Min(1, age * 2.5) * 0.45 + age * 0.45);
                    double alpha = Min(1, age * 10) * Min(1, k * 2.2) * 0.72;
                    SmokeBody(p, q.X, q.Y + r * 0.06, r, Mix(fresh, old, age), alpha);
                    if (light < 0.5)
                        p.SoftDisc(q.X - r * 0.2, q.Y - r * 0.32, r * 0.48, cap,
                            alpha * 0.32 * (1 - age * 0.7) * (1 - light * 2), 0);
                    if (dust) continue;
                    double dx = -q.X, dy = SkullY - q.Y, distance = Sqrt(dx * dx + dy * dy);
                    if (distance == 0) distance = 1;
                    double lit = light * Min(1, Max(0, 1.3 - distance / 50)) * alpha;
                    if (lit <= 0.02) continue;
                    double ux = dx / distance, uy = dy / distance;
                    p.SoftDisc(q.X + ux * r * 0.26, q.Y + uy * r * 0.26, r * 0.72, colors[4], lit * 0.55, 0);
                    p.SoftDisc(q.X + ux * r * 0.5, q.Y + uy * r * 0.5, r * 0.46, colors[5], lit * 0.5, 0);
                    if (r > 3)
                        p.SoftDisc(q.X + ux * r * 0.68, q.Y + uy * r * 0.68, r * 0.24, colors[6], lit * 0.4, 0);
                }
            }

            // Blend the core and rim in one pass to keep the source's alpha rounding.
            private static void SmokeBody(PixelPainter p, double x, double y, double radius, uint color, double alpha)
            {
                double edge = alpha * 0.5, core = 1 - (1 - edge) * (1 - alpha * 0.62);
                int right = (int)Ceiling(x + radius), bottom = (int)Ceiling(y + radius);
                for (int row = (int)Floor(y - radius); row < bottom; row++)
                for (int col = (int)Floor(x - radius); col < right; col++)
                {
                    double dx = col + 0.5 - x, dy = row + 0.5 - y, d2 = dx * dx + dy * dy;
                    if (d2 <= radius * radius)
                        p.BlendPixel(col, row, color, Sqrt(d2) / radius < 0.72 ? core : edge);
                }
            }

            private void DrawFlames(PixelPainter p)
            {
                foreach (var q in puffs)
                {
                    if (q.Kind != Kind.Fire) continue;
                    double k = q.Life / q.MaxLife, age = 1 - k;
                    int index = Min(7, (int)Floor((Pow(age, 0.62) + q.Seed % 1 * 0.1) * 8));
                    if (index < 6)
                    {
                        FireDrawing.Puff(p, q.X, q.Y, k, q.Size, q.Seed, flame, 0.2);
                        continue;
                    }
                    // Shadow flames fade as soft discs for the last two shades.
                    double r = q.Size * (0.55 + 0.45 * Min(1, age * 7)) * (1 - age * 0.55);
                    p.SoftDisc(q.X, q.Y, r, flame[index], Min(1, k * 3) * 0.8, 0);
                }
            }
        }
    }
}

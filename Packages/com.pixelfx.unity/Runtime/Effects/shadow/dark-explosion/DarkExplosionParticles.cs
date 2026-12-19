using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/dark-explosion.js. Adapted from Sprite Fusion's
    // black-hole and explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class DarkExplosionEffect
    {
        private sealed partial class DarkExplosionParticles : ExplosionParticles
        {
            private readonly uint[] colors, flame;
            private readonly uint fresh, old, cap;
            private readonly List<Particle> puffs = new List<Particle>(128);
            private readonly List<Particle> embers = new List<Particle>(64);
            private bool released, collapsing, popped;
            private double accumulator, dustAccumulator;

            internal DarkExplosionParticles(int seed, uint[] colors)
                : base(seed, default, 34, (White, colors[7], colors[6], colors[5]))
            {
                this.colors = colors;
                flame = new[] { White, colors[7], colors[6], colors[5], colors[5], colors[4], colors[4], colors[3], colors[2] };
                uint smoke = Hex(0x5d5468);
                fresh = Mix(Mix(colors[3], colors[1], 0.3), smoke, 0.45);
                old = Mix(colors[1], smoke, 0.3);
                cap = Mix(Mix(colors[4], colors[2], 0.5), smoke, 0.4);
            }

            internal void Render(PixelPainter p, double t, bool back, double light)
            {
                Advance(t);
                if (back)
                {
                    DrawSoot(p, light);
                    DrawParticles(p, true);
                    return;
                }
                DrawFlames(p);
                DrawShards(p, Min(1, Burning(t)) * 0.9);
                DrawParticles(p, false);
                foreach (var q in embers)
                {
                    double k = q.Life / q.MaxLife;
                    if (k < 0.25 && Sin(time * 40 + q.Seed) < 0) continue;
                    uint ink = colors[k > 0.6 ? 7 : k > 0.3 ? 6 : 5];
                    p.Dot(q.X, q.Y, ink);
                    p.Glow(q.X, q.Y, 4, ink, 0.35 * k);
                }
            }

            protected override void ResetEmission()
            {
                released = collapsing = popped = false;
                accumulator = dustAccumulator = 0;
                puffs.Clear();
                embers.Clear();
            }

            protected override void Emit()
            {
                if (time < Release - 0.06) Gather();
                if (!released && time >= Release)
                {
                    released = true;
                    Burst();
                }
                if (released && time < Burn) ShedFlames();
                if (!collapsing && time >= Burn)
                {
                    collapsing = true;
                    for (int i = 0; i < 14; i++) Streak(26, 48, 0.14, 0.2, White);
                }
                if (collapsing && !popped)
                {
                    Attract(puffs, 1.4e6, 64, 0.6, 3, 200, 0.35);
                    if (time >= Pop)
                    {
                        popped = true;
                        CollapseBurst();
                    }
                }
                double radius = FloorRadius(time);
                if (radius <= 0) return;
                for (dustAccumulator += Step * 60; dustAccumulator > 1; dustAccumulator--)
                {
                    int side = Side();
                    Spawn(Kind.Dust, side * radius + random.Range(-2, 2), -random.Range(1, 3),
                        side * random.Range(20, 50), -random.Range(4, 14), random.Range(0.4, 0.8),
                        Mix(colors[2], colors[3], random.Range(0, 1)), random.Range(1.5, 3));
                }
            }

            private void Streak(double near, double far, double minLife, double maxLife, uint bright)
            {
                double a = random.Range(0, Tau), d = random.Range(near, far), life = random.Range(minLife, maxLife);
                double speed = d * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, Cos(a) * d, CenterY + Sin(a) * d, -Cos(a) * speed, -Sin(a) * speed,
                    life, Chance(0.5) ? bright : colors[6]);
            }

            private void Gather()
            {
                double k = time / Release;
                for (accumulator += Step * (90 + 150 * k); accumulator > 1; accumulator--)
                {
                    double a = random.Range(0, Tau), d = random.Range(36, 84);
                    double vt = random.Range(50, 110), vi = random.Range(10, 40);
                    int pick = (int)random.Range(0, 4);
                    Spawn(Kind.Mote, Cos(a) * d, Min(-3, CenterY + Sin(a) * d),
                        -Sin(a) * vt - Cos(a) * vi, Cos(a) * vt - Sin(a) * vi, 0.9,
                        pick == 0 ? White : colors[pick == 3 ? 5 : 6], random.Range(0.7, 1.2));
                }
                if (Chance(0.75)) Streak(28, 70, 0.18, 0.28, colors[7]);
                if (time < Release - 0.2 && Chance(0.16))
                {
                    double a = random.Range(0, Tau), d = random.Range(34, 60);
                    Puff(Kind.Smoke, Cos(a) * d, CenterY + Sin(a) * d, -Sin(a) * 40, Cos(a) * 40,
                        random.Range(0.6, 0.9), random.Range(3, 6));
                }
                Attract(particles, 2.2e6 * (0.3 + k), 110, 0.55, 2.5, 420);
                Attract(puffs, 1.2e6 * (0.3 + k), 90, 0.7, 4, 160);
            }

            private void Burst()
            {
                EmitShards();
                // Upstream clears the release sparks and immediate flames before the first update.
                // Consume their random draws in order to keep the delayed smoke and embers in sync.
                particles.Clear();
                puffs.Clear();
                for (int i = 0; i < 84 * 4; i++) random.Range(0, 1);
                for (int i = 0; i < 28; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(30, 130);
                    Ember(Cos(a) * (Radius * 0.9), CenterY + Sin(a) * (Radius * 0.9),
                        Cos(a) * speed, Sin(a) * speed - 40, random.Range(1.3, 2.5));
                }
                for (int i = 0; i < 24; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(15, 70);
                    Puff(Kind.Smoke, Cos(a) * (Radius * 0.9), CenterY + Sin(a) * (Radius * 0.9),
                        Cos(a) * speed, Sin(a) * speed * 0.8 - 14, random.Range(2, 2.8),
                        random.Range(7, 12), random.Range(0.02, 0.3));
                }
                for (int i = 0; i < 12; i++)
                {
                    int side = i % 2 == 0 ? -1 : 1;
                    Puff(Kind.Smoke, side * random.Range(10, 40), -random.Range(2, 5), side * random.Range(50, 120),
                        -random.Range(0, 10), random.Range(1.6, 2.4), random.Range(5, 9), random.Range(0.08, 0.2));
                }
                // Each discarded flame samples angle, speed, lifetime, size, smoke flag and seed.
                for (int i = 0; i < 10 * 6; i++) random.Range(0, 1);
            }

            private void ShedFlames()
            {
                double radius = SphereRadius(time);
                for (accumulator += Step * 34; accumulator > 1; accumulator--)
                {
                    double gaussian = (random.Range(0, 1) + random.Range(0, 1) + random.Range(0, 1) +
                        random.Range(0, 1) - 2) * 1.732;
                    double a = -PI / 2 + gaussian * 1.1, speed = random.Range(10, 35);
                    Puff(Kind.Fire, Cos(a) * (radius + 1), CenterY + Sin(a) * (radius + 1),
                        Cos(a) * speed, Sin(a) * speed - random.Range(10, 30), random.Range(0.25, 0.45),
                        random.Range(1.2, 2.2), smokes: Chance(0.2));
                }
                if (Chance(Step * 10))
                {
                    double a = -PI / 2 + random.Range(-1.4, 1.4);
                    Puff(Kind.Smoke, Cos(a) * (radius * 0.9), CenterY + Sin(a) * (radius * 0.9),
                        Cos(a) * 20, -random.Range(15, 35), random.Range(1.2, 1.7), random.Range(5, 9));
                }
                if (Chance(Step * 8))
                {
                    double a = random.Range(0, Tau), speed = random.Range(110, 200);
                    Spawn(Kind.Spark, Cos(a) * radius, CenterY + Sin(a) * radius,
                        Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.2, 0.5));
                }
                if (Chance(Step * 7))
                {
                    double a = -PI / 2 + random.Range(-1.2, 1.2);
                    Ember(Cos(a) * radius, CenterY + Sin(a) * radius, Cos(a) * 30,
                        -random.Range(20, 50), random.Range(0.9, 1.6));
                }
            }

            private void CollapseBurst()
            {
                for (int i = 0; i < 26; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(120, 250);
                    Spawn(Kind.Spark, 0, CenterY, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.2, 0.6));
                }
                for (int i = 0; i < 14; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(20, 90);
                    Ember(0, CenterY, Cos(a) * speed, Sin(a) * speed - 30, random.Range(0.9, 1.6));
                }
                for (int i = 0; i < 10; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(20, 70);
                    Puff(Kind.Smoke, Cos(a) * 3, CenterY + Sin(a) * 3, Cos(a) * speed, Sin(a) * speed - 15,
                        random.Range(1.1, 1.7), random.Range(3, 6), random.Range(0, 0.08));
                }
                Push(embers);
                Push(puffs);
                for (int i = 0; i < 12; i++)
                    Puff(Kind.Smoke, random.Range(-6, 6), CenterY + random.Range(-4, 6), random.Range(-10, 10),
                        -random.Range(20, 55), random.Range(1.3, 1.8), random.Range(7, 12), random.Range(0.02, 0.2));
            }

            private static void Push(List<Particle> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var q = list[i];
                    double dx = q.X, dy = q.Y - CenterY, distance = Sqrt(dx * dx + dy * dy);
                    if (distance == 0) distance = 1;
                    double force = 90 * Max(0, 1 - distance / 70);
                    q.Vx += dx / distance * force;
                    q.Vy += dy / distance * force - force * 0.3;
                    list[i] = q;
                }
            }

            private void Ember(double x, double y, double vx, double vy, double life)
            {
                embers.Add(new Particle
                {
                    Kind = Kind.Ember, X = x, Y = y, Vx = vx, Vy = vy,
                    Life = life, MaxLife = life, Seed = random.Range(0, 100)
                });
            }

            private void AdvanceEmbers()
            {
                for (int i = embers.Count - 1; i >= 0; i--)
                {
                    var q = embers[i];
                    if ((q.Life -= Step) <= 0)
                    {
                        embers.RemoveAt(i);
                        continue;
                    }
                    q.Vy += (-30 + Sin(time * 3 + q.Seed) * 20) * Step;
                    q.Vx += Cos(time * 2.3 + q.Seed) * 45 * Step;
                    q.Vx -= q.Vx * 1.6 * Step;
                    q.Vy -= q.Vy * 1.6 * Step;
                    q.X += q.Vx * Step;
                    q.Y += q.Vy * Step;
                    embers[i] = q;
                }
            }
        }
    }
}

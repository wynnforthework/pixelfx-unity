using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/curse.js and core/sim.js, with Sprite Fusion VFX.
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CurseEffect
    {
        private sealed partial class CurseParticles : ExplosionParticles
        {
            private readonly uint[] colors, bones, flame;
            private readonly List<Particle> puffs = new List<Particle>(64);
            private int actorTop, actorWidth, actorHeight;
            private bool stamped, broken;
            private double accumulator;

            internal CurseParticles(int seed, uint[] colors, uint[] bones)
                : base(seed, default, 24, (White, colors[7], colors[6], colors[5]))
            {
                this.colors = colors;
                this.bones = bones;
                flame = new[] { White, colors[7], colors[6], colors[5], colors[4], colors[3], colors[2], colors[1], colors[0] };
            }

            internal void Render(PixelPainter p, double seconds, bool back, bool front, int head, int width, int height)
            {
                actorTop = head;
                actorWidth = width;
                actorHeight = height;
                Advance(seconds);
                if (back)
                {
                    DrawSoot(p, false);
                    DrawSoot(p, true);
                    DrawParticles(p, true, haze: colors[4]);
                }
                if (front)
                {
                    DrawBones(p);
                    DrawFlames(p);
                    DrawParticles(p, false);
                }
            }

            protected override void ResetEmission()
            {
                stamped = broken = false;
                accumulator = 0;
                puffs.Clear();
            }

            protected override void Emit()
            {
                // All emitters share the same RNG. The eyes emit once more on the break step.
                if (time < Stamp - 0.05) Gather();
                if (!stamped && time >= Stamp) Slam();
                if (stamped && !broken) Burn();
                if (!broken && time >= Break) Shatter();
            }

            private void Gather()
            {
                double k = time / Stamp;
                for (accumulator += Step * (40 + 60 * k); accumulator > 1; accumulator--)
                {
                    double a = random.Range(0, Tau), d = random.Range(22, 44);
                    Spawn(Kind.Mote, Cos(a) * d, SkullY + Sin(a) * d * 0.8, -Sin(a) * 60, Cos(a) * 60,
                        0.8, flame[(int)random.Range(0, 4)], random.Range(0.6, 1));
                }
                if (Chance(Step * 14))
                {
                    double a = random.Range(0, Tau), d = random.Range(20, 34);
                    Puff(Kind.Smoke, Cos(a) * d, SkullY + Sin(a) * d * 0.7, -Sin(a) * 40, Cos(a) * 30,
                        random.Range(0.5, 0.7), random.Range(3, 5.5));
                }
                Attract(particles, 9e5 * (0.4 + k), 70, 0.6, 2.5, 300);
                Attract(puffs, 5e5 * (0.4 + k), 60, 0.7, 3.5, 120);
            }

            private void Slam()
            {
                stamped = true;
                particles.Clear();
                puffs.Clear();
                for (int i = 0; i < 22; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(80, 160);
                    Spawn(Kind.Spark, Cos(a) * 6, SkullY + Sin(a) * 6, Cos(a) * speed, Sin(a) * speed - 30,
                        random.Range(0.2, 0.5));
                }
                for (int i = 0; i < 6; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(20, 45);
                    Puff(Kind.Smoke, Cos(a) * 8, SkullY + Sin(a) * 6, Cos(a) * speed, Sin(a) * speed * 0.6 - 10,
                        random.Range(0.6, 0.9), random.Range(2.5, 4.5));
                }
            }

            private void Burn()
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Chance(Step * 9))
                        Spawn(Kind.Ember, side * 3.5, SkullY - 1.5, random.Range(-10, 10), -random.Range(20, 45),
                            random.Range(0.5, 0.9), colors[6]);
                    if (Chance(Step * 7))
                        Puff(Kind.Smoke, side * 3.5 + random.Range(-1, 1), SkullY - 1.5, random.Range(-5, 5),
                            -random.Range(14, 26), random.Range(0.5, 0.8), random.Range(1.4, 2.4));
                }
                if (Chance(Step * 8))
                    Spawn(Kind.Vapour, random.Range(-7, 7), SkullY + random.Range(-6, 6), random.Range(-12, 12),
                        random.Range(-12, 4), random.Range(0.5, 0.8), Chance(0.5) ? colors[3] : colors[4], random.Range(5, 8));
                if (Chance(Step * 12))
                    Spawn(Kind.Mote, random.Range(-4, 4), SkullY + 9, random.Range(-6, 6), random.Range(40, 70),
                        random.Range(0.25, 0.4), Chance(0.5) ? colors[6] : colors[5], 0.8);
                if (Chance(Step * 10))
                    Puff(Kind.Smoke, random.Range(-3.5, 3.5), SkullY + 9, random.Range(-3, 3), random.Range(14, 26),
                        random.Range(0.45, 0.7), random.Range(1.2, 2.2));
                if (time > Stamp + 0.3 && Chance(Step * 5))
                    Spawn(Kind.Star, random.Range(-1, 1) * (actorWidth * 0.5), actorTop + random.Range(4, actorHeight - 4),
                        0, -6, random.Range(0.3, 0.5), colors[6], random.Range(1, 2));
            }

            private void Shatter()
            {
                broken = true;
                for (int i = 0; i < rocks.Length; i++)
                {
                    double x, y;
                    do
                    {
                        x = random.Range(-8.5, 8.5);
                        y = random.Range(-9, 9);
                    } while (!InSkull((int)Floor(x + 8.5), (int)Floor(y + 9)));
                    rocks[i] = new Rock
                    {
                        X = x, Y = SkullY + y,
                        Vx = x * random.Range(2.5, 6) + random.Range(-12, 12), Vy = random.Range(-70, 10),
                        Life = random.Range(0.8, 1.2), Angle = random.Range(0, Tau),
                        Spin = random.Range(-14, 14), Size = random.Range(1, 2.4)
                    };
                }
                for (int i = 0; i < 26; i++)
                    Spawn(Kind.Grit, random.Range(-7, 7), SkullY + random.Range(-8, 8), random.Range(-32, 32),
                        random.Range(-60, 20), random.Range(0.8, 1.3), PickGrit(), Chance(0.3) ? 2 : 1);
                for (int i = 0; i < 7; i++)
                    Puff(Kind.Dust, random.Range(-7, 7), SkullY + random.Range(-8, 6), random.Range(-25, 25),
                        random.Range(-20, 5), random.Range(0.5, 0.8), random.Range(2, 4), random.Range(0, 0.1));
                for (int side = -1; side <= 1; side += 2)
                    Puff(Kind.Fire, side * 3.5, SkullY + 1.5, side * 6, -30, 0.5, 2.6);
            }

            private uint PickGrit()
            {
                int pick = (int)random.Range(0, 4);
                return bones[pick == 0 ? 2 : pick == 3 ? 4 : 3];
            }

            protected override void AdvanceRocks()
            {
                if (!broken) return;
                for (int i = 0; i < rocks.Length; i++)
                {
                    ref var b = ref rocks[i];
                    // The shared integrator applies full gravity. Bone fragments use 85%.
                    if (!b.Rest && b.Life > 0) b.Vy -= Gravity * 0.15 * Step;
                    AdvanceRock(ref b, 0.4, 0.35);
                    if (!b.Rest || b.Dusted) continue;
                    b.Dusted = true;
                    Puff(Kind.Dust, b.X, -1.5, random.Range(-12, 12), -random.Range(4, 10),
                        random.Range(0.35, 0.6), random.Range(1.5, 2.5));
                }
            }

            private void DrawBones(PixelPainter p)
            {
                foreach (var b in rocks)
                {
                    if (b.Life <= 0) continue;
                    double fade = Min(1, b.Life / 0.4), ca = Cos(b.Angle), sa = Sin(b.Angle);
                    int x = Round(b.X), y = Round(b.Y), radius = (int)Ceiling(b.Size) + 1;
                    for (int py = -radius; py <= radius; py++)
                    for (int px = -radius; px <= radius; px++)
                    {
                        double u = (px + 0.5) * ca + (py + 0.5) * sa, v = -(px + 0.5) * sa + (py + 0.5) * ca;
                        double d = Abs(u) / b.Size + Abs(v) / (b.Size * 0.62);
                        if (d > 1.3) continue;
                        int shade = d > 1 ? 0 : v < 0 ? (u < 0 ? 4 : 3) : (u < 0 ? 2 : 1);
                        p.Dot(x + px, y + py, bones[shade], fade);
                    }
                }
            }
        }
    }
}

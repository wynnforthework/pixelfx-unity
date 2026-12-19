using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/arcane-missiles.js. See NOTICE.txt.
    internal sealed partial class ArcaneMissilesEffect
    {
        private struct Bolt
        {
            internal double Start, X, Y, Vx, Vy, GoalX, GoalY, Twist, Accumulator, Hit;
            internal int Count;
            internal (double x, double y)[] Trail;
        }

        private sealed class Simulation : ExplosionParticles
        {
            private static readonly double[] Fan = { -1.05, 0.7, -0.5, 1.1, -1.4 };
            internal readonly Bolt[] Bolts = new Bolt[Fan.Length];
            internal readonly int[] Hits = new int[Fan.Length];
            internal int HitCount { get; private set; }
            internal double Time => time;
            private readonly uint[] palette;
            private readonly TransitionLights lights = new TransitionLights();
            private readonly bool detailed;

            internal Simulation(int key, uint[] c, bool detailed) : base(key, default, 0, (White, c[6], c[5], c[4]))
            {
                palette = c;
                this.detailed = detailed;
                for (int i = 0; i < Bolts.Length; i++) Bolts[i].Trail = new (double, double)[18];
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                HitCount = 0;
                lights.Reset();
                for (int i = 0; i < Bolts.Length; i++)
                {
                    double angle = Fan[i] + random.Range(-0.12, 0.12), speed = random.Range(130, 165);
                    Bolts[i] = new Bolt
                    {
                        Start = 0.05 + i * 0.1, X = HandX, Y = HandY, Hit = -1,
                        Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                        GoalX = TargetX + random.Range(-3, 3), GoalY = TargetY + random.Range(-6, 6),
                        Twist = random.Range(0, Tau), Trail = Bolts[i].Trail
                    };
                }
            }

            protected override void Emit()
            {
                for (int i = 0; i < Bolts.Length; i++)
                {
                    ref var bolt = ref Bolts[i];
                    if (time < bolt.Start || bolt.Hit >= 0) continue;
                    if (bolt.Count == 0) Launch(Atan2(bolt.Vy, bolt.Vx));

                    double age = time - bolt.Start, dx = bolt.GoalX - bolt.X, dy = bolt.GoalY - bolt.Y;
                    double distance = Sqrt(dx * dx + dy * dy);
                    if (distance == 0) distance = 1;
                    double speed = 150 + 560 * age * age, steer = Min(1, (1.4 + 15 * age) * Step);
                    bolt.Vx += (dx / distance * speed - bolt.Vx) * steer;
                    bolt.Vy += (dy / distance * speed - bolt.Vy) * steer;
                    bolt.X += bolt.Vx * Step;
                    bolt.Y += bolt.Vy * Step;
                    bolt.Count = Min(bolt.Trail.Length, bolt.Count + 1);
                    Array.Copy(bolt.Trail, 0, bolt.Trail, 1, bolt.Count - 1);
                    bolt.Trail[0] = (bolt.X, bolt.Y);
                    if (detailed && (bolt.Accumulator += Step) > 0.012)
                    {
                        bolt.Accumulator = 0;
                        if (Chance(0.6))
                            Spawn(Kind.Mote, bolt.X, bolt.Y, -bolt.Vx * 0.08 + random.Range(-25, 25),
                                -bolt.Vy * 0.08 + random.Range(-25, 25), random.Range(0.2, 0.4),
                                Chance(0.5) ? palette[6] : palette[5], 0.55);
                    }

                    // Upstream tests the pre-step distance and records the post-step position.
                    if (distance >= 3 && age <= 1.3) continue;
                    bolt.Hit = time;
                    Hits[HitCount++] = i;
                    Impact(bolt.X, bolt.Y);
                }
            }

            private void Launch(double angle)
            {
                lights.Add(HandX, HandY, 28, palette[5], 0.7, 0.14);
                if (!detailed) return;
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Mote, HandX, HandY, Cos(angle + random.Range(-0.6, 0.6)) * random.Range(60, 140),
                        Sin(angle + random.Range(-0.6, 0.6)) * random.Range(60, 140), random.Range(0.12, 0.25), palette[6], 0.6);
            }

            private void Impact(double x, double y)
            {
                lights.Add(x, y, 70, palette[5], 0.9, 0.3);
                lights.Add(x, y, 24, White, 0.85, 0.09);
                if (!detailed) return;
                for (int i = 0; i < 16; i++)
                {
                    double angle = random.Range(0, Tau), speed = random.Range(80, 230);
                    Spawn(Kind.Spark, x, y, Cos(angle) * speed, Sin(angle) * speed - 40, random.Range(0.15, 0.45));
                }
                for (int i = 0; i < 7; i++)
                {
                    double angle = random.Range(-PI, 0.3), speed = random.Range(40, 140);
                    double life = random.Range(0.25, 0.48);
                    int index = (int)random.Range(0, 3);
                    Spawn(i % 2 == 1 ? Kind.Star : Kind.Mote, x, y, Cos(angle) * speed, Sin(angle) * speed,
                        life, index == 0 ? White : palette[7 - index], random.Range(0.8, 1.6));
                }
            }

            protected override void AfterParticles() => lights.Update(Step);

            internal void Draw(PixelPainter target)
            {
                if (detailed) DrawParticles(target);
                lights.Draw(target);
            }
        }
    }
}

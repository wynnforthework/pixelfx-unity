using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/time-stop.js. See NOTICE.txt.
    internal sealed partial class TimeStopEffect
    {
        private sealed partial class Simulation : ExplosionParticles
        {
            internal readonly (double angle, double radius, double speed, double tilt, uint color)[] Motes =
                new (double, double, double, double, uint)[14];
            internal readonly System.Collections.Generic.List<(double x, double y)[]> Cracks =
                new System.Collections.Generic.List<(double, double)[]>(24);
            private readonly double originX, originY;
            private readonly PixelFxRandom particleSeed;
            private readonly uint[] palette, cold;
            private readonly uint[] shardInk = new uint[64];
            private readonly TransitionLights lights = new TransitionLights();
            private readonly bool detailed;
            private int ticked;
            private bool frozen, shattered;
            internal double Time => time;
            internal double Clock { get; private set; }

            internal Simulation(int seed, uint[] c, uint[] grey, bool full) :
                base(seed, default, full ? 74 : 0, (White, c[6], c[5], c[4]))
            {
                palette = c;
                cold = grey;
                detailed = full;
                for (int i = 0; i < Motes.Length; i++)
                    Motes[i] = (random.Range(0, Tau), Radius + random.Range(5, 14), random.Range(1.4, 2.6) * (i % 2 == 1 ? 1 : -1),
                        random.Range(-0.5, 0.5), PickLight());
                originX = random.Range(-6, 6);
                originY = random.Range(-6, 6);
                for (int i = 0; i < 7; i++)
                    Walk(originX, originY, i / 7.0 * Tau + random.Range(-0.3, 0.3), 16, true);
                // The geometry is immutable. Rewind to the RNG state after crack generation.
                particleSeed = random;
            }

            private uint PickLight()
            {
                int index = (int)random.Range(0, 3);
                return index == 0 ? White : palette[7 - index];
            }

            private void Walk(double x, double y, double angle, int length, bool branch)
            {
                var points = new (double x, double y)[length + 1];
                points[0] = (x, y);
                int count = 1;
                for (int i = 0; i < length; i++)
                {
                    angle += random.Range(-0.55, 0.55);
                    x += Cos(angle) * random.Range(1.6, 2.6);
                    y += Sin(angle) * random.Range(1.6, 2.6);
                    if (Sqrt(x * x + y * y) > Radius - 0.5) break;
                    points[count++] = (x, y);
                    if (branch && count > 3 && Chance(0.14))
                        Walk(x, y, angle + Side() * random.Range(0.6, 1.1), length / 2, false);
                }
                Array.Resize(ref points, count);
                Cracks.Add(points);
            }

            protected override void ResetEmission()
            {
                random = particleSeed;
                ticked = 0;
                frozen = shattered = false;
                Clock = 0;
                lights.Reset();
            }

            protected override void Emit()
            {
                // Integrate before each step, matching clockTime(t) without replaying the full integral.
                if (time - Step < Freeze) Clock += Flow(time - Step) / 120;
                while (ticked < Ticks.Length && time >= Ticks[ticked])
                {
                    ticked++;
                    double a = Hand(time + 0.1), dx = Cos(a), dy = Sin(a);
                    lights.Add(dx * (Radius - 4), CenterY + dy * (Radius - 4), 22, palette[6], 0.6, 0.12);
                    if (!detailed) continue;
                    for (int i = 0; i < 3; i++)
                        Spawn(Kind.Star, dx * (Radius + 1), CenterY + dy * (Radius + 1),
                            dx * 30 + random.Range(-15, 15), dy * 30 + random.Range(-15, 15),
                            random.Range(0.2, 0.4), Chance(0.5) ? White : palette[6], random.Range(0.7, 1.3));
                }
                if (!frozen && time >= Freeze)
                {
                    frozen = true;
                    lights.Add(0, CenterY, 70, White, 0.7, 0.2);
                }
                if (shattered || time < Shatter) return;
                shattered = true;
                lights.Add(0, CenterY, 80, White, 0.8, 0.16);
                lights.Add(0, CenterY, 100, palette[5], 0.6, 0.6);
                if (!detailed) return;
                BreakFace();
                for (int i = 0; i < 26; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(30, 110);
                    Spawn(i % 2 == 1 ? Kind.Star : Kind.Mote, 0, CenterY, Cos(a) * speed, Sin(a) * speed,
                        random.Range(0.4, 0.8), PickLight(), random.Range(0.8, 1.8));
                }
                for (int i = 0; i < 18; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(90, 200);
                    Spawn(Kind.Spark, 0, CenterY, Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.45));
                }
                for (int i = 0; i < 12; i++)
                {
                    double a = random.Range(0, Tau), d = random.Range(0, Radius * 0.8);
                    Spawn(Kind.Vapour, Cos(a) * d, CenterY + Sin(a) * d, Cos(a) * random.Range(10, 40),
                        Sin(a) * random.Range(10, 30) - random.Range(5, 20), random.Range(0.6, 1),
                        Chance(0.5) ? cold[5] : palette[4], random.Range(3, 6));
                }
            }

            protected override void AfterParticles() => lights.Update(Step);

            internal void Draw(PixelPainter target)
            {
                if (detailed)
                {
                    if (shattered) DrawGlass(target);
                    DrawParticles(target);
                }
                lights.Draw(target);
            }
        }
    }
}

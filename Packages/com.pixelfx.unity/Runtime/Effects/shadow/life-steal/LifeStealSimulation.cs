using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/life-steal.js and the Drops helper in shadow/_lib.js.
    // Advance and rewind through the shared 120 Hz particle clock. See NOTICE.txt.
    internal sealed partial class LifeStealEffect : ExplosionParticles
    {
        private const int TargetX = 104, TargetY = -24, HeartX = 1, HeartY = -20;
        private const int OrbCount = 7, TrailLength = 26;
        private const double SwallowTime = 0.2;

        private sealed class Orb
        {
            internal double X, Y, Vx, Vy, Home, Size, Arrived;
            internal int Count;
            internal readonly (double X, double Y)[] Trail = new (double, double)[TrailLength];
        }

        private readonly Orb[] orbs = new Orb[OrbCount];
        private readonly List<(double X, double Y, double Vx, double Vy, bool Large)> drops =
            new List<(double, double, double, double, bool)>(14);
        private readonly List<(double X, double Time)> stains = new List<(double, double)>(14);
        private double flush;
        private bool hit;

        protected override void ResetEmission()
        {
            hit = false;
            flush = 0;
            drops.Clear();
            stains.Clear();
            for (int i = 0; i < orbs.Length; i++)
            {
                var orb = orbs[i] ??= new Orb();
                double angle = -PI / 2 + (i - 3) * 0.4 + random.Range(-0.12, 0.12);
                double speed = random.Range(100, 170);
                orb.X = TargetX;
                orb.Y = TargetY;
                orb.Vx = Cos(angle) * speed + 10;
                orb.Vy = Sin(angle) * speed;
                orb.Home = 0.36 + i * 0.05 + random.Range(0, 0.04);
                orb.Size = random.Range(1.6, 2.4);
                orb.Count = 0;
                orb.Arrived = 0;
            }
        }

        protected override void Emit()
        {
            if (!hit)
            {
                hit = true;
                if (full) EmitImpact();
            }
            foreach (var orb in orbs)
            {
                if (orb.Arrived > 0) continue;
                if (time < orb.Home)
                {
                    orb.Vx -= orb.Vx * 5 * Step;
                    orb.Vy -= orb.Vy * 5 * Step;
                }
                else
                {
                    double dx = HeartX - orb.X, dy = HeartY - orb.Y;
                    double distance = Sqrt(dx * dx + dy * dy);
                    double pull = 2600 * Min(1, (time - orb.Home) * 3);
                    if (distance > 0)
                    {
                        orb.Vx += dx / distance * pull * Step;
                        orb.Vy += dy / distance * pull * Step;
                    }
                    orb.Vx -= orb.Vx * 2.2 * Step;
                    orb.Vy -= orb.Vy * 2.2 * Step;
                    if (distance < 6)
                    {
                        orb.Arrived = time;
                        flush = Min(1.5, flush + 0.45);
                        if (full) EmitAbsorption();
                    }
                }

                // Include the arrival step. The trail then contracts toward this last sample.
                orb.X += orb.Vx * Step;
                orb.Y += orb.Vy * Step;
                orb.Count = Min(TrailLength, orb.Count + 1);
                Array.Copy(orb.Trail, 0, orb.Trail, 1, orb.Count - 1);
                orb.Trail[0] = (orb.X, orb.Y);
            }
            flush -= flush * 2.6 * Step;
            if (full) AdvanceDrops();
        }

        private void EmitImpact()
        {
            for (int i = 0; i < 14; i++)
                drops.Add((TargetX + random.Range(-3, 3), TargetY + random.Range(-3, 3),
                    random.Range(-40, 90), random.Range(-140, -20), Chance(0.4)));
            for (int i = 0; i < 12; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(80, 170);
                Spawn(Kind.Spark, TargetX, TargetY, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.15, 0.35));
            }
        }

        private void EmitAbsorption()
        {
            for (int i = 0; i < 6; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(40, 100);
                Spawn(Kind.Spark, HeartX, HeartY, Cos(angle) * speed, Sin(angle) * speed - 20, random.Range(0.12, 0.3));
            }
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Ember, HeartX + random.Range(-8, 8), HeartY + random.Range(-6, 14),
                    random.Range(-10, 10), -random.Range(15, 35), random.Range(0.6, 1.1), colors[6]);
        }

        private void AdvanceDrops()
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Vy += Gravity * 0.8 * Step;
                d.Vx -= d.Vx * 0.4 * Step;
                d.X += d.Vx * Step;
                d.Y += d.Vy * Step;
                if (d.Vy > 0 && d.Y >= 0)
                {
                    stains.Add((d.X, time));
                    drops.RemoveAt(i);
                }
                else drops[i] = d;
            }
        }
    }
}

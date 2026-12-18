using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // The Spark and Mote subset of Patch PixelFX 5294518 scifi/_lib.js Ghosts.
    // Motion adapted from Sprite Fusion VFX, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SciFiLoopParticles : ExplosionParticles
    {
        private readonly double period;
        private readonly List<(double Born, Particle Initial)> births = new List<(double, Particle)>(128);

        internal SciFiLoopParticles(double period, (uint Head, uint Bright, uint Warm, uint Tail) sparks)
            : base(1, default, 0, sparks) => this.period = period;

        protected override void ResetEmission() => births.Clear();

        internal void Spark(double born, double x, double y, double vx, double vy, double life) =>
            Add(Kind.Spark, born, x, y, vx, vy, life, 0, 1);

        internal void Mote(double born, double x, double y, double vx, double vy, double life, uint ink, double size) =>
            Add(Kind.Mote, born, x, y, vx, vy, life, ink, size);

        private void Add(Kind kind, double born, double x, double y, double vx, double vy, double life, uint ink, double size)
        {
            births.Add((Wrap(born), new Particle
            {
                Kind = kind, X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life, Color = ink, Size = size
            }));
        }

        private double Wrap(double age) => (age % period + period) % period;

        internal void Draw(PixelPainter painter, double t, int left, int top, int right, int bottom)
        {
            particles.Clear();
            foreach (var birth in births)
            {
                // A spark from late in the preceding cycle can still be visible at t = 0.
                for (double age = Wrap(t - birth.Born); age < birth.Initial.MaxLife; age += period)
                {
                    var p = birth.Initial;
                    Move(ref p, age);
                    if (p.Life > 0 && p.X >= left && p.X <= right && p.Y >= top && p.Y <= bottom)
                        particles.Add(p);
                }
            }
            DrawParticles(painter);
        }

        private static void Move(ref Particle p, double age)
        {
            // Ghosts integrates from birth at 240 Hz, including a fractional final step.
            double elapsed = 0;
            while (elapsed < age - 1e-9)
            {
                double dt = Min(1.0 / 240, age - elapsed);
                if (p.Kind == Kind.Spark)
                {
                    p.Vy += Gravity * 0.45 * dt;
                    p.Vx -= p.Vx * 2.2 * dt;
                    p.Vy -= p.Vy * 2.2 * dt;
                    double nextY = p.Y + p.Vy * dt;
                    p.X += p.Vx * dt;
                    if (p.Vy > 0 && p.Y <= 0 && nextY >= 0)
                    {
                        p.Y = -0.25;
                        p.Vy *= -0.45;
                        p.Vx *= 0.7;
                    }
                    else p.Y = nextY;
                }
                else
                {
                    p.Vx -= p.Vx * 0.6 * dt;
                    p.Vy -= p.Vy * 0.6 * dt;
                    p.X += p.Vx * dt;
                    p.Y += p.Vy * dt;
                }
                p.Life -= dt;
                elapsed += dt;
            }
        }
    }
}

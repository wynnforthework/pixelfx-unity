using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // Looping particles from Patch PixelFX 5294518 scifi/_lib.js Ghosts.
    // Motion adapted from Sprite Fusion VFX, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SciFiLoopParticles : ExplosionParticles
    {
        private readonly double period;
        private readonly List<(double Born, Particle Initial)> births = new List<(double, Particle)>(128);

        internal SciFiLoopParticles(double period, (uint Head, uint Bright, uint Warm, uint Tail) sparks)
            : base(1, default, 0, sparks) => this.period = period;

        protected override void ResetEmission() => births.Clear();
        internal void ClearBirths() => births.Clear();

        internal void Spark(double born, double x, double y, double vx, double vy, double life) =>
            Add(Kind.Spark, born, x, y, vx, vy, life, 0, 1);

        internal void Dust(double born, double x, double y, double vx, double vy, double life, uint ink, double size) =>
            Add(Kind.Dust, born, x, y, vx, vy, life, ink, size);

        internal void Grit(double born, double x, double y, double vx, double vy, double life, uint ink, double size) =>
            Add(Kind.Grit, born, x, y, vx, vy, life, ink, size);

        internal void Mote(double born, double x, double y, double vx, double vy, double life, uint ink, double size) =>
            Add(Kind.Mote, born, x, y, vx, vy, life, ink, size);

        internal void Star(double born, double x, double y, double vy, double life, uint ink, double size) =>
            Star(born, x, y, 0, vy, life, ink, size);

        internal void Star(double born, double x, double y, double vx, double vy, double life, uint ink, double size) =>
            Add(Kind.Star, born, x, y, vx, vy, life, ink, size);

        internal void Smoke(double born, double x, double y, double vx, double vy, double life, uint ink, double size, bool big = false) =>
            Add(Kind.Smoke, born, x, y, vx, vy, life, ink, size, big ? Flags.Big : Flags.None);

        internal void Fire(double born, double x, double y, double vx, double vy, double life, double size, bool big) =>
            Add(Kind.Fire, born, x, y, vx, vy, life, 0, size, Flags.Smokes | (big ? Flags.Big : Flags.None));

        internal void Ember(double born, double x, double y, double vx, double vy, double life, uint ink, double size) =>
            Add(Kind.Ember, born, x, y, vx, vy, life, ink, size);

        private void Add(Kind kind, double born, double x, double y, double vx, double vy, double life, uint ink,
            double size, Flags flags = Flags.None)
        {
            double particleSeed = PixelFxRandom.At(births.Count, 41) * 100;
            if (kind == Kind.Star)
            {
                // Choose a whole number of twinkles per loop, including stars crossing the seam.
                double offset = Tau * Ceiling(8 * period / Tau) / period - 8;
                if (offset < 5) particleSeed = offset + 5 * Floor(PixelFxRandom.At(births.Count, 43) * 19);
            }
            births.Add((Wrap(born), new Particle
            {
                Kind = kind, Flags = flags, Seed = particleSeed, X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life, Color = ink, Size = size
            }));
        }

        private double Wrap(double age) => (age % period + period) % period;

        internal void Draw(PixelPainter painter, double t, int left, int top, int right, int bottom)
        {
            Sample(t, left, top, right, bottom);
            DrawParticles(painter);
        }

        internal void Sample(double t, int left, int top, int right, int bottom)
        {
            time = t;
            particles.Clear();
            foreach (var birth in births)
            {
                // Smoke can outlive a loop. Keep older copies in birth order for alpha blending.
                double span = birth.Initial.MaxLife + ((birth.Initial.Flags & Flags.Smokes) != 0 ? 2.4 : 0);
                for (double age = Wrap(t - birth.Born); age < span; age += period)
                {
                    var p = birth.Initial;
                    Move(ref p, age);
                    if (p.Life > 0 && p.X >= left && p.X <= right && p.Y >= top && p.Y <= bottom)
                        particles.Add(p);
                }
            }
        }

        internal void DrawPass(PixelPainter painter, bool back, uint[] fire) =>
            DrawParticles(painter, back, fire);

        private static void Move(ref Particle p, double age)
        {
            // Ghosts integrates from birth at 240 Hz, including a fractional final step.
            int hops = 0;
            double elapsed = 0;
            while (elapsed < age - 1e-9)
            {
                double dt = Min(1.0 / 240, age - elapsed);
                if (p.Kind == Kind.Grit)
                {
                    p.Vy += Gravity * dt;
                    p.Vx -= p.Vx * 0.8 * dt;
                    double nextY = p.Y + p.Vy * dt;
                    p.X += p.Vx * dt;
                    if (p.Vy > 0 && p.Y <= 0 && nextY >= 0)
                    {
                        p.Y = -0.25;
                        if (p.Vy > 130 && PixelFxRandom.At((int)(p.Seed * 1000), hops++) < 0.4)
                        {
                            p.Vy *= -0.25;
                            p.Vx *= 0.5;
                        }
                        else
                        {
                            p.Vx = p.Vy = 0;
                            p.Life = Min(p.Life, 0.5);
                        }
                    }
                    else p.Y = nextY;
                }
                else if (p.Kind == Kind.Spark)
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
                    if (p.Kind == Kind.Fire)
                    {
                        p.Vy -= 95 * dt;
                        p.Vx += Sin(elapsed * 17 + p.Seed) * 30 * dt;
                        p.Vx -= p.Vx * 5 * dt;
                        p.Vy -= p.Vy * 3.2 * dt;
                    }
                    else if (p.Kind == Kind.Ember)
                    {
                        p.Vy += (-30 + Sin(elapsed * 3 + p.Seed) * 20) * dt;
                        p.Vx += Cos(elapsed * 2.3 + p.Seed) * 45 * dt;
                        p.Vx -= p.Vx * 1.6 * dt;
                        p.Vy -= p.Vy * 1.6 * dt;
                    }
                    else if (p.Kind == Kind.Smoke)
                    {
                        p.Vy -= ((p.Flags & Flags.Big) != 0 ? 23 : 16) * dt;
                        p.Vx += Sin(elapsed * 1.3 + p.Seed) * 8 * dt;
                        p.Vx -= p.Vx * 1.6 * dt;
                        p.Vy -= p.Vy * 1.2 * dt;
                    }
                    else if (p.Kind == Kind.Star || p.Kind == Kind.Dust)
                    {
                        double drag = p.Kind == Kind.Dust ? 4 : 1.6;
                        p.Vx -= p.Vx * drag * dt;
                        p.Vy -= p.Vy * drag * dt + 5 * dt;
                    }
                    else
                    {
                        p.Vx -= p.Vx * 0.6 * dt;
                        p.Vy -= p.Vy * 0.6 * dt;
                    }
                    p.X += p.Vx * dt;
                    p.Y += p.Vy * dt;
                }
                p.Life -= dt;
                elapsed += dt;
                if (p.Life > 0) continue;
                if (p.Kind != Kind.Fire || (p.Flags & Flags.Smokes) == 0) return;

                // Keep the original age and seed when fire cools into smoke.
                bool big = (p.Flags & Flags.Big) != 0;
                double sample = PixelFxRandom.At((int)(p.Seed * 7), 1);
                p.Kind = Kind.Smoke;
                p.Flags &= Flags.Big;
                p.Vx *= 0.6;
                p.Vy = p.Vy * 0.6 - 6;
                p.Life = p.MaxLife = big ? 1.3 + sample : 0.8 + sample * 0.6;
                p.Size *= big ? 0.85 : 0.7;
            }
        }
    }
}

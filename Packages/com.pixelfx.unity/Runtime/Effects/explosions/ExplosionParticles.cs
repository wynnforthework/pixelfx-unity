using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/sim.js. Adapted from Sprite Fusion, MIT License.
    // Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal abstract partial class ExplosionParticles
    {
        protected const double Step = ImpactParticles.Step, Tau = 2 * PI, Gravity = 950;
        protected enum Kind { Fire, Smoke, Spark, Ember, Brand, Grit, Dust, Flake, Vapour, Mote, Streak, Star }

        [System.Flags]
        protected enum Flags { None = 0, Smokes = 1, Big = 2, Back = 4 }

        protected struct Particle
        {
            internal Kind Kind;
            internal Flags Flags;
            internal double X, Y, Vx, Vy, Life, MaxLife, Size, Delay, Seed;
            internal uint Color;
        }

        protected struct Rock
        {
            internal double X, Y, Vx, Vy, Life, Angle, Spin, Size;
            internal bool Rest, Dusted;
        }

        private struct Blaze
        {
            internal double X, Life, MaxLife, Accumulator, Power;
        }

        protected readonly List<Particle> particles = new List<Particle>(512);
        private readonly List<Blaze> blazes = new List<Blaze>(12);
        protected readonly Rock[] rocks;
        protected readonly SmallExplosionEffect.Stone stone;
        protected PixelFxRandom random;
        protected double time;
        private readonly int seed;
        private readonly bool hasGround;
        private readonly (uint Head, uint Bright, uint Warm, uint Tail) sparks;
        private int steps;

        protected ExplosionParticles(int seed, SmallExplosionEffect.Stone stone, int rockCount,
            (uint Head, uint Bright, uint Warm, uint Tail) sparks, bool hasGround = true)
        {
            this.seed = seed;
            this.stone = stone;
            this.sparks = sparks;
            this.hasGround = hasGround;
            random = new PixelFxRandom(seed);
            rocks = new Rock[rockCount];
        }

        private double Next() => random.Range(0, 1);
        protected bool Chance(double probability) => Next() < probability;
        protected int Side() => Chance(0.5) ? -1 : 1;
        protected static int Round(double n) => (int)Floor(n + 0.5);

        protected void Spawn(Kind kind, double x, double y, double vx, double vy, double life,
            uint color = 0, double size = 1, double delay = 0, Flags flags = Flags.None)
        {
            particles.Add(new Particle
            {
                Kind = kind, X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life,
                Color = color, Size = size, Delay = delay, Flags = flags, Seed = Next() * 100,
            });
        }

        protected abstract void ResetEmission();
        protected virtual void Emit() { }
        protected virtual void EmitDust(double x) { }
        protected virtual void AfterParticles() { }
        protected virtual (double Life, double Power) BlazeOnLanding() => default;

        protected void CullAndFade(int left, int top, int right, int bottom, double fadeWidth = 24) =>
            Cull(left, top, right, bottom, fadeWidth);

        protected void Cull(int left, int top, int right, int bottom, double fadeWidth = 0)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var q = particles[i];
                if (q.X < left || q.X > right || q.Y < top || q.Y > bottom)
                {
                    particles.RemoveAt(i);
                    continue;
                }
                if (fadeWidth <= 0 || (q.Kind != Kind.Smoke && q.Kind != Kind.Dust && q.Kind != Kind.Vapour)) continue;
                double radius = q.Size * 1.65;
                double edge = Min((Min(q.X - left, right - q.X) - radius) / fadeWidth, (bottom - q.Y - radius) / 6);
                if (edge <= 0) particles.RemoveAt(i);
                else if (edge < 1)
                {
                    q.Life = Min(q.Life, q.MaxLife * 0.42 * edge);
                    particles[i] = q;
                }
            }
        }

        internal void Advance(double t)
        {
            int target = (int)Floor(t * 120 + 1e-8);
            if (target < steps)
            {
                random = new PixelFxRandom(seed);
                particles.Clear();
                blazes.Clear();
                System.Array.Clear(rocks, 0, rocks.Length);
                time = steps = 0;
                ResetEmission();
            }
            while (steps < target)
            {
                steps++;
                time += Step;
                Emit();
                AdvanceRocks();
                AdvanceBlazes();
                for (int i = particles.Count - 1; i >= 0; i--)
                {
                    var p = particles[i];
                    if (AdvanceParticle(ref p)) particles[i] = p;
                    else particles.RemoveAt(i);
                }
                AfterParticles();
            }
        }

        protected static void AdvanceRock(ref Rock r, double drag, double bounce = 0.3)
        {
            if (r.Life <= 0 || (r.Life -= Step) <= 0 || r.Rest) return;
            r.Vy += Gravity * Step;
            r.Vx -= r.Vx * drag * Step;
            r.Vy -= r.Vy * drag * Step;
            r.X += r.Vx * Step;
            r.Y += r.Vy * Step;
            r.Angle += r.Spin * Step;
            if (r.Y < 0 || r.Vy <= 0) return;
            r.Y = -0.01;
            if (r.Vy > 70)
            {
                r.Vy *= -bounce;
                r.Vx *= 0.7;
                r.Spin *= 0.6;
                return;
            }
            r.Rest = true;
            r.Vx = r.Vy = 0;
        }

        protected virtual void AdvanceRocks()
        {
            for (int index = 0; index < rocks.Length; index++)
                AdvanceRock(ref rocks[index], 0.4);
            // Dust uses the shared RNG after every rock has advanced, in emission order.
            for (int index = 0; index < rocks.Length; index++)
            {
                ref var r = ref rocks[index];
                if (r.Life <= 0 || !r.Rest || r.Dusted) continue;
                r.Dusted = true;
                EmitDust(r.X);
            }
        }

        protected void AddBlaze(double x, double life, double power) =>
            blazes.Add(new Blaze { X = x, Life = life, MaxLife = life, Power = power, Accumulator = Next() });

        private void AdvanceBlazes()
        {
            for (int i = blazes.Count - 1; i >= 0; i--)
            {
                var b = blazes[i];
                if ((b.Life -= Step) <= 0)
                {
                    blazes.RemoveAt(i);
                    continue;
                }
                double k = b.Life / b.MaxLife, intensity = b.Power * (k > 0.7 ? 1 : 0.35 + k / 0.7 * 0.65);
                for (b.Accumulator += Step * (6 + 16 * intensity); b.Accumulator > 1; b.Accumulator--)
                {
                    double size = random.Range(1.2, 2.8) * intensity;
                    Spawn(Kind.Fire, b.X + random.Range(-1.5, 1.5), -0.25 - size * 0.6,
                        random.Range(-6, 6), random.Range(-30, -12), random.Range(0.28, 0.6),
                        size: size, flags: Flags.Back | (Chance(0.3) ? Flags.Smokes : Flags.None));
                    if (Chance(0.06))
                        Spawn(Kind.Ember, b.X, -1.75, random.Range(-15, 15), random.Range(-45, -15),
                            random.Range(0.6, 1.4), Hot[2], flags: Flags.Back);
                }
                blazes[i] = b;
            }
        }

        private bool AdvanceParticle(ref Particle p)
        {
            if (p.Delay > 0)
            {
                p.Delay -= Step;
                return true;
            }
            bool big = (p.Flags & Flags.Big) != 0;
            if ((p.Life -= Step) <= 0)
            {
                if (p.Kind == Kind.Fire && (p.Flags & Flags.Smokes) != 0)
                    Spawn(Kind.Smoke, p.X, p.Y, p.Vx * 0.6, p.Vy * 0.6 - 6,
                        big ? random.Range(1.3, 2.3) : random.Range(0.8, 1.4),
                        size: p.Size * (big ? 0.85 : 0.7), flags: big ? Flags.Big : Flags.None);
                return false;
            }
            switch (p.Kind)
            {
                case Kind.Fire:
                    p.Vy -= 95 * Step;
                    p.Vx += Sin(time * 17 + p.Seed) * 30 * Step;
                    p.Vx -= p.Vx * 5 * Step;
                    p.Vy -= p.Vy * 3.2 * Step;
                    break;
                case Kind.Smoke:
                    p.Vy -= (big ? 23 : 16) * Step;
                    p.Vx += Sin(time * 1.3 + p.Seed) * 8 * Step;
                    p.Vx -= p.Vx * 1.6 * Step;
                    p.Vy -= p.Vy * 1.2 * Step;
                    break;
                case Kind.Flake:
                    p.Vx -= p.Vx * 2.2 * Step;
                    p.Vy -= p.Vy * 2.2 * Step - 35 * Step;
                    p.X += Sin(time * 2.5 + p.Seed) * 7 * Step;
                    break;
                case Kind.Ember:
                    p.Vy += (-30 + Sin(time * 3 + p.Seed) * 20) * Step;
                    p.Vx += Cos(time * 2.3 + p.Seed) * 45 * Step;
                    p.Vx -= p.Vx * 1.6 * Step;
                    p.Vy -= p.Vy * 1.6 * Step;
                    break;
                case Kind.Streak:
                    p.Vx += p.Vx * 3 * Step;
                    p.Vy += p.Vy * 3 * Step;
                    break;
                case Kind.Star:
                    p.Vx -= p.Vx * 1.6 * Step;
                    p.Vy -= p.Vy * 1.6 * Step + 5 * Step;
                    break;
                case Kind.Mote:
                    p.Vx -= p.Vx * 0.6 * Step;
                    p.Vy -= p.Vy * 0.6 * Step;
                    break;
                case Kind.Vapour:
                case Kind.Dust:
                    p.Vx -= p.Vx * 4 * Step;
                    p.Vy -= p.Vy * 4 * Step + 5 * Step;
                    break;
                case Kind.Spark:
                    p.Vy += Gravity * 0.45 * Step;
                    p.Vx -= p.Vx * 2.2 * Step;
                    p.Vy -= p.Vy * 2.2 * Step;
                    break;
                case Kind.Grit:
                    p.Vy += Gravity * Step;
                    p.Vx -= p.Vx * 0.8 * Step;
                    break;
                case Kind.Brand:
                    p.Vy += Gravity * 0.8 * Step;
                    p.Vx -= p.Vx * 0.9 * Step;
                    if (Chance(0.9 * Min(1, Step * 60)))
                        Spawn(Kind.Fire, p.X, p.Y, p.Vx * 0.1 + random.Range(-7, 7), p.Vy * 0.1 - 10,
                            random.Range(0.16, 0.32), size: random.Range(0.9, 1.7) * (0.5 + p.Life / p.MaxLife * 0.6),
                            flags: Chance(0.4) ? Flags.Smokes : Flags.None);
                    break;
            }
            double nextY = p.Y + p.Vy * Step;
            p.X += p.Vx * Step;
            if (hasGround && p.Vy > 0 && p.Y <= 0 && nextY >= 0)
            {
                switch (p.Kind)
                {
                    case Kind.Brand:
                        var (life, power) = BlazeOnLanding();
                        if (life > 0) AddBlaze(p.X, life, power);
                        return false;
                    case Kind.Grit:
                        if (p.Vy > 130 && Chance(0.4))
                        {
                            p.Vy *= -0.25;
                            p.Vx = p.Vx * 0.5 + random.Range(-10, 10);
                        }
                        else
                        {
                            p.Vx = p.Vy = 0;
                            p.Life = Min(p.Life, 0.5);
                        }
                        nextY = -0.25;
                        break;
                    case Kind.Spark:
                        p.Vy *= -0.45;
                        p.Vx *= 0.7;
                        nextY = -0.25;
                        break;
                }
            }
            p.Y = nextY;
            return true;
        }
    }
}

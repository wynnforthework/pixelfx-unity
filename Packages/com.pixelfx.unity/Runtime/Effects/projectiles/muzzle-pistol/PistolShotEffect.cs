using static System.Math;
using static PixelFx.ProjectileMuzzle;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/muzzle-pistol.js and projectiles/_lib.js.
    // Muzzle flash, smoke and casing adapted from Sprite Fusion VFX (Hugo Duprez, MIT).
    internal sealed class PistolShotEffect
    {
        internal const int Width = 96, Height = 72, OriginX = 44, OriginY = 66;
        internal const float Duration = 1.8f, DefaultHeight = 26, MinHeight = 12, MaxHeight = 32;
        private const double Step = ImpactParticles.Step;
        private readonly PixelPainter painter;
        private readonly uint[] fire, smoke, brass, warmSmoke;
        private readonly int seed;
        private readonly double tilt, muzzleY;
        private readonly Flash hot, cool;
        private readonly ImpactParticles sparks;
        private readonly Ember[] initialEmbers, embers;
        private readonly Puff[] initialPuffs, puffs;
        private readonly double shellVx, shellVy, shellSpin, shellAngle;
        private int steps;
        private double time;

        private struct Ember
        {
            internal double X, Y, Vx, Vy, Life, MaxLife, Seed;
        }

        private struct Puff
        {
            internal double X, Y, Vx, Vy, StartRadius, EndRadius, Life, Age, Delay, Seed;
            internal double Alpha, Brightness, Drag, Rise, Grow, Curl, Warm;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            bool full = timeline.Quality == PixelFxQuality.Full;
            var cloud = full ? new ProjectileSmokeCloud(18) : null;
            var shot = new PistolShotEffect(painter, settings.seed, Pack(settings.palette), full, settings.height,
                full ? Pack(settings.cloudPalette) : null, full ? Pack(settings.copperPalette) : null);
            return (pixels, _, time, _) =>
            {
                painter.Clear();
                shot.Draw((int)Round(time * 120), cloud);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false, roundRgb: true);
            };

            static uint[] Pack(UnityEngine.Color[] colors) =>
                System.Array.ConvertAll(colors, c => Hex(PixelFxLibrary.Pack(c)));
        }

        // Pistol Shots supplies its own offset canvas, muzzle height and shared smoke buffer.
        internal PistolShotEffect(PixelPainter painter, int seed, uint[] fire, bool full, double height,
            uint[] smoke = null, uint[] brass = null)
        {
            muzzleY = -height;
            this.painter = painter;
            this.seed = seed;
            this.fire = fire;
            var rng = new PixelFxRandom(seed);
            int shapeSeed = (int)rng.Range(0, 1000001);
            tilt = rng.Range(-0.05, 0.05);
            var shape = PixelFxRandom.Hashed(shapeSeed);
            hot = new Flash(shape, true, muzzleY, 1.15, smg: false);
            cool = new Flash(shape, false, muzzleY, 1.15, smg: false);
            if (!full) return;

            this.smoke = smoke ?? DefaultSmoke;
            this.brass = brass ?? DefaultBrass;
            var spray = new ImpactParticles.Particle[6];
            for (int i = 0; i < spray.Length; i++)
            {
                double angle = rng.Range(-0.3, 0.3), speed = rng.Range(180, 400);
                spray[i] = ImpactParticles.Spawn(ref rng, ImpactParticles.ParticleKind.Spark, 3, muzzleY,
                    Cos(angle) * speed, Sin(angle) * speed, rng.Range(0.06, 0.16), White, 1, 0);
            }
            sparks = new ImpactParticles(spray, fire[7], fire[6], fire[4], fire[3]);
            initialEmbers = new Ember[5];
            for (int i = 0; i < initialEmbers.Length; i++)
            {
                double angle = rng.Range(-0.35, 0.25), speed = rng.Range(60, 160), life = rng.Range(0.25, 0.5);
                initialEmbers[i] = new Ember
                {
                    X = 3, Y = muzzleY, Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                    Life = life, MaxLife = life, Seed = rng.Range(0, 100)
                };
            }
            embers = (Ember[])initialEmbers.Clone();
            warmSmoke = new[] { this.smoke[0], Mix(fire[1], this.smoke[1], 0.5), Mix(fire[2], this.smoke[2], 0.4),
                fire[3], fire[4], fire[5], fire[7] };
            initialPuffs = CreateSmoke(ref rng);
            puffs = (Puff[])initialPuffs.Clone();
            shellVx = -rng.Range(25, 45);
            shellVy = -rng.Range(95, 130);
            shellSpin = (rng.Range(0, 1) < 0.5 ? -1 : 1) * rng.Range(22, 32);
            shellAngle = rng.Range(0, 6.28);
        }

        private Puff[] CreateSmoke(ref PixelFxRandom rng)
        {
            var list = new Puff[18];
            for (int i = 0; i < 3; i++)
                list[i] = new Puff
                {
                    X = 3, Y = muzzleY, Vx = rng.Range(70, 120), Vy = rng.Range(-12, 6),
                    StartRadius = 1.6, EndRadius = rng.Range(4.5, 6), Life = rng.Range(0.8, 1.05),
                    Alpha = 0.55, Brightness = 0.85, Drag = 3.5, Rise = 10, Grow = 2,
                    Warm = 0.9, Delay = i * 0.012, Seed = rng.Range(0, 100)
                };
            for (int i = 0; i < 14; i++)
            {
                double k = i / 13.0;
                list[3 + i] = new Puff
                {
                    X = 2, Y = muzzleY, Vx = 115 - 75 * k + rng.Range(-12, 12), Vy = -6 - 10 * k + rng.Range(-5, 5),
                    StartRadius = 1.4, EndRadius = (3.6 + k * 2.6) * rng.Range(0.75, 1.25),
                    Life = 1.15 + k * 0.3, Alpha = 0.62, Brightness = rng.Range(0.85, 1),
                    Drag = 2.2, Rise = 6, Curl = -4.4 + k * 1.8 + rng.Range(-0.5, 0.5),
                    Grow = 1.6, Warm = 0.7, Delay = 0.02 + i * 0.022, Seed = rng.Range(0, 100)
                };
            }
            list[17] = new Puff
            {
                X = -7, Y = muzzleY - 2, Vx = -6, Vy = -18, StartRadius = 1.2, EndRadius = 4,
                Life = 1.05, Alpha = 0.4, Brightness = 0.85, Drag = 2.5, Rise = 8, Grow = 2,
                Delay = 0.03, Seed = rng.Range(0, 100)
            };
            return list;
        }

        internal void Draw(int ageTicks, ProjectileSmokeCloud cloud)
        {
            if (ageTicks < 0 || ageTicks >= 216) return;
            double age = ageTicks / 120.0;
            double pop = Exp(-(age + 0.008) / 0.035);
            if (sparks != null)
            {
                Advance(ageTicks);
                DrawSmoke(cloud, pop);
                DrawCasing(painter, brass, muzzleY, time, shellVx, shellVy, shellSpin, shellAngle,
                    Min(1, (1.75 - time) / 0.3));
            }
            if (ageTicks < 8)
            {
                bool first = ageTicks < 4;
                var flash = first ? hot : cool;
                flash.Draw(painter, tilt, fire, unchecked(seed + (first ? 1 : 2)));
            }
            if (sparks != null)
            {
                sparks.Draw(painter);
                foreach (var p in embers)
                {
                    if (p.Life <= 0) continue;
                    double k = p.Life / p.MaxLife;
                    if (k < 0.25 && Sin(time * 40 + p.Seed) < 0) continue;
                    uint color = fire[k > 0.6 ? 7 : k > 0.3 ? 6 : 4];
                    painter.Dot(p.X, p.Y, color);
                    painter.Glow(p.X, p.Y, 4, color, 0.35 * k);
                }
            }
            painter.Glow(4, muzzleY, 30, fire[4], 0.85 * pop);
            painter.Glow(2, muzzleY, 8, White, 0.5 * pop);
            painter.Glow(4, 0, 16, fire[4], 0.2 * pop);
        }

        private void Advance(int target)
        {
            sparks.Advance(target / 120.0);
            if (target < steps)
            {
                initialPuffs.CopyTo(puffs, 0);
                initialEmbers.CopyTo(embers, 0);
                steps = 0;
                time = 0;
            }
            while (steps < target)
            {
                time += Step;
                steps++;
                for (int i = 0; i < embers.Length; i++)
                {
                    ref var p = ref embers[i];
                    if (p.Life <= 0 || (p.Life -= Step) <= 0) continue;
                    p.Vy += (-30 + Sin(time * 3 + p.Seed) * 20) * Step;
                    p.Vx += Cos(time * 2.3 + p.Seed) * 45 * Step;
                    p.Vx -= p.Vx * 1.6 * Step;
                    p.Vy -= p.Vy * 1.6 * Step;
                    p.X += p.Vx * Step;
                    p.Y += p.Vy * Step;
                }
                for (int i = 0; i < puffs.Length; i++)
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
        }

        private void DrawSmoke(ProjectileSmokeCloud cloud, double pop)
        {
            cloud.Clear();
            foreach (var p in puffs)
            {
                if (p.Delay > 0 || p.Age >= p.Life) continue;
                double k = p.Age / p.Life;
                cloud.Add(p.X, p.Y, p.StartRadius + (p.EndRadius - p.StartRadius) * (1 - Exp(-p.Grow * p.Age)),
                    p.Alpha * Min(1, p.Age * 30) * Pow(1 - k, 1.3), p.Brightness * (1 - k * 0.5),
                    p.Warm * Exp(-p.Age * 5) * (0.4 + pop));
            }
            cloud.Draw(painter, smoke, warmSmoke, 1.5, 0.8, 1.4);
        }
    }
}

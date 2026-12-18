using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/muzzle-shotgun.js and projectiles/_lib.js.
    // Muzzle flash, smoke and casing adapted from Sprite Fusion VFX (Hugo Duprez, MIT).
    internal sealed class ShotgunBlastEffect
    {
        internal const int Width = 160, Height = 88, OriginX = 44, OriginY = 82;
        internal const float Duration = 3.2f, DefaultHeight = 26, MinHeight = 18, MaxHeight = 32;
        private const double Step = ImpactParticles.Step, EjectTime = 0.42, ShellEnd = 3.15;
        private static readonly uint[] DefaultSmoke =
        {
            Hex(0x221e2a), Hex(0x36313f), Hex(0x4e4858), Hex(0x6a6474),
            Hex(0x888192), Hex(0xa8a1b1), Hex(0xc8c1cf)
        };
        private static readonly uint[] DefaultShell =
            { Hex(0x4a0f14), Hex(0x9a1e22), Hex(0xd8423a), Hex(0x8c5c1c), Hex(0xe9b54a) };

        private readonly PixelPainter painter;
        private readonly uint[] fire, smoke, shell, warmSmoke;
        private readonly double muzzleY;
        private readonly Flash[] flashes;
        private readonly (double Cosine, double Sine, double Speed, double Start)[] pellets;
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

        internal static UnityEngine.Color[] SmokePalette() => Palette(DefaultSmoke);
        internal static UnityEngine.Color[] ShellPalette() => Palette(DefaultShell);

        private static UnityEngine.Color[] Palette(uint[] colors) => System.Array.ConvertAll(colors,
            c => (UnityEngine.Color)new UnityEngine.Color32((byte)c, (byte)(c >> 8), (byte)(c >> 16), 255));

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            bool full = timeline.Quality == PixelFxQuality.Full;
            var cloud = full ? new ProjectileSmokeCloud(32) : null;
            var shot = new ShotgunBlastEffect(painter, settings.seed, Pack(settings.palette), full, settings.height,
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

        // Rocket Launcher draws the same flash at its own height on the move's offset canvas.
        internal ShotgunBlastEffect(PixelPainter painter, int seed, uint[] fire, bool full, double height,
            uint[] smokeColors = null, uint[] shellColors = null)
        {
            muzzleY = -height;
            this.painter = painter;
            this.fire = fire;
            var rng = new PixelFxRandom(seed);
            var jitter = new double[32];
            for (int i = 0; i < jitter.Length; i++) jitter[i] = rng.Range(0, 1);
            flashes = new[] { new Flash(jitter, 1, muzzleY), new Flash(jitter, 2, muzzleY), new Flash(jitter, 3, muzzleY) };
            if (!full) return;

            smoke = smokeColors ?? DefaultSmoke;
            shell = shellColors ?? DefaultShell;
            pellets = new (double, double, double, double)[10];
            for (int i = 0; i < pellets.Length; i++)
            {
                double angle = rng.Range(-0.13, 0.13);
                pellets[i] = (Cos(angle), Sin(angle), rng.Range(900, 1150), rng.Range(0, 4));
            }
            var spray = new ImpactParticles.Particle[16];
            for (int i = 0; i < spray.Length; i++)
            {
                double angle = rng.Range(-0.55, 0.55), speed = rng.Range(180, 460);
                spray[i] = ImpactParticles.Spawn(ref rng, ImpactParticles.ParticleKind.Spark, 4, muzzleY,
                    Cos(angle) * speed, Sin(angle) * speed - 20, rng.Range(0.08, 0.3), White, 1, 0);
            }
            sparks = new ImpactParticles(spray, fire[7], fire[6], fire[4], fire[3]);
            initialEmbers = new Ember[7];
            for (int i = 0; i < initialEmbers.Length; i++)
            {
                double angle = rng.Range(-0.5, 0.3), speed = rng.Range(70, 200), life = rng.Range(0.4, 0.9);
                initialEmbers[i] = new Ember
                {
                    X = 4, Y = muzzleY, Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                    Life = life, MaxLife = life, Seed = rng.Range(0, 100)
                };
            }
            embers = (Ember[])initialEmbers.Clone();
            warmSmoke = new[] { smoke[0], Mix(fire[1], smoke[1], 0.5), Mix(fire[2], smoke[2], 0.4),
                fire[3], fire[4], fire[5], fire[7] };
            initialPuffs = CreateSmoke(ref rng);
            puffs = (Puff[])initialPuffs.Clone();
            shellVx = -rng.Range(30, 55);
            shellVy = -rng.Range(110, 150);
            shellSpin = (rng.Range(0, 1) < 0.5 ? -1 : 1) * rng.Range(16, 24);
            shellAngle = rng.Range(0, 6.28);
        }

        private Puff[] CreateSmoke(ref PixelFxRandom rng)
        {
            var list = new Puff[32];
            for (int i = 0; i < 26; i++)
            {
                double angle = rng.Range(-0.45, 0.35), speed = rng.Range(60, 230) * (i < 8 ? 1.15 : 0.8);
                list[i] = new Puff
                {
                    X = 4 + rng.Range(0, 4), Y = muzzleY + rng.Range(-1.5, 1.5),
                    Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                    StartRadius = rng.Range(2.5, 3.5), EndRadius = rng.Range(7, 12.5),
                    Life = rng.Range(2.1, 2.9), Alpha = rng.Range(0.55, 0.72), Brightness = rng.Range(0.9, 1),
                    Drag = rng.Range(2.6, 3.6), Rise = rng.Range(9, 15), Grow = rng.Range(1.8, 2.8),
                    Warm = 1, Delay = rng.Range(0, 0.04), Seed = rng.Range(0, 100)
                };
            }
            for (int i = 0; i < 6; i++)
            {
                list[26 + i] = new Puff
                {
                    X = 2, Y = muzzleY, Vx = rng.Range(15, 50), Vy = -rng.Range(10, 25),
                    StartRadius = 1.5, EndRadius = rng.Range(4, 6), Life = rng.Range(1.8, 2.4),
                    Alpha = 0.5, Brightness = 1, Drag = 2, Rise = 10, Grow = 2, Curl = -rng.Range(1.5, 3),
                    Warm = 0.6, Delay = 0.08 + i * 0.05, Seed = rng.Range(0, 100)
                };
            }
            return list;
        }

        internal void Draw(int ageTicks, ProjectileSmokeCloud cloud)
        {
            if (ageTicks < 0 || ageTicks >= 384) return;
            if (sparks != null) Advance(ageTicks);
            // Repeated additions in the source make tick 12 just shy of 0.1 seconds.
            double age = sparks != null ? time : ageTicks * Step;
            double pop = Exp(-(age + 0.008) / 0.05);
            if (sparks != null)
            {
                DrawSmoke(cloud, pop);
                if (age > EjectTime && age < ShellEnd) DrawCasing();
            }
            if (ageTicks <= 12)
                flashes[ageTicks < 4 ? 0 : ageTicks < 8 ? 1 : 2].Draw(painter, fire);
            if (sparks != null)
            {
                if (age < 0.2) DrawPellets();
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
            painter.Glow(8, muzzleY, 46, fire[4], 0.95 * pop);
            painter.Glow(4, muzzleY, 12, White, 0.6 * pop);
            painter.Glow(10, 0, 30, fire[4], 0.28 * pop);
        }

        private void DrawPellets()
        {
            // Preserve the original shotgun cue's own clip edge inside the larger move canvas.
            const int right = Width - OriginX - 2;
            foreach (var pellet in pellets)
            {
                double head = 6 + pellet.Start + pellet.Speed * time, tail = Max(4, head - 26);
                for (double d = tail; d <= head; d += 0.5)
                {
                    double x = pellet.Cosine * d;
                    if (x > right) break;
                    double u = (d - tail) / Max(1, head - tail);
                    painter.Dot(x, muzzleY + pellet.Sine * d, u > 0.85 ? White : fire[u > 0.5 ? 6 : 4],
                        u > 0.3 ? 1 : u / 0.3);
                }
                if (pellet.Cosine * head < right)
                    painter.Glow(pellet.Cosine * head, muzzleY + pellet.Sine * head, 4, fire[6], 0.5);
            }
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
                    p.Warm * Exp(-p.Age * 5) * (0.25 + pop * 1.2));
            }
            cloud.Draw(painter, smoke, warmSmoke, 1.4, 0.86, 1.4);
        }

        private void DrawCasing()
        {
            const double gravity = 850, floor = -1;
            double x = -9, y = muzzleY, vx = shellVx, vy = shellVy, angle = shellAngle, spin = shellSpin;
            double age = time - EjectTime, start = 0, sinceBounce = -1;
            for (int i = 0; i < 6; i++)
            {
                double flight = (-vy + Sqrt(Max(0, vy * vy + 2 * gravity * (floor - y)))) / gravity;
                double elapsed = age - start;
                if (elapsed < flight)
                {
                    x += vx * elapsed;
                    y = y + vy * elapsed + 0.5 * gravity * elapsed * elapsed;
                    angle += spin * elapsed;
                    break;
                }
                x += vx * flight;
                angle += spin * flight;
                start += flight;
                sinceBounce = age - start;
                y = floor;
                double rebound = (vy + gravity * flight) * 0.35;
                if (rebound < 45)
                {
                    x += vx * 0.6 * ((1 - Exp(-7 * sinceBounce)) / 7);
                    angle = Floor(angle / PI + 0.5) * PI;
                    break;
                }
                vy = -rebound;
                vx *= 0.55;
                spin *= 0.6;
            }

            double ca = Cos(angle), sa = Sin(angle), fade = Clamp((ShellEnd - time) / 0.3, 0, 1);
            for (double d = -1.5; d <= 1.5; d += 0.5)
                painter.Dot(x + ca * d, y + sa * d - 0.5, shell[d > 0.8 ? (d > 1.2 ? 4 : 3) : d > -0.6 ? 2 : 1], fade);
            for (double d = -1; d <= 1; d += 0.5)
                painter.Dot(x + ca * d - sa, y + sa * d + ca - 0.5, shell[d > 0.6 ? 3 : 0], fade);
            if (sinceBounce >= 0 && sinceBounce < 0.07)
                painter.Glow(x, y, 5, shell[4], 0.5 * (1 - sinceBounce / 0.07));
        }

        private sealed class Flash
        {
            private readonly (double Offset, double Cosine, double Sine, double Length, double Width, double Core)[] lobes;
            private readonly int frame;
            private readonly double extent, muzzleY;

            internal Flash(double[] jitter, int frame, double muzzleY)
            {
                this.muzzleY = muzzleY;
                this.frame = frame;
                double k = frame == 1 ? 1 : frame == 2 ? 0.82 : 0.55, w = frame == 1 ? 1 : 1.25;
                lobes = new (double, double, double, double, double, double)[frame == 1 ? 12 : 10];
                lobes[0] = (0.5, 1, 0, 11 * k, 3.6 * w, 0.5);
                for (int i = 0; i < 9; i++)
                {
                    double u = i / 8.0 - 0.5, angle = u * 1.15 + jitter[i * 3] * 0.12;
                    double length = (17 + 11 * (1 - Abs(u) * 1.4) + jitter[i * 3 + 1] * 7) * k;
                    lobes[i + 1] = (2, Cos(angle), Sin(angle), length, (1.7 + jitter[i * 3 + 2]) * w, frame == 1 ? 0.32 : 0);
                }
                if (frame == 1)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        double angle = (i == 0 ? -1 : 1) * (1.6 + jitter[27 + i] * 0.4);
                        lobes[10 + i] = (1, Cos(angle), Sin(angle), 5 + jitter[29] * 3, 1.2, 0);
                    }
                }
                foreach (var lobe in lobes) extent = Max(extent, lobe.Offset + lobe.Length + 2);
            }

            internal void Draw(PixelPainter painter, uint[] fire)
            {
                painter.Shade(-extent, muzzleY - extent, extent, muzzleY + extent, (Flash: this, Fire: fire),
                    static (x, y, q) => (q.Flash.Sample(x, y, q.Fire), 1.0));
            }

            private uint Sample(double x, double y, uint[] fire)
            {
                double along = x, across = y - muzzleY;
                double depth = 1.6 - Sqrt((along - 0.5) * (along - 0.5) + across * across);
                bool hot = depth > 0.6, warm = false;
                for (int i = 0; i < lobes.Length; i++)
                {
                    ref readonly var lobe = ref lobes[i];
                    double u = (along - lobe.Offset) * lobe.Cosine + across * lobe.Sine;
                    if (u < -1.5 || u > lobe.Length + 1) continue;
                    double v = Abs(-(along - lobe.Offset) * lobe.Sine + across * lobe.Cosine);
                    double k = Max(0, u) / lobe.Length;
                    double radius = lobe.Width * Pow(Max(0, 1 - k), 0.8) * Min(1, 0.45 + k * 3);
                    depth = Max(depth, radius - v);
                    if (u < lobe.Length * lobe.Core && v <= radius * 0.5) hot = true;
                    if (radius - v > radius * 0.4) warm = true;
                }
                int cell = (int)Floor(x) * 73 + (int)Floor(y) * 151;
                depth += (PixelFxRandom.At(cell, frame + 9) - 0.5) * 0.5 * Min(1, extent / 14);
                if (depth < -0.85) return 0;
                if (depth < 0) return fire[4 - frame];
                if (frame == 1) return hot ? White : fire[warm ? 7 : 6];
                if (frame == 2) return fire[hot ? 7 : warm ? 6 : 4];
                return fire[hot ? 5 : warm ? 4 : 3];
            }
        }
    }
}

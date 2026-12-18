using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/rocket.js and projectiles/_lib.js.
    // Spark and fire recipes adapted from Sprite Fusion VFX (Hugo Duprez, MIT).
    internal sealed class RocketEffect
    {
        internal const int Width = 288, Height = 76, OriginX = 252, OriginY = 42;
        internal const double Period = 1.2;
        internal const float DefaultSpeed = 120, MinSpeed = 0, MaxSpeed = 300;
        private const double Tau = 2 * PI, Nozzle = -14, JetLength = 22;
        private const int Left = 2 - OriginX;
        private static readonly uint[] DefaultSmoke =
            { Hex(0x26222e), Hex(0x3d3846), Hex(0x5a5463), Hex(0x7e7887), Hex(0xa7a1ad), Hex(0xd0cad2), Hex(0xf1ecee) };
        private static readonly uint[] DefaultMetal =
            { Hex(0x0f0d16), Hex(0x25243a), Hex(0x3e4058), Hex(0x61667f), Hex(0x8e97b0), Hex(0xc4cce0), Hex(0xf2f6ff) };
        private static readonly uint[] DefaultPaint =
            { Hex(0x3a0d14), Hex(0x7c1a22), Hex(0xbd2f2c), Hex(0xec5a45), Hex(0xff9b7e) };
        private static readonly uint Outline = Hex(0x100d17);

        private readonly PixelPainter painter;
        private readonly int seed;
        private readonly uint[] fire, smoke, warmSmoke;
        private readonly double wakeSpeed;
        private readonly uint[] body = new uint[30 * 19];
        private readonly double[] diamonds = new double[4];

        internal static UnityEngine.Color[] MetalPalette() => Palette(DefaultMetal);
        internal static UnityEngine.Color[] PaintPalette() => Palette(DefaultPaint);
        internal static UnityEngine.Color[] SmokePalette() => Palette(DefaultSmoke);

        private static UnityEngine.Color[] Palette(uint[] colors) => System.Array.ConvertAll(colors,
            c => (UnityEngine.Color)new UnityEngine.Color32((byte)c, (byte)(c >> 8), (byte)(c >> 16), 255));

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            bool full = timeline.Quality == PixelFxQuality.Full;
            var cloud = full ? new ProjectileSmokeCloud() : null;
            var rocket = new RocketEffect(painter, settings.seed, Pack(settings.palette), full, settings.rocketSpeed,
                Pack(settings.steelPalette), Pack(settings.paintPalette), full ? Pack(settings.cloudPalette) : null);
            return (pixels, _, time, _) =>
            {
                painter.Clear();
                rocket.Draw(0, time % Period, cloud);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false, roundRgb: true);
            };

            static uint[] Pack(UnityEngine.Color[] colors) =>
                System.Array.ConvertAll(colors, c => Hex(PixelFxLibrary.Pack(c)));
        }

        // Rocket Launcher supplies its own canvas, motion and clock for the flight cue.
        internal RocketEffect(PixelPainter painter, int seed, uint[] fire, bool full, double speed = DefaultSpeed,
            uint[] metal = null, uint[] paint = null, uint[] smokeColors = null)
        {
            this.painter = painter;
            this.seed = seed;
            this.fire = fire;
            wakeSpeed = speed;
            smoke = smokeColors ?? DefaultSmoke;
            BuildBody(metal ?? DefaultMetal, paint ?? DefaultPaint);
            if (full)
                warmSmoke = new[] { Mix(fire[0], smoke[0], 0.5), Mix(fire[1], smoke[1], 0.45),
                    Mix(fire[2], smoke[2], 0.35), fire[3], fire[4], fire[6], fire[7] };
        }

        private void BuildBody(uint[] metal, uint[] coating)
        {
            var solid = new bool[body.Length];
            void Set(int x, int y, uint color)
            {
                int index = (y + 9) * 30 + x + 15;
                body[index] = color;
                solid[index] = true;
            }
            for (int y = -3; y <= 3; y++)
            {
                int row = y + 3;
                uint paint = coating["3443210"[row] - '0'];
                for (int x = -11; x <= 5; x++) Set(x, y, metal["4654321"[row] - '0']);
                Set(-3, y, metal["3443211"[row] - '0']);
                Set(-9, y, paint);
                Set(-8, y, paint);
                for (int x = 6; x <= 13 - 2 * Abs(y); x++) Set(x, y, paint);
                if (Abs(y) <= 2) Set(-12, y, metal[y < 0 ? 3 : 2]);
                Set(-13, y, metal[y < -1 ? 2 : 1]);
                Set(-14, y, fire[Abs(y) < 2 ? 8 : 5]);
            }
            Set(7, -2, White);
            Set(8, -2, White);
            Set(9, -1, coating[4]);
            Set(13, 0, coating[4]);
            for (int i = 0; i < 4; i++)
            for (int x = -13; x <= -8 - i; x++)
            {
                bool edge = x == -8 - i;
                Set(x, -4 - i, metal[edge ? 5 : i > 1 ? 4 : 3]);
                Set(x, 4 + i, metal[edge ? 3 : i > 1 ? 1 : 2]);
            }

            // A custom palette may contain the outline color. Track shape separately from color.
            for (int y = 0; y < 19; y++)
            for (int x = 0; x < 30; x++)
            {
                int i = y * 30 + x;
                if (solid[i]) continue;
                if ((x > 0 && solid[i - 1]) || (x < 29 && solid[i + 1]) ||
                    (y > 0 && solid[i - 30]) || (y < 18 && solid[i + 30]))
                    body[i] = Outline;
            }
        }

        internal void Draw(double x, double time, ProjectileSmokeCloud cloud)
        {
            int frame = (int)Floor(time * 30 + 1e-6), bob = Bob(time);
            // Pixel strokes snap to local cells. Lighting and the jet keep sub-pixel placement.
            int cell = (int)Floor(x + 0.5);
            double flicker = 0.84 + 0.32 * PixelFxRandom.At(frame, seed, 1);
            double length = JetLength * flicker, wobble = 0.92 + 0.16 * PixelFxRandom.At(frame, seed, 2);
            if (warmSmoke != null)
            {
                DrawSmoke(x, time, cloud);
                painter.Glow(x + Nozzle - JetLength - 6, bob, 26, fire[4], 0.24 * flicker);
                DrawEmbers(x, cell, time, frame);
                DrawFlames(x, cell, time);
                DrawSparks(x, cell, time, false);
                DrawSparks(x, cell, time, true);
            }

            int noise = unchecked(frame + seed * 31);
            for (int i = 0; i < diamonds.Length; i++)
                diamonds[i] = 3.6 + i * 4.3 + (PixelFxRandom.At(noise, i, 41) - 0.5) * 0.7;
            double center = bob + 0.5;
            painter.Shade(x + Nozzle - length - 2, center - 6, x + Nozzle, center + 6,
                (Self: this, x, center, length, wobble, noise),
                static (px, py, q) => (q.Self.Jet(px - q.x, py, q.center, q.length, q.wobble, q.noise), 1.0));

            for (int i = 0; i < body.Length; i++)
                if (body[i] != 0) painter.Dot(cell + i % 30 - 15, bob + i / 30 - 9, body[i]);
            painter.Glow(x + Nozzle - 10, bob, 60, fire[4], 0.28 * flicker);
            painter.GlowLine(x + Nozzle - 3, center, x + Nozzle - length * 0.9, center, 11, fire[4], 0.2);
            painter.Glow(x + Nozzle - 1, center, 8, fire[7], 0.45);
            painter.Glow(x + Nozzle + 3, bob + 5, 12, fire[4], 0.22 * flicker);
        }

        private uint Jet(double x, double y, double center, double length, double wobble, int noise)
        {
            double u = Nozzle - x, q = u / length;
            if (u < 0 || q > 1.05) return 0;
            double dy = Abs(y - center), t = Min(q, 1);
            double width = (2.6 + 2.4 * Pow(t, 0.7)) * (1 - t * t) * wobble;
            double random = PixelFxRandom.At((int)Floor(x) * 7 + (int)Floor(y) * 131, noise);
            double depth = width - dy + (random - 0.5) * 0.9 * Min(1, 0.25 + q * 2);
            if (depth < -0.5) return 0;
            if (depth < 0.5) return fire[q < 0.45 ? 3 : 2];
            for (int i = 0; i < diamonds.Length && diamonds[i] <= length * 0.72; i++)
            {
                double distance = Abs(u - diamonds[i]) / (1.9 - i * 0.15) + dy / (1.7 - i * 0.25);
                if (distance < 1) return fire[distance < 0.55 && i < 3 ? 8 : 7];
            }
            if (u < 1.6 && dy < 1.6) return fire[8];
            double level = (1 - dy / Max(0.6, width)) * (1 - Pow(t, 1.5));
            return fire[level > 0.62 && u < 3 ? 7 : level > 0.38 ? 5 : level > 0.16 ? 4 : 3];
        }

        // Upstream uses a loop with a populated plume from the first sample.
        private static double Age(double time, int index, int count) =>
            ((time - index * Period / count + 1e-7) % Period + Period) % Period;

        private static int Bob(double time) => (int)Floor(Sin(time / Period * Tau) * 0.62 + 0.5);

        private (double X, double Y, double Vx, double Vy) Wake(double x, double y, double vx, double vy,
            double age, double drag, double gravity)
        {
            double e = Exp(-drag * age), travel = (1 - e) / drag, terminal = gravity / drag;
            return (x + vx * travel - wakeSpeed * age, y + terminal * age + (vy - terminal) * travel,
                vx * e - wakeSpeed, terminal + (vy - terminal) * e);
        }

        private void DrawSmoke(double offset, double time, ProjectileSmokeCloud cloud)
        {
            cloud.Clear();
            int stream = unchecked(seed + 1);
            for (int i = 0; i < 66; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(1.1, 1.45);
                for (double age = Age(time, i, 66); age < life; age += Period)
                {
                    var rng = new PixelFxRandom(stream, i);
                    var puff = Wake(Nozzle - JetLength * rng.Range(0.62, 0.8), Bob(time - age) + rng.Range(-1, 1),
                        -rng.Range(75, 105), rng.Range(-20, 20), age, 3, 0);
                    double k = age / life, rise = 0.5 * rng.Range(6, 16) * age * age;
                    double sway = Sin(age * 2.3 + rng.Range(0, Tau)) * age * 2;
                    double radius = rng.Range(2.2, 3) + ((rng.Range(0, 1) < 0.25 ? rng.Range(14, 19) : rng.Range(8, 13))
                        - 2.6) * (1 - Exp(-2.2 * age));
                    if (puff.X - radius < Left + 1) continue;
                    double fade = Clamp((puff.X - radius - Left) / 40, 0, 1);
                    double alpha = Min(1, age * 16) * Pow(1 - k, 1.25) * 0.68 * (fade * fade * (3 - 2 * fade));
                    cloud.Add(puff.X, puff.Y - rise + sway, radius, alpha,
                        Clamp(0.95 - k * 0.75 + rng.Range(-0.08, 0.08), 0, 1), Exp(-age * rng.Range(3.5, 6)));
                }
            }
            cloud.Draw(painter, smoke, warmSmoke, 1.3, 0.86, 1.5, offset);
        }

        private void DrawEmbers(double offset, int cell, double time, int frame)
        {
            int stream = unchecked(seed + 4);
            for (int i = 0; i < 9; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(0.6, 1.1), age = Age(time, i, 9);
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                double k = 1 - age / life;
                var ember = Wake(Nozzle - JetLength * 0.6, Bob(time - age), -rng.Range(40, 120),
                    rng.Range(-40, 30), age, 2.5, -8);
                if (ember.X < Left + 2 || (k < 0.3 && PixelFxRandom.At(frame, (int)rng.Range(0, 1000)) < 0.5)) continue;
                uint color = fire[k > 0.6 ? 6 : k > 0.3 ? 4 : 2];
                painter.Dot(cell + ember.X, ember.Y, color);
                painter.Glow(offset + ember.X, ember.Y, 3, color, 0.35 * k);
            }
        }

        private void DrawFlames(double offset, int cell, double time)
        {
            int stream = unchecked(seed + 3);
            for (int i = 0; i < 30; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(0.08, 0.16), age = Age(time, i, 30);
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                double k = age / life;
                var flame = Wake(Nozzle - JetLength * rng.Range(0.6, 0.9), Bob(time - age) + rng.Range(-1.5, 1.5),
                    -rng.Range(10, 50), rng.Range(-12, 12), age, 4, -30);
                int index = 7 - (int)Floor(Pow(k, 0.7) * 4);
                double radius = rng.Range(1.2, 2.2) * (1 - k * 0.6);
                painter.Circle((radius < 0.6 ? cell : offset) + flame.X, flame.Y, radius, fire[index - 2]);
                painter.Circle((radius * 0.65 < 0.6 ? cell : offset) + flame.X + radius * 0.25,
                    flame.Y - radius * 0.1, radius * 0.65, fire[index]);
                painter.Glow(offset + flame.X, flame.Y, radius * 2.4 + 2, fire[index], 0.2 * (1 - k));
            }
        }

        private void DrawSparks(double offset, int cell, double time, bool longLived)
        {
            int stream = unchecked(seed + (longLived ? 6 : 2)), count = longLived ? 8 : 30;
            for (int i = 0; i < count; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(longLived ? 0.5 : 0.18, longLived ? 0.8 : 0.45);
                double age = Age(time, i, count);
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                var spark = longLived
                    ? Wake(Nozzle - rng.Range(4, JetLength * 0.8), Bob(time - age) + rng.Range(-1, 1),
                        -rng.Range(10, 80), rng.Range(-60, 10), age, 1.8, 170)
                    : Wake(Nozzle - rng.Range(2, JetLength * 0.7), Bob(time - age) + rng.Range(-1.5, 1.5),
                        -rng.Range(20, 190), rng.Range(-80, 50), age, 2.6, 160);
                if (spark.X <= Left + 10) continue;
                double speed = Sqrt(spark.Vx * spark.Vx + spark.Vy * spark.Vy), length = Min(9, 1 + speed * 0.022);
                double dx = spark.Vx / speed * length, dy = spark.Vy / speed * length, k = 1 - age / life;
                uint head = fire[k > 0.6 ? 7 : k > 0.3 ? 6 : 4];
                double x = cell + spark.X, y = spark.Y;
                painter.Line(x - dx, y - dy, x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : fire[3]);
                painter.Line(x - dx * 0.45, y - dy * 0.45, x, y, head);
                painter.Glow(offset + spark.X, spark.Y, 3, head, (longLived ? 0.5 : 0.45) * k);
            }
        }
    }
}

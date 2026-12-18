using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/bullet-tracer.js and beat/wake from _lib.js.
    // Spark and streak recipes adapted from Sprite Fusion impact, MIT, (c) 2026 Hugo Duprez.
    internal sealed class BulletTracerEffect
    {
        internal const int Width = 200, Height = 40, OriginX = 184, OriginY = 18;
        internal const float MinLength = 24, MaxLength = 176, DefaultLength = 120;
        internal const float MinSpeed = 0, MaxSpeed = 1040, DefaultSpeed = 520;
        internal const double Period = 0.6;
        private const double Tau = 2 * PI, Left = 2 - OriginX;
        private static readonly string[] Slug = { "..oyyp..", ".ypwwwwp", "ywwwwwww", ".ypwwwwp", "..oyyp.." };
        private static readonly uint[] DefaultSmoke = { Hex(0x2e2a36), Hex(0x46404f), Hex(0x625b6b), Hex(0x817a8a), Hex(0xa39caa) };
        private readonly PixelPainter painter;
        private readonly uint[] fire, smoke;
        private readonly double length, hot, drift;
        private readonly int seed;

        internal static UnityEngine.Color[] SmokePalette() => System.Array.ConvertAll(DefaultSmoke,
            c => (UnityEngine.Color)new UnityEngine.Color32((byte)c, (byte)(c >> 8), (byte)(c >> 16), 255));

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            var cloud = timeline.Quality == PixelFxQuality.Full ? new ProjectileSmokeCloud() : null;
            var tracer = new BulletTracerEffect(painter, settings.seed,
                System.Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c))),
                System.Array.ConvertAll(settings.cloudPalette, c => Hex(PixelFxLibrary.Pack(c))),
                settings.tracerLength, settings.tracerSpeed);
            return (pixels, _, time, _) =>
            {
                painter.Clear();
                tracer.Draw(0, time % Period, cloud);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false, roundRgb: true);
            };
        }

        internal BulletTracerEffect(PixelPainter painter, int seed, uint[] fire, uint[] smoke = null,
            double length = DefaultLength, double speed = DefaultSpeed)
        {
            this.painter = painter;
            this.fire = fire;
            this.seed = seed;
            this.smoke = smoke ?? DefaultSmoke;
            this.length = length;
            hot = length * 0.32;
            drift = speed * 0.35;
        }

        internal void Draw(double x, double time, ProjectileSmokeCloud cloud)
        {
            // Pixel strokes transform the center of a local cell. The shader and lights
            // instead follow the continuous position of the projectile.
            int cell = (int)Floor(x + 0.5);
            double phase = Tau * time / Period;
            int frame = (int)Floor(time * 30 + 1e-6);
            if (cloud != null) DrawSmoke(cloud, x, time);
            painter.Shade(x - hot - 1, -4, x + 1, 5, (Self: this, x, time, phase),
                static (px, py, q) => q.Self.Core(q.x - px, py, q.time, q.phase));

            for (double d = hot; d <= length; d += 0.5)
            {
                double u = d / length;
                if (u > 0.55 && PixelFxRandom.At((int)Floor(d / 3), frame, seed) < (u - 0.55) * 1.6) continue;
                double h = Heat(d, time, phase);
                int index = h > 0.55 ? 6 : h > 0.42 ? 5 : h > 0.3 ? 4 : h > 0.18 ? 3 : h > 0.08 ? 2 : 1;
                painter.Dot(cell - d, Y(d, phase), fire[index], u < 0.85 ? 1 : (1 - u) / 0.15);
            }
            painter.GlowLine(x - 2, 1, x - length * 0.45, 1, 6, fire[4], 0.35);
            painter.GlowLine(x - 2, 1, x - length * 0.2, 1, 3, fire[7], 0.3);
            if (cloud != null) DrawSparks(cell, x, time);

            for (int row = 0; row < Slug.Length; row++)
            for (int col = 0; col < Slug[row].Length; col++)
            {
                char c = Slug[row][col];
                if (c != '.') painter.Dot(cell + col - 1, row - 1, c == 'w' ? White : fire[c == 'p' ? 7 : c == 'y' ? 6 : 5]);
            }
            painter.Glow(x + 2, 1, 24, fire[4], 0.5);
            painter.Glow(x + 3, 1, 8, White, 0.55);
        }

        private double Y(double d, double phase) => 0.5 + Sin(d * 0.09 + phase * 2) * (d / length) * 0.8;

        private double Heat(double d, double time, double phase) => 1 - Pow(d / length, 0.8)
            + FireDrawing.Noise(d * 0.12 - time * 40, seed) * 0.12 + 0.08 * Sin(d * 0.35 - phase * 9);

        private (uint, double) Core(double d, double y, double time, double phase)
        {
            double u = d / hot;
            if (u < 0 || u > 1) return default;
            double w = 0.7 + 2.3 * Pow(1 - u, 1.4) * (0.9 + 0.1 * Sin(d * 0.8 - phase * 12));
            double v = Abs(y - Y(d, phase)) / w;
            if (v > 1) return default;
            double h = Heat(d, time, phase);
            uint color = v < 0.38 ? (h > 0.8 ? White : fire[7]) :
                v < 0.7 ? fire[h > 0.75 ? 7 : h > 0.6 ? 6 : 5] : fire[u < 0.5 ? 5 : 4];
            return (color, 1);
        }

        // The source is a loop. A newly fired round already has a populated wake.
        private static double Age(double t, int i, int count) =>
            ((t - i * Period / count + 1e-7) % Period + Period) % Period;

        private void DrawSmoke(ProjectileSmokeCloud cloud, double offset, double time)
        {
            int stream = unchecked(seed + 7);
            cloud.Clear();
            for (int i = 0; i < 18; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(0.5, 0.7);
                for (double age = Age(time, i, 18); age < life; age += Period)
                {
                    var rng = new PixelFxRandom(stream, i);
                    double k = age / life, x = -length * rng.Range(0.45, 0.8) - age * 90;
                    double y = 0.5 + Sin(age * 6 + rng.Range(0, Tau)) * age * 3 - age * age * 8;
                    if (x < Left + 6) continue;
                    double fade = Clamp((x - Left) / 30, 0, 1);
                    double alpha = 0.55 * (1 - k) * Min(1, age * 8) * fade * fade * (3 - 2 * fade);
                    cloud.Add(x, y, 1.2 + age * 4, alpha, 0.95 - k * 0.4, 0);
                }
            }
            cloud.Draw(painter, smoke, smoke, 1.2, 0.6, 1, offset);
        }

        private void DrawSparks(int cell, double offset, double time)
        {
            int stream = unchecked(seed + 2);
            const double drag = 3, terminal = 260 / drag;
            for (int i = 0; i < 16; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(0.1, 0.28);
                double age = Age(time, i, 16);
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                double x = -rng.Range(4, length * 0.5), y = 0.5 + rng.Range(-0.5, 1);
                double vx = -rng.Range(10, 80), vy = rng.Range(-60, 50);
                double e = Exp(-drag * age), travel = (1 - e) / drag;
                x += vx * travel - drift * age;
                y += terminal * age + (vy - terminal) * travel;
                if (x <= Left + 8) continue;
                vx = vx * e - drift;
                vy = terminal + (vy - terminal) * e;
                double magnitude = Sqrt(vx * vx + vy * vy), trail = Min(6, 1 + magnitude * 0.012);
                double dx = vx / magnitude * trail, dy = vy / magnitude * trail, k = 1 - age / life;
                uint head = fire[k > 0.6 ? 7 : k > 0.3 ? 6 : 4];
                painter.Line(cell + x - dx, y - dy, cell + x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : fire[3]);
                painter.Line(cell + x - dx * 0.45, y - dy * 0.45, cell + x, y, head);
                painter.Glow(offset + x, y, 3, head, 0.45 * k);
            }
        }
    }
}

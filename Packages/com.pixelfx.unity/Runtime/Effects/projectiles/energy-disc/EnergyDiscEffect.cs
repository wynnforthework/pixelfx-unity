using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/energy-disc.js and beat/wake/spark from _lib.js.
    // Tangent sparks adapted from Sprite Fusion energy and impact, MIT, (c) 2026 Hugo Duprez.
    internal sealed class EnergyDiscEffect
    {
        internal const int Width = 120, Height = 52, OriginX = 92, OriginY = 26;
        internal const float Period = 0.5f;
        internal const float MinRadius = 5, MaxRadius = 18, DefaultRadius = 9;
        internal const int MinTeeth = 3, MaxTeeth = 16, DefaultTeeth = 8;
        internal const float MinSpeed = 0, MaxSpeed = 440, DefaultSpeed = 220;
        private const double Tau = 2 * PI, Left = 2 - OriginX;
        private readonly PixelPainter painter;
        private readonly uint[] palette;
        private readonly int seed;
        private readonly double radius, segment, drift;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new EnergyDiscEffect(timeline).Render;

        private EnergyDiscEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            palette = System.Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            radius = settings.discRadius;
            segment = Tau / settings.discTeeth;
            drift = settings.discSpeed * 0.6;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            int frame = (int)Floor(time % Period * 30 + 1e-6);
            // Match upstream's repeated 30 Hz additions even on a seek. Direct division
            // can put a tooth on the opposite side of a color boundary at frame 14.
            double t = 0;
            for (int i = 0; i < frame; i++) t += 1.0 / 30;
            double rotation = Tau * 3 * t / Period;
            painter.Clear();
            if (full) SpeedLines(t);
            painter.GlowLine(-2, 0, -26, 0, 8, palette[3], 0.35);
            if (full) Sparks(t, rotation);

            double edge = radius + 5;
            painter.Shade(-edge, -edge, edge, edge, (disc: this, rotation),
                static (x, y, s) => (s.disc.Blade(x, y, s.rotation), 1));
            Filaments(frame);
            ExplosionDrawing.Ring(painter, radius + 0.5, 1, palette[6], 1);
            painter.Glow(0, 0, 30, palette[3], 0.4);
            painter.Glow(0, 0, 6, palette[5], 0.35);
            painter.Glow(Cos(rotation) * radius, Sin(rotation) * radius, 5, palette[6], 0.4);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private uint Blade(double x, double y, double rotation)
        {
            double r = Sqrt(x * x + y * y);
            if (r > radius + 4.6) return 0;
            if (r < 1.8) return White;
            if (r < 2.9) return palette[1];
            double angle = Atan2(y, x);
            if (r <= radius)
            {
                if (r > radius - 1.1) return palette[5];
                double arm = Sin(3 * (angle - rotation * 0.5) - r * 0.85);
                return palette[arm > 0.65 ? 5 : arm > 0.2 ? 4 : arm > -0.3 ? 3 : 2];
            }

            double phase = (angle - rotation) / segment;
            phase -= Floor(phase);
            if (r - radius < 4.2 * Pow(phase, 1.4))
                return phase > 0.86 ? White : palette[phase > 0.6 ? 6 : phase > 0.35 ? 5 : 4];
            return r - radius < 1.6 ? palette[2] : 0;
        }

        private void Filaments(int frame)
        {
            for (int j = 0; j < 3; j++)
            {
                var rng = new PixelFxRandom(frame, j, seed);
                double start = rng.Range(0, Tau);
                double x = Cos(start) * 2.5, y = Sin(start) * 2.5;
                for (int i = 1; i <= 4; i++)
                {
                    double r = 2.5 + (radius - 3) * i / 4;
                    double angle = start + i * 0.25 + rng.Range(-0.35, 0.35);
                    double nextX = Cos(angle) * r, nextY = Sin(angle) * r;
                    painter.Line(x, y, nextX, nextY, j == 0 ? White : palette[6]);
                    x = nextX;
                    y = nextY;
                }
            }
        }

        // Both emitters use lifetimes shorter than one cycle. Sample the latest birth directly.
        private static double Age(double t, int index, int count) =>
            (t - index * (double)Period / count + 1e-7 + Period) % Period;

        private void SpeedLines(double t)
        {
            int stream = unchecked(seed + 4);
            for (int i = 0; i < 8; i++)
            {
                double age = Age(t, i, 8), life = new PixelFxRandom(stream, i, 911).Range(0.12, 0.22);
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                double k = age / life, side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double x = -2 - age * rng.Range(180, 260), length = rng.Range(8, 16) * (0.5 + k);
                if (x - length < Left) continue;
                double y = side * (radius + rng.Range(0.5, 3));
                painter.Line(x, y, x - length, y, palette[k < 0.35 ? 5 : k < 0.7 ? 4 : 3],
                    static (u, ink) => (ink, u < 0.65 ? 1 : (1 - u) / 0.35));
            }
        }

        private void Sparks(double t, double rotation)
        {
            const double drag = 2.4, terminal = 60 / drag;
            for (int i = 0; i < 20; i++)
            {
                double age = Age(t, i, 20), life = new PixelFxRandom(seed, i, 911).Range(0.12, 0.3);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                rng.Range(0, Tau); // The upstream angle expression consumes this draw with zero weight.
                double angle = rotation + rng.Range(0, Tau), speed = rng.Range(120, 230);
                double c = Cos(angle), s = Sin(angle), tip = radius + 3.5;
                double e = Exp(-drag * age), travel = (1 - e) / drag;
                double x = c * tip - s * speed * travel - drift * age;
                double y = s * tip + terminal * age + (c * speed - terminal) * travel;
                if (x <= Left + 8 || Abs(y) >= 23) continue;

                double vx = -s * speed * e - drift, vy = terminal + (c * speed - terminal) * e;
                double magnitude = Sqrt(vx * vx + vy * vy);
                if (magnitude == 0) magnitude = 1;
                double length = Min(7, 1 + magnitude * 0.014), k = 1 - age / life;
                double dx = vx / magnitude * length, dy = vy / magnitude * length;
                uint head = k > 0.6 ? White : palette[k > 0.3 ? 5 : 4];
                painter.Line(x - dx, y - dy, x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : palette[3]);
                painter.Line(x - dx * 0.45, y - dy * 0.45, x, y, head);
                painter.Glow(x, y, 3, head, 0.45 * k);
            }
        }
    }
}

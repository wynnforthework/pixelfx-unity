using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/laser-bolt.js and beat from _lib.js.
    // Energy beam adapted from Sprite Fusion, MIT, (c) 2026 Hugo Duprez.
    internal sealed class LaserBoltEffect
    {
        internal const int Width = 128, Height = 32, OriginX = 108, OriginY = 16;
        internal const float Period = 0.5f, MinLength = 12, MaxLength = 96, DefaultLength = 40;
        private const double Tau = 2 * PI;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] palette;
        private readonly double length;
        private readonly int seed;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new LaserBoltEffect(timeline).Render;

        private LaserBoltEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            palette = System.Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            length = settings.laserLength;
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            double t = time % Period, phase = t / Period;
            int frame = (int)Floor(t * 30 + 1e-6);
            painter.Clear();
            if (full) DrawTail(t, phase, frame);
            painter.Shade(-length - 1, -5, 4, 6, (bolt: this, phase, frame),
                static (x, y, s) => (s.bolt.Beam(x, y, s.phase, s.frame), 1));
            if (full) DrawSparks(phase);

            double glint = 0.75 + 0.25 * Sin(phase * Tau * 2);
            ExplosionDrawing.Sparkle(painter, 1, 0.5, 3 + Floor(glint * 2 + 0.5), palette[6], palette[4], 0.5);
            painter.GlowLine(1, 0.5, -length, 0.5, 9, palette[3], 0.4);
            painter.Glow(-2, 0.5, 20, palette[3], 0.5 * glint);
            painter.Glow(1, 0.5, 6, White, 0.25);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private uint Beam(double x, double y, double phase, int frame)
        {
            double d = 3 - x, u = d / (length + 3);
            if (u < 0 || u > 1) return 0;
            double head = x > 0 ? Sqrt(Max(0, 1 - x * x / 9)) : 1;
            double width = (3.4 * Pow(1 - u, 0.9) + 0.5) * head * (1 + 0.08 * Sin(d * 0.9 - phase * Tau * 4));
            double v = Abs(y - 0.5) / width;
            if (v > 1.2 || (v > 1 && (u > 0.5 || PixelFxRandom.At((int)Floor(x), frame) > 0.6))) return 0;

            int band = v < 0.22 ? (u < 0.6 ? 7 : 6) : v < 0.45 ? (u > 0.5 ? 5 : 6) :
                v < 0.72 ? 4 : v <= 1 ? 3 : 2;
            double pulse = ((d * 0.05 - phase * 3) % 1 + 1) % 1;
            if (v < 0.72 && pulse < 0.12) band = Min(7, band + 1);
            return palette[band];
        }

        private void DrawTail(double t, double phase, int frame)
        {
            // Each dash lives for less than a cycle. Its last birth is enough for any seek.
            const int count = 14;
            for (int i = 0; i < count; i++)
            {
                double age = (t - i * (double)Period / count + 1e-7 + Period) % Period;
                double life = new PixelFxRandom(seed, i, 911).Range(0.18, 0.3);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double k = age / life, x = -length * 0.8 - age * rng.Range(150, 230);
                double dash = rng.Range(3, 7) * (1 - k * 0.5);
                double y = 0.5 + Sin(x * 0.25 + phase * Tau * 2) * (0.5 + k * 1.5) + rng.Range(-0.6, 0.6) * k;
                if (x - dash < 2 - OriginX || PixelFxRandom.At(frame, (int)rng.Range(0, 1000)) < k * 0.5) continue;
                painter.Line(x, y, x - dash, y, palette[k < 0.3 ? 5 : k < 0.6 ? 4 : 3]);
                if (k < 0.4) painter.Glow(x - dash / 2, y, 4, palette[4], 0.3 * (1 - k));
            }
        }

        private void DrawSparks(double phase)
        {
            for (int strand = 0; strand < 2; strand++)
            for (int d = 2; d < length * 0.7; d++)
            {
                double a = d * 0.45 - phase * Tau * 3 + strand * PI, depth = Cos(a);
                if (depth <= 0.3) continue;
                double y = 0.5 + Sin(a) * (2.2 * (1 - d / length) + 0.6);
                painter.Dot(-d, y, depth > 0.8 ? White : palette[6]);
            }
        }
    }
}

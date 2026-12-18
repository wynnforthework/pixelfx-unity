using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/hologram.js. See NOTICE.txt.
    internal sealed partial class HologramEffect
    {
        internal const int Width = 112, Height = 104, OriginX = 56, OriginY = 92;
        internal const int Period = 4;
        private const double Tau = 2 * PI, Radius = 16, Lens = -6;
        private static readonly double[] Times = BuildTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, metal;
        private readonly uint split;
        private readonly int seed;
        private readonly (double Born, double Life, double Offset, uint Ink)[] bits;
        private readonly (int Row, int Height, int Shift)[] tears = new (int, int, int)[2];
        private bool flicker;
        private double cx, cy, scanY;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new HologramEffect(timeline).Render;

        private HologramEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            seed = settings.seed;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            metal = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            split = Hex(PixelFxLibrary.Pack(settings.sparkPalette[0]));
            if (timeline.Quality != PixelFxQuality.Full) return;

            // cycle() uses independent clocks and appearance streams for each bit.
            bits = new (double, double, double, uint)[18];
            for (int i = 0; i < bits.Length; i++)
            {
                var clock = new PixelFxRandom(seed + 1, i, 911);
                var look = new PixelFxRandom(seed + 1, i);
                bits[i] = (clock.Range(0, Period), clock.Range(0.8, 1.4), look.Range(-0.8, 0.8),
                    look.Range(0, 1) < 0.3 ? White : colors[5]);
            }
        }

        private static double[] BuildTimes()
        {
            // Reproduce the source's accumulated clock for floor(t * 30) and scanline boundaries.
            var times = new double[Period * 30];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength)
        {
            painter.Clear();
            double t = Times[(int)Round(seconds * 30) % Times.Length], phase = t / Period;
            cy = -50 + 1.5 * Sin(Tau * phase * 2);
            PrepareGlitch(t);
            DrawProjector(phase);
            DrawCone(t, phase);
            DrawCrystal(phase);
            double light = flicker ? 0.5 : 1;
            painter.Glow(cx, cy, Radius * 2.2, colors[4], 0.36 * light);
            painter.Glow(cx, cy - Radius * 0.6, Radius, colors[5], 0.15 * light);
            if (Abs(scanY - cy) < Radius * 1.4)
                painter.GlowLine(cx - Radius, scanY, cx + Radius, scanY, 5, colors[5], 0.3 * light);
            painter.Glow(0, -2, 22, colors[4], 0.2);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void PrepareGlitch(double t)
        {
            double power = t >= 0.92 && t < 1.04 ? 1 : t >= 2.55 && t < 2.75 ? 1.4
                : t >= 3.42 && t < 3.48 ? 0.7 : 0;
            int frame = (int)Floor(t * 30);
            flicker = power > 0 && PixelFxRandom.At(seed, frame) < 0.5;
            cx = power == 0 ? 0 : (PixelFxRandom.At(seed, frame, 2) < 0.5 ? -2 : 2) * power;
            if (power == 0) return;
            for (int i = 0; i < tears.Length; i++)
            {
                int row = (int)Floor(cy - Radius + PixelFxRandom.At(seed, frame, i) * Radius * 2);
                int height = 2 + (int)(PixelFxRandom.At(seed, frame, i, 1) * 4);
                int shift = (int)Floor((PixelFxRandom.At(seed, frame, i, 2) - 0.5) * 10 * power + 0.5);
                tears[i] = (row, height, shift);
            }
        }

        private void Put(double x, double y, uint ink, double alpha = 1)
        {
            if (cx != 0)
            {
                int row = (int)Floor(y);
                if (flicker && (row & 1) != 0) return;
                foreach (var band in tears)
                {
                    if (row < band.Row || row >= band.Row + band.Height) continue;
                    if (band.Shift != 0)
                    {
                        x += band.Shift;
                        painter.Dot(x, y, split, alpha * 0.8);
                        x += Sign(band.Shift);
                    }
                    break;
                }
            }
            painter.Dot(x, y, ink, alpha);
        }

        private void DrawProjector(double phase)
        {
            painter.Shade(-16, -8, 16, 2, metal, static (x, y, steel) =>
            {
                double dx = x / 15, dy = (y + 5) / 3, d = dx * dx + dy * dy;
                if (d <= 1) return (steel[d > 0.8 ? 0 : y < -6 ? 5 : 3], 1);
                if (Abs(x) > 15 || y <= -5 || y > 0) return default;
                return (steel[Abs(x) > 14 ? 0 : x < -6 ? 3 : x > 6 ? 1 : 2], 1);
            });
            painter.Shade(-5.5, Lens - 1.1, 5.5, Lens + 2.1, colors, static (x, y, c) =>
            {
                double dx = x / 5.5, dy = (y - Lens - 0.5) / 1.6, d = Sqrt(dx * dx + dy * dy);
                return d > 1 ? default : (d < 0.4 ? White : d < 0.8 ? c[6] : c[4], 1);
            });
            for (int i = 0; i < 4; i++)
            {
                double k = 0.5 + 0.5 * Cos(Tau * (2 * phase - i / 4.0));
                painter.Dot(-9 + i * 6, -2, k > 0.7 ? colors[6] : colors[3]);
            }
        }

        private void DrawCone(double t, double phase)
        {
            double top = cy + Radius * 1.3;
            for (int y = (int)Ceiling(top); y < Lens; y++)
            {
                double v = (y - Lens) / (top - Lens), w = 4 + Radius * v;
                bool lit = ((y + t * 24) % 5 + 5) % 5 < 1;
                int edge = (int)Ceiling(w);
                for (int x = -edge; x <= edge; x++)
                {
                    double q = Abs(x + 0.5) / w;
                    if (q > 1) continue;
                    if (q > 1 - 1 / w) Put(x, y, v < 0.5 ? colors[5] : colors[4]);
                    else painter.BlendPixel(x + 0.5, y + 0.5, lit ? colors[5] : colors[4],
                        (0.05 + 0.12 * (1 - v)) * (1 - 0.6 * q * q) + (lit ? 0.06 : 0));
                }
            }
            painter.Glow(0, Lens, 12, colors[5], 0.6);
            for (int i = 0; i < 56; i++)
            {
                if (i % 7 >= 5) continue;
                double angle = i / 56.0 * Tau - phase * Tau, depth = Sin(angle);
                Put(Cos(angle) * (Radius + 4), top + depth * 3,
                    depth > 0 ? colors[6] : colors[4], depth > 0 ? 1 : 0.7);
            }
            painter.GlowLine(-Radius - 4, top, Radius + 4, top, 4, colors[4], 0.2);
            if (bits == null) return;
            foreach (var bit in bits)
            {
                double age = ((t - bit.Born) % Period + Period) % Period;
                if (age >= bit.Life) continue;
                double k = age / bit.Life;
                Put(bit.Offset * (4 + (Radius - 2) * k), Lens - 2 + (top - (Lens - 2)) * k,
                    bit.Ink, Min(1, (1 - k) * 2));
            }
        }
    }
}

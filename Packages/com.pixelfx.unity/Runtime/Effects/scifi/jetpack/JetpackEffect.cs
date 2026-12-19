using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/jetpack.js. Exhaust adapted from Sprite Fusion fire,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class JetpackEffect
    {
        internal const int Width = 96, Height = 116, OriginX = 48, OriginY = 30, Period = 2;
        internal const int MinLength = 12, MaxLength = 36, DefaultLength = 26;
        private const int Gap = 8;
        private const double Tau = 2 * PI;
        private static readonly double[] Times = BuildTimes();
        // The detached puffs follow the toolkit ramp independently of the nozzle palette.
        private static readonly uint[] FireRamp =
        {
            White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
            Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712)
        };

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] flame, metal;
        private readonly int seed, length;
        private readonly SciFiLoopParticles particles;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new JetpackEffect(timeline).Render;

        private JetpackEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            seed = settings.seed;
            length = settings.jetLength;
            flame = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            metal = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality != PixelFxQuality.Full) return;
            particles = new SciFiLoopParticles(Period, (White, flame[6], flame[5], flame[4]));
            ScheduleExhaust();
        }

        private static double[] BuildTimes()
        {
            // floor(t * 30) uses the clock accumulated by upstream renderFrames.
            var times = new double[Period * 30];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private void ScheduleExhaust()
        {
            var rng = new PixelFxRandom(seed);
            for (int side = -1; side <= 1; side += 2)
            {
                int x = side * Gap;
                for (int i = 0; i < 26; i++)
                    particles.Fire(rng.Range(0, Period), x + rng.Range(-1.5, 1.5), length * rng.Range(0.55, 0.85),
                        rng.Range(-10, 10), rng.Range(70, 130), rng.Range(0.22, 0.4), rng.Range(2.2, 3.4),
                        rng.Range(0, 1) < 0.5);
                for (int i = 0; i < 10; i++)
                    particles.Smoke(rng.Range(0, Period), x + rng.Range(-3, 3), length + rng.Range(2, 8),
                        side * rng.Range(0, 14), rng.Range(40, 80), rng.Range(1.1, 1.6), 0, rng.Range(3, 5), big: true);
                for (int i = 0; i < 10; i++)
                    particles.Spark(rng.Range(0, Period), x + rng.Range(-1, 1), length * rng.Range(0.3, 0.7),
                        side * rng.Range(-40, 60), rng.Range(80, 200), rng.Range(0.2, 0.45));
                for (int i = 0; i < 5; i++)
                    particles.Ember(rng.Range(0, Period), x + rng.Range(-2, 2), length * rng.Range(0.6, 1),
                        side * rng.Range(10, 40), rng.Range(20, 60), rng.Range(0.6, 1.1), flame[4], rng.Range(0.8, 1.6));
            }
        }

        private static int Nearest(double value) => (int)Floor(value + 0.5);

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength)
        {
            painter.Clear();
            double t = Times[(int)Round(seconds * 30) % Times.Length], phase = t / Period;
            int frame = (int)Floor(t * 30), dy = Nearest(Sin(Tau * 12 * phase) * 0.6);
            particles?.Sample(t, -46, -28, 46, 84);
            particles?.DrawPass(painter, true, FireRamp);
            DrawPlume(-1, dy, phase, frame);
            DrawPlume(1, dy, phase, frame);
            DrawPack(dy);
            particles?.DrawPass(painter, false, FireRamp);
            painter.Glow(0, length + 14, 34, flame[4], 0.16);
            painter.Glow(0, length * 0.4, 30, flame[5], 0.18);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawPlume(int side, int dy, double phase, int frame)
        {
            double cx = side * Gap + (PixelFxRandom.At(seed, frame, side) < 0.15 ? side * 0.5 : 0);
            double extent = length * (0.92 + 0.08 * Sin(Tau * 7 * phase + side)
                + 0.06 * (PixelFxRandom.At(seed, frame, side, 1) - 0.5));
            int noiseSeed = unchecked(seed + (side > 0 ? 9 : 0));
            // The source shade box includes the last row at ceil(y1).
            painter.Shade(cx - 7, dy, cx + 7, Ceiling(dy + extent + 4) + 1,
                (cx, dy, extent, side, phase, noiseSeed, flame), static (x, y, s) =>
                {
                    double v = (y - s.dy) / s.extent;
                    if (v > 1.15) return default;
                    double width = 3.4 + (0.6 - 3.4) * v + (v < 1 ? 1.4 * Sin(v * PI) : 0);
                    double n = SciFiNoise.TileFbm((x - s.cx) / 3 + s.side * 5, (y - s.dy) / 4 - s.phase * 20,
                        0, 10, s.noiseSeed, 2);
                    double q = Abs(x - s.cx) / width + n * 0.45;
                    if (q > 1.2) return default;
                    double heat = (1 - v) * 1.15 - q * 0.9 + n * 0.25;
                    if (q > 0.95) return (s.flame[heat > 0.2 ? 3 : 2], heat < -0.3 ? 0.5 : 1);
                    return (heat > 0.82 ? White : s.flame[heat > 0.62 ? 6 : heat > 0.42 ? 5 :
                        heat > 0.22 ? 4 : heat > 0.02 ? 3 : 2], 1);
                });

            for (int i = 0; i < 3; i++)
            {
                int y = Nearest(dy + 5 + i * 6.5 + Sin(Tau * 4 * phase + i) * 0.5);
                int r = Nearest(2.2 - i * 0.45 + 0.4 * Sin(Tau * 8 * phase + i * 2));
                if (y > dy + extent * 0.75 || r < 1) break;
                for (int row = -r; row <= r; row++)
                for (int col = -r; col <= r; col++)
                {
                    int d = Abs(col) + Abs(row);
                    if (d <= r) painter.Dot(cx + col, y + row, d < r ? White : i == 0 ? flame[6] : flame[5]);
                }
                painter.Glow(cx, y, 6, flame[6], 0.35);
            }
            painter.Glow(cx, dy + 2, 9, White, 0.45);
            painter.Glow(cx, dy + extent * 0.45, extent * 0.8, flame[4], 0.35);
        }

        private void DrawPack(int dy)
        {
            for (int cx = -Gap; cx <= Gap; cx += 2 * Gap)
            {
                painter.Shade(cx - 5, -24 + dy, cx + 5, -2 + dy, (cx, dy, metal), static (x, y, s) =>
                {
                    double u = (x - s.cx) / 4.5, v = Min(0, (y + 19 - s.dy) / 4.5);
                    double d = u * u + v * v;
                    if (d > 1) return default;
                    double light = -u * 0.8 - v * 0.6;
                    return (s.metal[d > 0.78 ? 0 : Abs(y + 12 - s.dy) < 0.6 ? 1 :
                        light > 0.55 ? 5 : light > 0.15 ? 4 : light > -0.35 ? 3 : 2], 1);
                });
                for (int y = -3; y <= 0; y++)
                {
                    double w = 2 + (y + 3) * 0.7;
                    for (int x = (int)Floor(cx - w); x <= Ceiling(cx + w); x++)
                    {
                        double d = Abs(x + 0.5 - cx);
                        uint ink = d < w - 1.2 && y >= -1 ? flame[y == 0 ? 6 : 4] :
                            metal[d > w - 0.6 ? 0 : x < cx ? 3 : 1];
                        painter.Dot(x, y + dy, ink);
                    }
                }
            }
            for (int y = -20; y <= -6; y++)
            {
                painter.Dot(-1, y + dy, metal[1]);
                painter.Dot(0, y + dy, metal[2]);
                painter.Dot(1, y + dy, metal[0]);
            }
            painter.Dot(0, -16 + dy, flame[5]);
        }
    }
}

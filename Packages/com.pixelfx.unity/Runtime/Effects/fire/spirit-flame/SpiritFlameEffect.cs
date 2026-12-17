using System;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 fire/spirit-flame.js. Layered flames and puffs adapted
    // from Sprite Fusion fire, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SpiritFlameEffect
    {
        internal const int Width = 80, Height = 124, OriginX = 40, OriginY = 94, Duration = 3;
        private const double Tau = 2 * PI;
        private const int FramesPerSecond = 30;
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private enum TonguePart { Body, Left, Right }

        // The bright rim encloses a dark center and a short white core.
        private static readonly (double Width, double Height, int Color)[] Layers =
            { (1, 1, 1), (0.8, 0.92, 3), (0.6, 0.78, 6), (0.3, 0.42, 2), (0.14, 0.22, 0) };
        private static readonly double[] LightPositions = { 0.2, 0.45, 0.7 };

        private readonly PixelPainter painter;
        private readonly int seed;
        private readonly uint[] heat;
        private readonly uint cold;
        private readonly (double Born, double X, double HeightShare, double Vx, double Vy, double Life,
            double Size, double Phase, double Frequency)[] curls;
        private readonly (double Born, double X, double Y, double Vx, double Vy, double Life, double Phase)[] sparks;
        private double time, angle, lean;

        private SpiritFlameEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            heat = Array.ConvertAll(settings.palette, color => Hex(PixelFxLibrary.Pack(color)));
            Array.Reverse(heat);
            cold = Mix(heat[3], White, 0.15);
            seed = settings.seed;
            if (timeline.Quality != PixelFxQuality.Full) return;

            curls = new (double, double, double, double, double, double, double, double, double)[40];
            for (int i = 0; i < curls.Length; i++)
            {
                var random = new PixelFxRandom(unchecked(seed + 300), i);
                curls[i] = (random.Range(0, Duration), random.Range(-4, 4), random.Range(0.55, 0.95),
                    random.Range(-7, 7), -random.Range(10, 22), random.Range(1, 1.9),
                    random.Range(1.4, 2.8), random.Range(0, Tau), random.Range(2, 3.5));
            }

            sparks = new (double, double, double, double, double, double, double)[34];
            for (int i = 0; i < sparks.Length; i++)
            {
                var random = new PixelFxRandom(unchecked(seed + 400), i);
                sparks[i] = (random.Range(0, Duration), random.Range(-7, 7), -random.Range(4, 28),
                    random.Range(-12, 12), -random.Range(14, 34), random.Range(0.9, 1.8), random.Range(0, Tau));
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new SpiritFlameEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        // The upstream clock adds one step per frame. Its rounding at the bob's
        // zero crossing decides which pixel row receives each strand.
        private static double[] BuildFrameTimes()
        {
            var times = new double[Duration * FramesPerSecond];
            for (int i = 1; i < times.Length; i++)
                times[i] = times[i - 1] + 1.0 / FramesPerSecond;
            return times;
        }

        private void Render(byte[] pixels, double sample)
        {
            int frame = RoundPixel(Wrap(sample) * FramesPerSecond) % FrameTimes.Length;
            time = FrameTimes[frame];
            angle = time / Duration * Tau;
            lean = NoiseAt(0.67, seed + 2) * 3;
            double bob = Sin(angle) * 1.5;
            double height = 44 * (0.92 + 0.08 * NoiseAt(1.3, seed + 3));
            double brightness = 0.9 + 0.1 * NoiseAt(2, seed + 4);

            painter.Clear();
            painter.Glow(0, bob - 16, 60, cold, 0.36 * brightness);
            painter.Glow(Wave(0.5, 20) * 0.5, bob - 20, 26, heat[2], 0.2 * brightness);
            if (curls != null) DrawCurls(bob, height);

            double left = 0.25 + 0.55 * NoiseAt(1.7, seed + 6);
            double right = 0.25 + 0.55 * NoiseAt(1.7, seed + 7);
            if (left > 0.12) DrawTongue(TonguePart.Left, -4, bob - 4, height * left, 2.4);
            if (right > 0.12) DrawTongue(TonguePart.Right, 4.2, bob - 4, height * right, 2.4);
            DrawTongue(TonguePart.Body, 0, bob, height, 8.6);
            DrawStrands(bob, height);

            foreach (double v in LightPositions)
                painter.Glow(Wave(v, height * v), bob - height * v, 12, heat[2], 0.16 * brightness);
            painter.Glow(0, bob - 4, 9, heat[1], 0.22 + 0.06 * NoiseAt(3, seed + 5));
            if (sparks != null) DrawSparks(bob);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private double Wave(double v, double row, double phase = 0)
        {
            double fast = Sin(row * 0.24 - angle * 2 + phase) * 2.2;
            double slow = Sin(row * 0.11 - angle + phase * 0.5) * 3.2;
            return (fast + slow) * v * v + lean * v * v;
        }

        private double Center(TonguePart part, double v, int row)
        {
            switch (part)
            {
                case TonguePart.Left:
                    return Wave(v, row, 2.1) - 6 * v * v + 3 * Sin(v * 5 - angle * 2) * v;
                case TonguePart.Right:
                    return Wave(v, row, -1.8) + 6 * v * v - 3 * Sin(v * 5 - angle * 2 + 1) * v;
                default:
                    return Wave(v, row);
            }
        }

        private void DrawTongue(TonguePart part, double x, double y, double height, double width)
        {
            int stream = unchecked(seed * 11 + (int)part);
            double jitter = part == TonguePart.Body ? 0.6 : 0.5;
            foreach (var layer in Layers)
            {
                double extent = height * layer.Height;
                for (int row = 0; row <= extent; row++)
                {
                    double u = row / Max(1, extent);
                    double half = width * layer.Width * Pow(1 - u, 0.75) * Min(1, (row + 1.5) / 4)
                        + NoiseAt(6, stream, row * 0.4) * jitter * u;
                    if (half < 0.3) continue;
                    double center = x + Center(part, row / height, row);
                    int py = RoundPixel(y - row), right = RoundPixel(center + half);
                    for (int px = RoundPixel(center - half); px <= right; px++)
                        painter.Dot(px, py, heat[layer.Color]);
                }
            }
        }

        private void DrawStrands(double bob, double height)
        {
            for (int strand = 0; strand < 2; strand++)
            for (int row = 4; row < height * 0.72; row++)
            {
                if (Sin(row * 0.2 - angle * 4 + strand * 2) <= 0.2) continue;
                double v = row / height;
                double x = Wave(v, row) + Sin(row * 0.35 - angle * 3 + strand * PI) * 2.2 * (1 - v);
                painter.Dot(x, bob - row, heat[strand + 1]);
            }
        }

        private void DrawCurls(double bob, double height)
        {
            double offset = Wave(0.9, 26) * 0.5;
            foreach (var curl in curls)
            {
                double age = Wrap(time - curl.Born);
                if (age >= curl.Life) continue;
                var (x, _) = Drift(curl.X + offset, curl.Vx, 0, 1.2, age);
                var (y, _) = Drift(bob - height * curl.HeightShare, curl.Vy, -6, 0.6, age);
                x += Sin(age * curl.Frequency + curl.Phase) * 3 * (age + 0.2);
                double remaining = 1 - age / curl.Life;
                double alpha = Min(1, age * 5) * remaining;
                painter.SoftDisc(x, y, curl.Size * (0.8 + age * 0.8), heat[4], 0.35 * alpha, 0);
                painter.SoftDisc(x - 0.4, y - 0.6, curl.Size * 0.5 * (0.8 + age * 0.5), heat[2],
                    0.4 * alpha * remaining, 0);
                painter.Glow(x, y, 6, heat[3], 0.15 * alpha);
            }
        }

        private void DrawSparks(double bob)
        {
            foreach (var spark in sparks)
            {
                double age = Wrap(time - spark.Born);
                if (age >= spark.Life) continue;
                double remaining = 1 - age / spark.Life;
                double twinkle = 0.5 + 0.5 * Sin(age * 14 + spark.Phase);
                if (remaining * (0.4 + 0.6 * twinkle) < 0.2) continue;
                var (x, _) = Drift(spark.X, spark.Vx, 0, 1.2, age);
                var (y, _) = Drift(spark.Y + bob, spark.Vy, -10, 1.2, age);
                x += Sin(age * 3 + spark.Phase) * 3;
                painter.Dot(x, y, heat[remaining <= 0.5 ? 3 : twinkle > 0.7 ? 0 : 1]);
                if (twinkle > 0.85 && remaining > 0.6)
                {
                    painter.Dot(x - 1, y, heat[3]);
                    painter.Dot(x + 1, y, heat[3]);
                    painter.Dot(x, y - 1, heat[3]);
                    painter.Dot(x, y + 1, heat[3]);
                }
                painter.Glow(x, y, 4, heat[2], 0.3 * remaining);
            }
        }

        private double NoiseAt(double rate, int stream, double offset = 0) => LoopNoise(time, rate, stream, Duration, offset);
        private static double Wrap(double value) => (value % Duration + Duration) % Duration;
        private static int RoundPixel(double value) => (int)Floor(value + 0.5);
    }
}

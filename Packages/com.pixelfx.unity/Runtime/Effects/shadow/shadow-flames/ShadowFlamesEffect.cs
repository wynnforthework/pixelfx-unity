using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/shadow-flames.js. The nested flame layers are adapted
    // from Sprite Fusion's fire, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ShadowFlamesEffect
    {
        internal const int Width = 104, Height = 112, OriginX = 52, OriginY = 102;
        private const double Cycle = 2.4;
        internal const float Period = (float)Cycle;
        private static readonly double[] Times = FrameTimes();
        private const int HalfWidth = 22, Columns = HalfWidth * 2, Rows = 60;

        // Paint the outer tongues first, leaving the tallest one in front.
        private static readonly (int X, int Height, double Width, int Seed)[] Tongues =
        {
            (-11, 20, 4.2, 1), (11, 22, 4.4, 2), (-6, 31, 5.4, 3), (6, 29, 5.2, 4), (0, 40, 6.6, 5)
        };
        private static readonly (double Width, double Height)[] Layers =
        {
            (1, 1), (0.8, 0.88), (0.54, 0.68), (0.32, 0.48)
        };

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly byte[] grid = new byte[Columns * Rows];
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ShadowFlamesEffect(timeline).Render;

        private ShadowFlamesEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        // Preserve the JS clock's rounding when smoke puffs overlap.
        private static double[] FrameTimes()
        {
            var times = new double[(int)(Cycle * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            double t = Times[(int)Round(seconds * 30) % Times.Length];
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Shade(-22, -2.7, 22, 3.7, colors, static (x, y, palette) =>
                {
                    double dx = x / 22, dy = (y - 0.5) / 3.2, d = Sqrt(dx * dx + dy * dy);
                    return d > 1 ? default : (palette[d < 0.6 ? 0 : 1], d < 0.85 ? 1 : (1 - d) * 6);
                });
                painter.Glow(0, -2, 46, colors[4], 0.3);
                if (full) DrawSmoke(t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                double phase = 2 * PI * t / Cycle;
                double cosine = Cos(phase), sine = Sin(phase);
                DrawTongues(cosine, sine);
                if (full) DrawSparks(t);
                double pulse = 0.85 + 0.15 * SciFiNoise.TileNoise(cosine * 6, sine * 6, 0, 0, 77);
                painter.Glow(0, -16, 52, colors[4], 0.5 * pulse);
                painter.Glow(0, -12, 26, colors[6], 0.34 * pulse);
                // Keep the core dark even under the pooled light and passing embers.
                for (int i = 0; i < grid.Length; i++)
                    if (grid[i] == 4) painter.ClearLight(i % Columns - HalfWidth, i / Columns - Rows);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawTongues(double cosine, double sine)
        {
            // Follow a closed path through the noise field for a seamless loop.
            double Noise(double offset, int stream, double speed) =>
                SciFiNoise.TileNoise(cosine * speed + offset, sine * speed, 0, 0, stream);

            Array.Clear(grid, 0, grid.Length);
            foreach (var tongue in Tongues)
            {
                int n = tongue.Seed;
                double height = tongue.Height * (0.78 + 0.22 * Noise(n * 3, n, 4));
                double sway = Noise(n * 7, n + 9, 3) * 3;
                for (int layer = 0; layer < Layers.Length; layer++)
                {
                    var scale = Layers[layer];
                    double h = height * scale.Height;
                    // The floor is outside the grid. Row one is just above the feet.
                    for (int row = 1; row <= h; row++)
                    {
                        double u = row / Max(1, h);
                        double half = tongue.Width * scale.Width * Pow(1 - u, 0.85) * Min(1, (row + 1.5) / 3.5)
                            + Noise(row * 0.45 + n, n + 20, 6) * 1.1 + Noise(row * 1.3 + n * 5, n + 50, 9) * 0.6;
                        if (half < 0.3) continue;
                        double center = tongue.X + sway * u * u * scale.Height + Noise(row * 0.2 + n * 2, n + 30, 5) * u * 1.4;
                        int left = Max(-HalfWidth, (int)Floor(center - half + 0.5));
                        int right = Min(HalfWidth - 1, (int)Floor(center + half + 0.5));
                        for (int x = left; x <= right; x++)
                        {
                            if (layer == 0 && u > 0.45 && Noise(x * 0.9 + row * 0.7 + n, n + 60, 8) > 0.35) continue;
                            grid[(Rows - row) * Columns + x + HalfWidth] = (byte)(layer + 1);
                        }
                    }
                }
            }

            for (int i = 0; i < grid.Length; i++)
            {
                int tone = grid[i];
                if (tone == 0) continue;
                int y = i / Columns - Rows;
                uint ink = colors[8 - 2 * tone];
                if (tone == 1 && y < -24 && (i < Columns || grid[i - Columns] == 0))
                    ink = y < -32 ? White : colors[7];
                painter.Dot(i % Columns - HalfWidth, y, ink);
            }
        }

        // Match core/particles.js cycle: timing and position use independent seeded streams.
        private static bool Active(double t, int stream, int index, double minLife, double maxLife,
            out double age, out double u)
        {
            var clock = new PixelFxRandom(stream, index, 911);
            double born = clock.Range(0, Cycle), life = clock.Range(minLife, maxLife);
            age = ((t - born) % Cycle + Cycle) % Cycle;
            u = age / life;
            return age < life;
        }

        private void DrawSmoke(double t)
        {
            uint baseColor = Mix(colors[3], colors[2], 0.5);
            for (int i = 0; i < 14; i++)
            {
                if (!Active(t, seed + 1, i, 1.2, 1.9, out _, out double u)) continue;
                var rng = new PixelFxRandom(seed + 1, i);
                double x = rng.Range(-6, 6) + Sin(u * 4 + rng.Range(0, 6)) * 5 * u;
                double y = -30 - u * rng.Range(36, 52), radius = 3 + u * 6;
                double alpha = Min(1, u * 6) * (1 - u) * 0.7;
                SmokeDisc(x, y, radius, Mix(baseColor, colors[1], u), alpha);
                SmokeDisc(x - radius * 0.2, y - radius * 0.3, radius * 0.5, colors[3], alpha * 0.4);
                SmokeDisc(x, y + radius * 0.45, radius * 0.55, colors[5], alpha * 0.45 * (1 - u));
            }
        }

        // Use the source's weighted RGB blend before truncating each channel to a byte.
        private void SmokeDisc(double x, double y, double radius, uint ink, double alpha)
        {
            if (alpha <= 0.004) return;
            int right = (int)Ceiling(x + radius), bottom = (int)Ceiling(y + radius);
            for (int row = (int)Floor(y - radius); row < bottom; row++)
            for (int col = (int)Floor(x - radius); col < right; col++)
            {
                double dx = col + 0.5 - x, dy = row + 0.5 - y;
                if (dx * dx + dy * dy <= radius * radius) painter.BlendPixel(col, row, ink, alpha);
            }
        }

        private void DrawSparks(double t)
        {
            for (int i = 0; i < 34; i++)
            {
                if (!Active(t, seed, i, 0.25, 0.5, out _, out double u)) continue;
                var rng = new PixelFxRandom(seed, i);
                var tongue = Tongues[(int)rng.Range(0, Tongues.Length)];
                double x = tongue.X + rng.Range(-4, 4) + u * rng.Range(-5, 5);
                double y = -tongue.Height * rng.Range(0.45, 0.85) - u * rng.Range(10, 20);
                double radius = rng.Range(1, 2.2) * (1 - u) + 0.3;
                painter.Circle(x, y, radius + 0.6, colors[u < 0.5 ? 6 : 4]);
                if (radius > 1) painter.Circle(x, y + 0.4, radius * 0.5, colors[u < 0.3 ? 2 : 4]);
            }
            for (int i = 0; i < 30; i++)
            {
                if (!Active(t, seed + 2, i, 1, 1.8, out double age, out double u)) continue;
                var rng = new PixelFxRandom(seed + 2, i);
                double x = rng.Range(-12, 12) + Sin(u * 6 + rng.Range(0, 6)) * 5 * u;
                double y = -10 - u * rng.Range(40, 70);
                if (u > 0.7 && Sin(age * 40 + x) < 0) continue;
                painter.Dot(x, y, u < 0.3 ? White : colors[u < 0.6 ? 7 : 6]);
                painter.Glow(x, y, 3, colors[6], 0.35 * (1 - u));
            }
        }
    }
}

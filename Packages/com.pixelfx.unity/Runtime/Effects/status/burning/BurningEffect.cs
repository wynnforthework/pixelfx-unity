using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/burning.js and status/_lib.js. Flame tongues, embers and smoke adapted from Sprite Fusion fire.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BurningEffect
    {
        internal const int Width = 72, Height = 80, OriginX = 36, OriginY = 70;
        internal const double Period = 1.2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private const double Tick = 0.6, Wind = -14;
        private readonly PixelFxTimeline timeline;
        private readonly uint[] heat = new uint[9];
        private readonly (double X, double Y)[] spots = new (double, double)[4];
        private readonly (double X, double Height, int Seed)[] tongues = new (double, double, int)[9];
        private readonly (double X, double Y, double Radius)[] scorch = new (double, double, double)[4];
        private static readonly (double Width, double Height, int Heat)[] ShortLayers =
            { (1, 1, 6), (0.76, 0.86, 4), (0.54, 0.68, 2) };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BurningEffect(timeline).Render;

        private BurningEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            this.timeline = timeline;
            for (int i = 0; i < heat.Length; i++) heat[i] = colors[8 - i];
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (shape.Refresh() && shape.HasBody) PlaceSpots();
            double t = seconds % Period, phase = (t % Tick + Tick) % Tick;
            double flare = Exp(-phase / 0.12);
            int tick = (int)Floor(t / Tick) % 2;
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor(t, flare);
                if (full && shape.HasBody) DrawSmoke(t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                bool white = phase < 0.034;
                timeline.HasReplacement = white && shape.HasBody && shape.FitsCanvas;
                if (shape.HasBody)
                {
                    shape.DrawTint(painter, white ? White : heat[4], white ? 1 : 0.55 * Max(0, 1 - (phase - 0.034) / 0.186));
                    DrawScorch(t, phase, tick);
                    DrawFlames(t, flare);
                    if (full) DrawSparks(t, phase, tick);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void PlaceSpots()
        {
            var hair = shape.Edge(0, -1, false);
            var shoulder = shape.Edge(0.5, 1, false);
            bool hairFound = false, shoulderFound = false;
            for (int y = 0; y < shape.Height; y++)
            for (int x = 0; x < shape.Width; x++)
            {
                if (!shape.Covered(x, y) || shape.Covered(x, y - 1)) continue;
                if (!hairFound && x < shape.Width * 0.42)
                {
                    hair = (x, y);
                    hairFound = true;
                }
                if (!shoulderFound && x > shape.Width / 2.0 && y > shape.Height * 0.4 && y < shape.Height * 0.62)
                {
                    shoulder = (x, y);
                    shoulderFound = true;
                }
            }
            var random = new PixelFxRandom(unchecked(seed * 13 + 5));
            int next = 0;
            void Add(int i, (int X, int Y) at, int count, double height)
            {
                spots[i] = (shape.Left + at.X + 0.5, shape.Top + at.Y + 1.5);
                for (int j = 0; j < count; j++)
                    tongues[next++] = ((j - (count - 1) / 2.0) * 1.6 + random.Range(-0.4, 0.4),
                        height * random.Range(0.8, 1.2), unchecked(i * 17 + j * 5 + seed));
            }
            Add(0, hair, 3, 4.5);
            Add(1, shoulder, 2, 4);
            Add(2, shape.Edge(0.62, -1, false), 2, 3.5);
            Add(3, shape.Edge(0.6, 1, false), 2, 3.5);
            for (int i = 0; i < scorch.Length; i++)
            {
                var spot = spots[(i + 1) % spots.Length];
                // Select in mask scan order, without allocating a candidate list per animation frame.
                int count = 0;
                bool fallback = false;
                bool Candidate(int x, int y)
                {
                    if (!shape.Covered(x, y)) return false;
                    if (fallback) return y > shape.Height * 0.45;
                    double dx = shape.Left + x + 0.5 - spot.X, dy = shape.Top + y + 0.5 - spot.Y;
                    double luma = shape.Luma(x, y);
                    return dx * dx + dy * dy < 81 && y > shape.Height * 0.42 && luma > 0.3 && luma < 0.6;
                }
                for (int pass = 0; pass < 2 && count == 0; pass++)
                {
                    fallback = pass == 1;
                    for (int y = 0; y < shape.Height; y++)
                    for (int x = 0; x < shape.Width; x++)
                        if (Candidate(x, y)) count++;
                }
                int selected = (int)random.Range(0, count);
                double radius = random.Range(3.2, 4.4);
                scorch[i] = (spot.X, spot.Y, radius);
                for (int y = 0; y < shape.Height && selected >= 0; y++)
                for (int x = 0; x < shape.Width; x++)
                    if (Candidate(x, y) && selected-- == 0)
                    {
                        scorch[i] = (shape.Left + x + 0.5, shape.Top + y + 0.5, radius);
                        break;
                    }
            }
        }

        private void DrawFloor(double t, double flare)
        {
            double flicker = 0.8 + 0.2 * FireDrawing.LoopNoise(t, 7.5, 3, Period);
            uint color = Mix(heat[3], heat[4], 0.5);
            for (int y = -3; y < 5; y++)
            for (int x = -26; x < 26; x++)
            {
                double u = (x + 0.5) / 26, v = y / 4.5;
                double d = Sqrt(u * u + v * v);
                if (d < 1) painter.Light(x, y, color, (0.16 + 0.22 * flare) * flicker * (1 - d) * (1 - d));
            }
        }

        private void DrawScorch(double t, double phase, int tick)
        {
            double fade = 1 - Min(1, Max(0, (phase - 0.25) / 0.33));
            if (fade <= 0) return;
            for (int j = tick * 2; j < tick * 2 + 2; j++)
            {
                var sc = scorch[j];
                double radius = sc.Radius * (0.4 + 0.6 * Min(1, phase / 0.14));
                for (int y = 0; y < shape.Height; y++)
                for (int x = 0; x < shape.Width; x++)
                {
                    if (!shape.Covered(x, y)) continue;
                    int px = shape.Left + x, py = shape.Top + y;
                    double dx = px + 0.5 - sc.X, dy = (py + 0.5 - sc.Y) * 1.2;
                    double d = Sqrt(dx * dx + dy * dy) + PixelFxRandom.At(x, y, 7) * 0.9;
                    if (d > radius) continue;
                    if (d > radius - 1)
                        painter.Dot(px, py, heat[PixelFxRandom.At(x, y, (int)Floor(t * 20)) < 0.5 ? 3 : 4], fade * 1.2);
                    else painter.Dot(px, py, colors[d < radius * 0.5 ? 9 : 10], fade * 1.1);
                }
                painter.Glow(sc.X, sc.Y, 6, heat[4], 0.3 * fade);
            }
        }

        private void DrawFlames(double t, double flare)
        {
            int next = 0;
            for (int i = 0; i < spots.Length; i++)
            {
                var spot = spots[i];
                for (int j = 0; j < (i == 0 ? 3 : 2); j++)
                {
                    var tongue = tongues[next++];
                    double h = tongue.Height * (0.85 + 0.25 * FireDrawing.LoopNoise(t, 5, tongue.Seed, Period)) * (1 + 1.6 * flare);
                    double sweep = Wind * 0.08 * h / 4 + FireDrawing.LoopNoise(t, 3, tongue.Seed + 9, Period) * 0.8;
                    FireDrawing.Tongue(painter, spot.X + tongue.X, spot.Y, h, 1.1 + 0.3 * flare, sweep, t,
                        tongue.Seed, heat, h < 4 ? ShortLayers : FireDrawing.HotLayers, Period);
                }
                painter.Glow(spot.X, spot.Y - 2, 9 + 6 * flare, heat[4], 0.22 + 0.35 * flare);
            }
        }
    }
}

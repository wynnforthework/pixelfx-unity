using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/haste.js and status/_lib.js. Afterimages, streaks and dust adapted from Sprite Fusion movement.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class HasteEffect
    {
        internal const int Width = 100, Height = 56, OriginX = 64, OriginY = 48;
        internal const double Period = 1.2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new HasteEffect(timeline).Render;

        private HasteEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            shape.Refresh();
            double t = seconds % Period;
            int frame = (int)Floor(t * 30);
            int top = shape.HasBody ? shape.Top : -38, h = shape.HasBody ? shape.Height : 38;
            if (pass != PixelFxRenderPass.Front)
            {
                if (shape.HasBody)
                {
                    for (int g = 3; g > 0; g--) DrawEcho(g, frame);
                    DrawWake(frame >> 1);
                }
                DrawLines(t, top, h, false);
                if (full) DrawDust(t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                shape.DrawTint(painter, 0, 0);
                if (shape.HasBody) DrawRim((int)Floor(t * 15));
                DrawLines(t, top, h, true);
                painter.Glow(-6, top + h * 0.5, 22, colors[3], 0.16);
                painter.Glow(0, top + h * 0.45, 30, colors[3], 0.16);
                painter.Glow(shape.HasBody ? shape.Left + shape.Width : 12, top + h * 0.5, 10, colors[5],
                    0.12 + 0.06 * Sin(t / Period * (2 * PI) * 3));
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawEcho(int index, int frame)
        {
            int left = shape.Left - index * 14 - (int)Floor(PixelFxRandom.At(frame >> 1, index, 3) * 1.6 + 0.5);
            int spacing = index == 1 ? 3 : 4;
            for (int y = -1; y <= shape.Height; y++)
            for (int x = -1; x <= shape.Width; x++)
            {
                if (shape.Covered(x, y))
                {
                    if (index == 3 || (y + frame) % spacing != 0) continue;
                    double v = shape.Luma(x, y);
                    int level = v < 0.24 ? 1 : v < 0.66 ? 2 : 3;
                    painter.Dot(left + x, shape.Top + y, colors[3 - index + level]);
                }
                else if ((index != 3 || (x + y) % 2 == 0) && (shape.Covered(x - 1, y) || shape.Covered(x + 1, y)
                    || shape.Covered(x, y - 1) || shape.Covered(x, y + 1)))
                    painter.Dot(left + x, shape.Top + y, colors[5 - index]);
            }
            painter.Glow(left + shape.Width / 2.0, shape.Top + shape.Height * 0.45, 16, colors[3],
                0.12 * (1 - index * 0.25));
        }

        private void DrawWake(int tick)
        {
            for (int y = 0; y < shape.Height; y++)
            {
                if ((y + tick) % 3 != 0) continue;
                int len = 3 + (int)Floor(PixelFxRandom.At(y, tick, 5) * 6);
                for (int x = 0; x < shape.Width; x++)
                {
                    if (!shape.Covered(x, y) || shape.Covered(x - 1, y)) continue;
                    for (int d = 1; d <= len; d++)
                        painter.Dot(shape.Left + x - d, shape.Top + y, colors[d < 3 ? 5 : 4], 1 - d / (len + 1.0));
                }
            }
        }

        private void DrawRim(int tick)
        {
            for (int y = 0; y < shape.Height; y++)
            for (int x = 0; x < shape.Width; x++)
                if (shape.Covered(x, y) && !shape.Covered(x + 1, y) && PixelFxRandom.At(x, y, tick) < 0.85)
                    painter.Dot(shape.Left + x, shape.Top + y, colors[PixelFxRandom.At(y, tick, 2) < 0.3 ? 6 : 5]);
        }

        private void DrawLines(double t, int top, int height, bool front)
        {
            int stream = seed + (front ? 9 : 7);
            for (int i = 0; i < (front ? 5 : 11); i++)
            {
                var cycle = new PixelFxRandom(stream, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(0.12, 0.26);
                if (age >= life) continue;
                var r = new PixelFxRandom(stream, i);
                double u = age / life, y = top + r.Range(2, height - 3), length = r.Range(10, 26) * (front ? 0.7 : 1);
                double x = r.Range(-14, 4) - age * r.Range(160, 240);
                for (int d = 0; d < length; d++)
                {
                    if (d > length * 0.45 && d % 2 != 0) continue;
                    painter.Dot(x + d, y, colors[d < 2 ? 6 : d < length * 0.4 ? 5 : 3],
                        (1 - d / length) * (1 - u) * (front ? 0.7 : 1.1));
                }
                painter.Light(x, y, colors[4], 0.4 * (1 - u));
            }
        }

        private void DrawDust(double t)
        {
            for (int i = 0; i < 12; i++)
            {
                var cycle = new PixelFxRandom(seed + 5, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(0.45, 0.7);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 5, i);
                double u = age / life, drag = 1 - Exp(-3.5 * age);
                double x = (i % 2 != 0 ? -7 : 3) - r.Range(50, 100) * drag / 3.5;
                double y = -1.5 - r.Range(6, 18) * drag / 3.5;
                double radius = r.Range(2.6, 4.6) * (0.6 + u), k = Pow(1 - u, 1.2) * Min(1, u * 10);
                BlendDisc(x, y, radius, colors[7], k * 0.5);
                BlendDisc(x + radius * 0.05, y + radius * 0.08, radius * 0.74, colors[7], k * 0.62);
                BlendDisc(x - radius * 0.22, y - radius * 0.3, radius * 0.5, colors[5], k * 0.25);
            }
        }

        // Match the source painter's weighted channels before truncating each translucent layer.
        private void BlendDisc(double cx, double cy, double radius, uint c, double alpha)
        {
            if (alpha <= 0.004) return;
            if (radius < 0.5)
            {
                painter.BlendPixel(cx, cy, c, alpha);
                return;
            }
            for (int y = (int)Ceiling(cy - radius - 0.5); y + 0.5 <= cy + radius; y++)
            for (int x = (int)Ceiling(cx - radius - 0.5); x + 0.5 <= cx + radius; x++)
            {
                double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                if (dx * dx + dy * dy <= radius * radius) painter.BlendPixel(x, y, c, alpha);
            }
        }
    }
}

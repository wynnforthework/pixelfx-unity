using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/frozen.js and status/_lib.js. Shivering actor replacement, fern growth and meltwater.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FrozenEffect
    {
        internal const int Width = 72, Height = 64, OriginX = 36, OriginY = 54;
        internal const double Period = 2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private readonly PixelFxTimeline timeline;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FrozenEffect(timeline).Render;

        private FrozenEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            this.timeline = timeline;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (shape.Refresh() && shape.HasBody) Plan();
            double t = seconds % Period, phase = (t % 1 + 1) % 1;
            if (pass != PixelFxRenderPass.Front) DrawFloor(t);
            if (pass != PixelFxRenderPass.Back)
            {
                timeline.HasReplacement = shape.HasBody && shape.FitsCanvas;
                int top = shape.HasBody ? shape.Top : -38, height = shape.HasBody ? shape.Height : 38;
                if (timeline.HasReplacement)
                {
                    int dx = phase < 0.22 ? ((int)Floor(t * 50) % 2 == 1 ? 1 : -1) : 0;
                    int left = shape.Left + dx;
                    DrawBody(left, top, phase);
                    DrawIce(left, top, t);
                    if (full) DrawBreath(left, top, phase);
                    if (full) DrawFlakes(top, t, phase);
                    if (phase < 0.25) ExplosionDrawing.Sparkle(painter, left + Floor(shape.Width * 0.3 + 0.5),
                        top + 4, Floor(3 * (1 - phase / 0.25) + 0.5), colors[6], colors[5], 0.4);
                }
                painter.Glow(0, top + height * 0.45, 30, colors[4], 0.2 + 0.12 * Exp(-phase / 0.2));
                painter.Glow(0, top + 2, 16, colors[5], 0.1);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private static double Smooth(double t)
        {
            t = Max(0, Min(1, t));
            return t * t * (3 - 2 * t);
        }

        private void DrawFloor(double t)
        {
            double angle = t / Period * (2 * PI), reach = 13 + 3.5 * Sin(angle);
            for (int y = -3; y < 4; y++)
            for (int x = -24; x < 24; x++)
            {
                double dx = (x + 0.5) / 24, dy = y / 4.0;
                double d = Sqrt(dx * dx + dy * dy);
                if (d < 1) painter.Light(x, y, colors[4], 0.24 * (1 - d) * (1 - d));
            }
            for (int x = -(int)Ceiling(reach) - 1; x <= reach + 1; x++)
            {
                double q = Abs(x + 0.5) / reach, h = PixelFxRandom.At(x, 17), k = 1 - q * q;
                if (q > 1 + h * 0.15) continue;
                bool bright = Sin(angle * 2 + PixelFxRandom.At(x, 3) * (2 * PI)) > 0.94;
                painter.Dot(x, 0, colors[bright || h < 0.3 ? 7 : q > 0.85 ? 5 : 6]);
                if (h < 0.3 * k) painter.Dot(x, -1, colors[6]);
                for (int j = 1; j <= 1 + Floor(2 * k + 0.5); j++)
                    painter.Dot(x, j, colors[j == 1 ? 5 : 4], (1.05 - j / 4.0) * 0.85);
            }
        }

        private void DrawBody(int left, int top, double phase)
        {
            for (int y = 0; y < shape.Height; y++)
            for (int x = 0; x < shape.Width; x++)
            {
                if (!shape.Covered(x, y)) continue;
                double light = shape.Luma(x, y);
                uint ice = colors[1 + (int)Floor(light * 5.6 + 0.5)];
                bool edge = !shape.Covered(x - 1, y);
                bool rim = edge || !shape.Covered(x, y - 1) || !shape.Covered(x + 1, y);
                painter.Dot(left + x, top + y, rim && light < 0.3
                    ? colors[y < shape.Height * 0.5 || edge ? 5 : 3] : Mix(shape.ColorAt(x, y), ice, 0.38));
            }
            double grow = 0.2 + 0.65 * Smooth((phase - 0.05) / (0.95 - 0.05));
            foreach (var p in ferns)
                if (p.Growth < grow)
                    painter.Dot(left + p.X, top + p.Y, p.Growth > grow - 0.1
                        ? White : colors[PixelFxRandom.At(p.X, p.Y, 5) < 0.5 ? 6 : 5]);
            foreach (var p in snow)
            {
                painter.Dot(left + p.X, top + p.Y - 1, colors[7]);
                if (p.Depth > 1)
                    painter.Dot(left + p.X, top + p.Y - 2, colors[PixelFxRandom.At(p.X, p.Y, 9) < 0.5 ? 7 : 6]);
            }
        }

        private void DrawIce(int left, int top, double t)
        {
            for (int i = 0; i < count; i++)
            {
                var ic = icicles[i];
                double u = ((t / ic.Cycle + ic.Phase) % 1 + 1) % 1;
                double length = ic.Length * (0.55 + 0.45 * Smooth(u / 0.7));
                int x = left + ic.X, y = top + ic.Y;
                for (int j = 0; j < length; j++)
                {
                    double v = j / length;
                    painter.Dot(x, y + j, v > 0.75 ? White : colors[v < 0.3 ? 7 : 6]);
                    if (v < 0.5) painter.Dot(x + 1, y + j, colors[4]);
                }
                if (full && u > 0.7 && u < 0.86) painter.Dot(x, y + length, colors[6]);
                else if (full && u >= 0.86)
                {
                    double f = (u - 0.86) * ic.Cycle, drop = y + length + 380 * f * f;
                    if (drop < -1)
                    {
                        painter.Dot(x, drop, colors[6]);
                        painter.Dot(x, drop - 1, colors[5]);
                    }
                }
                painter.Glow(x, y + length * 0.6, 4, colors[5], 0.18);
            }
        }

        private void DrawBreath(int left, int top, double phase)
        {
            for (int i = 0; i < 4; i++)
            {
                double age = phase - 0.35 - i * 0.05;
                if (age < 0 || age > 0.65) continue;
                double u = age / 0.65, radius = 0.8 + 2.4 * Sqrt(u);
                double x = left + mouthX + 1 + 16 * (1 - Exp(-2.2 * age)) / 2.2 + i;
                double y = top + mouthY - (3 * age + 3 * (1 - Exp(-age))) - i * 0.5;
                BlendDisc(x, y, radius, colors[7], 0.5 * (1 - u) * Min(1, u * 8));
                BlendDisc(x - radius * 0.2, y - radius * 0.3, radius * 0.5, White, 0.4 * (1 - u));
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

        private void DrawFlakes(int top, double t, double phase)
        {
            for (int i = 0; i < 9; i++)
            {
                var cycle = new PixelFxRandom(seed + 2, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period;
                if (age >= cycle.Range(1.2, 1.8)) continue;
                var r = new PixelFxRandom(seed + 2, i);
                double x = r.Range(-14, 14) + Sin(age * 3 + r.Range(0, 2 * PI)) * 1.5;
                double y = top - 16 + age * 14;
                if (y <= top + 2)
                    painter.Dot(x, y, r.Range(0, 1) < 0.5 ? White : colors[6], Min(1, age * 4));
            }
            if (phase >= 0.5) return;
            for (int i = 0; i < 8; i++)
            {
                int side = i % 2 == 1 ? 1 : -1;
                double vx = side * (20 + 30 * PixelFxRandom.At(i, 4)), vy = -(20 + 30 * PixelFxRandom.At(i, 5));
                double x = side * (6 + 6 * PixelFxRandom.At(i, 6)) + vx * phase;
                double y = top + 3 * PixelFxRandom.At(i, 7) + vy * phase + 150 * phase * phase;
                painter.Dot(x, y, i % 3 == 0 ? White : colors[6], 1.2 - phase * 2);
            }
        }
    }
}

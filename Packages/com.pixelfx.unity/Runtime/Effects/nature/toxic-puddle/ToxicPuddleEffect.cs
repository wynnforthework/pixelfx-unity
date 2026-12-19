using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/toxic-puddle.js and core/particles.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ToxicPuddleEffect : PixelFxSampledEffect
    {
        internal const int Width = 176, Height = 100, OriginX = 88, OriginY = 86;
        internal const double Period = 4;
        internal const float DefaultHalfWidth = 42, MinHalfWidth = 16, MaxHalfWidth = 72;
        private readonly double width;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ToxicPuddleEffect(timeline).Render;

        private ToxicPuddleEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            width = timeline.Settings.puddleHalfWidth;
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                double pulse = 0.85 + 0.15 * Sin(Tau * t * 2 / Period);
                painter.Glow(0, -3, width * 1.25, colors[5], 0.22 * pulse);
                painter.Glow(0, -10, width * 1.1, colors[6], 0.1 * pulse);
                for (int side = -1; side <= 1; side += 2)
                    painter.Glow(side * width, -1, 12, colors[6], 0.35 * pulse);
                Pool(t);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Bubbles(t, seed * 7 + 1);
            if (!full) return;
            int key = seed * 13 + 4;
            for (int i = 0; i < 9; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(2.4, 3.4);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double x = rng.Range(-0.85, 0.85) * width;
                Ribbon(x, Surface(x, t) - 1, age, life, rng, 0.75);
            }
        }

        private int Surface(double x, double t)
        {
            double d = Min(1, Abs(x) / width), phase = Tau * t / Period;
            double lens = Sqrt(1 - d * d) * 6.6 + (d > 0.8 ? 1.6 * Smooth(0.8, 0.9, d) : 0);
            double swell = Pow(Max(0, Sin(x * 0.09 - phase)), 6) * 1.2 + Pow(Max(0, Sin(x * 0.06 + phase * 2 + 1)), 8) * 0.9;
            return -RoundPixel(lens + swell * (1 - d));
        }

        private void Pool(double t)
        {
            double phase = t / Period;
            for (int x = (int)Floor(-width - 1); x <= Ceiling(width + 1); x++)
            {
                double d = Abs(x + 0.5) / width;
                if (d > 1.03) continue;
                int top = Surface(x + 0.5, t);
                double oil = 0.6 * SciFiNoise.TileNoise(x * 0.08, phase * 4, 0, 4, seed)
                    + 0.6 * SciFiNoise.TileNoise(x * 0.11 - phase * 4, 1, 4, 0, seed + 1);
                double hue = SciFiNoise.TileNoise(x * 0.05, phase * 2 + 7, 0, 2, seed + 3);
                for (int y = top; y <= 2; y++)
                {
                    if ((y == 2 && d > 0.75) || (y == 1 && d > 0.9)) continue;
                    uint ink;
                    if (d > 0.93 && y <= 0) ink = colors[y == top ? 7 : 6];
                    else if (y == top)
                    {
                        bool glint = Abs(((x * 0.07 - phase * 3) % 1 + 1) % 1 - 0.5) < 0.012
                            || PixelFxRandom.At(x, (int)Floor(t * 10)) < 0.015;
                        ink = glint ? White : colors[oil > 0.55 ? (hue > 0 ? 11 : 10) : oil > 0.15 && hue > 0 ? 9 : 5];
                        if (glint) painter.Light(x, y, colors[7], 0.5);
                    }
                    else if (y == top + 1) ink = colors[oil > 0.4 ? 8 : 3];
                    else if (y >= 1) ink = colors[0];
                    else
                    {
                        double pulse = 0.5 + 0.5 * Sin(Tau * t / Period + x * 0.03);
                        double v = Abs(SciFiNoise.TileNoise(x * 0.09, y * 0.75 + phase * 4, 0, 4, seed + 7)
                            + 0.2 * Sin(Tau * t * 2 / Period + x * 0.15));
                        double w = 0.6 + 0.6 * pulse;
                        ink = colors[v < 0.035 * w ? 7 : v < 0.08 * w ? 6 : v < 0.14 * w ? 4 : 1];
                        if (v < 0.08 * w) painter.Light(x, y, colors[6], 0.25 + 0.3 * pulse);
                    }
                    painter.Dot(x, y, ink);
                }
                if (d > 0.9) painter.Dot(x, top - 1, colors[1]);
            }
            for (int side = -1; side <= 1; side += 2)
            for (int k = 1; k <= 6; k++)
                painter.Dot(side * (width + k), 0, colors[k < 3 ? 6 : 5], 1 - k / 7.0);
        }

        private void Ribbon(double x0, double y0, double age, double life, PixelFxRandom rng, double intensity)
        {
            double u = age / life, length = rng.Range(16, 26), rise = rng.Range(9, 14), amp = rng.Range(2, 4.5);
            double w = rng.Range(0.18, 0.3), phase = rng.Range(0, Tau), head = rise * age, tail = Max(0, head - length);
            double fray = Smooth(0.35, 0.85, u), fade = Smooth(0, 0.12, u) * (1 - Smooth(0.5, 1, u)) * intensity;
            if (fade < 0.02) return;
            int count = fray > 0.05 ? 3 : 1;
            for (double h = tail; h <= head; h += 0.5)
            {
                double s = (h - tail) / Max(1, head - tail);
                double cx = x0 + amp * Sin(h * w + phase + age * 1.6) * (0.3 + s);
                double alpha = fade * PixelFxFalloff.HalfSine(s) * 0.45;
                double lit = Max(0, 1 - h / 22) * (1 - 0.6 * fray);
                uint ink = Mix(Hex(0xb4b8ae), colors[6], 0.75 * lit);
                for (int i = 0; i < count; i++)
                {
                    double offset = count == 1 ? 0 : fray * s * (i - 1) * 3
                        + fray * 2.5 * Sin(h * (0.35 + i * 0.17) + phase * (i + 1) + age * 2);
                    painter.BlendPixel(cx + offset, y0 - h, ink, alpha * (count == 1 ? 1 : 0.65 - 0.25 * fray) * (0.8 + 0.4 * lit));
                }
            }
        }

        private void Bubbles(double t, int key)
        {
            for (int i = 0; i < 8; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(2.4, 3.2);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double swell = rng.Range(1, 1.6), x = rng.Range(-0.7, 0.7) * width, radius = rng.Range(4.5, 8);
                double y = Surface(x, t) + 0.5;
                if (age < swell)
                {
                    Dome(x, y, age / swell, radius);
                    continue;
                }
                double elapsed = age - swell;
                if (elapsed < 0.3)
                {
                    double k = elapsed / 0.3, r = 2 + 14 * (1 - Pow(1 - k, 3));
                    for (double a = 0; a < Tau; a += 0.5 / r)
                    {
                        double px = x + Cos(a) * r, py = y + Sin(a) * r * 0.22;
                        if (Abs(px) < width * 0.95)
                            painter.Dot(px, py, k < 0.4 ? White : colors[k < 0.7 ? 7 : 6], (1 - k) * 1.4);
                    }
                    painter.GlowRing(x, y, r, 3, colors[6], 0.35 * (1 - k));
                    if (elapsed < 0.1) painter.Glow(x, y - 2, 18, colors[6], 0.7 * (1 - elapsed / 0.1));
                }
                if (!full) continue;
                int salt = RoundPixel(x * 10);
                for (int j = 0; j < 7 && elapsed < 0.6; j++)
                {
                    double vx = (PixelFxRandom.At(j, key, salt) - 0.5) * 80;
                    double vy = -45 - PixelFxRandom.At(j, key + 3, salt) * 70;
                    double dx = x + vx * elapsed, dy = y - 2 + vy * elapsed + 210 * elapsed * elapsed;
                    if (dy >= y) continue;
                    painter.Dot(dx, dy, colors[1]);
                    painter.Dot(dx, dy - 1, colors[(j & 1) == 1 ? 11 : 6]);
                }
                Ribbon(x, y - 2, elapsed, life - swell, rng, 0.9);
            }
        }

        private void Dome(double x, double y, double k, double radius)
        {
            double stretch = Smooth(0.65, 1, k), scale = 1 - Pow(1 - Min(1, k * 1.3), 3);
            double rx = radius * scale * (1 - 0.18 * stretch), ry = radius * scale * (1 + 0.5 * stretch);
            int cx = RoundPixel(x), cy = RoundPixel(y);
            double inner = 0.35 + 0.65 * k;
            for (int j = -(int)Ceiling(ry) - 1; j <= 0; j++)
            for (int i = -(int)Ceiling(rx) - 1; i <= Ceiling(rx) + 1; i++)
            {
                double dx = i / Max(0.6, rx), dy = j / Max(0.6, ry), d = Sqrt(dx * dx + dy * dy);
                if (d > 1.1) continue;
                int c = d > 0.9 ? 0 : d < 0.55 * inner && j > -ry * 0.75 ? (d < 0.3 * inner ? 6 : 5)
                    : d < 0.8 * inner ? 4 : j < -ry * 0.5 ? 2 : 3;
                painter.Dot(cx + i, cy + j, colors[c]);
            }
            if (rx > 1.8)
                for (double a = 3.5; a < 4.7; a += 0.16)
                    painter.Dot(cx + Cos(a) * rx * 0.68, cy + Sin(a) * ry * 0.68, colors[a < 3.9 ? 11 : a < 4.3 ? 7 : 9]);
            if (rx > 1.2)
            {
                int px = cx - RoundPixel(rx * 0.35), py = cy - RoundPixel(ry * 0.62);
                painter.Dot(px, py, White);
                painter.Dot(px + 1, py, colors[7]);
            }
            painter.Glow(x, y - ry * 0.5, 7 + rx * 1.4, colors[6], (0.2 + 0.35 * stretch) * scale);
        }
    }
}

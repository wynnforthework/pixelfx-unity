using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/bubbles.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BubblesEffect : WaterEffect
    {
        internal const int Width = 104, Height = 112, OriginX = 52, OriginY = 104;
        internal const double Period = 4;
        private const int Top = -92, Half = 48;
        private static readonly int[] Mouths = { -5, 1, 6 };
        private static readonly (double X, double Y, double Radius)[] Pebbles =
        {
            (-9, -1.5, 2.4), (-4, -1, 1.8), (3.5, -1.2, 2.2), (9, -1.4, 2.6), (0, -0.6, 1.4), (-12.5, -0.8, 1.6),
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BubblesEffect(timeline).Render;

        private BubblesEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        private static double Surface(double x, double phase) =>
            Top + Sin(x * 0.13 + phase * Tau * 2) * 1.1 + Sin(x * 0.051 - phase * Tau) * 1.3;

        private static double Shaft(double x, double y, double phase)
        {
            double u = x + (y - Top) * 0.32;
            double s = Sin(u * 0.16 + phase * Tau) * 0.6 + Sin(u * 0.07 - phase * Tau + 1) * 0.4;
            return Max(0, s - 0.35) / 0.65;
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period, phase = t / Period;
            if (pass != PixelFxRenderPass.Front) Water(phase);
            if (pass == PixelFxRenderPass.Back) return;
            if (full) Specks(t, phase);
            for (int i = 0; i < 46; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= timing.Range(2.2, 3.4)) continue;
                var rng = new PixelFxRandom(seed, i);
                double size = rng.Range(0, 1) < 0.7 ? rng.Range(0.5, 1.4) : rng.Range(1.6, 2.6);
                double speed = 30 + 9 * size + rng.Range(-4, 4), rate = rng.Range(3, 6), amplitude = 0.8 + size * 1.2;
                double offset = rng.Range(0, Tau), drift = rng.Range(-4, 4), y = -2 - speed * age, k = Unit(-y / -Top);
                double x = Mouths[i % 3] + drift * k + Sin(age * rate + offset) * amplitude * k;
                double radius = size * (1 + 0.45 * k), surface = Surface(x, phase);
                if (y > surface + radius)
                    Bubble(x, y, radius, 0.12 * Sin(age * rate * 2 + offset) * Min(1, size / 2), Shaft(x, y, phase));
                else Pop(x, surface, radius, (surface + radius - y) / speed);
            }
            for (int col = -Half; col < Half; col++)
            {
                double x = col + 0.5, y = Surface(x, phase), edge = 1 - Smooth(Half - 12, Half, Abs(x));
                bool glint = Sin(x * 0.37 - phase * Tau * 3) * Sin(x * 0.13 + phase * Tau) > 0.55;
                painter.Dot(col, y, glint ? White : colors[5], edge * 1.3);
                painter.Dot(col, y + 1, colors[3], edge * 1.3);
                if ((col & 3) == 0) painter.Glow(x, y + 1, 7, colors[5], (glint ? 0.22 : 0.1) * edge);
            }
        }

        private void Water(double phase)
        {
            for (int col = -Half; col < Half; col++)
            {
                double x = col + 0.5, surface = Surface(x, phase), edge = 1 - Smooth(Half - 14, Half, Abs(x));
                for (int row = Top - 2; row < 0; row++)
                {
                    double y = row + 0.5;
                    if (y < surface) continue;
                    double depth = (y - Top) / -Top;
                    painter.BlendPixel(x, y, colors[1], (0.22 + 0.22 * depth) * edge);
                    if (!full) continue;
                    double intensity = Shaft(x, y, phase) * (1 - depth * 0.7) * edge;
                    if (intensity > 0.05) painter.Light(x, y, colors[4], 0.2 * intensity);
                }
                if (!full) continue;
                double strength = Shaft(x, -2, phase);
                double caustic = Max(0, 1 - Abs(Sin(x * 0.42 + Sin(x * 0.11 + phase * Tau * 2) * 2.2)) * 2.4);
                if (strength * caustic * edge <= 0.05) continue;
                painter.Light(x, -1, colors[5], 0.5 * strength * caustic * edge);
                painter.Light(x, -2, colors[4], 0.25 * strength * caustic * edge);
                painter.Light(x, 0, colors[4], 0.3 * strength * caustic * edge);
            }
            foreach (var b in Pebbles)
                painter.Shade(b.X - b.Radius - 1, b.Y - b.Radius - 1, b.X + b.Radius + 1, b.Y + b.Radius + 1,
                    b, static (px, py, s) =>
                    {
                        double dx = px - s.X, dy = py - s.Y, d = Sqrt(Pow(dx * 1.1, 2) + dy * dy);
                        if (d > s.Radius + 0.7 || py > 0) return default;
                        return (Rock[d > s.Radius ? 0 : dx + dy < -s.Radius * 0.6 ? 5 : dx + dy < s.Radius * 0.3 ? 3 : 2], 1);
                    });
            foreach (int mouth in Mouths) painter.Dot(mouth, -1, Rock[0]);
        }

        private void Specks(double t, double phase)
        {
            for (int i = 0; i < 26; i++)
            {
                var timing = new PixelFxRandom(seed + 7, i, 911);
                double age = CycleAge(t, Period, ref timing);
                var rng = new PixelFxRandom(seed + 7, i);
                double x = rng.Range(-Half + 6, Half - 6) + Sin(age / Period * Tau + rng.Range(0, Tau)) * 3;
                double y = Top + 6 + (rng.Range(0, 86) + age * 4) % 86;
                double light = Shaft(x, y, phase), twinkle = Sin(age / Period * Tau * 3 + rng.Range(0, Tau));
                if (twinkle < -0.3 && light < 0.2) continue;
                painter.Dot(x, y, light > 0.4 ? White : colors[twinkle > 0.6 ? 5 : 4]);
                if (light > 0.4) painter.Glow(x, y, 3, colors[5], 0.25 * light);
            }
        }

        private void Bubble(double x, double y, double r, double squash, double light)
        {
            if (r < 0.9)
            {
                painter.Dot(x, y, light > 0.3 ? White : colors[r < 0.7 ? 5 : 6]);
                return;
            }
            if (r < 1.5)
            {
                double left = Floor(x), top = Floor(y);
                painter.Dot(left, top, White);
                painter.Dot(left + 1, top, colors[6]);
                painter.Dot(left, top + 1, colors[5]);
                painter.Dot(left + 1, top + 1, colors[4]);
                painter.Glow(x + 0.5, y + 0.5, 3, colors[5], 0.12 + 0.2 * light);
                return;
            }
            double rx = r * (1 + squash), ry = r * (1 - squash);
            painter.Shade(x - rx - 1, y - ry - 1, x + rx + 1, y + ry + 1, (x, y, rx, ry, r, light, colors, painter),
                static (px, py, s) =>
                {
                    double dx = (px - s.x) / s.rx, dy = (py - s.y) / s.ry, d = Sqrt(dx * dx + dy * dy) * s.r;
                    if (d > s.r + 0.5) return default;
                    double lit = (-dx - dy) / Sqrt(2) / Max(0.01, d / s.r);
                    if (d > s.r - 0.6) return (s.colors[lit > 0.45 ? 6 : lit < -0.55 ? 3 : 4], 1);
                    s.painter.BlendPixel(px, py, s.colors[5], 0.16 + 0.2 * s.light);
                    return default;
                });
            int hx = RoundPixel(x - rx * 0.45), hy = RoundPixel(y - ry * 0.45);
            painter.Dot(hx, hy, White);
            if (r >= 2.5) painter.Dot(hx + 1, hy, colors[6]);
            if (r >= 2) painter.Dot(RoundPixel(x + rx * 0.5), RoundPixel(y + ry * 0.5), colors[6]);
            painter.Glow(x, y, r * 2.4 + 2, colors[5], 0.12 + 0.3 * light);
        }

        private void Pop(double x, double y, double r, double age)
        {
            if (age < 0.12 && r >= 1.4)
            {
                for (double a = PI; a <= Tau + 0.01; a += 0.4 / r)
                    painter.Dot(x + Cos(a) * r, y + Sin(a) * r * 0.9, colors[6]);
                painter.Dot(x - r * 0.4, y - r * 0.6, White);
                return;
            }
            if (age >= (r >= 1.4 ? 0.32 : 0.2)) return;
            double k = Unit((age - (r >= 1.4 ? 0.12 : 0)) / 0.2), w = Max(1, r + 1 + k * 4);
            for (double a = 0; a < PI; a += 0.5 / w)
                if (Sin(a) > 0.15) painter.Dot(x + Cos(a) * w, y + Sin(a) * w * 0.3, k < 0.4 ? White : colors[5], 1.2 - k);
            if (full && r >= 1.4 && k < 0.6)
            {
                painter.Dot(x - 2, y - 2 - k * 4, colors[6]);
                painter.Dot(x + 2, y - 3 - k * 5, colors[6]);
            }
        }
    }
}

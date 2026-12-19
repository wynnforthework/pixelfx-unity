using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/heart-pickup.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class HeartPickupEffect : PixelFxSampledEffect
    {
        internal const int Width = 56, Height = 60, OriginX = 28, OriginY = 52;
        internal const double Period = 1.2;
        private static readonly string[] Mini = { ".a.a.", "abbba", ".aba.", "..a.." };
        private readonly PickupLayer heart = new PickupLayer(40, 40);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new HeartPickupEffect(timeline).Render;

        private HeartPickupEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static double Beat(double u, double amplitude) =>
            u < 0 || u > 0.3 ? 0 : amplitude * Exp(-u * 16) * Cos(u * 34);

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double phase = t / Period, y = -18 - 1.2 * Sin(phase * Tau);
            double beat = Beat(phase - 0.04, 1) + Beat(phase - 0.24, 0.55) + Beat(phase + 1 - 0.04, 1);
            if (pass != PixelFxRenderPass.Front)
            {
                PickupDrawing.Shadow(painter, 0, 8 + 1.5 * beat, 0.8);
                if (full) MiniHearts(t, y);
            }
            if (pass == PixelFxRenderPass.Back) return;
            int cy = RoundPixel(y);
            painter.Glow(0, cy, 22 + 6 * Max(0, beat), colors[4], 0.26 + 0.3 * Max(0, beat));
            DrawHeart(cy, 7.2 * (1 + 0.16 * beat), 7.2 * (1 - 0.13 * beat));
            double u = ((phase - 0.04) % 1 + 1) % 1;
            if (u < 0.28)
            {
                double k = u / 0.28, r = 9 + 8 * (1 - Pow(1 - k, 3));
                PickupDrawing.Ring(painter, 0, cy, r, 1, colors[k < 0.2 ? 6 : 5], 0.85 * (1 - k));
                painter.GlowRing(0, cy, r, 4, colors[4], 0.25 * (1 - k));
            }
            double glint = ((phase - 0.04 - 0.08) % 0.5 + 0.5) % 0.5;
            if (glint < 0.12) PickupDrawing.Glint(painter, -3.5, cy - 4, 2.6 * Sin(glint / 0.12 * PI), White, 0.45);
        }

        private void MiniHearts(double t, double cy)
        {
            for (int i = 0; i < 4; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, ref timing);
                if (age >= 0.95) continue;
                var rng = new PixelFxRandom(seed, i);
                double k = age / 0.95, side = i % 2 != 0 ? 1 : -1;
                double x = side * (rng.Range(2, 5) + age * rng.Range(9, 15)) + Sin(age * 7 + rng.Range(0, Tau)) * 1.5;
                double y = cy - 5 - age * rng.Range(14, 19), a = Min(1, age / 0.12) * (1 - k * k);
                int left = RoundPixel(x - 2.5), top = RoundPixel(y - 2);
                for (int j = 0; j < Mini.Length; j++)
                for (int col = 0; col < Mini[j].Length; col++)
                {
                    char pixel = Mini[j][col];
                    if (pixel == '.') continue;
                    uint ink = pixel == 'a' ? colors[k < 0.5 ? 5 : 4] : k < 0.3 ? White : colors[6];
                    painter.Dot(left + col, top + j, ink, a * 1.3);
                }
                painter.Glow(x, y, 5, colors[4], 0.3 * a);
            }
        }

        // Distance to the sextic heart, normalized by its gradient to keep the bevel in pixels.
        private static double Distance(double px, double py, double w, double h)
        {
            double scale = w / 1.14, x = px / scale, y = -py / (h / 1.14) + 0.12;
            double q = x * x + y * y - 1, f = q * q * q - x * x * y * y * y;
            double gx = 6 * x * q * q - 2 * x * y * y * y, gy = 6 * y * q * q - 3 * x * x * y * y;
            return f / Max(Sqrt(gx * gx + gy * gy), 0.6) * scale;
        }

        private void DrawHeart(int cy, double w, double h)
        {
            heart.Begin(-20, cy - 20);
            for (int j = -11; j <= 11; j++)
            for (int i = -12; i <= 12; i++)
            {
                double x = i + 0.5, y = j + 0.5, depth = -Distance(x, y, w, h);
                if (depth < 0) continue;
                double gx = Distance(x + 0.5, y, w, h) - Distance(x - 0.5, y, w, h);
                double gy = Distance(x, y + 0.5, w, h) - Distance(x, y - 0.5, w, h);
                double length = Sqrt(gx * gx + gy * gy);
                if (length == 0) length = 1;
                double angle = Max(0, 1 - depth / 3.6) * 1.25;
                double light = gx / length * Sin(angle) * -0.5 + gy / length * Sin(angle) * -0.6 + Cos(angle) * 0.62;
                heart[i, j + cy] = light > 0.92 && depth > 1.2 ? White :
                    colors[light > 0.8 ? 6 : light > 0.6 ? 5 : light > 0.38 ? 4 : light > 0.12 ? 3 : 2];
            }
            heart.Outline(Hex(0x12060c));
            heart.Draw(painter);
        }
    }
}

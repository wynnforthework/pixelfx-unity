using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/fireflies.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class FirefliesEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 12;
        private readonly struct Fly
        {
            private readonly int stream, cyclesX, cyclesY;
            private readonly double scale, cx, cy, rx, ry, phaseX, phaseY, pulseTime, phase;
            private readonly bool doubleFlash;

            internal Fly(int seed, int i)
            {
                double R(int n) => PixelFxRandom.At(seed, i, n);
                stream = i * 3;
                scale = i < 14 ? 0.5 : i < 26 ? 0.8 : 1;
                cx = -150 + R(1) * 300;
                cy = -16 - R(2) * (i >= 26 ? 70 : 130);
                rx = (14 + R(3) * 26) * scale;
                ry = (8 + R(4) * 14) * scale;
                cyclesX = 1 + (int)Floor(R(5) * 2);
                cyclesY = 1 + (int)Floor(R(6) * 3);
                phaseX = R(7) * Tau;
                phaseY = R(8) * Tau;
                pulseTime = Period / (3 + Floor(R(9) * 4));
                phase = R(10);
                doubleFlash = R(11) < 0.35;
            }

            internal (double X, double Y) Position(double t)
            {
                double angle = t / Period * Tau;
                double x = Cos(angle) * 1.5 + 50, y = Sin(angle) * 1.5 + 50;
                return (cx + rx * Sin(Tau * cyclesX * t / Period + phaseX) + 10 * scale * Noise(x, y, stream),
                    cy + ry * Sin(Tau * cyclesY * t / Period + phaseY) + 6 * scale * Noise(x, y, stream + 1));
            }

            internal double Brightness(double t)
            {
                double u = ((t / pulseTime + phase) % 1 + 1) % 1;
                return Max(Pulse(u), doubleFlash ? Pulse(u - 0.22) * 0.8 : 0);
            }

            private static double Pulse(double v) =>
                v < 0.06 ? v / 0.06 : v < 0.14 ? 1 : v < 0.4 ? 1 - (v - 0.14) / 0.26 : 0;
        }

        private readonly Fly[] flies = new Fly[32];
        private readonly (double X, double Y, double Glow)[] lights = new (double, double, double)[32];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FirefliesEffect(timeline).Render;

        private FirefliesEffect(PixelFxTimeline timeline) : base(timeline)
        {
            for (int i = 0; i < flies.Length; i++) flies[i] = new Fly(seed, i);
        }

        private static double Noise(double x, double y, int stream)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double fx = x - ix, fy = y - iy;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            double a = PixelFxRandom.At(ix, iy, stream), b = PixelFxRandom.At(ix + 1, iy, stream);
            double c = PixelFxRandom.At(ix, iy + 1, stream), d = PixelFxRandom.At(ix + 1, iy + 1, stream);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            for (int i = full ? 0 : 14; i < flies.Length; i++)
            {
                var p = flies[i].Position(t);
                lights[i] = (p.X, p.Y, flies[i].Brightness(t));
            }
            if (pass != PixelFxRenderPass.Front)
            {
                for (int row = 0; row < Height; row++)
                {
                    double k = (row + 0.5) / Height;
                    uint sky = Mix(colors[6], colors[7], k);
                    float alpha = (float)(0.48 + 0.14 * k);
                    for (int x = -OriginX; x < Width - OriginX; x++)
                        painter.BlendPixel(x, row - OriginY, sky, alpha);
                }
                Grass(t, false);
                for (int i = full ? 0 : 14; i < 26; i++) Lantern(t, i);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                Grass(t, true);
                for (int i = 26; i < flies.Length; i++) Lantern(t, i);
            }
        }

        private void Lantern(double t, int i)
        {
            var (x, y, g) = lights[i];
            int px = RoundPixel(x), py = RoundPixel(y);
            if (i < 14)
            {
                if (g < 0.08) return;
                painter.Dot(px, py, g > 0.6 ? colors[4] : colors[3], Min(1, g * 1.6));
                painter.Glow(x, y, 6, colors[2], 0.45 * g);
                return;
            }
            if (full && g > 0.3)
                for (int j = 1; j <= 4; j++)
                {
                    var tail = flies[i].Position(t - j * 0.05);
                    painter.Dot(tail.X, tail.Y, colors[2], (g - 0.3) * (1 - j / 5.0) * 1.3);
                }
            if (i < 26)
            {
                painter.Dot(px, py, g > 0.5 ? colors[5] : g > 0.15 ? colors[3] : colors[1]);
                if (g > 0.4) painter.Dot(px, py + 1, colors[2]);
                if (full) painter.Glow(x, y, 9, colors[2], 0.5 * g);
                painter.Glow(x, y, 3, colors[4], 0.5 * g);
                return;
            }
            int dir = flies[i].Position(t + 0.05).X >= x ? 1 : -1;
            int beat = (int)Floor(t * 30) % 2;
            painter.Dot(px + dir, py, colors[0]);
            painter.Dot(px + dir * 2, py, colors[0]);
            uint wing = Mix(colors[1], White, 0.4);
            painter.Dot(px, py - 1 - beat, wing, 0.7);
            painter.Dot(px + dir, py - 1 - beat, wing, 0.7);
            painter.Dot(px, py, g > 0.3 ? colors[5] : colors[1]);
            painter.Dot(px - dir, py, g > 0.5 ? colors[4] : g > 0.15 ? colors[3] : colors[1]);
            if (g > 0.6) painter.Dot(px - dir, py + 1, colors[3]);
            if (full && g > 0.7)
            {
                double a = (g - 0.7) * 3;
                painter.Dot(px - dir, py - 2, colors[3], a);
                painter.Dot(px - dir, py + 2, colors[3], a);
                painter.Dot(px - dir - 2, py, colors[3], a);
                painter.Dot(px - dir + 2, py, colors[3], a);
            }
            if (full) painter.Glow(x, y, 28, colors[2], 0.45 * g);
            painter.Glow(x, y, 10, colors[4], 0.5 * g);
            if (full) painter.Glow(x, y, 4, colors[5], 0.5 * g);
        }

        private void Grass(double t, bool front)
        {
            int count = front ? 150 : 230, key = unchecked(seed * 3 + (front ? 1 : 0));
            for (int i = 0; i < count; i += full ? 1 : 2)
            {
                double R(int n) => PixelFxRandom.At(key, i, n);
                double x = -162 + (i + R(1)) * (324.0 / count);
                double height = (front ? 4 : 5) + R(2) * (front ? 8 : 11) + (R(3) < 0.1 ? 6 : 0);
                double bottom = (front ? 9 : 2) - R(4) * 3;
                double sway = (1.2 + R(5)) * Sin(Tau * 2 * t / Period - x * 0.03 + R(6))
                    + 0.6 * Sin(Tau * 5 * t / Period + x * 0.07);
                int tone = 1 + (int)Floor(R(7) * (front ? 3 : 2));
                double tip = 0;
                // Both rows see the same positions, including lights on the other side of the actor.
                for (int j = 14; j < lights.Length; j++)
                {
                    var light = lights[j];
                    if (light.Glow <= 0.25) continue;
                    double dx = light.X - (x + sway), dy = light.Y - (bottom - height);
                    double d = Sqrt(dx * dx + dy * dy);
                    if (d < 28) tip = Max(tip, light.Glow * (1 - d / 28));
                }
                for (int row = 0; row < height; row++)
                {
                    double u = row / height;
                    int ink = u > 0.8 && tip > 0.2 ? (tip > 0.55 && u > 0.9 ? 3 : 2)
                        : u > 0.7 ? 6 + Min(5, tone + 1) : 6 + tone;
                    painter.Dot(x + sway * u * u, bottom - row, colors[ink]);
                }
                if (full && R(8) < 0.07)
                {
                    painter.Dot(x + sway, bottom - height - 1, tip > 0.2 ? colors[3] : colors[11]);
                    painter.Dot(x + sway - 1, bottom - height, colors[10]);
                    painter.Dot(x + sway + 1, bottom - height, colors[10]);
                }
            }
        }
    }
}

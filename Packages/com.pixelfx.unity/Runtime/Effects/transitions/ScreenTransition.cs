using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/_lib.js. Glint follows Sprite Fusion sparkle.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal abstract class ScreenTransition
    {
        internal const int Width = 320, Height = 180, OriginX = 0, OriginY = 0;
        protected readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        protected readonly uint[] colors;
        protected readonly uint ink;
        protected readonly int seed;
        protected readonly bool full;

        protected ScreenTransition(PixelFxTimeline timeline)
        {
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            ink = Hex(PixelFxLibrary.Pack(timeline.Settings.coverColor));
            painter.LightStrength = timeline.Settings.glow;
        }

        protected abstract void Draw(double seconds);

        protected void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }
            painter.Clear();
            Draw(seconds);
            // A screen overlay is clipped to the canvas and can cover its very last pixel.
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        protected static double Unit(double value) => Max(0, Min(1, value));
        protected static int RoundPixel(double x) => (int)Floor(x + 0.5);

        protected void Rect(double x, double y, double w, double h, uint color)
        {
            int x0 = Max(0, RoundPixel(x)), x1 = Min(Width, RoundPixel(x + w));
            int y0 = Max(0, RoundPixel(y)), y1 = Min(Height, RoundPixel(y + h));
            for (int row = y0; row < y1; row++)
            for (int col = x0; col < x1; col++) painter.Dot(col, row, color);
        }

        protected void Glint(double x, double y, double radius, double angle, uint mid, uint tip, double alpha = 1)
        {
            if (radius < 0.8 || alpha <= 0) return;
            for (int i = 0; i < 8; i++)
            {
                bool diagonal = (i & 1) != 0;
                double a = angle + i * PI / 4, length = diagonal ? radius * 0.42 : radius;
                double c = Cos(a), s = Sin(a);
                for (double d = 0; d <= length; d += 0.5)
                {
                    double u = d / length, px = x + c * d, py = y + s * d;
                    uint col = diagonal ? (u < 0.5 ? mid : tip) : u < 0.3 ? White : u < 0.65 ? mid : tip;
                    painter.Dot(px, py, col, alpha * (u < 0.7 ? 1 : 1 - (u - 0.7) / 0.35));
                    if (diagonal || u >= 0.22 || radius <= 4) continue;
                    painter.Dot(px - s, py + c, mid, alpha);
                    painter.Dot(px + s, py - c, mid, alpha);
                }
            }
            painter.Dot(x, y, White, alpha);
            painter.Glow(x, y, 4 + radius * 1.4, mid, 0.5 * alpha);
            painter.Glow(x, y, 2 + radius * 0.5, White, 0.4 * alpha);
        }
    }
}

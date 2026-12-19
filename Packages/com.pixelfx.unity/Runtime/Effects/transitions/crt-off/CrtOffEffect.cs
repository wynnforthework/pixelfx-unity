using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/crt-off.js. See NOTICE.txt for MIT attribution.
    internal sealed class CrtOffEffect : ScreenTransition
    {
        internal const double Period = 2;
        private const double Squeeze = 0.06, Line = 0.34, Dot = 0.56, Cool = 0.86;
        private const double SwitchOn = 1.06, Expand = 1.16, Open = 1.42;
        private const int X = Width / 2, Y = Height / 2;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CrtOffEffect(timeline).Render;

        private CrtOffEffect(PixelFxTimeline timeline) : base(timeline) { }

        private static (double Height, double Radius) Shape(double t)
        {
            if (t < Squeeze) return (Height, X);
            if (t < Line)
            {
                double u = (t - Squeeze) / (Line - Squeeze);
                return (Max(1, Height * (1 - u * u * u)), X);
            }
            if (t < Dot)
            {
                double u = (t - Line) / (Dot - Line);
                return (1, X * (1 - u * u));
            }
            if (t < SwitchOn) return (0, 0);
            if (t < Expand) return (1, X * (1 - Pow(2, -10 * ((t - SwitchOn) / (Expand - SwitchOn)))));
            return (Max(1, Height * (1 - Pow(1 - Unit((t - Expand) / (Open - Expand)), 3))), X);
        }

        protected override void Draw(double t)
        {
            if (t >= Open + 0.02 && t < Open + 0.6)
            {
                double u = (t - Open) / 0.6, band = -20 + u * (Height + 40);
                for (int y = 0; y < Height; y++)
                {
                    double k = 0.22 * Pow(1 - u, 2) + 0.3 * Pow(Max(0, 1 - Abs(y - band) / 10), 2) * (1 - u)
                        + ((y & 1) != 0 ? 0.05 * (1 - u) : 0);
                    if (k > 0.01) for (int x = 0; x < Width; x++) painter.Light(x, y, colors[5], k);
                }
                return;
            }
            var (h, radius) = Shape(t);
            if (h >= Height) return;
            int top = RoundPixel(Y - h / 2), bottom = RoundPixel(Y + h / 2);
            Rect(0, 0, Width, top, ink);
            Rect(0, bottom, Width, Height - bottom, ink);
            int frame = (int)Floor(t * 30);
            double flicker = 0.85 + 0.15 * PixelFxRandom.At(frame, 7, seed);
            if (h > 2)
            {
                double sq = 1 - h / Height;
                for (int y = top; y < bottom; y++)
                {
                    int edge = Min(y - top, bottom - 1 - y);
                    double k = 0.55 * sq * sq + ((y & 1) != 0 ? 0.08 * sq : 0) + 0.35 * Pow(Max(0, 1 - edge / 6.0), 2);
                    for (int x = 0; x < Width; x++) painter.Light(x, y, colors[5], k * flicker);
                }
                uint rim = colors[sq > 0.6 ? 6 : 5];
                Rect(0, top - 1, Width, 1, rim);
                Rect(0, bottom, Width, 1, rim);
                return;
            }
            if (h > 0 && radius >= 1) DrawLine(t, radius, frame, flicker);
            if (t >= Dot && t < SwitchOn) DrawDot((t - Dot) / (Cool - Dot));
            double s = t - SwitchOn;
            if (s >= 0 && s < 0.14)
            {
                Glint(X, Y, 12 * (1 - s / 0.14) + 2, 0.4 + s * 6, colors[6], colors[5]);
                painter.Glow(X, Y, 40, White, 0.5 * (1 - s / 0.14));
            }
        }

        private void DrawLine(double t, double w, int frame, double flicker)
        {
            int left = (int)Floor(X - w), right = (int)Ceiling(X + w);
            bool fresh = t < Line + 0.08 || (t > SwitchOn && t < Expand + 0.04);
            for (int x = Max(0, left); x < Min(Width, right); x++)
            {
                double u = Abs(x + 0.5 - X) / w;
                int y = Y + RoundPixel(FireDrawing.Noise(x / 23.0 + t * 9, seed) * (0.7 + 0.5 * u));
                painter.Dot(x, y, u < 0.85 ? White : colors[6]);
                if (u < 0.92)
                {
                    painter.Dot(x, y - 1, colors[6]);
                    painter.Dot(x, y + 1, colors[u < 0.6 ? 6 : 5]);
                }
                if (fresh && u < 0.8)
                {
                    painter.Dot(x, y - 2, colors[4], 0.5);
                    painter.Dot(x, y + 2, colors[4], 0.5);
                }
                if (full && PixelFxRandom.At(x, frame, seed + 3) < 0.06)
                {
                    int dy = (PixelFxRandom.At(x, frame, seed + 4) < 0.5 ? -1 : 1)
                        * (2 + (int)Floor(PixelFxRandom.At(x, frame, seed + 5) * 4));
                    painter.Dot(x, y + dy, PixelFxRandom.At(x, frame, 6) < 0.5 ? White : colors[5]);
                }
                painter.Light(x, y, colors[6], 0.5 * flicker * (1 - u * 0.6));
            }
            for (int x = left; x <= right; x += 9) painter.Glow(x, Y, 10, colors[5], 0.35 * flicker);
            painter.Glow(X, Y, Min(70, 16 + w * 0.4), colors[5], 0.4 * flicker);
        }

        private void DrawDot(double u)
        {
            if (u >= 1) return;
            if (u < 0.35) Glint(X, Y, 10 * (1 - u / 0.35) + 3, 0.2 + u * 2, colors[6], colors[5]);
            painter.Dot(X, Y, u < 0.5 ? White : u < 0.75 ? colors[6] : colors[4]);
            painter.Dot(X - 1, Y, colors[u < 0.4 ? 6 : 4]);
            int smear = RoundPixel(9 * (1 - u));
            for (int i = 2; i <= smear; i++)
            {
                double a = 1 - i / (smear + 1.0);
                painter.Dot(X - i, Y, colors[4], a);
                painter.Dot(X + i - 1, Y, colors[4], a);
            }
            painter.Glow(X, Y, 22 * (1 - u * 0.5), colors[5], 0.55 * Pow(1 - u, 1.5));
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/_lib.js. Local coordinates use the definition's pixel pivot.
    internal abstract class UiEffect
    {
        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly int seed;
        protected readonly bool full;

        protected UiEffect(PixelFxTimeline timeline)
        {
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY)
                { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = timeline.Settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        protected static double Unit(double v) => Max(0, Min(1, v));
        protected static double Segment(double t, double a, double b) => Unit((t - a) / (b - a));
        protected static int RoundPixel(double v) => (int)Floor(v + 0.5);
        protected abstract void Draw(double seconds);

        protected static (int X, int Y) Shake(double t, double amplitude, double start, double duration, int seed, int hz = 32)
        {
            if (t < start || t > start + duration) return default;
            double k = 1 - (t - start) / duration;
            return (RoundPixel(FireDrawing.Noise(t * hz, seed) * amplitude * k * 1.7),
                RoundPixel(FireDrawing.Noise(t * hz, seed + 7) * amplitude * k * 1.3));
        }

        protected void Rect(double x, double y, double width, double height, uint color, double alpha = 1)
        {
            int right = RoundPixel(x + width), bottom = RoundPixel(y + height);
            for (int row = RoundPixel(y); row < bottom; row++)
            for (int col = RoundPixel(x); col < right; col++) painter.Dot(col, row, color, alpha);
        }

        protected void Ring(double x, double y, double radius, double width, uint ink, double alpha)
        {
            double inner = Max(0, radius - width);
            painter.Shade(x - radius, y - radius, x + radius, y + radius,
                (x, y, low: inner * inner, high: radius * radius, ink, alpha), static (px, py, state) =>
                {
                    double dx = px - state.x, dy = py - state.y, d = dx * dx + dy * dy;
                    return d >= state.low && d <= state.high ? (state.ink, state.alpha) : default;
                });
        }

        protected void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }
            painter.Clear();
            Draw(seconds);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        protected void Panel(double x, double y, double w, double h,
            (uint Outline, uint Rim, uint Top, uint Body, uint Low) style,
            double radius = 3, double alpha = 1, double? shine = null)
        {
            if (w < 2 || h < 2) return;
            painter.Shade(x, y, x + w, y + h, (x, y, w, h, style, radius, alpha, shine), static (px, py, state) =>
            {
                var (left, top, width, height, c, r, a, gloss) = state;
                double right = left + width, bottom = top + height;
                double dx = Max(left + r - px, Max(0, px - (right - r)));
                double dy = Max(top + r - py, Max(0, py - (bottom - r)));
                double e = dx > 0 && dy > 0 ? r - Sqrt(dx * dx + dy * dy) : Min(Min(px - left, right - px), Min(py - top, bottom - py));
                if (e < 0) return default;
                if (e < 1) return (c.Outline, a);
                if (py - top < 2) return (c.Rim, a);
                if (bottom - py < 2) return (c.Low, a);
                if (gloss.HasValue)
                {
                    double d = Abs(px - (py - top) * 0.6 - gloss.Value);
                    if (d < 1.3) return (White, a);
                    if (d < 3) return (c.Rim, a);
                }
                return (py - top < height * 0.45 ? c.Top : c.Body, a);
            });
        }
    }
}

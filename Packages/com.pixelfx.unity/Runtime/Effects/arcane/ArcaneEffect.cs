using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/_lib.js and core/particles.js. See NOTICE.txt.
    internal abstract class ArcaneEffect
    {
        protected const double Tau = 2 * PI;
        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly int seed;
        protected readonly bool full;
        private readonly PixelFxActorMask preview;
        private static readonly byte[] Threshold = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        protected ArcaneEffect(PixelFxTimeline timeline, bool showActor = true)
        {
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY)
                { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = timeline.Settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
            if (showActor && timeline.PreviewActor) preview = HitFlashPreviewActor.CreateMask();
        }

        protected abstract void Draw(double t, PixelFxRenderPass pass);

        protected void Render(byte[] pixels, PixelFxStage stage, double time, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            Draw(time, pass);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        protected void PreviewActor(PixelFxRenderPass pass)
        {
            if (preview != null && pass == PixelFxRenderPass.Combined)
                preview.DrawFill(painter, 0, 0, 32, 0, static (c, _) => Rgb(c.r, c.g, c.b));
        }

        protected static double Bayer(double x, double y) =>
            (Threshold[(((int)Floor(y) & 3) << 2) | ((int)Floor(x) & 3)] + 0.5) / 16;

        protected static double Unit(double v) => Max(0, Min(1, v));
        protected static double Fract(double v) => v - Floor(v);
        protected static int RoundPixel(double v) => (int)Floor(v + 0.5);

        protected static double LoopNoise(double phase, double radius, int key)
        {
            double x = Cos(phase * Tau) * radius + 50, y = Sin(phase * Tau) * radius + 50;
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double u = x - ix, v = y - iy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            double a = PixelFxRandom.At(ix, iy, key), b = PixelFxRandom.At(ix + 1, iy, key);
            double c = PixelFxRandom.At(ix, iy + 1, key), d = PixelFxRandom.At(ix + 1, iy + 1, key);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        protected static double CycleAge(double t, double period, ref PixelFxRandom timing) =>
            ((t - timing.Range(0, period)) % period + period) % period;

        protected void Ring(double x, double y, double radius, double width, uint ink, double alpha)
        {
            double inner = Max(0, radius - width);
            painter.Shade(x - radius, y - radius, x + radius, y + radius,
                (x, y, outer: radius * radius, inner: inner * inner, ink, alpha), static (px, py, state) =>
                {
                    double dx = px - state.x, dy = py - state.y, d = dx * dx + dy * dy;
                    return (d <= state.outer && d >= state.inner ? state.ink : 0u, state.alpha);
                });
        }

        protected void Mote(double x, double y, double vx, double vy, uint ink, double size, double k, double glow)
        {
            double speed = Sqrt(vx * vx + vy * vy);
            if (speed == 0) speed = 1;
            double length = Min(16, 0.5 + speed * 0.026) * size, a = k < 0.35 ? k / 0.35 : 1;
            double dx = vx / speed * length, dy = vy / speed * length;
            if (length > 1.2) painter.Line(x - dx, y - dy, x - dx * 0.35, y - dy * 0.35, Scale(ink, 0.55), a);
            painter.Line(x - dx * 0.4, y - dy * 0.4, x, y, ink, a);
            if (glow > 0) painter.Glow(x, y, 2.5 + size, ink, glow * k);
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/fx.js and core/particles.js. See NOTICE.txt.
    // Effects drawn directly from local time can seek without a simulation history.
    internal abstract class PixelFxSampledEffect
    {
        protected const double Tau = 2 * PI;
        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly bool full;
        protected readonly int seed;
        private readonly double period;
        private readonly PixelFxActorMask preview;

        protected PixelFxSampledEffect(PixelFxTimeline timeline, double period, bool showActor = false)
        {
            this.period = period;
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
            Draw(period > 0 ? time % period : time, pass);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        protected void PreviewActor(PixelFxRenderPass pass)
        {
            if (preview != null && pass == PixelFxRenderPass.Combined)
                preview.DrawFill(painter, 0, 0, 32, 0, static (c, _) => Rgb(c.r, c.g, c.b));
        }

        protected static double Unit(double x) => Max(0, Min(1, x));
        protected static double Lerp(double a, double b, double t) => a + (b - a) * t;
        protected static int RoundPixel(double x) => (int)Floor(x + 0.5);
        protected static double Smooth(double a, double b, double x)
        {
            double q = Unit((x - a) / (b - a));
            return q * q * (3 - 2 * q);
        }

        // Birth and lifetime consume stream 911. Motion starts from a separate per-index seed.
        protected double CycleAge(double t, ref PixelFxRandom timing) =>
            ((t - timing.Range(0, period)) % period + period) % period;
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/_lib.js. See NOTICE.txt.
    internal abstract class CritterEffect
    {
        protected const double Tau = PI * 2;
        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly bool full;
        protected readonly int seed;
        private readonly double duration;

        protected CritterEffect(PixelFxTimeline timeline, double duration)
        {
            this.duration = duration;
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY)
                { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
        }

        protected abstract void Draw(double t, PixelFxRenderPass pass);

        protected void Render(byte[] pixels, PixelFxStage stage, double time, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            Draw(Wrap(time + (seed - 1.0) * 0.618 * duration, duration), pass);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        protected static double Wrap(double t, double period) => (t % period + period) % period;
        protected static int RoundPixel(double x) => (int)Floor(x + 0.5);
        protected static double Unit(double x) => Min(1, Max(0, x));
        protected static double Lerp(double a, double b, double q) => a + (b - a) * q;

        protected static double Smooth(double a, double b, double t)
        {
            double q = Unit((t - a) / (b - a));
            return q * q * (3 - 2 * q);
        }

        protected static double CycleAge(double t, double period, ref PixelFxRandom timing) =>
            Wrap(t - timing.Range(0, period), period);
    }
}

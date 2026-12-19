using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/_lib.js. See NOTICE.txt.
    internal abstract partial class WaterEffect
    {
        protected const double Tau = 2 * PI;
        protected static readonly uint[] Rock =
        {
            Hex(0x141219), Hex(0x221f2b), Hex(0x34303f), Hex(0x4a4558), Hex(0x655f74), Hex(0x8a8498),
        };

        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly int seed;
        protected readonly bool full;

        protected WaterEffect(PixelFxTimeline timeline)
        {
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY)
                { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = timeline.Settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        protected static double Unit(double v) => Max(0, Min(1, v));
        protected static double Smooth(double a, double b, double t)
        {
            double u = Unit((t - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        protected static int RoundPixel(double v) => (int)Floor(v + 0.5);
        protected static double CycleAge(double t, double period, ref PixelFxRandom timing) =>
            ((t - timing.Range(0, period)) % period + period) % period;

        protected abstract void Draw(double seconds, PixelFxRenderPass pass);

        protected void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            Draw(seconds, pass);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}

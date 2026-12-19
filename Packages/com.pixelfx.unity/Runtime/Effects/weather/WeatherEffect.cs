using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/_lib.js. See NOTICE.txt.
    internal abstract class WeatherEffect
    {
        protected const double Tau = 2 * PI;
        private static readonly int[] Threshold = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        protected static double Bayer(int x, int y) => (Threshold[((y & 3) << 2) | (x & 3)] + 0.5) / 16;

        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly int seed;
        protected readonly bool full;

        protected WeatherEffect(PixelFxTimeline timeline)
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

        // Each slot crosses the screen a whole number of times per loop. Keep the
        // crossing index for drops that continue to splash after the next trip starts.
        protected static (double Progress, int Index, int Count) Trip(double t, double period,
            int key, int slot, int min, int max)
        {
            int count = min + (int)Floor(PixelFxRandom.At(key, slot, 72) * (max - min + 1));
            double position = t / period * count + PixelFxRandom.At(key, slot, 71);
            int index = (int)Floor(position);
            return (position - index, index, count);
        }

        protected static int Wrap(int i, int count) => (i % count + count) % count;

        protected abstract void Draw(double seconds, PixelFxRenderPass pass);

        protected void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            Draw(seconds, pass);
            // Screen-sized weather fills the canvas, including lights on the outermost pixels.
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}

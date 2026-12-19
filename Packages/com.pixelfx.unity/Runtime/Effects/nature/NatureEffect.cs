using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/_lib.js and core/sim.js. See NOTICE.txt.
    internal abstract class NatureEffect : ExplosionParticles
    {
        protected readonly PixelPainter painter;
        protected readonly uint[] colors;
        protected readonly bool full;
        protected readonly int effectSeed;
        protected readonly TransitionLights lights = new TransitionLights();

        protected NatureEffect(PixelFxTimeline timeline, int sparkIndex = -1, int rocks = 0, bool ground = true)
            : base(timeline.Settings.seed, default, rocks, SparkRamp(timeline, sparkIndex), ground)
        {
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY)
                { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            full = timeline.Quality == PixelFxQuality.Full;
            effectSeed = timeline.Settings.seed;
        }

        private static (uint, uint, uint, uint) SparkRamp(PixelFxTimeline timeline, int offset)
        {
            var palette = timeline.Settings.palette;
            uint Ink(int i) => Hex(PixelFxLibrary.Pack(palette[i]));
            if (offset >= 0) return (Ink(offset), Ink(offset + 1), Ink(offset + 2), Ink(offset + 3));
            int end = palette.Length - 1;
            return (Ink(end), Ink(end - 1), Ink(end - 2), Ink(end - 3));
        }

        protected override void AfterParticles() => lights.Update(Step);

        protected abstract void Draw(PixelFxRenderPass pass);

        protected void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            Draw(pass);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        protected static double Unit(double x) => Min(1, Max(0, x));
        protected static double Smooth(double a, double b, double x)
        {
            double q = Unit((x - a) / (b - a));
            return q * q * (3 - 2 * q);
        }

        protected static double Cubic(double q) => 1 - Pow(1 - q, 3);
        protected static double Sq(double x) => x * x;
        protected static double Lerp(double a, double b, double q) => a + (b - a) * q;
        protected double Range(double a, double b) => random.Range(a, b);
        protected int Integer(int a, int b) => (int)Floor(Range(a, b + 1));
    }
}

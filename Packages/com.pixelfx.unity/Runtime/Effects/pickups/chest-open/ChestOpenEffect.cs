using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/chest-open.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ChestOpenEffect : ExplosionParticles
    {
        internal const int Width = 176, Height = 112, OriginX = 88, OriginY = 96;
        internal const double Period = 4.6;
        internal const int MinCount = 0, MaxCount = 24, DefaultCount = 12;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, wood = new uint[7];
        private readonly bool full;
        private readonly TransitionLights lights = new TransitionLights();

        private static (uint, uint, uint, uint) Sparks(PixelFxTimeline timeline)
        {
            uint Ink(int i) => Hex(PixelFxLibrary.Pack(timeline.Settings.palette[i]));
            return (Ink(7), Ink(6), Ink(5), Ink(4));
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ChestOpenEffect(timeline).Render;

        private ChestOpenEffect(PixelFxTimeline timeline) : base(timeline.Settings.seed, default, 0, Sparks(timeline))
        {
            painter.LightStrength = timeline.Settings.glow;
            full = timeline.Quality == PixelFxQuality.Full;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            Array.Copy(colors, 8, wood, 0, wood.Length);
            loot = new Loot[timeline.Settings.chestCoins + Gems.Length];
            order = new int[loot.Length];
            if (full) dust = new GoldDust(timeline.Settings.seed, colors);
            ResetEmission();
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                if (time < Dissolve + 0.2) PickupDrawing.Shadow(painter, 0, 15, 1 - Smooth(Dissolve, Dissolve + 0.2, time));
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back) Foreground();
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private static double Unit(double x) => Max(0, Min(1, x));
        private static double Smooth(double a, double b, double x)
        {
            double q = Unit((x - a) / (b - a));
            return q * q * (3 - 2 * q);
        }
        private static double Cubic(double t) => 1 - Pow(1 - t, 3);
        private static double Sq(double x) => x * x;
        private double Range(double a, double b) => random.Range(a, b);
    }
}

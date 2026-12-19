using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/blink-out.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BlinkOutEffect : BlinkEffect
    {
        internal const int Width = 136, Height = 96, OriginX = 68, OriginY = 80;
        internal const double Period = 1.6;
        private const double Flash = 0.32, Compress = 0.12, Collapse = 0.08, Pop = Flash + Compress + Collapse;
        private readonly Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BlinkOutEffect(timeline).Render;

        private BlinkOutEffect(PixelFxTimeline timeline) : base(timeline)
        {
            simulation = new Simulation(seed, colors, full);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            shape.Refresh();
            double t = simulation.Sample(this, seconds), band = (t - Pop) / 0.5;
            if (pass != PixelFxRenderPass.Front)
            {
                if (HasMask && t > Pop && t < Pop + 0.6)
                {
                    double opacity = 0.5 * (1 - (t - Pop) / 0.6);
                    for (int y = 0; y < shape.Height; y++)
                    for (int x = 0; x < shape.Width; x++)
                        if (shape.Covered(x, y))
                            painter.BlendPixel(shape.Left + x, shape.Top + y, colors[shape.Luma(x, y) < 0.24 ? 3 : 4], opacity);
                }
                FloorBand(band, false);
                if (t < Pop + 0.3)
                    painter.Glow(0, -1, 26, colors[5], 0.3 * (t < Flash ? t / Flash : 1 - Unit((t - Pop) / 0.3)));
            }
            if (pass == PixelFxRenderPass.Back) return;
            ShowActor(t < Flash);
            if (t < Flash)
            {
                double k = t / Flash;
                Illuminate(t, k, 0.75, 0.25 + 0.65 * k, 0.6);
                painter.Glow(CenterX, CenterY, 30, colors[5], 0.5 * k);
            }
            else if (t < Flash + 0.05)
            {
                Squeeze(1);
                painter.Glow(CenterX, CenterY, 40, colors[5], 0.8);
            }
            else if (t < Flash + Compress)
            {
                double q = (t - Flash - 0.05) / (Compress - 0.05);
                Squeeze(1 - q * q * q);
                painter.Glow(CenterX, CenterY, 34, colors[5], 0.8);
            }
            else if (t < Pop)
            {
                double q = (t - Flash - Compress) / Collapse, half = (BodyHeight / 2.0 + 2) * (1 - q * q);
                LineOfLight(half, 3, half > 4);
            }
            if (t >= Pop && t < Pop + 0.22)
            {
                double q = (t - Pop) / 0.22;
                ExplosionDrawing.Flare(painter, CenterX, CenterY, 22 * Pow(1 - q, 1.5) + 2, 1 - q, colors[6], colors[5]);
                if (q < 0.3) painter.Circle(CenterX, CenterY, 4 * (1 - q / 0.3) + 1, White);
            }
            FloorBand(band, true);
            if (t > Pop && t < Pop + 0.3)
                ExplosionDrawing.Sparkle(painter, CenterX, CenterY - 1, 3, colors[6], colors[5], 0.3 * (1 - (t - Pop) / 0.3));
            simulation.Draw(painter);
        }
    }
}

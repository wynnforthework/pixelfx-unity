using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/blink-in.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BlinkInEffect : BlinkEffect
    {
        internal const int Width = 136, Height = 96, OriginX = 68, OriginY = 80;
        internal const double Period = 1.4;
        private const double Line = 0.26, Grow = 0.1, Open = 0.12, Arrival = Line + Grow + Open;
        private readonly Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BlinkInEffect(timeline).Render;

        private BlinkInEffect(PixelFxTimeline timeline) : base(timeline)
        {
            simulation = new Simulation(seed, colors, full);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            shape.Refresh();
            double t = simulation.Sample(this, seconds), band = (t - Arrival + 0.03) / 0.5;
            if (pass != PixelFxRenderPass.Front)
            {
                FloorBand(band, false);
                painter.Glow(0, -1, 26, colors[5], 0.3 * (t < Arrival ? t / Arrival : 1 - Unit((t - Arrival) / 0.5)));
            }
            if (pass == PixelFxRenderPass.Back) return;
            ShowActor(t >= Arrival);
            if (full) simulation.Converge(painter);
            if (t >= Line - 0.04 && t < Line)
            {
                double q = (t - Line + 0.04) / 0.04;
                ExplosionDrawing.Sparkle(painter, CenterX, CenterY, 2 + 3 * q, colors[6], colors[5], 0.6);
            }
            else if (t >= Line && t < Line + Grow)
            {
                LineOfLight((BodyHeight / 2.0 + 3) * OutCubic((t - Line) / Grow), 2, true);
            }
            else if (t >= Line + Grow && t < Arrival)
            {
                Squeeze(OutCubic((t - Line - Grow) / Open));
                painter.Glow(CenterX, CenterY, 36, colors[5], 0.8);
            }
            else if (t >= Arrival && t < Arrival + 0.42)
            {
                double k = 1 - (t - Arrival) / 0.42;
                if (k > 0.86) Squeeze(1);
                Illuminate(t, k, 0.8, 0.85 * k, 0.5);
                painter.Glow(CenterX, CenterY, 34, colors[5], 0.6 * k);
            }
            if (t >= Arrival && t < Arrival + 0.2)
            {
                double q = (t - Arrival) / 0.2;
                ExplosionDrawing.Flare(painter, CenterX, CenterY - 4, 18 * Pow(1 - q, 1.5) + 2, 1 - q, colors[6], colors[5]);
            }
            FloorBand(band, true);
            simulation.Draw(painter);
        }
    }
}

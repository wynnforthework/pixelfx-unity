using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/disintegrate.js. Outline, flash and breakup adapted from
    // Sprite Fusion movement, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class DisintegrateEffect
    {
        internal const int Width = 176, Height = 100, OriginX = 48, OriginY = 86;
        internal const float Duration = 3.4f;
        internal const float MaxWind = 1.5f;
        private const double Flash = 0.42, Handoff = Flash - 0.1, Start = Flash + 0.07, Peel = 1.2, Core = -20;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly uint[] colors;
        private Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new DisintegrateEffect(timeline).Render;

        private DisintegrateEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private static double Smooth(double a, double b, double t)
        {
            double u = Clamp((t - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        private static double Front(double t) => -0.06 + 1.14 * ((1 - Cos(PI * Clamp((t - Start) / Peel))) / 2);

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawRing(seconds, false);
                double pool = Smooth(0.1, Flash, seconds) * (1 - Smooth(Start + Peel * 0.8, Start + Peel + 0.6, seconds));
                if (pool > 0) painter.Glow(0, -1, 30, colors[4], 0.22 * pool);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                simulation ??= new Simulation(this);
                simulation.Sample(seconds);
                simulation.DrawBody();
                DrawRing(seconds, true);
                simulation.DrawDebris();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawRing(double t, bool near)
        {
            double k = (t - Flash) / 0.5;
            if (k <= 0 || k >= 1) return;
            double radius = 6 + 30 * (1 - Pow(1 - k, 3)), width = Max(1, 3.5 * (1 - k));
            int count = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * (2 * PI), depth = Sin(angle);
                if ((depth >= 0) != near) continue;
                for (double offset = width; offset >= 0; offset -= 0.5)
                {
                    double u = offset / width, r = radius - offset;
                    uint ink = u < 0.15 ? (k < 0.12 ? White : colors[7]) : colors[u < 0.4 ? 6 : u < 0.7 ? 5 : 4];
                    painter.Dot(Cos(angle) * r, depth * r * 0.18, ink, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}

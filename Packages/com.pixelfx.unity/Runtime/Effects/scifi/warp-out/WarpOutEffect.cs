using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/warp-out.js. Breakup adapted from Sprite Fusion blink,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class WarpOutEffect
    {
        internal const int Width = 128, Height = 168, OriginX = 64, OriginY = 128;
        internal const float Duration = 2.6f;
        private const int Top = -OriginY;
        private const double Flash = 0.42, BreakStart = 0.5, BreakEnd = 1.1, Lift = 1.3, Gone = 1.62;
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
            new WarpOutEffect(timeline).Render;

        private WarpOutEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
        }

        private static double Clamp(double x) => Max(0, Min(1, x));
        private static double OutCubic(double k) => 1 - Pow(1 - k, 3);

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            // All streaks, sparks and stars are in the front pass. The rear needs only the clock.
            double t = Times[Min(Times.Length - 1, (int)Round(seconds * 30))];
            if (pass != PixelFxRenderPass.Front)
            {
                DrawRing(t, false);
                DrawBeam(t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                simulation ??= new Simulation(this);
                simulation.Sample(t);
                if (timeline.PreviewActor && timeline.ActorMask == null && t < Flash)
                    simulation.DrawPreviewActor();
                DrawRing(t, true);
                simulation.Draw();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        // Four 120 Hz steps per displayed frame. Keep the upstream accumulator at the start of the lift.
        private static readonly double[] Times = FrameTimes();

        private static double[] FrameTimes()
        {
            var times = new double[(int)(Duration * 30) + 1];
            double t = 0;
            for (int i = 1; i < times.Length; i++)
            {
                for (int step = 0; step < 4; step++) t += 1.0 / 120;
                times[i] = t;
            }
            return times;
        }

        private void DrawRing(double t, bool near)
        {
            double fade = Clamp((t - Lift) / 0.6);
            if (fade >= 1) return;
            double k = Clamp(t / Flash), radius = 30 - 16 * OutCubic(k);
            double alpha = (0.4 + 0.6 * k) * (1 - fade * fade * (3 - 2 * fade));
            int count = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * (2 * PI), depth = Sin(angle);
                if ((depth >= 0) != near) continue;
                for (double offset = 1.5; offset >= 0; offset -= 0.5)
                {
                    double u = offset / 1.5, r = radius - offset;
                    uint ink = u < 0.15 ? (near ? White : colors[6]) : u < 0.4 ? colors[near ? 6 : 5] :
                        u < 0.7 ? colors[near ? 5 : 4] : colors[3];
                    painter.Dot(Cos(angle) * r, depth * r * 0.16, ink, alpha * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void DrawBeam(double t)
        {
            if (t < BreakStart || t >= Gone) return;
            double k = Clamp((t - Lift) / (Gone - Lift));
            double w = t < Lift ? 2 + 7 * OutCubic(Clamp((t - BreakStart) / 0.35)) : 9 + (0.6 - 9) * (k * k * k);
            double foot = Top * (k * k);
            for (int y = Top; y < foot; y++)
            {
                for (int x = (int)Floor(-w) - 1; x <= Ceiling(w); x++)
                {
                    double q = Abs(x + 0.5) / w;
                    if (q > 1 + 1 / w) continue;
                    if (w < 2.2) painter.Dot(x, y, q < 0.7 ? White : colors[6]);
                    else if (q > 1) painter.Dot(x, y, colors[4], 0.5);
                    else if (q > 1 - 1.2 / w) painter.Dot(x, y, colors[6]);
                    else painter.BlendPixel(x + 0.5, y + 0.5, colors[5], 0.12 + 0.25 * q * q);
                }
                if ((y & 7) == 0) painter.Glow(0, y, Min(w * 2.5 + 6, y - Top + 2), colors[4], 0.28);
            }
        }
    }
}

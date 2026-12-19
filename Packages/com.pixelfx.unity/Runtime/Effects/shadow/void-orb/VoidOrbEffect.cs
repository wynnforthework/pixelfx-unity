using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/void-orb.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class VoidOrbEffect
    {
        internal const int Width = 168, Height = 160, OriginX = 84, OriginY = 150;
        private const int CenterY = -62, Radius = 12, Reach = 48;
        private const double Cycle = 3.2, Tau = 2 * PI, LensRadius = Radius + 4.5;
        internal const float Period = (float)Cycle;
        private static readonly double[] Pulses = { 0.2, 0.68 };
        private static readonly double[] Times = FrameTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new VoidOrbEffect(timeline).Render;

        private VoidOrbEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        private static double[] FrameTimes()
        {
            var times = new double[(int)(Cycle * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Wrap(double phase) => phase - Floor(phase);
        private static double Square(double value) => value * value;

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            double t = Times[(int)Round(seconds * 30) % Times.Length];
            double pulse = 0;
            foreach (double phase in Pulses)
            {
                double offset = (Wrap(t / Cycle - phase + 0.5) - 0.5) * Cycle;
                pulse += Exp(-Square(offset / 0.07));
            }

            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Glow(0, -1, 52, colors[4], 0.22 + 0.1 * pulse);
                DrawVortex(t, pulse);
                DrawLensing(t, pulse);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (full)
                {
                    DrawDust(t);
                    DrawMotes(t);
                    DrawStreaks(t);
                }
                foreach (double phase in Pulses)
                {
                    double u = Wrap(t / Cycle - phase) / (0.4 / Cycle);
                    if (u < 1) DrawRing(Radius + 2 + (Reach - Radius) * (1 - u * u), 1 - u);
                }
                DrawOrb(t, pulse);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawRing(double radius, double fade)
        {
            int extent = (int)Ceiling(radius + 4);
            for (int row = -extent; row < extent; row++)
            for (int col = -extent; col < extent; col++)
            {
                double d = Sqrt(Square(col + 0.5) + Square(row + 0.5));
                double delta = d - radius;
                if (delta >= -1 && delta < 0) painter.Dot(col, CenterY + row, colors[4], 0.35 * fade);
                if (Abs(delta) < 4)
                    painter.Light(col, CenterY + row, colors[5], Square(1 - Abs(delta) / 4) * (0.3 * fade));
            }
        }

        private void DrawOrb(double t, double pulse)
        {
            const int outer = Radius + 46;
            const double inner = Radius - 0.5;
            for (int row = -outer; row < outer; row++)
            for (int col = -outer; col < outer; col++)
            {
                double dx = col + 0.5, dy = row + 0.5;
                double d2 = dx * dx + dy * dy;
                if (d2 >= outer * outer) continue;
                int y = CenterY + row;
                double d = Sqrt(d2);
                if (d <= Radius + 0.5)
                {
                    double angle = Atan2(dy, dx);
                    uint ink;
                    if (d > Radius - 0.6)
                    {
                        double rim = 0.5 * Cos(3 * angle - Tau * 2 * t / Cycle)
                            + 0.3 * Cos(7 * angle + Tau * 3 * t / Cycle + 1)
                            + 0.25 * Cos(13 * angle - Tau * 5 * t / Cycle + 2) + pulse;
                        ink = rim > 0.5 ? White : colors[rim > 0.05 ? 6 : rim > -0.4 ? 5 : 4];
                    }
                    else if (Radius - d < 1.4 && Cos(angle - 0.8) > 0.6) ink = colors[2];
                    else if (Square(dx + Radius * 0.42) + Square(dy + Radius * 0.45) < 1.6) ink = colors[3];
                    else ink = colors[0];
                    painter.Dot(col, y, ink);
                }

                // Both halos leave a hole. Remove any earlier light inside the opaque orb.
                if (d < Radius - 0.6) painter.ClearLight(col, y);
                if (d < inner) continue;
                if (d < Radius + 7)
                    painter.Light(col, y, colors[6], Square(1 - (d - inner) / 7.5) * (0.6 + 0.3 * pulse));
                painter.Light(col, y, colors[4], Square(1 - (d - inner) / 46.5) * (0.38 + 0.15 * pulse));
            }
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/slime.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SlimeEffect : CritterEffect
    {
        internal const int Width = 112, Height = 88, OriginX = 56, OriginY = 72;
        internal const double Period = 1.8;
        internal const float DefaultHop = 24, MinHop = 8, MaxHop = 36;
        private const double Squat = 0.5, Up = 0.84, Lift = 0.9, Land = 1.44, Snap = 0.965, Pop = 0.4;
        private readonly double hop;
        private double age, flight, by, bottom, stretch, lean, roundness, width, height;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SlimeEffect(timeline).Render;

        private SlimeEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            hop = timeline.Settings.slimeHop;
        }

        private static double Sq(double x) => x * x;
        private static double Ease(double q) => (1 - Cos(PI * q)) / 2;
        private static double Cubic(double q) => 1 - Pow(1 - q, 3);

        private double Rise(double t)
        {
            double q = (t - Lift) / (Land - Lift);
            return -hop * 4 * q * (1 - q);
        }

        private void Pose(double t)
        {
            age = Wrap(t - Land, Period);
            flight = -1;
            by = lean = 0;
            roundness = 0.1;
            if (t >= Lift && t < Land)
            {
                double q = flight = (t - Lift) / (Land - Lift);
                by = Rise(t);
                stretch = q <= 0.4 ? Lerp(0.36, 0.02, Smooth(0, 0.4, q)) :
                    q <= 0.55 ? Lerp(0.02, -0.05, Smooth(0.4, 0.55, q)) :
                    q <= 0.85 ? Lerp(-0.05, 0.08, Smooth(0.55, 0.85, q)) :
                    Lerp(0.08, 0.16, Smooth(0.85, 1, q));
                roundness += 0.8 * Smooth(0, 0.16, q) * (1 - Smooth(0.86, 1, q));
            }
            else if (t >= Up && t < Lift) stretch = Lerp(-0.3, 0.36, Cubic((t - Up) / (Lift - Up)));
            else if (t >= Squat && t < Up)
            {
                double u = (t - Squat) / (Up - Squat);
                stretch = -0.3 * Ease(u) + 0.018 * Sin(t * Tau * 16) * Smooth(0.55, 1, u);
            }
            else
            {
                double elapsed = age - 0.06;
                stretch = age < 0.06 ? -0.46 : -0.46 * (Exp(-elapsed * 4.6) * Cos(elapsed * 2.1 * Tau));
                lean = 0.07 * Exp(-age * 4) * Sin(age * Tau * 1.9);
                if (t < Squat) stretch += 0.02 * Sin(t / Squat * Tau);
            }
            bottom = by - 1;
            width = 30 / Sqrt(1 + stretch);
            height = 22 * (1 + stretch);
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            Pose(t);
            bool settling = t >= Land || t < Squat;
            double radius = flight >= 0 ? (30 / Sqrt(1.36) / 2 + 3) * (1 - 0.22 * flight) :
                width / 2 + 3 + (settling ? 9 * Exp(-age * 5) * (1 - Exp(-age * 40)) : 0);
            if (pass != PixelFxRenderPass.Front) Ground(t, radius);
            if (pass == PixelFxRenderPass.Back) return;
            Body(t);
            if (t >= Pop && t < Pop + 0.16)
            {
                double k = (t - Pop) / 0.16, x = lean * height - Half(0.86) * 0.05, y = bottom - height - 0.5;
                for (double a = 0; a < Tau; a += 0.6)
                    painter.Dot(x + Cos(a) * (1 + k * 3), y + Sin(a) * (1 + k * 3) * 0.7, colors[6], 1.2 - k);
                if (full)
                    for (int side = -1; side <= 1; side += 2)
                        painter.Dot(x + side * (1 + k * 4), y - 1 - k * 6 + k * k * 4, colors[5], 1.3 - k);
                painter.Glow(x, y, 6, colors[5], 0.4 * (1 - k));
            }
            if (full)
            {
                Drops(false);
                Spores(t);
                Drip(t, 1.02, -4);
                Drip(t, 1.18, 3);
            }
            if (flight > 0.4 && flight < 0.64)
            {
                double k = Sin(PI * ((flight - 0.4) / (0.64 - 0.4)));
                ExplosionDrawing.Sparkle(painter, lean * 0.8 * height - width * 0.21, bottom - height * 0.8,
                    1 + 2.5 * k, colors[6], colors[5], 0.5 * k);
            }
            double cx = lean * height * 0.4, cy = bottom - height * 0.45, near = Unit(1 + by / (hop * 1.1));
            painter.Glow(cx * 0.5, -14, 64, colors[3], 0.3 * (0.9 + 0.1 * Sin(t / Period * Tau * 2)));
            painter.Glow(cx, cy, 30 + width * 0.3, colors[4], 0.2);
            painter.Glow(cx, cy + 3, 14, colors[5], 0.16);
            painter.Glow(0, -2, radius * 1.3 + 6, colors[4], 0.12 + 0.08 * near);
            if (settling) painter.Glow(0, -3, 40, colors[5], 0.42 * Exp(-age * 9));
        }
    }
}

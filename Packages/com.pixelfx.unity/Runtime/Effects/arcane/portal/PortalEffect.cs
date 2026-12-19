using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/portal.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class PortalEffect : ArcaneEffect
    {
        internal const int Width = 152, Height = 116, OriginX = 76, OriginY = 106;
        internal const double Period = 2.4;
        internal const float DefaultWidth = 17, MinWidth = 8, MaxWidth = 28;
        internal const float DefaultHeight = 29, MinHeight = 14, MaxHeight = 34;
        private readonly double rx, ry, cy;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PortalEffect(timeline).Render;

        private PortalEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
            rx = timeline.Settings.arcanePortalWidth;
            ry = timeline.Settings.arcanePortalHeight;
            cy = -(ry + 5);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double phase = seconds % Period / Period, pulse = 0.85 + 0.15 * Sin(phase * Tau * 2);
            if (pass != PixelFxRenderPass.Front)
            {
                for (int x = -36; x <= 36; x++)
                {
                    double u = Abs(x + 0.5) / 36, alpha = (u < 0.55 ? 1 : 1 - (u - 0.55) / 0.45) * (0.8 + 0.2 * pulse);
                    painter.Dot(x, 0, u < 0.2 ? White : u < 0.5 ? colors[6] : colors[5], alpha);
                    if (u < 0.3) painter.Dot(x, 1, u < 0.15 ? colors[5] : colors[4], u < 0.15 ? 1 : 0.5);
                }
            }
            if (pass == PixelFxRenderPass.Back) return;
            painter.Shade(-rx - 4, cy - ry - 4, rx + 4, cy + ry + 4, (portal: this, phase),
                static (x, y, s) => s.portal.Rift(x, y, s.phase));
            if (full)
            {
                Well(phase);
                Orbit(phase);
                Infall(phase);
                Skaters(phase);
            }
            painter.Glow(0, cy, ry * 5, colors[4], 0.17 * pulse);
            painter.Glow(0, cy, ry * 2.6, colors[4], 0.1 * pulse);
            for (int i = 0; i < 16; i++)
            {
                double a = i / 16.0 * Tau, r = Rim(a, phase) * 1.08;
                painter.Glow(Cos(a) * r * rx, cy + Sin(a) * r * ry, 15, colors[4], 0.15 * pulse);
            }
            for (int i = 0; i < 2; i++)
            {
                double a = phase * Tau * 2 + i * PI - 0.6, r = Rim(a, phase);
                painter.Glow(Cos(a) * r * rx, cy + Sin(a) * r * ry, 16, colors[6], 0.42);
            }
            for (int i = -3; i <= 3; i++) painter.Glow(i * 7, -1, 16, colors[5], 0.12 * pulse);
        }

        private double Rim(double angle, double phase) =>
            1 + 0.05 * SciFiNoise.TileNoise(angle / Tau * 10 + phase * 10, phase * 4, 10, 4, seed)
                + 0.018 * Sin(angle * 3 - phase * Tau * 2);

        private static double Wrap(double a) => a - Tau * Floor((a + PI) / Tau);

        private static double Smooth(double a, double b, double t)
        {
            double k = Unit((t - a) / (b - a));
            return k * k * (3 - 2 * k);
        }

        private (uint, double) Rift(double x, double y, double phase)
        {
            double u = x / rx, v = (y - cy) / ry, r = Sqrt(u * u + v * v), angle = Atan2(v, u);
            if (r == 0) r = 1e-6;
            double rim = Rim(angle, phase), gx = u / rx, gy = v / ry;
            double edge = (r - rim) / (Sqrt(gx * gx + gy * gy) / r);
            if (edge > 2.5) return default;
            double first = Wrap(angle - (phase * Tau * 2 - 0.6)), second = Wrap(angle - (phase * Tau * 2 + PI - 0.6));
            double hot = Max(Exp(-first * first / 0.12), 0.85 * Exp(-second * second / 0.08)) + 0.35 * Max(0, Cos(angle + 2.3));
            if (edge > 1.5) return hot > 0.6 ? (colors[3], 0.5) : default;
            if (edge > 0.5) return (hot > 0.5 ? colors[4] : colors[2], 1);
            if (edge > -0.5)
            {
                uint rimColor = hot > 0.42 ? White : colors[6];
                painter.Light(x, y, rimColor, 0.25 + 0.4 * hot);
                return (rimColor, 1);
            }

            // Logarithmic depth winds the two sets of arms and the knots back into the well.
            double d = r / rim, z = -Log(Max(0.02, d)), phi = 3 * angle + 6.5 * z - Tau * 3 * phase;
            double a = 0.5 + 0.5 * Cos(phi), b = 0.5 + 0.5 * Cos(phi + PI + 0.6 * z);
            double lit = Pow(d, 1.5), sink = Smooth(0.2, 0.62, d), knot = Pow(Max(0, Cos(4 * z - phi / 3 + Tau * 5 * phase)), 6);
            double crest = Pow(a, 16) * (0.6 + 5.6 * lit) * (1 + 0.5 * knot) * sink;
            double strength = Smooth(0.4, 0.7, d) + 0.6 * Smooth(0.8, 0.95, d);
            strength += crest + Pow(a, 5) * 1.1 * lit;
            strength += Pow(b, 18) * (0.3 + 1.8 * lit) * sink;
            strength += Pow(0.5 + 0.5 * Cos(Tau * (z * 1.5 - phase * 2)), 20) * 1.3 * sink * (1 - 0.5 * a);
            strength += Pow(0.5 + 0.5 * Cos(3 * phi + 2 * z + 1.3), 10) * 1.1 * lit * sink;
            strength += 2.2 * Pow(Smooth(0.8, 1, d), 2) * (0.75 + 0.45 * hot);
            double level = Unit(strength / 7) * 7;
            int index = (int)Floor(level);
            if (Unit((level - index - 0.5) / (1 - 0.65) + 0.5) > Bayer(x, y)) index = Min(7, index + 1);
            uint ink = colors[index];
            if (crest > 2.2) painter.Light(x, y, ink, 0.12 + 0.05 * crest);
            return (ink, 1);
        }
    }
}

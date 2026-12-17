using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/implosion.js. Energy charge adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ImplosionEffect : ExplosionParticles
    {
        internal const int Width = 208, Height = 184, OriginX = 104, OriginY = 92;
        internal const float Duration = 1.65f;
        private const double Collapse = 0.8, Release = 1.02;
        private static readonly uint Void = Hex(0x05040a);
        private readonly PixelPainter painter;
        private readonly uint[] colors;

        private ImplosionEffect(PixelFxTimeline timeline)
            : base(timeline.Settings.seed, default, 0, default)
        {
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full) grit = new Speck[70];
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new ImplosionEffect(timeline);
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            if (time < Release) DrawCollapse();
            else DrawRelease((time - Release) / 0.5);
            if (grit != null) DrawParticles(painter);
            if (violetLife > 0)
            {
                double k = violetLife / 0.4;
                painter.Glow(0, 0, 90 * (0.55 + 0.45 * k), colors[4], k * k);
            }
            if (whiteLife > 0)
            {
                double k = whiteLife / 0.08;
                painter.Glow(0, 0, 30 * (0.55 + 0.45 * k), White, 0.9 * k * k);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawCollapse()
        {
            double k = Min(1, time / Collapse);
            if (k < 1)
            {
                double radius = 64 * (1 - k * k * k) + 3;
                painter.Disc(0, 0, radius, Void, 0.35 + 0.35 * k);
                Ring(radius + 1, 1, colors[k < 0.5 ? 3 : 4], 0.5 + 0.5 * k);
                painter.GlowRing(0, 0, radius, 5, colors[4], 0.18 + 0.3 * k);
            }
            for (int i = 0; i < 4; i++)
            {
                double u = (time - i * 0.17) / 0.34;
                if (u <= 0 || u >= 1) continue;
                Ring((70 - i * 8) * (1 - u * u) + 2, u > 0.7 ? 2 : 1,
                    colors[u > 0.6 ? 5 : 3], 0.4 + 0.6 * u);
            }
            if (grit != null) DrawGrit();

            // Only the compressed core trembles during the brief pause.
            bool still = time > Collapse;
            double x = still ? ((int)Floor(time * 40) % 2 == 1 ? 0.5 : -0.5) : 0;
            double core = still ? 1.6 : 1 + 3.5 * (1 - k) * k * 4;
            painter.Disc(x, 0, core + 3.5, Void, 0.85);
            painter.Circle(x, 0, core + 1.2, colors[4]);
            painter.Circle(x, 0, core, White);
            painter.Glow(0, 0, 10 + 26 * k, colors[4], 0.3 + 0.5 * k);
            if (still) painter.Glow(0, 0, 8, White, 0.4 + 0.2 * Sin(time * 60));
        }

        private void DrawRelease(double u)
        {
            if (u < 0.08) painter.Circle(0, 0, 6 * (1 - u / 0.08) + 1, White);
            if (u < 0.35)
            {
                double length = (1 - u / 0.35) * 34 + 3;
                for (int i = 0; i < 4; i++)
                {
                    double angle = i * Tau / 4 + PI / 4;
                    double dx = Cos(angle), dy = Sin(angle);
                    for (double d = 0; d <= length; d += 0.5)
                        painter.Dot(dx * d, dy * d, d < length * 0.4 ? White : colors[5],
                            d < length * 0.7 ? 1 : 1 - (d / length - 0.7) / 0.3);
                    dx = Cos(angle + PI / 4);
                    dy = Sin(angle + PI / 4);
                    for (double d = 0; d <= length * 0.45; d += 0.5)
                        painter.Dot(dx * d, dy * d, colors[5], 1 - d / (length * 0.45));
                }
            }
            if (u < 1)
            {
                Ring(4 + 74 * OutCubic(u), Max(1, 2.5 * (1 - u)), u < 0.2 ? White : colors[5], 1.15 - u);
                Ring(2 + 40 * OutCubic(Min(1, u * 1.4)), 1, colors[4], 1 - u);
            }
            if (u < 0.6) ExplosionDrawing.Sparkle(painter, 0, 0, 5 * (1 - u / 0.6), White, colors[5], 0.6);
        }

        private static double OutCubic(double u) => 1 - Pow(1 - u, 3);

        private void Ring(double radius, double width, uint ink, double alpha)
        {
            double inner = Max(0, radius - width);
            painter.Shade(-radius, -radius, radius, radius,
                (low: inner * inner, high: radius * radius, ink, alpha), static (x, y, s) =>
                {
                    double d = x * x + y * y;
                    return d >= s.low && d <= s.high ? (s.ink, s.alpha) : default;
                });
        }
    }
}

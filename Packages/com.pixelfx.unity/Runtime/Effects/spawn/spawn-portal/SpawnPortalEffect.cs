using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/spawn-portal.js. Streaks, rings, lights and collapse
    // adapted from Sprite Fusion black-hole, MIT (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SpawnPortalEffect : ExplosionParticles
    {
        internal const int Width = 208, Height = 150, OriginX = 104, OriginY = 122;
        internal const float Duration = 3.8f, DefaultWidth = 28, MinWidth = 12, MaxWidth = 32;
        private const double Open = 0.3, Burst = 1, Shut = 1.9, Pop = 2.22, Squash = 0.34;
        private static readonly uint VoidInk = Hex(0x06030b), Fume = Hex(0x3a3046), Dust = Hex(0x5a5070);
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, smoke;
        private readonly bool full;
        private readonly double width;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SpawnPortalEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private SpawnPortalEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, timeline.Quality == PixelFxQuality.Full ? 12 : 0,
                (colors[7], colors[6], colors[5], colors[3]))
        {
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            width = timeline.Settings.portalWidth;
            painter.LightStrength = timeline.Settings.glow;
            smoke = new[] { Mix(colors[4], Fume, 0.4), Mix(colors[3], Fume, 0.3), Mix(colors[5], Fume, 0.55) };
        }

        private static double Clamp(double x) => Max(0, Min(1, x));
        private static double OutCubic(double k) => 1 - Pow(1 - k, 3);

        private double Smooth(double from, double to)
        {
            double k = Clamp((time - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        private double Radius()
        {
            if (time < Open)
            {
                if (time <= 0) return 0;
                double u = time / Open - 1;
                return width * (1 + 3.2 * Pow(u, 3) + 2.2 * Pow(u, 2));
            }
            if (time < Shut)
                return width * (1 + 0.035 * Sin(time * 9) + 0.1 * Exp(-Pow(time - Burst - 0.05, 2) / 0.006));
            double k = Clamp((time - Shut) / (Pop - Shut));
            return width * (k < 0.35 ? 1 + 0.1 * Sin(k / 0.35 * PI * 0.5) : 1.1 * (1 - Pow((k - 0.35) / 0.65, 1.6)));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            double radius = Radius();
            double spin = time * 2.4 + 1.5 * Smooth(Burst - 0.1, Burst + 0.3)
                + 10 * Pow(Clamp((time - Shut) / (Pop - Shut)), 2.2);
            double heat = 0.85 + 0.15 * Sin(time * 7) + 0.6 * Exp(-Pow(time - Burst, 2) / 0.01);
            if (pass != PixelFxRenderPass.Front)
            {
                if (time < Pop)
                {
                    double k = Clamp(radius / width);
                    painter.Glow(0, -4, radius * 1.8 + 10, colors[4], 0.32 * k);
                    painter.GlowLine(0, -2, 0, -44, radius * 0.7 + 6, colors[4], 0.16 * k);
                }
                if (time < Open * 0.6)
                {
                    double k = time / (Open * 0.6), length = width * 1.1 * OutCubic(k);
                    painter.Line(-length, 0, length, 0, colors[6], static (u, color) => (Abs(u - 0.5) < 0.3 ? White : color, 1.0));
                    painter.GlowLine(-length, 0, length, 0, 7, colors[5], 0.6);
                }
                if (time > Open * 0.35 && time < Pop && radius >= 1)
                    DrawVortex(radius, spin, heat + 0.4 * Smooth(Shut, Pop), 2.3 + 2.6 * Smooth(Shut, Pop - 0.05));
                DrawFloor(radius, spin, heat, false);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawFloor(radius, spin, heat, true);
                DrawColumn();
                double age = time - Pop;
                if (age > -0.08 && age < 0.25)
                {
                    double k = 1 - Clamp(age / 0.25);
                    ExplosionDrawing.Sparkle(painter, 0, -1, Round((age < 0 ? 4 : 12) * k), White, colors[5], 0.7 * k);
                }
                if (full)
                {
                    DrawRubble();
                    DrawWisps();
                    DrawParticles(painter, false);
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawColumn()
        {
            double age = time - Burst;
            if (age <= 0 || age >= 0.45) return;
            double k = age / 0.45, top = -84 * (age >= 0.14 ? 1 : 1 - Pow(2, -10 * (age / 0.14)));
            double bottom = -1 - 60 * (k * k), halfWidth = width * 0.55 * (1 - k * 0.8);
            // JS Painter.each samples both boundary cells, even when their centers lie outside the box.
            painter.Shade(Floor(-halfWidth - 1), Floor(top), Ceiling(halfWidth + 1) + 0.5, Ceiling(bottom) + 0.5,
                (top, bottom, halfWidth, time, colors), static (x, y, s) =>
                {
                    // The outermost row takes the rim color above the tip.
                    if (y < s.top) return (s.colors[5], 1.0);
                    double u = (y - s.bottom) / (s.top - s.bottom);
                    double half = s.halfWidth * Pow(1 - u, 0.8) * (0.85 + 0.15 * Sin(y * 0.7 + s.time * 40));
                    double d = Abs(x) / Max(0.5, half);
                    if (d > 1) return default;
                    return (d < 0.35 ? White : s.colors[d < 0.7 ? 6 : 5], 1.0);
                });
            painter.GlowLine(0, bottom, 0, top, halfWidth + 12, colors[5], 0.55 * (1 - k));
            if (age < 0.14)
            {
                double fade = 1 - age / 0.14;
                ExplosionDrawing.Flare(painter, 0, -4, 36 * fade, fade, colors[6], colors[5]);
            }
        }
    }
}

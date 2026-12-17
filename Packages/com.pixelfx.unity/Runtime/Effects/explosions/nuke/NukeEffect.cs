using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/nuke.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class NukeEffect : ExplosionParticles
    {
        internal const int Width = 400, Height = 320, OriginX = 200, OriginY = 284;
        internal const float Duration = 9;
        private const double Flash = 0.05, Lift = 0.07;
        private readonly PixelPainter painter;
        private readonly uint[] palette, fire, dust;
        private readonly bool full;

        private NukeEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (colors[6], colors[5], colors[3], colors[2]))
        {
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            palette = colors;
            fire = ExplosionDrawing.FireRamp(colors);
            // The ninth swatch controls the upstream dust option independently of the fire ramp.
            uint ground = colors[8];
            dust = new[] { Mix(ground, White, 0.22), ground, Mix(ground, Hex(0x3a3040), 0.35),
                Mix(ground, Hex(0x2a2330), 0.6), Mix(ground, Hex(0x1c1720), 0.8) };
            full = timeline.Quality == PixelFxQuality.Full;
            if (full)
            {
                veil = new Wisp[72];
                skirt = new Wisp[110];
            }
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new NukeEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front && time >= Flash)
            {
                GroundShock(true);
                if (full) DrawParticles(painter, true);
                DrawSkirt(true);
                DrawCloud();
                DrawSkirt(false);
                ExplosionDrawing.FloorLight(painter, palette[3], 140, 16, 0.3 * HeatFraction);
            }
            if (pass != PixelFxRenderPass.Back) DrawFront();
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void GroundShock(bool back) =>
            ExplosionDrawing.Wave(painter, (time - Lift) / 0.8, 196, 5,
                (dust[2], dust[0], palette[5], palette[7]), 1.15, back);

        private void DrawFront()
        {
            if (time < Flash)
            {
                Wash(1.6);
                painter.Circle(0, -40, 64, White);
                return;
            }
            GroundShock(false);
            double f = (time - Flash) / 0.13;
            if (f < 1)
            {
                double r = 22 + 8 * f;
                painter.Circle(0, -26, r + 1.5, palette[2]);
                painter.Circle(0, -26, r, palette[f < 0.5 ? 6 : 5]);
                painter.Circle(0, -26, r * 0.62, f < 0.5 ? White : palette[6]);
            }
            if (full)
            {
                DrawFire(painter, false, fire);
                DrawParticles(painter, false);
            }
            double u = (time - Flash) / 0.7;
            if (u < 1) AirShock(u);
            double wash = Exp(-f);
            if (wash > 0.02) Wash(0.9 * wash);
            if (lightLife > 0)
            {
                double k = lightLife / 1.6;
                painter.Glow(0, -60, 150 * (0.55 + 0.45 * k), palette[4], 0.7 * k * k);
            }
        }

        // A different falloff above and below the flash keeps the canvas edges dark.
        private void Wash(double strength)
        {
            for (int y = -OriginY; y < Height - OriginY; y++)
            {
                double dy = (y + 0.5 + 40) / (y < -40 ? OriginY - 44 : Height - OriginY + 36);
                if (Abs(dy) >= 1) continue;
                for (int x = 4 - OriginX; x < OriginX - 4; x++)
                {
                    double dx = (x + 0.5) / (OriginX - 4), d = Sqrt(dx * dx + dy * dy);
                    if (d < 1) painter.Light(x, y, White, strength * (1 - d * d * (3 - 2 * d)));
                }
            }
        }

        private void AirShock(double u)
        {
            double radius = 30 + 250 * (1 - Pow(1 - u, 3)), inner = radius - Max(1, 2.5 * (1 - u));
            double glow = 0.3 * (1 - u);
            uint ink = u < 0.3 ? White : palette[6];
            int extent = (int)Ceiling(radius + 7);
            // Clip the shell by its outer circumference, independent of the glow dome.
            for (int y = Max(3 - OriginY, -26 - extent); y <= 0; y++)
            for (int x = Max(3 - OriginX, -extent); x <= Min(OriginX - 4, extent); x++)
            {
                double dx = x + 0.5, dy = y + 26.5, d = Sqrt(dx * dx + dy * dy);
                if (d >= inner && d <= radius)
                {
                    double outerY = dy * radius / d - 26;
                    if (outerY <= 0 && outerY >= 3 - OriginY && Abs(dx * radius / d) <= OriginX - 3)
                        painter.Dot(x, y, ink, 1.1 - u);
                }
                if (y > -25 || glow <= 0.004) continue;
                double falloff = 1 - Abs(d - radius) / 7;
                if (falloff > 0) painter.Light(x, y, palette[5], falloff * falloff * glow);
            }
        }
    }
}

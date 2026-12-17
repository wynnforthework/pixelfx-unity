using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/grenade.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class GrenadeEffect
    {
        internal const int Width = 300, Height = 200, OriginX = 160, OriginY = 170;
        internal const float Duration = 4.2f;
        internal const double Blow = 1.62;
        private const double Step = ImpactParticles.Step;
        private readonly PixelPainter painter;
        private readonly GrenadeBody body = new GrenadeBody();
        private readonly GrenadeParticles particles;
        private readonly uint[] colors, heat;
        private readonly uint warm;
        private readonly (uint Body, uint Light, uint Warm, uint Crest) wave;
        private int steps;
        private double time, warmLife, whiteLife;

        private GrenadeEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            var fire = ExplosionDrawing.FireRamp(colors);
            heat = ExplosionDrawing.HeatRamp(fire);
            warm = Mix(colors[3], colors[6], 0.45);
            wave = (Hex(0x4a3f69), Hex(0x6e6390), colors[3], colors[6]);
            if (timeline.Quality == PixelFxQuality.Full)
                particles = new GrenadeParticles(settings.seed, fire, body);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new GrenadeEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Advance(double sample)
        {
            int target = (int)Floor(sample * 120 + 1e-8);
            if (target < steps)
            {
                time = warmLife = whiteLife = 0;
                steps = 0;
                body.Reset();
            }
            // Full advances the same body inside the particle simulation so the bounce and fuse
            // emissions use its exact position on every tick. Simplified needs only the trajectory.
            particles?.Advance(sample);
            while (steps < target)
            {
                steps++;
                double previous = time;
                time += Step;
                if (previous < Blow)
                {
                    if (particles == null) body.Advance();
                    if (time < Blow) continue;
                    warmLife = 0.5;
                    whiteLife = 0.07;
                }
                warmLife -= Step;
                whiteLife -= Step;
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double age = time - Blow;
            if (pass != PixelFxRenderPass.Front)
            {
                if (age >= 0)
                {
                    // The source centers the scorch on the ground pivot and the wave on the casing.
                    ExplosionDrawing.Scorch(painter, heat, age, 22, 1.6, 1 - Smooth(1.78, 2.43, age), 2);
                    ExplosionDrawing.Wave(painter, age / 0.4, 70, 3.5, wave, 1.15, true, body.X);
                }
                particles?.DrawBack(painter);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (age < 0) body.Draw(painter, time, colors);
                else ExplosionDrawing.Wave(painter, age / 0.4, 70, 3.5, wave, 1.15, false, body.X);
                particles?.DrawFront(painter);
                if (age >= 0) DrawBlast(body.X, age);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawBlast(double x, double age)
        {
            if (age < 0.07)
            {
                double k = 1 - age / 0.07, radius = 11 * (0.8 + 0.2 * k);
                painter.Circle(x, -6, radius + 1.2, colors[2]);
                painter.Circle(x, -6, radius, colors[k > 0.45 ? 6 : 5]);
                painter.Circle(x, -6, radius * 0.6, k > 0.45 ? White : colors[6]);
            }
            if (age < 0.2) ExplosionDrawing.Flare(painter, colors, -6, 40, 1 - age / 0.2, x);
            if (age < 0.3)
            {
                double k = 1 - age / 0.3, radius = 8 + 40 * (1 - Pow(k, 3));
                double inner = radius - Max(1, 2.5 * k + 0.4);
                painter.Shade(x - radius, -6 - radius, x + radius, -6 + radius,
                    (x, radius, inner, ink: colors[5], alpha: Min(1, k * 1.6)), static (px, py, s) =>
                    {
                        double dx = px - s.x, dy = py + 6, d = dx * dx + dy * dy;
                        if (d < s.inner * s.inner || d > s.radius * s.radius || dy * s.radius > 9 * Sqrt(d)) return default;
                        return (s.ink, s.alpha);
                    });
            }
            ExplosionDrawing.FloorLight(painter, colors[3], 70, 12, 0.55 * Max(0, 1 - age / 0.6), x);
            if (warmLife > 0)
            {
                double k = warmLife / 0.5;
                painter.Glow(x, -15, 70 * (0.55 + 0.45 * k), warm, 0.85 * k * k);
            }
            if (whiteLife > 0)
            {
                double k = whiteLife / 0.07;
                painter.Glow(x, -5, 30 * (0.55 + 0.45 * k), White, 0.7 * k * k);
            }
        }

        internal static double Smooth(double start, double end, double value)
        {
            double u = Max(0, Min(1, (value - start) / (end - start)));
            return u * u * (3 - 2 * u);
        }
    }
}

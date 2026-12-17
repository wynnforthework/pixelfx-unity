using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/big-explosion.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BigExplosionEffect
    {
        internal const int Width = 360, Height = 300, OriginX = 180, OriginY = 262;
        internal const float Duration = 7.2f;
        internal static readonly (double Time, double X, double Y, double Radius, double Power)[] Blasts =
        {
            (0, 0, -9, 30, 1.45),
            (0.13, -17, -30, 17, 0.9),
            (0.25, 15, -46, 15, 0.8),
        };

        private readonly PixelPainter painter;
        private readonly BigExplosionDrawing drawing;
        private readonly BigExplosionParticles particles;
        private readonly BigExplosionCloud cloud = new BigExplosionCloud();
        private readonly uint[] fire;
        private readonly int seed;
        private PixelFxRandom cloudRandom;
        private double time;
        private int steps;

        private BigExplosionEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            var colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            fire = new[] { colors[7], colors[6], colors[5], colors[4], colors[3], colors[2], colors[1],
                Mix(colors[1], colors[0], 0.5), colors[0] };
            var stone = new SmallExplosionEffect.Stone(Hex(0x4a3f69));
            drawing = new BigExplosionDrawing(colors, fire, stone);
            seed = settings.seed;
            if (timeline.Quality == PixelFxQuality.Full)
                particles = new BigExplosionParticles(seed, stone, fire, cloud);
            Reset();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new BigExplosionEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Reset()
        {
            steps = 0;
            time = 0;
            drawing.Reset();
            if (particles != null) return;
            cloudRandom = new PixelFxRandom(seed);
            cloud.Reset(ref cloudRandom);
        }

        private void Advance(double sample)
        {
            int target = (int)Floor(sample * 120 + 1e-8);
            if (target < steps) Reset();
            particles?.Advance(sample);
            while (steps < target)
            {
                steps++;
                time += ImpactParticles.Step;
                drawing.Step();
                // Full shares a single random stream between the smoke column and debris.
                // Simplified keeps the mushroom silhouette without simulating loose particles.
                if (particles != null) continue;
                if (time > 0.08) cloud.AdvancePlume(ImpactParticles.Step);
                cloud.AdvanceColumn(ImpactParticles.Step, time > 0.22 && time < 2.5, ref cloudRandom);
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                drawing.DrawBack(painter, time);
                particles?.DrawSmoke(painter);
                cloud.Draw(painter, fire, time);
                particles?.DrawGroundFires(painter);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                drawing.DrawDome(painter, time);
                particles?.DrawFront(painter);
                drawing.DrawFront(painter, time, cloud.Hot);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/barrel-explosion.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BarrelExplosionEffect
    {
        internal const int Width = 300, Height = 240, OriginX = 150, OriginY = 204;
        internal const float Duration = 5.2f;
        internal const double Rupture = 0.8, CenterY = -BarrelExplosionDrum.Height * 0.5;
        private const double Step = ImpactParticles.Step;
        private static readonly uint Body = Hex(0x4a3f69), LightStone = Hex(0x6e6390), Oil = Hex(0x221a22);
        private readonly PixelPainter painter;
        private readonly BarrelExplosionParticles particles;
        private readonly uint[] colors, heat;
        private readonly uint warm;
        private readonly int seed;
        private readonly (double X, double Width)[] pools = new (double, double)[7];
        private BarrelExplosionDrum.Lid lid;
        private int steps;
        private double time, warmLife, whiteLife;

        private BarrelExplosionEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            var fire = ExplosionDrawing.FireRamp(colors);
            heat = ExplosionDrawing.HeatRamp(fire);
            warm = Mix(colors[3], colors[6], 0.45);
            seed = settings.seed;
            if (timeline.Quality == PixelFxQuality.Full)
                particles = new BarrelExplosionParticles(seed, fire, pools);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new BarrelExplosionEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Advance(double sample)
        {
            particles?.Advance(sample);
            int target = (int)Floor(sample * 120 + 1e-8);
            if (target < steps)
            {
                steps = 0;
                time = warmLife = whiteLife = 0;
                lid = default;
            }
            while (steps < target)
            {
                steps++;
                double previous = time;
                time += Step;
                if (time < Rupture) continue;
                if (previous < Rupture)
                {
                    warmLife = 0.9;
                    whiteLife = 0.09;
                    // Simplified keeps a seeded lid and fuel silhouette without simulating the sparks.
                    if (particles == null)
                    {
                        var random = new PixelFxRandom(seed);
                        lid = BarrelExplosionDrum.Lid.Launch(ref random);
                        for (int i = 0; i < pools.Length; i++)
                            pools[i] = (random.Range(-34, 34), random.Range(5, 10));
                    }
                }
                if (particles == null) lid.Step();
                warmLife -= Step;
                whiteLife -= Step;
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double age = time - Rupture;
            if (pass != PixelFxRenderPass.Front)
            {
                if (age >= 0)
                {
                    DrawFuel(age);
                    ExplosionDrawing.Wave(painter, colors, age / 0.45, 100, 4.5, Body, LightStone, true);
                }
                particles?.DrawBack(painter);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (age < 0) BarrelExplosionDrum.Draw(painter, time, colors[4]);
                else ExplosionDrawing.Wave(painter, colors, age / 0.45, 100, 4.5, Body, LightStone, false);
                particles?.DrawFront(painter);
                if (age >= 0)
                {
                    var cover = particles == null ? lid : particles.Lid;
                    cover.Draw(painter, Min(1, (5.2 - time) / 0.4));
                    DrawFlash(age);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFuel(double age)
        {
            double fade = 1 - Smooth(3.4, 4.2, age);
            ExplosionDrawing.Scorch(painter, heat, age, 30, 2.2, fade);
            double left = 1 - Smooth(1.6, 3.4, age);
            if (left <= 0) return;
            foreach (var pool in pools)
            {
                double radius = pool.Width * left;
                int extent = (int)Ceiling(radius);
                for (int x = -extent; x <= extent; x++)
                {
                    double edge = Abs(x) / (radius + 0.01), px = pool.X + x;
                    bool lit = PixelFxRandom.At((int)Floor(px), (int)Floor(time * 12)) < 0.25;
                    painter.Dot(px, 1, lit ? colors[4] : Oil, fade * (edge < 0.8 ? 1 : 0.6));
                    if (edge < 0.6) painter.Dot(px, 2, Oil, fade * 0.8);
                }
            }
        }

        private void DrawFlash(double age)
        {
            if (age < 0.08)
            {
                double k = 1 - age / 0.08, radius = 18 * (0.85 + 0.15 * k);
                painter.Circle(0, CenterY, radius + 1.4, colors[2]);
                painter.Circle(0, CenterY, radius, colors[k > 0.45 ? 6 : 5]);
                painter.Circle(0, CenterY, radius * 0.6, k > 0.45 ? White : colors[6]);
            }
            if (age < 0.22) ExplosionDrawing.Flare(painter, colors, CenterY, 54, 1 - age / 0.22);
            ExplosionDrawing.FloorLight(painter, colors[3], 90, 14,
                0.5 * Max(0, 1 - age / 0.7) + 0.22 * (1 - Smooth(1.6, 3.4, age)));
            if (warmLife > 0)
            {
                double k = warmLife / 0.9;
                painter.Glow(0, CenterY - 20, 90 * (0.55 + 0.45 * k), warm, 0.85 * k * k);
            }
            if (whiteLife > 0)
            {
                double k = whiteLife / 0.09;
                painter.Glow(0, CenterY, 44 * (0.55 + 0.45 * k), White, 0.7 * k * k);
            }
        }

        private static double Smooth(double start, double end, double value)
        {
            double u = Max(0, Min(1, (value - start) / (end - start)));
            return u * u * (3 - 2 * u);
        }
    }
}

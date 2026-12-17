using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/dirt-explosion.js and explosions/_lib.js.
    // Adapted from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class DirtExplosionEffect
    {
        internal const int Width = 260, Height = 240, OriginX = 130, OriginY = 206;
        internal const float Duration = 3.6f;
        private static readonly uint[] Fire =
        {
            Hex(0x4a1712), Hex(0xc9281f), Hex(0xf2561d), Hex(0xff8a2a),
            Hex(0xffc23d), Hex(0xffe26b), Hex(0xfff3a6), White,
        };

        private readonly PixelPainter painter;
        private readonly DirtExplosionParticles particles;
        private readonly uint[] earth;
        private readonly (uint Body, uint Light, uint Warm, uint Crest) wave;
        private int steps;
        private double time, warmLife = 0.22, whiteLife = 0.06;

        private DirtExplosionEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            earth = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            wave = (earth[2], earth[4], earth[5], earth[6]);
            if (timeline.Quality == PixelFxQuality.Full)
                particles = new DirtExplosionParticles(settings.seed, earth, Fire);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new DirtExplosionEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Advance(double sample)
        {
            particles?.Advance(sample);
            int target = (int)Floor(sample * 120 + 1e-8);
            if (target < steps)
            {
                steps = 0;
                time = 0;
                warmLife = 0.22;
                whiteLife = 0.06;
            }
            while (steps < target)
            {
                steps++;
                time += ImpactParticles.Step;
                warmLife -= ImpactParticles.Step;
                whiteLife -= ImpactParticles.Step;
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawCrater();
                ExplosionDrawing.Wave(painter, time / 0.45, 90, 3, wave, 1.1, true);
                particles?.DrawBack(painter);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                ExplosionDrawing.Wave(painter, time / 0.45, 90, 3, wave, 1.1, false);
                if (time < 0.09) ExplosionDrawing.Dome(painter, Fire, 15 * (1 - time * 3), 1 - time / 0.09);
                particles?.DrawFront(painter);
                ExplosionDrawing.FloorLight(painter, Fire[3], 60, 10, 0.5 * Max(0, 1 - time / 0.3));
                if (warmLife > 0)
                {
                    double k = warmLife / 0.22;
                    painter.Glow(0, -10, 56 * (0.55 + 0.45 * k), Fire[4], 0.7 * k * k);
                }
                if (whiteLife > 0)
                {
                    double k = whiteLife / 0.06;
                    painter.Glow(0, -4, 26 * (0.55 + 0.45 * k), White, 0.6 * k * k);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawCrater()
        {
            if (time <= 0 || time >= 3.5) return;
            double k = 1 - Pow(1 - Min(1, time / 0.12), 3);
            double f = Max(0, (time - 2.9) / 0.6), fade = 1 - f * f * (3 - 2 * f);
            const double radius = 28;
            double rx = radius * k, ry = Max(1.5, radius * 0.17 * k);
            int halfWidth = (int)Ceiling(rx + 1);
            for (int y = -1; y <= Ceiling(ry) + 1; y++)
            for (int x = -halfWidth; x <= halfWidth; x++)
            {
                double dx = (x + 0.5) / rx, dy = (y + 0.5 - ry * 0.35) / ry;
                double distance = Sqrt(dx * dx + dy * dy);
                if (distance > 1.08) continue;
                int shade = distance > 0.92 ? (dy < 0 ? 5 : 2) : dy < -0.2 ? 0 : dy < 0.35 ? 1 : 2;
                painter.Dot(x, y, earth[shade], fade);
            }

            // Raised edges and loose soil use position hashes, independent of the particle stream.
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 9; i++)
            {
                double u = i / 8.0, bump = PixelFxRandom.At(i, side > 0 ? 3 : 4) < 0.4 ? k : 0;
                int height = (int)Floor(Sin(PI * u) * 2.2 * k + bump + 0.5);
                double x = side * (rx * 0.82 + u * radius * 0.55);
                for (int j = 0; j <= height; j++)
                    painter.Dot(x, -j, earth[j == height ? 5 : j == height - 1 ? 3 : 2], fade);
            }
            for (int i = 0; i < 26; i++)
            {
                if (PixelFxRandom.At(i, 10) >= k) continue;
                int side = PixelFxRandom.At(i, 7) < 0.5 ? -1 : 1;
                double distance = rx * (1.05 + PixelFxRandom.At(i, 8) * 1.4);
                double y = Floor(PixelFxRandom.At(i, 9) * 3 + 0.5) - 1;
                painter.Dot(side * distance, y, earth[PixelFxRandom.At(i, 11) < 0.5 ? 3 : 2], fade);
            }
        }
    }
}

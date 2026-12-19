using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/tractor-beam.js. Lift and debris adapted from
    // Sprite Fusion black hole, MIT, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class TractorBeamEffect
    {
        internal const int Width = 120, Height = 132, OriginX = 60, OriginY = 114;
        internal const double Period = 3;
        private const double Tau = 2 * PI;
        private const int Lens = -84, BaseRadius = 32;
        private static readonly double[] Times = BuildTimes();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, hull, stone;
        private readonly double[] curtainOffsets = new double[4], curtains = new double[4];
        private readonly SciFiLoopParticles particles;

        internal static Color[] HullPalette() => new Color[]
        {
            new Color32(0x0d, 0x0f, 0x17, 255), new Color32(0x1c, 0x20, 0x30, 255),
            new Color32(0x2e, 0x34, 0x48, 255), new Color32(0x4a, 0x54, 0x70, 255),
            new Color32(0x7a, 0x86, 0xa8, 255), new Color32(0xb8, 0xc4, 0xe0, 255)
        };

        internal static Color[] StonePalette() => new Color[]
        {
            new Color32(0x1a, 0x16, 0x22, 255), new Color32(0x2e, 0x28, 0x38, 255),
            new Color32(0x4a, 0x42, 0x58, 255), new Color32(0x6d, 0x64, 0x80, 255),
            new Color32(0x9a, 0x90, 0xaa, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new TractorBeamEffect(timeline).Render;

        private TractorBeamEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            hull = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            stone = Array.ConvertAll(settings.stonePalette, c => Hex(PixelFxLibrary.Pack(c)));
            for (int i = 0; i < curtains.Length; i++)
                curtainOffsets[i] = (PixelFxRandom.At(settings.seed, i, 7) - 0.5) * 1.4;

            var rng = new PixelFxRandom(settings.seed);
            BuildRocks(settings.seed, ref rng);
            if (timeline.Quality != PixelFxQuality.Full) return;
            particles = new SciFiLoopParticles(Period, default);
            BuildDebris(ref rng);
            BuildCycles(settings.seed);
        }

        private static double[] BuildTimes()
        {
            // Sample the accumulated JS clock even on backward seeks at ring births.
            var times = new double[(int)(Period * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Since(double t, double birth) => ((t - birth) % Period + Period) % Period;

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            double t = Times[(int)Round(sample * 30) % Times.Length], phase = t / Period;
            painter.Clear();
            particles?.Sample(t, -58, -112, 58, 14);
            if (pass != PixelFxRenderPass.Front)
            {
                DrawPool();
                DrawHoop(0, BaseRadius + 1, colors[5], true);
                particles?.DrawPass(painter, true, null);
                DrawRocks(t, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawCone(phase);
                DrawRings(t);
                if (particles != null) DrawCycles(t);
                DrawRocks(t, false);
                particles?.DrawPass(painter, false, null);
                DrawHoop(0, BaseRadius + 1, White, false);
                DrawHoop(1, BaseRadius, colors[5], false);
                DrawPod(phase);
                double flare = 0.85 + 0.15 * Sin(Tau * 6 * phase);
                painter.Glow(0, Lens + 6, 36, colors[5], 0.7 * flare);
                painter.Glow(0, Lens + 6, 12, White, 0.7 * flare);
                for (int y = Lens + 16; y < -8; y += 14) painter.Glow(0, y, HalfWidth(y) + 10, colors[4], 0.16);
                for (int x = -20; x <= 20; x += 20) painter.Glow(x, -2, 22, colors[4], 0.26);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private static double HalfWidth(double y) => BaseRadius + (5.5 - BaseRadius) * Min(1, Max(0, y / Lens));

        private void DrawPool()
        {
            for (int y = -6; y <= 6; y++)
            for (int x = -BaseRadius; x <= BaseRadius; x++)
            {
                double u = (x + 0.5) / BaseRadius, v = (y + 0.5) / 5.5, d = Sqrt(u * u + v * v);
                if (d <= 1) painter.BlendPixel(x + 0.5, y + 0.5, colors[d < 0.35 ? 6 : 5], 0.2 + 0.55 * Pow(1 - d, 1.5));
            }
        }

        private void DrawCone(double phase)
        {
            for (int i = 0; i < curtains.Length; i++)
                curtains[i] = curtainOffsets[i] + 0.12 * Sin(Tau * phase + i * 1.7);

            for (int y = Lens + 3; y < 0; y++)
            {
                double w = HalfWidth(y), v = (y - Lens) / (double)-Lens, falloff = Pow(1 - v, 1.6);
                bool pulse = ((v * 3.2 + phase * 6) % 1 + 1) % 1 < 0.08;
                for (int x = (int)Floor(-w) - 1; x <= Ceiling(w); x++)
                {
                    double u = (x + 0.5) / w, q = Abs(u);
                    if (q > 1 + 1.2 / w) continue;
                    if (q > 1) painter.Dot(x, y, colors[4], 0.6 - 0.3 * v);
                    else if (q > 1 - 1 / w) painter.Dot(x, y, v < 0.2 ? White : colors[v < 0.45 ? 6 : 5]);
                    else
                    {
                        bool curtain = false;
                        foreach (double center in curtains)
                            if (Abs(u - center) < 0.045) { curtain = true; break; }
                        double core = (1 - q) * (1 - q) * falloff;
                        double alpha = 0.08 + 0.22 * Pow(q, 4) + 0.6 * core + (pulse ? 0.12 : 0) + (curtain ? 0.18 : 0);
                        uint ink = core > 0.45 ? White : colors[curtain || pulse || v < 0.35 ? 5 : 4];
                        painter.BlendPixel(x + 0.5, y + 0.5, ink, Min(1, alpha));
                    }
                }
                if ((y & 3) != 0) continue;
                painter.Glow(-w, y, 8, colors[4], 0.18);
                painter.Glow(w, y, 8, colors[4], 0.18);
            }
        }

        private void DrawRings(double t)
        {
            // Both arcs of a climbing ring are in front of the actor. Only the floor rim straddles it.
            for (int i = 0; i < 5; i++)
            {
                double k = Since(t, i / 5.0 * Period) / 1.1;
                if (k >= 1) continue;
                double y = (Lens + 5) * (k * k), w = HalfWidth(y) + 1;
                DrawHoop(y, w, colors[3], true);
                DrawHoop(y, w, k < 0.12 ? White : colors[6], false);
                painter.Glow(0, y + w * 0.17, w + 4, colors[5], 0.12);
            }
        }

        private void DrawHoop(double y, double radius, uint ink, bool far)
        {
            double ry = radius * 0.17;
            int count = (int)Ceiling(radius * 7);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, depth = Sin(angle);
                if ((depth < 0) == far) painter.Dot(Cos(angle) * radius, y + depth * ry, ink);
            }
        }

        private void DrawPod(double phase)
        {
            double y = Floor(Lens - 5 + 1.5 * Sin(Tau * 2 * phase) + 0.5);
            painter.Shade(-21, y - 12, 21, y + 6, (y, hull, colors), static (x, row, s) =>
            {
                double dy = row - s.y, cx = x / 8.5, cy = (dy + 5) / 6;
                if (cy < 0 && cx * cx + cy * cy <= 1)
                {
                    double light = -cx * 0.6 - cy * 0.8;
                    return (cx * cx + cy * cy > 0.8 ? s.hull[0] : light > 0.85 ? White :
                        s.colors[light > 0.6 ? 6 : light > 0.2 ? 4 : 3], 1);
                }
                double hx = x / 20, hy = (dy + 0.5) / 4.5;
                if (dy <= 0 && hx * hx + hy * hy <= 1)
                {
                    double light = -hx * 0.55 - hy * 0.7;
                    return (s.hull[hx * hx + hy * hy > 0.88 ? 0 : dy == -2 ? 1 :
                        light > 0.55 ? 5 : light > 0.25 ? 4 : light > -0.1 ? 3 : 2], 1);
                }
                double w = 19.5 - dy * 2.4;
                if (dy <= 0 || dy > 5 || Abs(x) > w) return default;
                return (Abs(x) > w - 1 ? s.hull[0] : dy == 1 ? s.hull[2] :
                    dy >= 4 && Abs(x) < 9 ? s.colors[3] : s.hull[1], 1);
            });
            for (int i = 0; i < 6; i++)
            {
                int x = -15 + i * 6;
                double k = 0.5 + 0.5 * Cos(Tau * (4 * phase - i / 6.0));
                painter.Dot(x, y + 1, k > 0.7 ? White : colors[k > 0.35 ? 5 : 2]);
                if (k > 0.5) painter.Glow(x, y + 1, 5, colors[5], 0.35 * k);
            }
            painter.Shade(-7.5, y + 3.3, 7.5, y + 7.7, (y, colors), static (x, row, s) =>
            {
                double u = x / 7.5, v = (row - (s.y + 5.5)) / 2.2, d = Sqrt(u * u + v * v);
                if (d > 1) return default;
                return (d < 0.45 ? White : s.colors[d < 0.75 ? 6 : d < 0.9 ? 5 : 3], 1);
            });
        }
    }
}

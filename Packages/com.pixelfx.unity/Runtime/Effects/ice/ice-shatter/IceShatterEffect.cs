using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-shatter.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceShatterEffect : ExplosionParticles
    {
        internal const int Width = 224, Height = 112, OriginX = 68, OriginY = 90;
        internal const float Duration = 2.8f;
        private const double Hit = 0.26, Crack2 = 0.4, Shiver = 0.54, Flash = 0.62, Burst = 0.68;
        private const int HitX = -16, HitY = -15;
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly List<(int X, double Age)> scuffs = new List<(int, double)>(256);
        private bool struck, secondWave, flashed, broken;

        private IceShatterEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = palette;
            full = timeline.Quality == PixelFxQuality.Full;
            if (full) fragments = new List<Fragment>(256);
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new IceShatterEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private static double Smooth(double from, double to, double x)
        {
            double k = Clamp((x - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        protected override void ResetEmission()
        {
            struck = secondWave = flashed = broken = false;
            vertexCount = 0;
            scuffs.Clear();
            panes.Clear();
            fragments?.Clear();
            lights.Clear();
            BuildBlock();
        }

        protected override void Emit()
        {
            if (!struck && time >= Hit)
            {
                struck = true;
                AddLight(HitX, HitY, 24, White, 0.6, 0.08);
                AddLight(HitX + 6, HitY, 40, colors[5], 0.4, 0.3);
                if (full) Impact();
            }
            if (!secondWave && time >= Crack2)
            {
                secondWave = true;
                AddLight(0, -16, 36, colors[6], 0.35, 0.15);
                if (full)
                    for (int i = 0; i < 3; i++)
                        AddFragment(random.Range(-14, 18), -random.Range(4, 30), random.Range(-30, 30),
                            -random.Range(10, 50), 0.85, 0.3, random.Range(0.4, 0.7), 20, 1, 2, 5);
            }
            if (!flashed && time >= Flash)
            {
                flashed = true;
                AddLight(2, -17, 44, White, 0.7, 0.08);
            }
            if (!broken && time >= Burst)
            {
                broken = true;
                BreakFace(Front, 0.6, 46);
                BreakFace(Top, 1, 40);
                BreakFace(SideFace, 0.3, 46);
                if (full) Scatter();
                AddLight(2, -17, 64, White, 0.85, 0.14);
                AddLight(16, -18, 86, colors[4], 0.5, 0.55);
            }
            if (!full) return;
            if (broken && time < Burst + 1 && Chance(0.08) && fragments.Count > 0)
            {
                var b = fragments[(int)random.Range(0, fragments.Count)];
                Spawn(Kind.Star, b.X, b.Y - 1, 0, -3, random.Range(0.2, 0.4),
                    Chance(0.5) ? White : colors[6], random.Range(0.6, 1.5));
            }
            for (int i = scuffs.Count - 1; i >= 0; i--)
            {
                var s = scuffs[i];
                s.Age += Step;
                if (s.Age > 0.9) scuffs.RemoveAt(i);
                else scuffs[i] = s;
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor();
                if (full) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (!broken) DrawBlock();
                DrawImpact();
                DrawPanes();
                if (full)
                {
                    DrawFragments();
                    DrawParticles(painter, false);
                }
                foreach (var light in lights)
                {
                    double f = light.Life / light.Duration;
                    painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * f), light.Ink, light.Power * f * f);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFloor()
        {
            double fade = 1 - Smooth(Burst + 0.6, Burst + 1.5, time);
            for (int x = -22; fade > 0 && x <= 26; x++)
            {
                double d = Abs(x - 2) / 24.0, h = PixelFxRandom.At(x, 41);
                double alpha = fade * Clamp((1.1 - d) / 0.25);
                painter.Dot(x, 0, h < 0.35 ? White : colors[6], alpha);
                if (h < 0.4 && (x < -16 || x > 20)) painter.Dot(x, -1, colors[5], alpha);
                int depth = 1 + Round(PixelFxRandom.At(x, 7) * 3 * (1 - d));
                for (int j = 1; j <= depth; j++) painter.Dot(x, j, colors[j < 2 ? 5 : 4], alpha * (1 - j / 5.0));
            }
            foreach (var s in scuffs)
            {
                double alpha = 1 - s.Age / 0.9;
                painter.Dot(s.X, 0, s.Age < 0.15 ? White : colors[6], alpha);
                painter.Dot(s.X, 1, colors[4], alpha * 0.6);
            }
        }

        private void DrawImpact()
        {
            double h = time - Hit;
            if (h >= 0 && h < 0.2)
            {
                double u = Min(1, h / 0.04) - 1;
                double arm = 9 * (1 + 2.70158 * u * u * u + 1.70158 * u * u) * (1 - h / 0.2);
                ExplosionDrawing.Sparkle(painter, HitX - 1, HitY, arm, colors[6], colors[4], 0.7);
                if (h < 0.08)
                    ExplosionDrawing.Flare(painter, HitX - 1, HitY, 14 * (1 - h / 0.08), 1 - h / 0.08, colors[6], colors[5]);
            }
            double k = 1 - Smooth(Burst, Burst + 0.4, time);
            if (k > 0)
            {
                painter.Glow(2, -17, 34, colors[4], (0.16 + 0.22 * Smooth(Hit, Flash, time)) * k);
                painter.Glow(2, -2, 30, colors[4], 0.14 * k);
            }
            if (time >= Flash && time < Burst + 0.12)
            {
                double flash = 1 - Clamp((time - Flash) / 0.18);
                ExplosionDrawing.Flare(painter, 2, -17, 26 * flash, flash, colors[6], colors[5]);
            }
        }
    }
}

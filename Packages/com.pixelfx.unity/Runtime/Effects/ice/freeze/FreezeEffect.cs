using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/freeze.js. Cracks and burst adapted from Sprite
    // Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FreezeEffect : ExplosionParticles
    {
        internal const int Width = 176, Height = 128, OriginX = 88, OriginY = 108;
        internal const float Duration = 4;
        private const int Reach = 38;
        private const double Snap = 0.16, ClimbStart = 0.14, ClimbEnd = 0.62, Seal = 0.6;
        private const double Crack = 2.2, Crack2 = 2.34, Flash = 2.46, Burst = 2.52, Thaw = 0.36;
        private readonly PixelFxTimeline timeline;
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private int formed, struck;
        private bool sealedBlock, flashed, broken;
        private readonly List<(double X, double Y, double Radius, uint Ink, double Power, double Duration, double Life)>
            lights = new List<(double, double, double, uint, double, double, double)>(12);

        private FreezeEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            this.timeline = timeline;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = palette;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new FreezeEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Clamp(double n) => Max(0, Min(1, n));

        private static double Smooth(double from, double to, double x)
        {
            double k = Clamp((x - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        protected override void ResetEmission()
        {
            formed = struck = 0;
            sealedBlock = flashed = broken = false;
            lights.Clear();
            ResetDebris();
            random = afterClimb;
            BuildCracks();
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            if (UpdateFrost())
            {
                // The flood consumes the same random stream as the cracks and debris.
                // Replay from the new mask even when the sprite changed on a paused frame.
                if (time > 0) Advance(0);
                else ResetEmission();
            }
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor();
                if (full) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawCharacter();
                DrawBlock();
                DrawColdLight();
                DrawDebris();
                if (full) DrawParticles(painter, false);
                foreach (var light in lights)
                {
                    double f = light.Life / light.Duration;
                    painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * f), light.Ink, light.Power * f * f);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void AddLight(double x, double y, double radius, uint ink, double power, double life) =>
            lights.Add((x, y, radius, ink, power, life, life));

        private void AdvanceLights()
        {
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                light.Life -= Step;
                if (light.Life <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
        }

        protected override void Emit()
        {
            if (full && time < Snap)
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = side * Reach * (1 - time / Snap);
                    if (Chance(0.12))
                        Spawn(Kind.Vapour, x, -random.Range(0, 2), -side * random.Range(40, 90), -random.Range(0, 5),
                            random.Range(0.3, 0.5), colors[6], random.Range(1.4, 2.4));
                    if (Chance(0.45))
                        Spawn(Kind.Streak, x + side * random.Range(0, 6), -random.Range(1, 4), -side * random.Range(50, 90),
                            0, random.Range(0.1, 0.16), Chance(0.5) ? colors[6] : colors[5]);
                }
            if (full && time > ClimbStart && time < ClimbEnd + 0.03) EmitClimb();

            while (formed < Facets.Length && time >= Facets[formed].At)
            {
                var c = Facets[formed++].Center;
                if (full) EmitFacet(c);
                AddLight(c.X, c.Y, 16, colors[6], 0.4, 0.12);
            }
            if (!sealedBlock && formed == Facets.Length)
            {
                sealedBlock = true;
                AddLight(0, -26, 70, colors[5], 0.6, 0.4);
                if (full)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.Star, random.Range(-15, 15), -random.Range(6, 44), random.Range(-6, 6), -random.Range(0, 8),
                            random.Range(0.3, 0.6), Chance(0.5) ? White : colors[6], random.Range(1, 2.2));
            }
            if (full && sealedBlock && time < Crack2) EmitFrost();
            if (struck == 0 && time >= Crack)
            {
                struck++;
                AddLight(0, -21, 26, White, 0.4, 0.1);
                if (full)
                    for (int i = 0; i < 4; i++)
                        Shard(random.Range(-14, 14), -random.Range(10, 40), random.Range(-40, 40), -random.Range(10, 60),
                            0.9, 0.6, 0.3, random.Range(0.5, 0.9), 20, 1, 2, 5);
            }
            if (struck == 1 && time >= Crack2)
            {
                struck++;
                AddLight(0, -21, 40, colors[6], 0.35, 0.16);
                if (full)
                    for (int i = 0; i < 3; i++)
                        Spawn(Kind.Star, random.Range(-12, 12), -random.Range(8, 40), 0, -3, random.Range(0.15, 0.3),
                            White, random.Range(1, 2));
            }
            if (!flashed && time >= Flash)
            {
                flashed = true;
                AddLight(0, -21, 60, White, 0.9, 0.1);
            }
            if (!broken && time >= Burst)
            {
                broken = true;
                AddLight(0, -21, 64, White, 0.85, 0.14);
                AddLight(0, -25, 72, colors[4], 0.55, 0.6);
                BurstDebris();
            }
            if (full && broken) SettleDebris();
        }

        private void EmitFacet(Point c)
        {
            for (int i = 0; i < 3; i++)
            {
                double a = Atan2(c.Y + 21, c.X) + random.Range(-0.7, 0.7), speed = random.Range(50, 120);
                Shard(c.X, c.Y, Cos(a) * speed, Sin(a) * speed - 40, 0.8, 0.8, 0.3, random.Range(0.35, 0.7), 18, 1, 2.2, 5);
            }
            if (c.Y > -14)
                Spawn(Kind.Vapour, c.X, -1, (c.X < 0 ? -1 : 1) * random.Range(10, 30), -random.Range(2, 8),
                    random.Range(0.5, 0.8), colors[6], random.Range(2.2, 3.4));
            Spawn(Kind.Star, c.X + random.Range(-2, 2), c.Y + random.Range(-2, 2), 0, -4, random.Range(0.25, 0.45),
                White, random.Range(1.2, 2.2));
        }

        private void EmitFrost()
        {
            if (Chance(0.035))
            {
                var v = Vertices[(int)random.Range(0, Vertices.Length)];
                Spawn(Kind.Star, v.X + random.Range(-1, 1), v.Y + random.Range(-1, 1), 0, -2,
                    random.Range(0.3, 0.6), Chance(0.6) ? colors[6] : White, random.Range(0.8, 2.2));
            }
            if (Chance(0.025))
            {
                int s = Side();
                Spawn(Kind.Vapour, s * random.Range(12, 18), -random.Range(1, 3), s * random.Range(8, 24),
                    -random.Range(1, 5), random.Range(0.7, 1.1), colors[6], random.Range(1.8, 3));
            }
            if (Chance(0.012))
                Spawn(Kind.Flake, random.Range(-30, 30), -random.Range(56, 76), random.Range(-4, 4), random.Range(4, 10),
                    random.Range(1.2, 1.8), Chance(0.5) ? White : colors[6], random.Range(0.5, 1.4));
        }

        private void DrawFloor()
        {
            double fade = 1 - Smooth(2.95, 3.7, time);
            for (int x = -Reach; fade > 0 && x <= Reach; x++)
            {
                double d = Abs(x + 0.5) / Reach, age = time - Snap * (1 - d);
                if (age < 0) continue;
                double alpha = fade * Clamp((1.12 - d) / 0.2);
                double g = Smooth(0, 0.4, age), h = PixelFxRandom.At(x, 31);
                painter.Dot(x, 0, age < 0.05 || h < 0.3 ? White : colors[6], alpha);
                if (h < 0.55)
                {
                    int length = Round(g * (1 + PixelFxRandom.At(x, 7) * 3.4) * (1 - d * 0.55)), side = x < 0 ? -1 : 1;
                    for (int j = 1; j <= length; j++) painter.Dot(x, -j, j == length ? White : colors[5], alpha);
                    if (length >= 2) painter.Dot(x + side, 1 - length, colors[6], alpha);
                    if (length >= 4) painter.Dot(x - side, 2 - length, colors[5], alpha);
                }
                double depth = g * (2 + PixelFxRandom.At(x, 11) * 4) * (1 - d * 0.5);
                for (int j = 1; j <= depth; j++)
                    painter.Dot(x, j, PixelFxRandom.At(x * 13 + j, 5) < 0.07 ? White : colors[j < 2 ? 5 : j < 4 ? 4 : 3],
                        alpha * (1.05 - j / (depth + 1)));
            }
        }

        private void DrawColdLight()
        {
            double hold = Smooth(ClimbStart, Seal, time) * (1 - Smooth(Burst, Burst + 0.6, time));
            if (hold > 0)
            {
                painter.Glow(0, -2, 34, colors[4], 0.22 * hold * (0.85 + 0.15 * Sin(time * 3)));
                painter.Glow(0, -25, 40, colors[3], (0.22 + 0.1 * Smooth(Crack, Flash, time)) * hold);
            }
            if (time > ClimbStart && time < ClimbEnd)
            {
                double k = (ClimbEnd - time) / (ClimbEnd - ClimbStart);
                painter.Glow(0, -38 * (1 - k * k), 18, colors[5], 0.28);
            }
            double age = time - Facets[Facets.Length - 1].At;
            if (age > 0 && age < 0.3)
            {
                double u = Min(1, age / 0.06) - 1;
                double arm = 8 * (1 + 2.70158 * u * u * u + 1.70158 * u * u) * (1 - age / 0.3);
                ExplosionDrawing.Sparkle(painter, 0, -52, arm, colors[6], colors[4], 0.6);
            }
            if (time >= Flash && time < Burst + 0.16)
            {
                double k = 1 - Clamp((time - Flash) / 0.22);
                ExplosionDrawing.Flare(painter, 0, -21, 34 * Pow(k, 1.4), k, colors[6], colors[5]);
            }
        }
    }
}

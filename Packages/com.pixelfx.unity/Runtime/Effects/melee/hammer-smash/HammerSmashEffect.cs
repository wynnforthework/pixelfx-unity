using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/hammer-smash.js and melee/_lib.js. Debris,
    // ring and dome adapted from Sprite Fusion explosion and ice nova, MIT,
    // (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class HammerSmashEffect : ExplosionParticles
    {
        internal const int Width = 208, Height = 112, OriginX = 80, OriginY = 92;
        internal const float Duration = 2f;
        private const double Drop = 0.15, First = -2.25, Radius = 32, HeadWidth = 13;
        private const double MidRadius = Radius - HeadWidth / 2;
        private static readonly double[] Directions = { -0.95, -0.6, -0.3, -0.05, 0.22, 0.5, 0.85 };
        private static readonly double[] Lengths = { 12, 18, 26, 34, 26, 18, 12 };
        private static readonly uint[] Coals = { Hex(0xfff3a6), Hex(0xffc23d), Hex(0xff8a2a), Hex(0xc9281f) };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly bool full;
        private readonly double span, impactX;
        private readonly PixelFxRandom emissionSeed;
        private readonly (double Angle, double Length)[] rays = new (double, double)[Directions.Length];
        private readonly List<(List<(double X, double Y)> Points, double Delay, bool Fork)> cracks =
            new List<(List<(double, double)>, double, bool)>();
        private bool hit;
        private double flash, light;

        private HammerSmashEffect(PixelFxSettings settings, bool full)
            : base(settings.seed, new SmallExplosionEffect.Stone(Hex(PixelFxLibrary.Pack(settings.stone))),
                full ? 15 : 0, (Hex(0xfff3a6), Hex(0xffe26b), Hex(0xff8a2a), Hex(0xf2561d)))
        {
            this.full = full;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            chips = new Chip[full ? 11 : 0];
            // Find the first ground contact using the same angular increments as the source.
            while (-25 + Sin(First + span) * Radius < -0.5 && span < 4) span += 0.005;
            impactX = 5 + Cos(First + span) * MidRadius;
            BuildCracks();
            for (int i = 0; i < rays.Length; i++)
                rays[i] = (-PI / 2 + Directions[i] + random.Range(-0.06, 0.06), Lengths[i] * random.Range(0.9, 1.1));
            emissionSeed = random;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new HammerSmashEffect(timeline.Settings, timeline.Quality == PixelFxQuality.Full);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void BuildCracks()
        {
            for (int i = 0; i < 5; i++)
            {
                int side = Chance(0.5) ? 1 : -1;
                double length = 24 * random.Range(0.45, 1) * (i < 2 ? 1 : 0.7);
                double x = impactX + side * random.Range(0, 1.5), y = 0;
                var points = new List<(double, double)> { (x, y) };
                while (Abs(x - impactX) < length && y < 6)
                {
                    x += side * random.Range(1.5, 3.5);
                    y = Clamp(y + random.Range(-0.6, 1.6) * (Abs(x - impactX) > 3 ? 1 : 0.3), 0, 6);
                    points.Add((Round(x), Round(y)));
                    if (!Chance(0.18) || points.Count <= 3 || y >= 4) continue;
                    var fork = new List<(double, double)> { (Round(x), Round(y)) };
                    double fx = x, fy = y;
                    for (int j = (int)random.Range(1, 4); j > 0; j--)
                    {
                        fx += side * random.Range(1, 3);
                        fy += random.Range(0.8, 2);
                        fork.Add((Round(fx), Round(Min(7, fy))));
                    }
                    cracks.Add((fork, Abs(x - impactX) / 24 * 0.06, true));
                }
                cracks.Add((points, 0, false));
            }
        }

        protected override void ResetEmission()
        {
            random = emissionSeed;
            hit = false;
            flash = light = 0;
            Array.Clear(chips, 0, chips.Length);
        }

        protected override void Emit()
        {
            if (!hit && time >= Drop)
            {
                hit = true;
                flash = 0.08;
                light = 0.6;
                if (full) EmitDebris();
            }
            if (flash > 0) flash -= Step;
            if (light > 0) light -= Step;
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double age = time - Drop, fade = 1 - Smooth(1.3, 1.7, age);
            if (pass != PixelFxRenderPass.Front && hit)
            {
                DrawDent(fade);
                DrawRing(age, true);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawSwing();
                if (hit)
                {
                    DrawCracks(age, fade);
                    DrawRing(age, false);
                    DrawImpact(age);
                    if (full) DrawDebris();
                    DrawLight(-5, 16, White, 0.35, flash / 0.08);
                    DrawLight(-10, 64, colors[4], 0.42, light / 0.6);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawRing(double age, bool back) =>
            ExplosionDrawing.Wave(painter, age / 0.5, 50, 2, (stone.Body, colors[3], colors[5], colors[7]),
                1.15, back, impactX, initialRadius: 6);

        private void DrawLight(double y, double radius, uint ink, double power, double k)
        {
            if (k > 0) painter.Glow(impactX, y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }

        private static double Smooth(double start, double end, double value)
        {
            double t = Clamp((value - start) / (end - start), 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}

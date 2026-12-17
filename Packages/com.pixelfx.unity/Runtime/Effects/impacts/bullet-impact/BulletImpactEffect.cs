using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 impacts/bullet-impact.js and impacts/_lib.js.
    // Adapted from Sprite Fusion impact and explosion, MIT License,
    // Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BulletImpactEffect : ExplosionParticles
    {
        internal const int Width = 152, Height = 100, OriginX = 116, OriginY = 84;
        internal const float Duration = 1.4f, DefaultHeight = 24, MinHeight = 16, MaxHeight = 36;
        private const double Aim = PI - 0.08;
        private static readonly uint Soot = Hex(0x0d0a12);
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly double hitY;
        private readonly bool full;
        private readonly (double Angle, double Length, double Width)[] rays = new (double, double, double)[9];
        private readonly (double X0, double Y0, double X1, double Y1)[] cracks = new (double, double, double, double)[3];
        private readonly (int X, int Y, bool Rim)[] mark = new (int, int, bool)[20];
        private readonly int markCount;

        private BulletImpactEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, new SmallExplosionEffect.Stone(Hex(PixelFxLibrary.Pack(timeline.Settings.stone))),
                0, (palette[6], palette[5], palette[4], palette[2]))
        {
            colors = palette;
            hitY = -timeline.Settings.height;
            full = timeline.Quality == PixelFxQuality.Full;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };

            // The ragged hole uses coordinate noise independent of the spray's RNG.
            for (int y = -2; y <= 2; y++)
            for (int x = 0; x <= 3; x++)
            {
                double dx = (x - 1) / 1.6, dy = y / 2.1;
                double d = Sqrt(dx * dx + dy * dy) + PixelFxRandom.At(x, y, timeline.Settings.seed) * 0.35;
                if (d < 1.25) mark[markCount++] = (x, y, d >= 0.75);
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
            var effect = new BulletImpactEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            // The wall faces left. Shorten the rays that would point into it.
            for (int i = 0; i < rays.Length; i++)
            {
                double angle = Aim + i / (double)rays.Length * Tau + random.Range(-0.18, 0.18);
                double c = Cos(angle - Aim);
                double length = random.Range(7, 10.5) * (1 + 1.8 * Pow(Max(0, c), 3) + 0.4 * Pow(Max(0, -c), 3));
                if (Cos(angle - PI) < -0.2) length *= 0.3;
                rays[i] = (angle, length, random.Range(1.6, 2.1));
            }
            for (int i = 0; i < cracks.Length; i++)
            {
                double a = random.Range(-1.2, 1.2), end = 2.2 + random.Range(2, 4.5);
                cracks[i] = (Cos(a) * 2.2 + 1, Sin(a) * 2.2, Cos(a) * end + 1, Sin(a) * end);
            }
            if (!full) return;
            for (int i = 0; i < 18; i++)
            {
                double a = Aim + random.Range(-1, 1) * 0.8, speed = random.Range(170, 450);
                Spawn(Kind.Spark, -1, hitY, Cos(a) * speed, Sin(a) * speed - 30,
                    random.Range(0.12, 0.4), White, 1, i > 13 ? random.Range(0.01, 0.04) : 0);
            }
            uint lip = Mix(Scale(stone.Body, 1.55), White, 0.12);
            for (int i = 0; i < 8; i++)
            {
                double a = PI + random.Range(-0.8, 0.6), speed = random.Range(60, 190);
                double y = hitY + random.Range(-1, 1), vy = Sin(a) * speed - random.Range(20, 70);
                double life = random.Range(0.9, 1.3);
                int shade = (int)random.Range(0, 4);
                Spawn(Kind.Grit, -1, y, Cos(a) * speed, vy, life,
                    shade == 0 ? stone.Light : shade == 3 ? lip : stone.Body, i < 3 ? 2 : 1);
            }
            for (int i = 0; i < 9; i++)
            {
                double a = PI + random.Range(-1.1, 1.1), speed = random.Range(15, 60);
                Spawn(Kind.Dust, -2, hitY + random.Range(-1.5, 1.5), Cos(a) * speed, Sin(a) * speed,
                    random.Range(0.3, 0.55), Chance(0.5) ? stone.Dust : Mix(stone.Dust, White, 0.25), random.Range(1.2, 2.3));
            }
            Spawn(Kind.Smoke, -4, hitY, random.Range(-10, -4), random.Range(-16, -8),
                random.Range(0.8, 1.2), stone.Dust, random.Range(1.8, 2.4), 0.05);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (full && pass != PixelFxRenderPass.Front) DrawParticles(painter, true);
            if (pass != PixelFxRenderPass.Back)
            {
                DrawMark();
                DrawRing();
                if (full) DrawParticles(painter, false);
                if (time < 0.03)
                    ImpactShapes.DrawStar(painter, rays, hitY, 1, 1, colors[2], colors[5], colors[4], White, 2.2);
                else if (time < 0.06)
                    ImpactShapes.DrawStar(painter, rays, hitY, 1.25, 0.55, colors[1], colors[4], colors[3], colors[5], 2.2);
                double pop = Exp(-time / 0.045);
                if (pop > 0.02)
                {
                    painter.Glow(-2, hitY, 22, colors[3], 0.6 * pop);
                    painter.Glow(-1, hitY, 8, White, 0.5 * pop);
                    painter.GlowLine(1, hitY - 16, 1, hitY + 16, 4, colors[4], 0.4 * pop);
                }
                DrawLight(-4, 40, colors[4], 0.22);
                DrawLight(-2, 14, White, 0.06);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawMark()
        {
            double t = Min(1, Max(0, (time - 0.95) / 0.35));
            double fade = 1 - t * t * (3 - 2 * t);
            if (fade <= 0) return;
            double heat = Pow(Max(0, 1 - time / 0.9), 1.3);
            foreach (var line in cracks)
                painter.Line(line.X0, hitY + line.Y0, line.X1, hitY + line.Y1,
                    heat > 0.5 ? colors[3] : stone.Shade, heat > 0.5 ? fade : fade * 0.85);
            for (int i = 0; i < markCount; i++)
            {
                var pixel = mark[i];
                double h = heat * (pixel.Rim ? 0.85 : 1.15);
                uint ink = !pixel.Rim && h < 0.75 ? Soot : h > 0.85 ? White : h > 0.6 ? colors[5]
                    : h > 0.4 ? colors[4] : h > 0.22 ? colors[3] : h > 0.1 ? colors[2] : stone.Shade;
                painter.Dot(pixel.X, hitY + pixel.Y, ink, fade);
            }
            if (heat > 0) painter.Glow(1, hitY, 6 + 6 * heat, colors[3], 0.5 * heat);
        }

        private void DrawRing()
        {
            double u = (time - 0.03) / 0.18;
            if (u < 0 || u >= 1) return;
            double radius = 5 + 12 * (1 - Pow(1 - u, 3));
            uint ink = colors[u < 0.3 ? 5 : u < 0.6 ? 4 : 3];
            int n = (int)Ceiling(radius * Tau * 1.3);
            for (int j = 0; j < n; j++)
            {
                double angle = j / (double)n * Tau;
                if (Cos(angle - PI) > -0.25)
                    painter.Dot(Cos(angle) * radius, hitY + Sin(angle) * radius, ink, 1.15 - u);
            }
        }

        private void DrawLight(double x, double radius, uint ink, double duration)
        {
            if (time >= duration) return;
            double k = (duration - time) / duration;
            painter.Glow(x, hitY, radius * (0.55 + 0.45 * k), ink, 0.6 * k * k);
        }
    }
}

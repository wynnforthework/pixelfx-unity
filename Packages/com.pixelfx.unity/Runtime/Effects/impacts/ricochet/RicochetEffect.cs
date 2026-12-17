using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 impacts/ricochet.js and impacts/_lib.js.
    // Adapted from Sprite Fusion impact, MIT License, Copyright (c) 2026 Hugo Duprez.
    // See NOTICE.txt.
    internal sealed class RicochetEffect : ExplosionParticles
    {
        internal const int Width = 232, Height = 84, OriginX = 64, OriginY = 60;
        internal const float Duration = 1.1f;
        private const double Hit = 0.05, Speed = 760, Incoming = 0.32, Outgoing = -0.21;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly bool full;
        private readonly (double Angle, double Length, double Width)[] rays = new (double, double, double)[9];
        private readonly PixelFxRandom spraySeed;
        private bool struck;
        private double warmLife, whiteLife;

        private RicochetEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, new SmallExplosionEffect.Stone(Hex(PixelFxLibrary.Pack(timeline.Settings.stone))),
                0, (palette[6], palette[5], palette[4], palette[2]))
        {
            colors = palette;
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;

            // Stretch the star along the outgoing tracer and shorten rays pointing into the floor.
            for (int i = 0; i < rays.Length; i++)
            {
                double angle = Outgoing + i / (double)rays.Length * Tau + random.Range(-0.18, 0.18);
                double c = Cos(angle - Outgoing);
                double length = random.Range(6, 9) * (1 + 2.6 * Pow(Max(0, c), 3) + 0.6 * Pow(Max(0, -c), 3));
                if (Sin(angle) > 0.2) length *= 0.3;
                if (Abs(Sin(angle - Outgoing)) > 0.6) length *= 0.65;
                rays[i] = (angle, length, random.Range(1.4, 1.9));
            }
            spraySeed = random;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new RicochetEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            random = spraySeed;
            struck = false;
            warmLife = whiteLife = 0;
        }

        protected override void Emit()
        {
            if (struck || time < Hit) return;
            struck = true;
            warmLife = 0.25;
            whiteLife = 0.06;
            if (!full) return;

            for (int i = 0; i < 18; i++)
            {
                bool low = i < 12;
                double angle = Outgoing + (low ? random.Range(-0.22, 0.12) : random.Range(-0.7, 0.25));
                double speed = random.Range(260, 520) * (low ? 1 : 0.7);
                Spawn(Kind.Spark, random.Range(-1, 2), -1, Cos(angle) * speed, Sin(angle) * speed,
                    random.Range(0.15, 0.42) * (low ? 1.3 : 1), White, 1, low ? random.Range(0, 0.05) : 0);
            }
            uint lip = Mix(Scale(stone.Body, 1.55), White, 0.12);
            for (int i = 0; i < 7; i++)
            {
                double angle = -PI / 2 + random.Range(-0.2, 0.9), speed = random.Range(60, 170);
                double x = random.Range(0, 4), life = random.Range(0.6, 0.95);
                int shade = (int)random.Range(0, 3);
                Spawn(Kind.Grit, x, -1, Cos(angle) * speed, Sin(angle) * speed, life,
                    shade == 0 ? stone.Light : shade == 1 ? stone.Body : lip, i < 2 ? 2 : 1);
            }
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Dust, random.Range(0, 8), -1, random.Range(20, 70), -random.Range(4, 16),
                    random.Range(0.25, 0.45), Mix(stone.Dust, White, random.Range(0.1, 0.3)), random.Range(1.2, 2));
        }

        protected override void AfterParticles()
        {
            // Both lights lose one step on the update that creates them.
            if (warmLife > 0) warmLife -= Step;
            if (whiteLife > 0) whiteLife -= Step;
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double age = time - Hit;
            if (pass != PixelFxRenderPass.Front)
            {
                if (age >= 0) DrawSkid(age);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (full) DrawParticles(painter, false);
                if (age < 0)
                    DrawTracer(Incoming, age * Speed, 0, 22, 1);
                else
                    DrawBounce(age);
                DrawLight(-2, 44, colors[4], 0.65, warmLife / 0.25);
                DrawLight(-1, 14, White, 0.6, whiteLife / 0.06);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawSkid(double age)
        {
            double heat = Pow(Max(0, 1 - age / 0.85), 1.2);
            double t = Clamp((time - 0.7) / 0.35, 0, 1);
            double fade = 1 - t * t * (3 - 2 * t), length = 12 * Min(1, age / 0.03);
            for (int x = -3; x <= length; x++)
            {
                double h = heat * (1.15 - (x + 3) / 15.0 * 0.6);
                uint ink = h > 0.8 ? White : h > 0.55 ? colors[5] : h > 0.35 ? colors[4]
                    : h > 0.18 ? colors[3] : h > 0.08 ? colors[2] : ImpactCracks.Soot;
                painter.Dot(x, 0, ink, fade);
                if (x > -2 && x < length - 2 && (x & 1) == 0)
                    painter.Dot(x, 1, h > 0.4 ? colors[3] : ImpactCracks.Soot, fade * 0.7);
            }
            if (heat > 0) painter.GlowLine(-3, 0, length, 0, 5, colors[3], 0.45 * heat);
        }

        private void DrawTracer(double angle, double distance, double offsetY, double length, double power)
        {
            double c = Cos(angle), s = Sin(angle), x = c * distance, y = offsetY + s * distance;
            for (double d = 0; d <= length; d += 0.5)
            {
                double u = d / length;
                uint ink = u < 0.12 ? White : u < 0.45 ? colors[5] : u < 0.75 ? colors[4] : colors[2];
                painter.Dot(x - c * d, y - s * d, ink, u < 0.45 ? 1 : power * (1.25 - u));
            }
            painter.Glow(x, y, 9, colors[4], 0.6 * power);
        }

        private void DrawBounce(double age)
        {
            if (age < 0.03)
                ImpactShapes.DrawStar(painter, rays, -1, 1, 1, colors[2], colors[5], colors[4], White, 2);
            else if (age < 0.06)
                ImpactShapes.DrawStar(painter, rays, -1, 1.25, 0.55, colors[1], colors[4], colors[3], colors[5], 2);

            if (age < 0.2)
            {
                double head = 4 + age * Speed;
                DrawTracer(Outgoing, head, -1, Min(head - 2, 18 + age * 200), 1 - age / 0.2);
            }
            double g = (age - 0.02) / 0.2;
            if (g >= 0 && g < 1)
            {
                double radius = 5 + 12 * (1 - Pow(1 - g, 3));
                uint ink = colors[g < 0.3 ? 5 : g < 0.6 ? 4 : 3];
                int n = (int)Ceiling(radius * PI * 1.3);
                for (int j = 0; j <= n; j++)
                {
                    double angle = -PI + j / (double)n * PI;
                    painter.Dot(Cos(angle) * radius, -1 + Sin(angle) * radius, ink, 1.15 - g);
                }
            }
            double pop = Exp(-age / 0.045);
            if (pop > 0.02)
            {
                painter.Glow(0, -2, 22, colors[3], 0.75 * pop);
                painter.Glow(0, -1, 8, White, 0.5 * pop);
            }
        }

        private void DrawLight(double y, double radius, uint color, double power, double fraction)
        {
            if (fraction > 0)
                painter.Glow(0, y, radius * (0.55 + 0.45 * fraction), color, power * fraction * fraction);
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/firework-rocket.js. Flare, glitter and crackle adapted
    // from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FireworkRocketEffect : ExplosionParticles
    {
        internal const int Width = 300, Height = 300, OriginX = 150, OriginY = 288;
        internal const float Duration = 3.8f;
        private const double Flight = 1.05;
        private static readonly (double X, double Y) Tip = Position(Flight);
        private static readonly uint Smoke = Hex(0x4a4458), LaunchSmoke = Hex(0x5a5468);
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private bool burst;
        private double emission, ignitionLife, burstLife, flashLife;

        private FireworkRocketEffect(PixelFxTimeline timeline)
            : this(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))) { }

        private FireworkRocketEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[6], palette[5], palette[4], palette[3]), hasGround: false)
        {
            full = timeline.Quality == PixelFxQuality.Full;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = palette;
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new FireworkRocketEffect(timeline);
            return (pixels, _, sample, _) => effect.Render(pixels, sample, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new FireworkRocketEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static (double X, double Y) Position(double t)
        {
            double u = t / Flight;
            return (Sin(t * 8) * 1.6 * u, -8 - 192 * (1 - (1 - u) * (1 - u)));
        }

        protected override void ResetEmission()
        {
            burst = false;
            ignitionLife = 0.35;
            emission = burstLife = flashLife = 0;
            newest = -1;
            historyCount = popCount = 0;
            for (int i = 0; i < 18; i++)
            {
                double a = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(60, 180);
                Exhaust(Kind.Spark, 0, -2, Cos(a) * speed, Sin(a) * speed * 0.6, random.Range(0.15, 0.4));
            }
            for (int i = 0; i < 5; i++)
                Exhaust(Kind.Vapour, random.Range(-3, 3), -2, random.Range(-20, 20), -random.Range(2, 10),
                    random.Range(0.6, 1), LaunchSmoke, random.Range(3, 5));
        }

        // The launch and the palm share a random stream. Consume the spawn seed even
        // when Simplified skips exhaust simulation so the nine paths stay identical.
        private void Exhaust(Kind kind, double x, double y, double vx, double vy, double life,
            uint ink = 0, double size = 1)
        {
            if (full) Spawn(kind, x, y, vx, vy, life, ink, size);
            else random.Range(0, 1);
        }

        protected override void Emit()
        {
            ignitionLife -= Step;
            if (time < Flight)
            {
                EmitTrail();
                return;
            }
            if (!burst)
            {
                burst = true;
                burstLife = 1.6;
                flashLife = 0.08;
                LaunchFronds();
                if (full) EmitCharge();
            }
            AdvanceFronds();
            burstLife -= Step;
            flashLife -= Step;
        }

        private void EmitTrail()
        {
            var (x, y) = Position(time);
            var (prevX, prevY) = Position(Max(0, time - 0.02));
            double vx = (x - prevX) / 0.02, vy = (y - prevY) / 0.02;
            for (emission += Step * 90; emission > 1; emission--)
            {
                double a = PI / 2 + random.Range(-0.45, 0.45), speed = random.Range(30, 110);
                Exhaust(Kind.Spark, x, y + 4, Cos(a) * speed + vx * 0.2, Sin(a) * speed + vy * 0.15,
                    random.Range(0.15, 0.4));
                if (Chance(0.25))
                    Exhaust(Kind.Star, x + random.Range(-1.5, 1.5), y + random.Range(2, 6), random.Range(-6, 6),
                        random.Range(5, 20), random.Range(0.4, 0.9), Chance(0.5) ? colors[5] : White, Chance(0.15) ? 1.2 : 0.5);
                if (Chance(0.18))
                    Exhaust(Kind.Vapour, x, y + 5, random.Range(-4, 4), random.Range(4, 12),
                        random.Range(0.6, 1.1), Smoke, random.Range(1.2, 2.2));
            }
        }

        private void EmitCharge()
        {
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Vapour, Tip.X + random.Range(-4, 4), Tip.Y + random.Range(-4, 4),
                    random.Range(-20, 20), random.Range(-15, 15), random.Range(1.8, 2.6), Smoke, random.Range(6, 10));
            for (int i = 0; i < 30; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(40, 160);
                Spawn(Kind.Spark, Tip.X, Tip.Y, Cos(a) * speed, Sin(a) * speed, random.Range(0.15, 0.35));
            }
        }

        protected override void AfterParticles()
        {
            if (full) Cull(-OriginX + 2, -OriginY + 2, Width - OriginX - 2, Height - OriginY - 2);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front && full) DrawParticles(painter, true);
            if (pass != PixelFxRenderPass.Back)
            {
                if (!burst) DrawRocket();
                else
                {
                    DrawFronds();
                    if (time - Flight < 0.26) DrawFlare(time - Flight);
                }
                if (full) DrawParticles(painter, false);
                Pulse(0, -14, 24, colors[4], 0.7, ignitionLife / 0.35);
                Pulse(Tip.X, Tip.Y, 82, colors[4], 0.8, burstLife / 1.6);
                Pulse(Tip.X, Tip.Y, 40, White, 0.6, flashLife / 0.08);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void Pulse(double x, double y, double radius, uint ink, double power, double k)
        {
            if (k > 0) painter.Glow(x, y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }

        private void DrawRocket()
        {
            var (x, y) = Position(time);
            painter.Line(x, y + 4, x, y + 12, Hex(0x5a4030));
            Rect(x - 1, y - 3, 3, 7, Hex(0xb8303a));
            painter.Dot(x - 1, y - 3, Hex(0xe86070));
            painter.Dot(x, y - 4, Hex(0xd8d0c0));
            double flame = Sin(time * 70) > 0 ? 3 : 2;
            painter.Line(x, y + 4, x, y + 4 + flame, colors[5], static (u, ink) => (u < 0.4 ? White : ink, 1));
            painter.Glow(x, y + 5, 9, colors[4], 0.6);
        }

        private void Rect(double x, double y, int width, int height, uint ink)
        {
            int left = Round(x), top = Round(y);
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
                painter.Dot(left + col, top + row, ink);
        }

        private void DrawFlare(double age)
        {
            double u = age / 0.26, length = 30 * Pow(1 - u, 1.3);
            for (int i = 0; i < 8; i++)
            {
                double angle = u * 0.5 + i * Tau / 8, extent = i % 2 == 1 ? length * 0.45 : length;
                double dx = Cos(angle), dy = Sin(angle);
                for (double d = 0; d <= extent; d += 0.5)
                {
                    double v = d / extent;
                    painter.Dot(Tip.X + dx * d, Tip.Y + dy * d, v < 0.3 ? White : colors[v < 0.65 ? 5 : 4],
                        v < 0.7 ? 1 : 1 - (v - 0.7) / 0.35);
                }
            }
            if (age < 0.07) painter.Circle(Tip.X, Tip.Y, 2.5, White);
            painter.Glow(Tip.X, Tip.Y, 4 + length * 1.2, colors[4], 0.35);
        }
    }
}

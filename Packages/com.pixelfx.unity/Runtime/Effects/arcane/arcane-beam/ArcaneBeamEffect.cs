using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/arcane-beam.js and arcane/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ArcaneBeamEffect : ArcaneEffect
    {
        internal const int Width = 264, Height = 100, OriginX = 26, OriginY = 84;
        internal const double Period = 1.2;
        private const int HandX = 15, HandY = -24, Length = 168, EndX = HandX + Length;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ArcaneBeamEffect(timeline).Render;

        private ArcaneBeamEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double t = seconds % Period, phase = t / Period;
            PreviewActor(pass);
            Beam(phase);
            Source(t, phase);
            Impact(phase);
            if (full) Particles(t);
            painter.Glow(EndX, -1, 30, colors[5], 0.25);
            painter.Glow(HandX + Length / 2, -1, 60, colors[4], 0.12);
        }

        private void Beam(double phase)
        {
            for (double d = 0; d <= Length; d += 0.5)
            {
                double x = HandX + d, width = 6 * (1 + 0.12 * Sin(d * 0.35 - phase * Tau * 8)) * Min(1, (d + 3) / 7);
                int pulse = Fract(d * 0.025 - phase * 4) < 0.07 ? 1 : 0;
                for (double dy = -width * 1.3; dy <= width * 1.3; dy += 0.5)
                {
                    double q = Abs(dy) / width, y = HandY + dy;
                    int level = q < 0.2 ? 0 : q < 0.4 ? 1 : q < 0.62 ? 2 : q < 0.85 ? 3 : q < 1 ? 4 : 5;
                    level = Max(0, level - pulse);
                    if (level == 5 && Bayer(x, y) > (1.3 - q) / 0.3) continue;
                    painter.Dot(x, y, level == 0 ? White : colors[7 - level]);
                }
                for (int j = 0; j < 3; j++)
                {
                    double angle = d * 0.17 - phase * Tau * 6 + j * Tau / 3;
                    double depth = Cos(angle);
                    if (depth > -0.15) painter.Dot(x, HandY + Sin(angle) * width * 1.05, depth > 0.55 ? White : colors[6]);
                }
                if ((RoundPixel(d * 2) & 11) == 0) painter.Glow(x, HandY, width * 2.2 + 4, colors[5], 0.2);
            }
        }

        private void Source(double t, double phase)
        {
            double radius = 4.2 + Sin(phase * Tau * 10) * 0.6;
            for (int i = 0; i < 4; i++)
            {
                double angle = phase * Tau * 2.5 + i * Tau / 4, length = 7 + 3 * Sin(phase * Tau * 6 + i);
                painter.Line(HandX, HandY, HandX + Cos(angle) * length, HandY + Sin(angle) * length, colors[6],
                    static (u, tip) => (u < 0.5 ? White : tip, u < 0.6 ? 1 : 1.6 - u));
            }
            Core(HandX, radius, 0.6);
            painter.Glow(HandX, HandY, 32, colors[5], 0.8);
            if (!full) return;
            int key = unchecked(seed * 3 + 1);
            for (int i = 0; i < 10; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 0.18) continue;
                var random = new PixelFxRandom(key, i);
                double angle = random.Range(0, Tau), distance = 16 * (1 - age / 0.18) + 3;
                painter.Dot(HandX + Cos(angle) * distance, HandY + Sin(angle) * distance, age / 0.18 > 0.6 ? White : colors[6]);
            }
        }

        private void Core(int x, double radius, double inner)
        {
            painter.Circle(x, HandY, radius + 1.5, colors[4]);
            painter.Circle(x, HandY, radius, colors[6]);
            painter.Circle(x, HandY, radius * inner, White);
        }

        private void Impact(double phase)
        {
            for (int i = 0; i < 7; i++)
            {
                double angle = PI + (i - 3) * 0.36, length = 8 + 8 * Abs(LoopNoise(phase, 4, unchecked(seed * 7 + i)));
                painter.Line(EndX, HandY, EndX + Cos(angle) * length, HandY + Sin(angle) * length, colors[i % 2 == 1 ? 5 : 6],
                    static (u, tip) => (u < 0.4 ? White : tip, u < 0.6 ? 1 : 1.6 - u));
            }
            for (int i = 0; i < 3; i++)
            {
                double u = Fract(phase * 3 + i / 3.0);
                Ring(EndX, HandY, 3 + 15 * (1 - Pow(1 - u, 3)), Max(1, 2 * (1 - u)), u < 0.25 ? White : colors[5], 1.1 - u);
            }
            Core(EndX, 5 + Sin(phase * Tau * 12) * 0.8, 0.55);
            painter.Glow(EndX, HandY, 40, colors[5], 0.9);
            painter.Glow(EndX, HandY, 12, White, 0.6);
        }

        private void Particles(double t)
        {
            int key = unchecked(seed * 3 + 2);
            for (int i = 0; i < 220; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.18, 0.5);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double angle = PI * 1.5 + random.Range(-1.7, 0.45), speed = random.Range(70, 260);
                double vx = Cos(angle) * speed, vy = Sin(angle) * speed - 30;
                double drag = Exp(-2.2 * age), travel = (1 - drag) / 2.2, terminal = 480 / 2.2;
                double x = EndX + vx * travel, y = HandY + terminal * age + (vy - terminal) * travel;
                if (y > -1) continue;
                double ux = vx * drag, uy = terminal + (vy - terminal) * drag, k = 1 - age / life;
                double magnitude = Sqrt(ux * ux + uy * uy);
                if (magnitude == 0) magnitude = 1;
                double length = Min(8, 1 + magnitude * 0.022);
                uint head = k > 0.6 ? White : k > 0.3 ? colors[6] : colors[5];
                painter.Line(x - ux / magnitude * length, y - uy / magnitude * length, x, y,
                    (head, tail: colors[4]), static (u, style) => (u > 0.5 ? style.head : style.tail, 1.0));
                painter.Glow(x, y, 3, head, 0.45 * k);
            }
            key = unchecked(seed * 3 + 3);
            for (int i = 0; i < 6; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 0.3) continue;
                var random = new PixelFxRandom(key, i);
                double k = Sin(age / 0.3 * PI);
                ExplosionDrawing.Sparkle(painter, EndX + random.Range(-12, 4), HandY + random.Range(-12, 12),
                    1 + 2.5 * k, colors[6], colors[5], 0.4 * k);
            }
            key = unchecked(seed * 3 + 5);
            for (int i = 0; i < 7; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.8, 1.2);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double q = age / life, x = EndX + random.Range(-8, 4) - q * 6, y = HandY - 4 - q * random.Range(14, 24);
                painter.SoftDisc(x, y, random.Range(3, 5) * (0.7 + 0.8 * q), colors[4], 0.28 * Sin(q * PI), 1);
            }
            key = unchecked(seed * 3 + 4);
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.3, 0.6);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double q = age / life, x = HandX + random.Range(10, Length - 10) + q * 20;
                double y = HandY + (random.Range(0, 1) < 0.5 ? -1 : 1) * (7 + q * random.Range(4, 10));
                Mote(x, y, 40, (y - HandY) * 1.5, colors[random.Range(0, 1) < 0.5 ? 6 : 5], 0.6, 1 - q, 0.3);
            }
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/shooting-stars.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ShootingStarsEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 180;
        internal const double Period = 10;
        private const double TrailDuration = 1.6;
        private readonly struct Meteor
        {
            internal readonly double Start, X, Y, Angle, Speed, Life, Size, Cosine, Sine;
            internal readonly bool Flare;

            internal Meteor(double start, double x, double y, double angle, double speed, double life, double size, bool flare)
            {
                Start = start;
                X = x;
                Y = y;
                Angle = angle;
                Speed = speed;
                Life = life;
                Size = size;
                Flare = flare;
                Cosine = Cos(angle);
                Sine = Sin(angle);
            }

            internal (double X, double Y) At(double t) => (X + Cosine * Speed * t, Y + Sine * Speed * t);
        }

        private static readonly Meteor[] Meteors =
        {
            new Meteor(0.5, 60, -170, 2.45, 260, 0.55, 0.6, false),
            new Meteor(1.9, -40, -176, 2.2, 220, 0.7, 0.8, false),
            new Meteor(3.4, 150, -150, 2.62, 300, 0.45, 0.5, false),
            new Meteor(4.6, 130, -178, 2.35, 240, 1.05, 1.4, true),
            new Meteor(6.7, -90, -168, 2.05, 200, 0.6, 0.7, false),
            new Meteor(7.9, 20, -160, 2.5, 280, 0.5, 0.6, false),
            new Meteor(9.2, -10, -176, 2.28, 230, 0.8, 1, true),
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ShootingStarsEffect(timeline).Render;

        private ShootingStarsEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double t = seconds % Period;
            Sky(t);
            for (int i = 0; i < Meteors.Length; i++)
            {
                var meteor = Meteors[i];
                double age = ((t - meteor.Start) % Period + Period) % Period;
                double end = meteor.Life + (meteor.Flare ? 0.5 : 0);
                if (age > end + TrailDuration) continue;
                double burn = Min(age, meteor.Life);
                Trail(meteor, age, burn);
                if (age > end) continue;
                if (age < meteor.Life) Head(meteor, age);
                if (meteor.Flare && age >= meteor.Life * 0.82) Burst(meteor, age, i);
            }
        }

        private void Sky(double t)
        {
            if (full)
                for (int y = -OriginY; y < 0; y++)
                for (int i = 0; i < Width; i++)
                {
                    int x = i - OriginX;
                    double d = Abs(y + 0.5 + 110 - (x + 0.5) * -0.32) / 36;
                    if (d >= 1) continue;
                    double k = (1 - d) * (1 - d);
                    if (PixelFxRandom.At(i, y, seed, 5) < 0.05 * k) painter.Dot(x, y, colors[8], 0.7f);
                    painter.Light(x, y, colors[8], (float)(0.1 * k));
                }
            for (int i = 0; i < 130; i++)
            {
                double r = PixelFxRandom.At(seed, i, 3);
                if (!full && r < 0.6) continue;
                double x = -160 + PixelFxRandom.At(seed, i, 1) * 320, y = -180 + PixelFxRandom.At(seed, i, 2) * 178;
                double cycles = 1 + Floor(PixelFxRandom.At(seed, i, 4) * 4);
                double twinkle = 0.5 + 0.5 * Sin(Tau * cycles * t / Period + PixelFxRandom.At(seed, i, 5) * Tau);
                if (r < 0.6) painter.Dot(x, y, colors[9], 0.35 + 0.5 * twinkle);
                else if (r < 0.94)
                {
                    painter.Dot(x, y, r < 0.8 ? colors[10] : White);
                    if (full) painter.Glow(x + 0.5, y + 0.5, 3, colors[9], 0.22 * twinkle);
                }
                else ExplosionDrawing.Sparkle(painter, x, y, 1 + RoundPixel(twinkle * 2), colors[10], colors[9], 0.3 * twinkle);
            }
        }

        private void Trail(Meteor m, double age, double burn)
        {
            double fade = age < m.Life ? 1 : 1 - (age - m.Life) / (TrailDuration + (m.Flare ? 0.5 : 0));
            if (fade <= 0) return;
            double length = m.Speed * burn;
            for (int d = 0; d < length; d++)
            {
                double passed = age - d / m.Speed;
                if (passed < 0.08) continue;
                double g = fade * Min(1, (passed - 0.08) * 4) * (0.35 + 0.65 * Sin(PI * d / length)) * m.Size;
                double twist = Sin(d * 0.09 + passed * 1.7) * Min(4, passed * 3);
                double x = m.X + m.Cosine * d - m.Sine * twist + passed * 4, y = m.Y + m.Sine * d + m.Cosine * twist;
                painter.Dot(x, y, colors[passed < 0.6 ? 2 : 1], g * 0.75);
                if (full && d % 6 == 0) painter.Glow(x, y, 6 + passed * 4, colors[1], 0.12 * g);
            }
        }

        private void Head(Meteor m, double age)
        {
            var (x, y) = m.At(age);
            double u = age / m.Life, k = Min(1, u * 6) * (u > 0.75 ? 1 - (u - 0.75) / 0.25 : 1);
            if (k <= 0) return;
            double length = (24 + 40 * m.Size) * Min(1, u * 3);
            for (double d = 0; d <= length; d += 0.5)
            {
                double v = d / length, px = x - m.Cosine * d, py = y - m.Sine * d;
                uint ink = v < 0.08 ? White : colors[5 - (int)Floor(v * 0.95 * 5)];
                painter.Dot(px, py, ink, k * (v < 0.6 ? 1 : (1 - v) / 0.4));
                if (m.Size > 0.9 && v < 0.4)
                    painter.Dot(px - m.Sine * 0.9, py + m.Cosine * 0.9, colors[v < 0.15 ? 4 : 3], k * (1 - v / 0.4));
            }
            painter.Dot(x, y, White);
            if (m.Size > 0.9)
            {
                painter.Dot(x + 1, y, White);
                painter.Dot(x, y + 1, colors[4]);
            }
            painter.Glow(x, y, 8 + 10 * m.Size, colors[4], 0.45 * k);
            if (full) painter.Glow(x - m.Cosine * length * 0.3, y - m.Sine * length * 0.3, 10 + 8 * m.Size, colors[3], 0.2 * k);
        }

        private void Burst(Meteor m, double age, int index)
        {
            double duration = m.Life * 0.18 + 0.5, f = (age - m.Life * 0.82) / duration;
            var (fx, fy) = m.At(m.Life * 0.86);
            if (f < 0.35)
            {
                ExplosionDrawing.Sparkle(painter, fx, fy, 9 * Sin(PI * f / 0.35) + 2, colors[4], colors[3], 0.6);
                painter.Glow(fx, fy, 40, colors[3], 0.5 * (1 - f / 0.35));
            }
            if (!full) return;
            for (int j = 0; j < 7; j++)
            {
                double angle = PixelFxRandom.At(seed, index, j, 5) * Tau, r = 5 + PixelFxRandom.At(seed, index, j, 6) * 16;
                double g = (f - PixelFxRandom.At(seed, index, j, 7) * 0.3) / 0.45;
                if (g <= 0 || g >= 1) continue;
                double x = fx + Cos(angle) * r * (0.6 + g * 0.5), y = fy + Sin(angle) * r * (0.6 + g * 0.5) - g * 3;
                int arm = RoundPixel(2.5 * Sin(PI * g));
                if (arm >= 1)
                    ExplosionDrawing.Sparkle(painter, x, y, arm, j % 3 != 0 ? colors[4] : White, colors[3], 0.3 * (1 - g));
                else painter.Dot(x, y, colors[4]);
            }
            for (int j = 0; j < 4; j++)
            {
                double angle = m.Angle + (PixelFxRandom.At(seed, index, j, 1) - 0.5) * 0.5;
                double speed = m.Speed * (0.5 + PixelFxRandom.At(seed, index, j, 2) * 0.4);
                double t = f * duration, g = 1 - f;
                if (g <= 0) continue;
                double x = fx + Cos(angle) * speed * t, y = fy + Sin(angle) * speed * t;
                painter.Line(x - Cos(angle) * 5 * g, y - Sin(angle) * 5 * g, x, y, colors[3], g);
                painter.Dot(x, y, g > 0.5 ? White : colors[4]);
                painter.Glow(x, y, 5, colors[3], 0.35 * g);
            }
        }
    }
}

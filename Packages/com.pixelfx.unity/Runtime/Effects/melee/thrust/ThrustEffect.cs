using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/thrust.js. Speed lines and star adapted from
    // Sprite Fusion dash and sparkle, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ThrustEffect : ExplosionParticles
    {
        internal const int Width = 196, Height = 76, OriginX = 34, OriginY = 62;
        internal const float Duration = 0.75f, DefaultReach = 66, MinReach = 32, MaxReach = 96;
        private const double HandX = 9, Y = -20, Strike = 0.07, Hold = 0.06, Pull = 0.2;
        private const double LineLife = 0.24;
        private static readonly int[] Offsets = { -7, -4, -2, 0, 2, 4, 7 };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly double tipX;
        private readonly (double X, double Start, double Length)[] streaks =
            new (double, double, double)[Offsets.Length];
        private readonly List<(double X, double Y, double Length, double Speed, double Start)> lines;
        private readonly PixelFxRandom emissionSeed;
        private bool struck;
        private double light, flash;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new ThrustEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        private ThrustEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            tipX = HandX + timeline.Settings.reach;
            for (int i = 0; i < streaks.Length; i++)
            {
                int offset = Abs(Offsets[i]);
                streaks[i] = (HandX + 1 + random.Range(0, 5) + offset * 0.6,
                    random.Range(0, 0.02) + offset * 0.003, random.Range(0.75, 1));
            }
            // Seeking back must resume after the seven permanent streaks consumed their seed.
            emissionSeed = random;
            if (timeline.Quality == PixelFxQuality.Full)
                lines = new List<(double, double, double, double, double)>(18);
        }

        protected override void ResetEmission()
        {
            random = emissionSeed;
            lines?.Clear();
            struck = false;
            light = flash = 0;
        }

        protected override void Emit()
        {
            if (lines != null)
            {
                if (time < Strike + 0.08 && Chance(0.5))
                {
                    int side = Side();
                    lines.Add((HandX + random.Range(0, (tipX - HandX) * 0.6), Y + side * random.Range(7, 17),
                        random.Range(18, 42), random.Range(200, 340), time));
                }
                for (int i = lines.Count - 1; i >= 0; i--)
                {
                    var line = lines[i];
                    if (time - line.Start > LineLife)
                    {
                        lines.RemoveAt(i);
                        continue;
                    }
                    line.X += line.Speed * Step;
                    lines[i] = line;
                }
            }
            if (!struck && time >= Strike)
            {
                struck = true;
                light = 0.3;
                flash = 0.06;
                if (lines != null) Burst();
            }
            if (light > 0) light -= Step;
            if (flash > 0) flash -= Step;
        }

        private void Burst()
        {
            for (int i = 0; i < 12; i++)
            {
                double a = random.Range(-0.55, 0.45), speed = random.Range(150, 330);
                Spawn(Kind.Spark, tipX, Y, Cos(a) * speed, Sin(a) * speed - 30, random.Range(0.12, 0.35));
            }
            for (int i = 0; i < 10; i++)
            {
                double a = random.Range(-0.9, 0.9) + (Chance(0.3) ? PI : 0), speed = random.Range(40, 120);
                Spawn(Kind.Mote, tipX + random.Range(-6, 2), Y + random.Range(-2, 2), Cos(a) * speed,
                    Sin(a) * speed, random.Range(0.25, 0.5), Chance(0.5) ? colors[5] : colors[4], 0.6);
            }
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Star, tipX + random.Range(-10, 8), Y + random.Range(-9, 9), 0, -3,
                    random.Range(0.2, 0.4), Chance(0.5) ? colors[5] : White, random.Range(1, 2), random.Range(0.06, 0.2));
        }

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            if (time < 0.05)
                ExplosionDrawing.Sparkle(painter, HandX + 2, Y, 5 * (1 - time / 0.05) + 1, colors[5], colors[3], 0.4);
            if (lines != null) DrawSpeedLines();
            if (time < Strike + Hold + Pull) DrawStreaks();
            DrawImpact(time - Strike);
            if (lines != null) DrawParticles(painter);
            DrawLight(light / 0.3, 44, colors[4], 0.45);
            DrawLight(flash / 0.06, 14, White, 0.6);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawSpeedLines()
        {
            foreach (var line in lines)
            {
                double age = (time - line.Start) / LineLife;
                for (int d = 0; d < line.Length * (1 - age * 0.6); d++)
                    painter.Dot(line.X - d, line.Y, d < 3 ? White : d < line.Length * 0.4 ? colors[5] : colors[3],
                        (1 - d / line.Length) * (1 - age));
            }
        }

        private static double Smooth(double from, double to, double value)
        {
            double t = Clamp((value - from) / (to - from), 0, 1);
            return t * t * (3 - 2 * t);
        }

        private static double Head(double age) => age >= Strike ? 1 : 1 - Pow(2, -10 * (age / Strike));

        private void DrawStreaks()
        {
            double pull = Smooth(Strike + Hold, Strike + Hold + Pull, time);
            for (int i = 0; i < streaks.Length; i++)
            {
                var s = streaks[i];
                if (time <= s.Start) continue;
                double head = Head(time - s.Start);
                double end = s.X + (tipX - s.X) * s.Length;
                double right = s.X + (end - s.X) * head;
                double left = s.X + (end - s.X) * Max(pull, head * 0.35 * (1 - s.Length) * 3);
                int offset = Offsets[i];
                for (double x = left; x <= right; x += 0.5)
                {
                    double y = Y + offset - offset * Clamp((x - s.X) / (tipX - s.X), 0, 1) * 0.85;
                    double v = (x - left) / Max(1, right - left);
                    uint ink = v > 0.88 ? White : offset == 0 ? (v > 0.35 ? colors[6] : colors[5])
                        : v > 0.55 ? colors[5] : v > 0.25 ? colors[4] : colors[3];
                    painter.Dot(x, y, ink, Min(1, v / 0.12));
                    if (offset == 0 && v > 0.1)
                        painter.Dot(x, y + 1, v > 0.6 ? colors[5] : colors[3], Min(1, v / 0.2));
                }
            }
            painter.GlowLine(HandX + (tipX - HandX) * pull, Y, HandX + (tipX - HandX) * Head(time), Y,
                6, colors[4], 0.22 * (1 - pull));
        }

        private void DrawImpact(double age)
        {
            if (age < 0 || age >= 0.4) return;
            double t = Min(1, age / 0.04) - 1;
            double growth = 1 + 3.4 * Pow(t, 3) + 2.4 * Pow(t, 2);
            double length = 24 * growth * (1 - Smooth(0.08, 0.4, age)) * (1 + 0.12 * Sin(age * 70));
            if (length >= 1) DrawStar(length, 1 - age / 0.4);
            if (age >= 0.2) return;
            double k = age / 0.2, expansion = 1 - Pow(1 - k, 3);
            double rx = 2 + 7 * expansion, ry = 4 + 12 * expansion;
            for (double a = 0; a < Tau; a += 0.05)
                painter.Dot(tipX + 4 + 10 * k + Cos(a) * rx, Y + Sin(a) * ry,
                    k < 0.3 ? White : colors[5], 1.15 - k);
        }

        private void DrawStar(double length, double fade)
        {
            DrawArm(1, 0, length);
            DrawArm(-1, 0, length * 0.7);
            DrawArm(0, -1, length * 0.42);
            DrawArm(0, 1, length * 0.42);
            for (int d = 1; d <= Min(3, length * 0.14); d++)
            {
                uint ink = d < 2 ? colors[5] : colors[4];
                painter.Dot(tipX + d, Y + d, ink);
                painter.Dot(tipX + d, Y - d, ink);
                painter.Dot(tipX - d, Y + d, ink);
                painter.Dot(tipX - d, Y - d, ink);
            }
            painter.Dot(tipX, Y, White);
            painter.Glow(tipX, Y, 6 + length * 1.3, colors[4], 0.35 * fade);
            painter.Glow(tipX, Y, 3 + length * 0.4, White, 0.3 * fade);
        }

        private void DrawArm(int dx, int dy, double length)
        {
            for (double d = 1; d <= length; d += 0.5)
            {
                double u = d / length, x = tipX + dx * d, y = Y + dy * d;
                painter.Dot(x, y, u < 0.3 ? White : u < 0.65 ? colors[5] : colors[4],
                    u < 0.7 ? 1 : 1 - (u - 0.7) / 0.35);
                if (u >= 0.25 || length <= 6) continue;
                painter.Dot(x - dy, y + dx, colors[5]);
                painter.Dot(x + dy, y - dx, colors[5]);
            }
        }

        private void DrawLight(double k, double radius, uint ink, double power)
        {
            if (k > 0) painter.Glow(tipX, Y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }
    }
}

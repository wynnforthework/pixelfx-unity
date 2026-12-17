using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/claw-swipe.js and melee/_lib.js. Shading,
    // light and trace adapted from Sprite Fusion slash, MIT, (c) 2026 Hugo Duprez.
    internal sealed class ClawSwipeEffect : ExplosionParticles
    {
        internal const int Width = 128, Height = 96, OriginX = 36, OriginY = 84;
        internal const float Duration = 0.9f;
        private const double Radius = 40, Rake = 0.05, CloseStart = 0.16, CloseDuration = 0.3;
        private const double LightLife = 0.3;
        private static readonly Mark[] Marks = { new Mark(0), new Mark(1), new Mark(2) };

        // Each stroke uses a fixed circle. Cache the pixel centres that can fall
        // inside the fully opened lens, independent of time, palette and seed.
        private sealed class Mark
        {
            internal readonly double Start, Span, MidRadius, TipAngle;
            internal readonly (double X, double Y) Tip;
            internal readonly (int X, int Y, double U, double Width, double Offset)[] Band;
            private readonly double cx, cy, startAngle;

            internal Mark(int index)
            {
                const double normal = 1.84 - PI / 2;
                Start = index * 0.04;
                Span = 0.84 - index * 0.05;
                double width = 4.2 - index * 0.4;
                MidRadius = Radius - width / 2;
                cx = 31 + index * 8 - Cos(normal) * Radius;
                cy = -23 + index * 2 - Sin(normal) * Radius;
                startAngle = normal - Span / 2;
                Tip = Point(Radius, Span);
                var next = Point(Radius, Span + 0.01);
                TipAngle = Atan2(next.Y - Tip.Y, next.X - Tip.X);

                var band = new List<(int, int, double, double, double)>();
                for (int y = (int)Floor(cy - Radius); y <= cy + Radius; y++)
                for (int x = (int)Floor(cx); x <= cx + Radius + 1; x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                    double offset = Abs(Sqrt(dx * dx + dy * dy) - MidRadius);
                    if (offset > width / 2 + 0.01) continue;
                    double u = Atan2(dy, dx) - startAngle;
                    if (u < 0 || u > Span) continue;
                    double w = width * Pow(Sin(PI * (u / Span)), 1.15);
                    if (w >= 0.5 && offset <= w / 2 + 0.01) band.Add((x, y, u, w, offset));
                }
                Band = band.ToArray();
            }

            internal (double X, double Y) Point(double radius, double u) =>
                (cx + Cos(startAngle + u) * radius, cy + Sin(startAngle + u) * radius);
        }

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly double[] lights = new double[Marks.Length];
        private readonly (double X, double Y, double Vx, double Vy, double Life)[] drips;
        private int opened;

        internal static Color[] DefaultSparkPalette() => new Color[]
        {
            new Color32(0xff, 0xf3, 0xc4, 255), new Color32(0xff, 0xd1, 0x66, 255),
            new Color32(0xff, 0x8a, 0x2a, 255), new Color32(0xc4, 0x2a, 0x1a, 255)
        };

        private ClawSwipeEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                drips = new (double, double, double, double, double)[Marks.Length * 2];
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new ClawSwipeEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        protected override void ResetEmission()
        {
            opened = 0;
            Array.Clear(lights, 0, lights.Length);
            if (drips != null) Array.Clear(drips, 0, drips.Length);
        }

        protected override void Emit()
        {
            while (opened < Marks.Length && time >= Marks[opened].Start + Rake * 0.7)
            {
                lights[opened] = LightLife;
                if (drips != null) Scatter(Marks[opened], opened * 2);
                opened++;
            }
            for (int i = 0; i < opened; i++) lights[i] -= Step;
            if (drips == null) return;
            for (int i = 0; i < opened * 2; i++)
            {
                ref var d = ref drips[i];
                if (d.Life <= 0 || (d.Life -= Step) <= 0) continue;
                d.Vy += Gravity * 0.55 * Step;
                d.X += d.Vx * Step;
                d.Y += d.Vy * Step;
                if (d.Y >= 0) d.Life = 0;
            }
        }

        private void Scatter(Mark mark, int firstDrip)
        {
            for (int i = 0; i < 7; i++)
            {
                double angle = mark.TipAngle + random.Range(-0.5, 0.5), speed = random.Range(110, 260);
                Spawn(Kind.Spark, mark.Tip.X, mark.Tip.Y, Cos(angle) * speed, Sin(angle) * speed,
                    random.Range(0.12, 0.32));
            }
            for (int i = 0; i < 5; i++)
            {
                var p = mark.Point(Radius, mark.Span * random.Range(0.15, 0.9));
                Spawn(Kind.Mote, p.X, p.Y, random.Range(-60, -10), random.Range(-30, 30),
                    random.Range(0.2, 0.4), Chance(0.5) ? colors[5] : colors[4], 0.5);
            }
            for (int i = 0; i < 2; i++)
            {
                var p = mark.Point(Radius - 1, mark.Span * random.Range(0.35, 0.75));
                drips[firstDrip + i] = (p.X, p.Y, random.Range(-8, 8), random.Range(10, 40), 1.2);
            }
        }

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            foreach (var mark in Marks)
                if (time >= mark.Start) DrawMark(mark, time - mark.Start);
            if (drips != null)
            {
                foreach (var d in drips)
                {
                    if (d.Life <= 0) continue;
                    double alpha = Min(1, d.Life / 0.4);
                    painter.Dot(d.X, d.Y, colors[3], alpha);
                    painter.Dot(d.X, d.Y - 1, colors[3], alpha * 0.5);
                }
                DrawParticles(painter);
            }
            for (int i = 0; i < opened; i++)
            {
                double k = lights[i] / LightLife;
                var tip = Marks[i].Tip;
                if (k > 0) painter.Glow(tip.X, tip.Y - 6, 34 * (0.55 + 0.45 * k), colors[4], 0.45 * k * k);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawMark(Mark mark, double age)
        {
            double span = mark.Span, head = age >= Rake ? span : span * (1 - Pow(2, -10 * (age / Rake)));
            double t = Clamp((age - CloseStart) / CloseDuration, 0, 1);
            double close = t * t * (3 - 2 * t), lo = span / 2 * close, hi = Min(head, span - lo);
            if (hi - lo > 0.02)
            {
                double heat = Max(0, 1 - age / 0.42);
                foreach (var pixel in mark.Band)
                {
                    if (pixel.U < lo || pixel.U > hi) continue;
                    double width = pixel.Width * (1 - 0.55 * close);
                    double off = pixel.Offset / (width / 2 + 0.01);
                    if (width < 0.5 || off > 1) continue;
                    double opening = head < span ? (span - pixel.U) / span : 0;
                    int shade = Round((1 - heat) * 5.2 + off * 1.6 + opening * 0.5);
                    painter.Dot(pixel.X, pixel.Y, colors[7 - Min(shade, 6)]);
                }
                double glow = 0.42 * heat * heat;
                if (glow > 0.004)
                    for (double u = lo; u <= hi; u += 0.2)
                    {
                        var p = mark.Point(mark.MidRadius, u);
                        painter.Glow(p.X, p.Y, 11, colors[4], glow);
                    }
            }

            double scar = 0.8 * (1 - Clamp((age - CloseStart - CloseDuration * 0.5) / 0.4, 0, 1));
            if (close > 0.05 && scar > 0)
            {
                Trace(mark, 0.04 * span, lo, scar);
                Trace(mark, span - lo, 0.96 * span, scar);
            }
            double g = age - Rake * 0.4;
            if (g <= 0 || g >= 0.16) return;
            double b = Min(1, g / 0.04) - 1;
            double arm = 5 * (1 + 2.70158 * Pow(b, 3) + 1.70158 * b * b) * (1 - g / 0.16);
            ExplosionDrawing.Sparkle(painter, mark.Tip.X, mark.Tip.Y, arm, colors[6], colors[4], 0.4);
        }

        private void Trace(Mark mark, double from, double to, double alpha)
        {
            for (double u = from; u <= to; u += 0.6 / mark.MidRadius)
            {
                var p = mark.Point(mark.MidRadius, u);
                painter.Dot(p.X, p.Y, colors[2], alpha);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/whip-crack.js and melee/_lib.js. Star, slivers
    // and sparks adapted from Sprite Fusion impact and slash, MIT, (c) 2026 Hugo Duprez.
    internal sealed class WhipCrackEffect : ExplosionParticles
    {
        internal const int Width = 192, Height = 80, OriginX = 30, OriginY = 68;
        internal const float Duration = 0.85f, MinLength = 40, DefaultLength = 76, MaxLength = 96;
        private const double HandX = 11, HandY = -21, TipY = HandY - 1;
        private const double RollStart = 0.02, Roll = 0.19, Crack = RollStart + Roll;
        private const double RecoilStart = Crack + 0.04, End = RecoilStart + 0.16, TrailLife = 0.06;
        private static readonly double[] SpikeAngles = { 0, 0.8, 1.6, 2.4, 3.14, 3.9, 4.7, 5.5 };
        private static readonly double[] SliverAngles = { -1.2, -0.3, 0.5, 1.3 };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly double length, tipX;
        private readonly (double Angle, double Length, double Width)[] spikes =
            new (double, double, double)[SpikeAngles.Length];
        private readonly (double Angle, double Radius, double Speed, double Arc)[] slivers;
        private readonly List<(double X, double Y, double Time)> trail = new List<(double, double, double)>(8);
        private readonly PixelFxRandom emissionSeed;
        private bool cracked;
        private double light, flash;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new WhipCrackEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        private WhipCrackEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            length = timeline.Settings.whipLength;
            tipX = HandX + length;
            for (int i = 0; i < spikes.Length; i++)
                spikes[i] = (SpikeAngles[i] + random.Range(-0.15, 0.15),
                    (i == 0 ? 13 : i % 2 != 0 ? 6 : 9) + random.Range(0, 3), 1.4 + random.Range(0, 0.5));
            if (timeline.Quality == PixelFxQuality.Full)
            {
                slivers = new (double, double, double, double)[SliverAngles.Length];
                for (int i = 0; i < slivers.Length; i++)
                    slivers[i] = (SliverAngles[i] + random.Range(-0.2, 0.2), random.Range(4, 6),
                        random.Range(80, 120), random.Range(0.4, 0.7));
            }
            emissionSeed = random;
        }

        private static double Smooth(double from, double to, double t)
        {
            double u = Clamp((t - from) / (to - from), 0, 1);
            return u * u * (3 - 2 * u);
        }

        // The whip doubles back after a semicircle. Evaluate points by distance
        // along the cord so afterimages and tip samples need no temporary arrays.
        private readonly struct Shape
        {
            internal readonly double Loop, Radius;
            internal readonly int Last;
            private readonly double length, recoil;

            internal Shape(double length, double t)
            {
                this.length = length;
                double k = Clamp((t - RollStart) / Roll, 0, 1);
                Loop = length * (0.34 + 0.66 * (k * k));
                Radius = 6.5 - 3.5 * (Loop / length);
                recoil = Smooth(RecoilStart, End, t);
                Last = (int)Floor(length * (1 - recoil * 0.85));
            }

            internal (double X, double Y) Point(int s)
            {
                double x, y;
                if (s <= Loop)
                {
                    x = HandX + s;
                    y = HandY - Sin(PI * s / Loop) * 2.5 * (1 - Loop / length);
                }
                else if (s <= Loop + PI * Radius)
                {
                    double a = (s - Loop) / Radius;
                    x = HandX + Loop + Sin(a) * Radius;
                    y = HandY + Radius - Cos(a) * Radius;
                }
                else
                {
                    x = HandX + Loop - (s - Loop - PI * Radius);
                    y = HandY + 2 * Radius;
                }
                if (recoil > 0) y += Sin(PI * s / length) * 6 * recoil;
                return (x, y);
            }
        }

        protected override void ResetEmission()
        {
            random = emissionSeed;
            trail.Clear();
            cracked = false;
            light = flash = 0;
        }

        protected override void Emit()
        {
            if (time > Crack - 0.05 && time < Crack + 0.01)
            {
                var shape = new Shape(length, time);
                var tip = shape.Point(shape.Last);
                trail.Add((tip.X, tip.Y, time));
            }
            while (trail.Count > 0 && time - trail[0].Time > TrailLife) trail.RemoveAt(0);
            if (!cracked && time >= Crack)
            {
                cracked = true;
                light = 0.3;
                flash = 0.07;
                if (slivers != null) Burst();
            }
            if (light > 0) light -= Step;
            if (flash > 0) flash -= Step;
        }

        private void Burst()
        {
            for (int i = 0; i < 16; i++)
            {
                double a = random.Range(-1.3, 1.2), speed = random.Range(130, 300);
                Spawn(Kind.Spark, tipX, TipY, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.12, 0.36));
            }
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Smoke, tipX + random.Range(-2, 3), TipY + random.Range(-2, 2),
                    random.Range(10, 40), -random.Range(6, 18), random.Range(0.5, 0.8), colors[2],
                    random.Range(2.5, 4), random.Range(0.02, 0.06));
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Star, tipX + random.Range(-8, 10), TipY + random.Range(-8, 8), 0, -3,
                    random.Range(0.2, 0.4), Chance(0.5) ? colors[5] : White, random.Range(0.8, 1.8), random.Range(0.05, 0.2));
        }

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            if (time < End) DrawWhip();
            for (int i = 1; i < trail.Count; i++)
            {
                var a = trail[i - 1];
                var b = trail[i];
                double k = 1 - (time - b.Time) / TrailLife;
                painter.Line(a.X, a.Y, b.X, b.Y, k > 0.6 ? White : colors[5], k);
            }
            DrawCrack(time - Crack);
            if (slivers != null) DrawParticles(painter);
            DrawLight(light / 0.3, 46, colors[4], 0.6);
            DrawLight(flash / 0.07, 14, White, 0.8);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawAfterimage(double lag, uint ink, double alpha)
        {
            var old = new Shape(length, Max(0, time - lag));
            for (int i = 1; i <= old.Last; i += 2)
            {
                var p = old.Point(i);
                painter.Dot(p.X, p.Y, ink, alpha);
            }
        }

        private void DrawWhip()
        {
            if (time < Crack && slivers != null)
            {
                DrawAfterimage(0.03, colors[1], 0.5);
                DrawAfterimage(0.015, colors[2], 0.7);
            }
            var shape = new Shape(length, time);
            double fade = 1 - Smooth(End - 0.06, End, time);
            var previous = shape.Point(0);
            for (int i = 1; i <= shape.Last; i++)
            {
                var p = shape.Point(i);
                double u = (double)i / (shape.Last + 1);
                bool loop = time < Crack && i > shape.Loop && i < shape.Loop + PI * shape.Radius;
                bool lead = loop && Abs(i - shape.Loop - PI * shape.Radius / 2) < shape.Radius * 0.9;
                uint ink = lead ? White : loop ? colors[5] : u < 0.5 ? colors[4] : colors[3];
                painter.Line(previous.X, previous.Y, p.X, p.Y, ink, fade);
                if (u < 0.4) painter.Line(previous.X, previous.Y + 1, p.X, p.Y + 1, colors[2], fade);
                previous = p;
            }
            if (time < Crack)
                painter.Glow(HandX + shape.Loop + shape.Radius, HandY + shape.Radius, 12, colors[4], 0.4);
        }

        private void DrawCrack(double age)
        {
            if (age < 0 || age >= 0.2) return;
            if (age < 0.035)
                ImpactShapes.DrawStar(painter, spikes, TipY, 1, 1, colors[4], colors[5], colors[6], White, 2.4, tipX);
            else if (age < 0.07)
                ImpactShapes.DrawStar(painter, spikes, TipY, 1.3, 0.5, colors[3], colors[5], colors[5], colors[6], 2.4, tipX);
            if (age >= 0.02)
            {
                double k = (age - 0.02) / 0.18, radius = 4 + 16 * (1 - Pow(1 - k, 3));
                double thickness = Max(1, 2.2 * (1 - k));
                uint ink = k < 0.25 ? White : k < 0.5 ? colors[5] : k < 0.75 ? colors[4] : colors[3];
                for (double a = 0; a < Tau; a += 0.6 / radius)
                for (double offset = 0; offset < thickness; offset += 0.5)
                    painter.Dot(tipX + Cos(a) * (radius - offset), TipY + Sin(a) * (radius - offset) * 0.8,
                        ink, 1.15 - k);
                painter.Glow(tipX, TipY, radius + 6, colors[4], 0.25 * (1 - k));
            }
            if (age >= 0.04 && age < 0.16 && slivers != null)
            {
                double k = (age - 0.04) / 0.12;
                foreach (var s in slivers)
                    MeleeSlash.DrawSliver(painter, tipX, TipY, s.Angle, s.Radius + s.Speed * (age - 0.04),
                        s.Arc * (1 - 0.4 * k), k < 0.4 ? colors[6] : colors[5], 1 - k);
            }
            if (age < 0.15) painter.Glow(tipX, TipY, 26, colors[5], 0.7 * Exp(-age / 0.04));
        }

        private void DrawLight(double k, double radius, uint ink, double power)
        {
            if (k > 0) painter.Glow(tipX, TipY, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }
    }
}

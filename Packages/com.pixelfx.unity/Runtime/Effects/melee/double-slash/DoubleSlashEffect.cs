using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/double-slash.js. Blade, trace, glint and
    // spark recipes adapted from Sprite Fusion slash, MIT, (c) 2026 Hugo Duprez.
    internal sealed class DoubleSlashEffect : ExplosionParticles
    {
        internal const int Width = 164, Height = 108, OriginX = 44, OriginY = 92;
        internal const float Duration = 0.8f;
        private const double X = 34, Y = -23, SecondCut = 0.14, Crossing = SecondCut + 0.012;
        private static readonly MeleeSlash Down = MeleeSlash.Through(X, Y, 0.72, 1, 62, 0.84,
            10, 0, 0.06, 0.07, 0.24, lens: true);
        private static readonly MeleeSlash Up = MeleeSlash.Through(X, Y, -0.66, -1, 62, 0.84,
            11, SecondCut, 0.06, 0.06, 0.26, lens: true);
        private static readonly double[] SliverAngles = { -2.4, -1.1, 0.2, 1.6 };
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly (double Angle, double Radius, double Speed, double Arc)[] slivers;
        private readonly PixelFxRandom emissionSeed;
        private bool downDone, crossed, upDone;
        private double light, flash;

        internal static Color[] DefaultSparkPalette() => new Color[]
        {
            new Color32(0xff, 0xf3, 0xa6, 255), new Color32(0xff, 0xe2, 0x6b, 255),
            new Color32(0xff, 0x8a, 0x2a, 255), new Color32(0xf2, 0x56, 0x1d, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            var effect = new DoubleSlashEffect(painter, timeline.Settings.seed, timeline.Settings.palette,
                timeline.Settings.sparkPalette, timeline.Quality == PixelFxQuality.Full);
            return (pixels, _, sample, _) =>
            {
                painter.Clear();
                effect.Draw(sample);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false);
            };
        }

        internal DoubleSlashEffect(PixelPainter painter, int seed, Color[] palette, Color[] sparks, bool full)
            : base(seed, default, 0, (Ink(sparks[0]), Ink(sparks[1]), Ink(sparks[2]), Ink(sparks[3])))
        {
            this.painter = painter;
            colors = Array.ConvertAll(palette, Ink);
            if (full)
            {
                slivers = new (double, double, double, double)[SliverAngles.Length];
                for (int i = 0; i < slivers.Length; i++)
                    slivers[i] = (SliverAngles[i] + random.Range(-0.2, 0.2), random.Range(5, 8),
                        random.Range(70, 120), random.Range(0.4, 0.7));
            }
            emissionSeed = random;
        }

        private static uint Ink(Color color) => Hex(PixelFxLibrary.Pack(color));

        protected override void ResetEmission()
        {
            random = emissionSeed;
            downDone = crossed = upDone = false;
            light = flash = 0;
        }

        protected override void Emit()
        {
            if (!downDone && time >= Down.Sweep && slivers != null)
            {
                downDone = true;
                Shavings(Down, 10);
                for (int i = 0; i < 6; i++)
                {
                    double a = Down.TipAngle + random.Range(-0.5, 0.5), speed = random.Range(120, 300);
                    Spawn(Kind.Spark, Down.Tip.X, Down.Tip.Y, Cos(a) * speed, Sin(a) * speed, random.Range(0.12, 0.3));
                }
            }
            if (!crossed && time >= Crossing)
            {
                crossed = true;
                light = 0.4;
                flash = 0.08;
                if (slivers != null) Burst();
            }
            if (!upDone && time >= Up.Start + Up.Sweep && slivers != null)
            {
                upDone = true;
                Shavings(Up, 12);
            }
            if (light > 0) light -= Step;
            if (flash > 0) flash -= Step;
        }

        private void Shavings(MeleeSlash slash, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = slash.Rim(slash.Span * random.Range(0.3, 1));
                double dx = p.X - slash.X, dy = p.Y - slash.Y;
                double length = Sqrt(dx * dx + dy * dy), speed = random.Range(30, 100);
                Spawn(Kind.Mote, p.X, p.Y, dx / length * speed, Min(25, dy / length * speed) - 10,
                    random.Range(0.25, 0.55), Chance(0.5) ? colors[4] : colors[5], 0.6);
            }
        }

        private void Burst()
        {
            for (int i = 0; i < 18; i++)
            {
                double a = random.Range(-PI, PI) * 0.8, speed = random.Range(140, 360);
                Spawn(Kind.Spark, X, Y, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.14, 0.4));
            }
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Star, X + random.Range(-14, 14), Y + random.Range(-12, 12),
                    0, -4, random.Range(0.2, 0.4), Chance(0.5) ? colors[5] : White,
                    random.Range(1, 2.2), random.Range(0.05, 0.2));
        }

        internal void Draw(double sample)
        {
            Advance(sample);
            double heat = time >= Crossing && time < Crossing + 0.07 ? 1 : 0;
            Down.Draw(painter, colors, time, heat);
            Up.Draw(painter, colors, time, heat);
            Glint(Down);
            Glint(Up);
            DrawCrossing(time - Crossing);
            EdgeLight(Down);
            EdgeLight(Up);
            if (slivers != null) DrawParticles(painter);
            Light(light / 0.4, 56, colors[3], 0.45);
            Light(flash / 0.08, 18, White, 0.6);
        }

        private void Glint(MeleeSlash slash)
        {
            double g = time - slash.Start - slash.Sweep * 0.6;
            if (g <= 0 || g >= 0.2) return;
            double b = Min(1, g / 0.05) - 1;
            double arm = 7 * (1 + 2.70158 * Pow(b, 3) + 1.70158 * Pow(b, 2)) * (1 - g / 0.2);
            ExplosionDrawing.Sparkle(painter, slash.Tip.X, slash.Tip.Y, arm, colors[5], colors[3], 0.5);
        }

        private void DrawCrossing(double age)
        {
            if (age < 0 || age >= 0.26) return;
            double fade = 1 - age / 0.26;
            ExplosionDrawing.Flare(painter, X, Y, 22 * Pow(fade, 1.4), fade, colors[5], colors[4]);
            painter.Glow(X, Y, 34, colors[4], 0.35 * fade);
            if (slivers == null || age < 0.03 || age >= 0.15) return;
            double k = (age - 0.03) / 0.12;
            foreach (var s in slivers)
                MeleeSlash.DrawSliver(painter, X, Y, s.Angle, s.Radius + s.Speed * (age - 0.03),
                    s.Arc * (1 - 0.4 * k), colors[k < 0.4 ? 6 : k < 0.7 ? 5 : 4], 1 - k);
        }

        private void EdgeLight(MeleeSlash slash)
        {
            double elapsed = time - slash.Start;
            if (elapsed <= 0 || elapsed >= 0.25) return;
            var tip = slash.MovingTip(elapsed);
            painter.Glow(tip.X, tip.Y, 40, colors[3], 0.5 * (1 - elapsed / 0.25));
        }

        private void Light(double k, double radius, uint ink, double power)
        {
            if (k > 0) painter.Glow(X, Y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }
    }
}

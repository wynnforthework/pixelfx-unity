using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/dagger-flurry.js. Crescent, trace, glint and
    // spark recipes adapted from Sprite Fusion slash, MIT, (c) 2026 Hugo Duprez.
    internal sealed class DaggerFlurryEffect : ExplosionParticles
    {
        internal const int Width = 148, Height = 104, OriginX = 36, OriginY = 86;
        internal const float Duration = 0.95f;
        private const double Interval = 0.055;
        private static readonly (int X, int Y, double Rotation, int Direction)[] Cuts =
        {
            (21, -27, -0.5, 1), (33, -16, 0.9, -1), (26, -38, 2.4, 1),
            (37, -30, -1.8, -1), (19, -17, 0.2, 1), (30, -24, 1.4, -1)
        };
        private static readonly double[] SliverAngles = { -2.6, -1.5, -0.4, 0.7 };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly MeleeSlash[] slashes = new MeleeSlash[Cuts.Length + 1];
        private readonly MeleeSlash finisher;
        private readonly (double Angle, double Radius, double Speed, double Arc)[] slivers;
        private readonly PixelFxRandom emissionSeed;
        private readonly double[] lights = new double[Cuts.Length + 1];
        private double flash;
        private int emitted;

        internal static Color[] DefaultSparkPalette() => new Color[]
        {
            new Color32(0xff, 0xff, 0xff, 255), new Color32(0xef, 0xe9, 0xff, 255),
            new Color32(0xc7, 0xb8, 0xf5, 255), new Color32(0x94, 0x80, 0xd8, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new DaggerFlurryEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        private DaggerFlurryEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            for (int i = 0; i < Cuts.Length; i++)
            {
                var cut = Cuts[i];
                slashes[i] = new MeleeSlash(cut.X, cut.Y, random.Range(12, 15), random.Range(0.55, 0.75),
                    cut.Rotation, random.Range(-2.8, -2.2), cut.Direction, random.Range(2.3, 2.8),
                    random.Range(5.2, 6.4), i * Interval, 0.035, 0.03, 0.13);
            }
            finisher = new MeleeSlash(24, -26, 30, 0.36, 0.12, 3, -1, 2.85, 11,
                Cuts.Length * Interval + 0.04, 0.055, 0.06, 0.24, lift: 0.24);
            slashes[Cuts.Length] = finisher;
            if (timeline.Quality == PixelFxQuality.Full)
            {
                slivers = new (double, double, double, double)[SliverAngles.Length];
                for (int i = 0; i < slivers.Length; i++)
                    slivers[i] = (SliverAngles[i] + random.Range(-0.2, 0.2), random.Range(4, 7),
                        random.Range(70, 110), random.Range(0.4, 0.7));
            }
            // Rewinds must resume after the random draws used to build the geometry.
            emissionSeed = random;
        }

        protected override void ResetEmission()
        {
            random = emissionSeed;
            emitted = 0;
            flash = 0;
            Array.Clear(lights, 0, lights.Length);
        }

        protected override void Emit()
        {
            while (emitted < slashes.Length)
            {
                var slash = slashes[emitted];
                if (time < slash.Start + slash.Sweep) break;
                bool last = slash == finisher;
                lights[emitted++] = last ? 0.4 : 0.14;
                if (last) flash = 0.08;
                if (slivers != null) Scatter(slash, last);
            }
            for (int i = 0; i < emitted; i++) lights[i] -= Step;
            if (flash > 0) flash -= Step;
        }

        private void Scatter(MeleeSlash slash, bool last)
        {
            for (int i = 0; i < (last ? 12 : 3); i++)
            {
                double a = slash.TipAngle + random.Range(-0.5, 0.5), speed = random.Range(100, last ? 340 : 220);
                Spawn(Kind.Spark, slash.Tip.X, slash.Tip.Y, Cos(a) * speed, Sin(a) * speed,
                    random.Range(0.1, last ? 0.35 : 0.22));
            }
            for (int i = 0; i < (last ? 14 : 4); i++)
            {
                var p = slash.Rim(slash.Span * random.Range(0.3, 1));
                double dx = p.X - slash.X, dy = p.Y - slash.Y;
                double length = Sqrt(dx * dx + dy * dy), speed = random.Range(30, 100);
                Spawn(Kind.Mote, p.X, p.Y, dx / length * speed, Min(25, dy / length * speed) - 10,
                    random.Range(0.25, 0.55), Chance(0.5) ? colors[4] : colors[5], 0.6);
            }
            if (!last) return;
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Star, slash.X + random.Range(-22, 22), slash.Y + random.Range(-14, 14),
                    0, -4, random.Range(0.2, 0.45), Chance(0.5) ? colors[5] : White,
                    random.Range(1, 2.2), random.Range(0.05, 0.25));
        }

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            foreach (var slash in slashes) slash.Draw(painter, colors, time);
            foreach (var slash in slashes) DrawEdge(slash);
            if (slivers != null)
            {
                DrawSlivers();
                DrawParticles(painter);
            }
            for (int i = 0; i < emitted; i++)
            {
                bool last = slashes[i] == finisher;
                DrawLight(slashes[i], lights[i] / (last ? 0.4 : 0.14), last ? 56 : 26, colors[3], last ? 0.6 : 0.4);
            }
            if (flash > 0) DrawLight(finisher, flash / 0.08, 16, White, 0.7);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawEdge(MeleeSlash slash)
        {
            bool last = slash == finisher;
            double elapsed = time - slash.Start, g = elapsed - slash.Sweep * 0.6;
            double life = last ? 0.24 : 0.12;
            if (g > 0 && g < life)
            {
                double b = Min(1, g / 0.04) - 1;
                double arm = (last ? 10 : 4) * (1 + 2.70158 * Pow(b, 3) + 1.70158 * Pow(b, 2)) * (1 - g / life);
                ExplosionDrawing.Sparkle(painter, slash.Tip.X, slash.Tip.Y, arm, colors[5], colors[3], last ? 0.6 : 0.35);
            }
            if (elapsed <= 0 || elapsed >= slash.Sweep + 0.1) return;
            var tip = slash.MovingTip(elapsed);
            painter.Glow(tip.X, tip.Y, last ? 40 : 22, colors[3], (last ? 0.5 : 0.35) * (1 - elapsed / (slash.Sweep + 0.1)));
        }

        private void DrawLight(MeleeSlash slash, double k, double radius, uint ink, double power)
        {
            if (k > 0) painter.Glow(slash.Tip.X, slash.Tip.Y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }

        private void DrawSlivers()
        {
            double age = time - finisher.Start - finisher.Sweep;
            if (age <= 0.02 || age >= 0.14) return;
            double k = (age - 0.02) / 0.12;
            foreach (var s in slivers)
                MeleeSlash.DrawSliver(painter, finisher.Tip.X, finisher.Tip.Y, s.Angle + finisher.TipAngle,
                    s.Radius + s.Speed * (age - 0.02), s.Arc * (1 - 0.4 * k), colors[k < 0.4 ? 6 : k < 0.7 ? 5 : 4], 1 - k);
        }
    }
}

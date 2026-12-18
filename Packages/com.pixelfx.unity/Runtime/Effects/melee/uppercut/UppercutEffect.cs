using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/uppercut.js and melee/_lib.js. Crescent and
    // star adapted from Sprite Fusion slash and impact, MIT, (c) 2026 Hugo Duprez.
    internal sealed class UppercutEffect : ExplosionParticles
    {
        internal const int Width = 132, Height = 128, OriginX = 48, OriginY = 110;
        internal const float Duration = 0.85f;
        private static readonly MeleeSlash Swing = new MeleeSlash(8, -25, 27, 1, 0, 1.08, -1, 2.5,
            13, 0.02, 0.07, 0.05, 0.22);
        private static readonly double Hit = Swing.Start + Swing.Sweep * 0.8;
        private static readonly double X = Swing.Tip.X + 3, Y = Swing.Tip.Y - 5;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly uint outline;
        private const int SpikeCount = 10;
        private readonly (double Angle, double Length, double Width)[] spikes =
            new (double, double, double)[SpikeCount];
        private readonly double[] baseAngles = new double[SpikeCount];
        private readonly (double Angle, double Radius, double Length)[] bursts;
        private readonly PixelFxRandom emissionSeed;
        private bool kicked, hit;
        private double light, flash;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new UppercutEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        private UppercutEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            outline = Hex(PixelFxLibrary.Pack(timeline.Settings.outline));
            for (int i = 0; i < spikes.Length; i++)
            {
                bool shortRay = i % 2 != 0;
                baseAngles[i] = (double)i / spikes.Length * Tau + random.Range(-0.12, 0.12) - PI / 2;
                spikes[i] = (baseAngles[i],
                    (shortRay ? 7 : 13) + random.Range(0, 4), shortRay ? 2.2 : 3);
            }
            if (timeline.Quality == PixelFxQuality.Full)
            {
                bursts = new (double, double, double)[8];
                for (int i = 0; i < bursts.Length; i++)
                    bursts[i] = ((double)i / bursts.Length * Tau + 0.2 + random.Range(-0.15, 0.15),
                        random.Range(15, 18), random.Range(5, 9));
            }
            // Reverse seeks replay emissions from just after the seeded star and rays.
            emissionSeed = random;
        }

        protected override void ResetEmission()
        {
            random = emissionSeed;
            kicked = hit = false;
            light = flash = 0;
        }

        protected override void Emit()
        {
            if (!kicked && bursts != null)
            {
                kicked = true;
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Dust, 18 + random.Range(-4, 4), -1, random.Range(-30, 30), -random.Range(5, 20),
                        random.Range(0.3, 0.55), Hex(0x6a6080), random.Range(1.5, 2.6));
            }
            if (!hit && time >= Hit)
            {
                hit = true;
                light = 0.4;
                flash = 0.08;
                if (bursts != null) Burst();
            }
            if (light > 0) light -= Step;
            if (flash > 0) flash -= Step;
        }

        private void Burst()
        {
            for (int i = 0; i < 16; i++)
            {
                double a = -PI / 2 + random.Range(-1.6, 1.6), speed = random.Range(120, 320);
                Spawn(Kind.Spark, X, Y, Cos(a) * speed, Sin(a) * speed, random.Range(0.15, 0.45));
            }
            for (int i = 0; i < 6; i++)
            {
                double a = random.Range(0, Tau), d = random.Range(14, 24);
                Spawn(Kind.Star, X + Cos(a) * d, Y + Sin(a) * d, Cos(a) * 20, Sin(a) * 20 - 10,
                    random.Range(0.25, 0.5), Chance(0.5) ? colors[5] : White,
                    random.Range(1.4, 2.6), random.Range(0.04, 0.18));
            }
        }

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            Swing.Draw(painter, colors, time);
            DrawRise(time - Swing.Start);
            DrawImpact(time - Hit);
            if (bursts != null) DrawParticles(painter);
            DrawLight(light / 0.4, 56, colors[4], 0.6);
            DrawLight(flash / 0.08, 18, White, 0.7);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawRise(double age)
        {
            if (age <= 0) return;
            if (age < 0.16 && bursts != null)
            {
                double k = age / 0.16;
                SpeedLine(Swing.X + Swing.Radius + 7, -16, 18, k);
                SpeedLine(Swing.X + Swing.Radius + 11, -30, 12, k);
                SpeedLine(Swing.X - 4, -40, 10, k);
            }
            if (age >= Swing.Sweep + 0.06) return;
            var tip = Swing.Project(Swing.Head(age), Swing.Radius - 5, 0);
            painter.Glow(tip.X, tip.Y, 34, colors[3], 0.45 * (1 - age / (Swing.Sweep + 0.06)));
        }

        private void SpeedLine(double x, double y, int length, double k)
        {
            for (int d = 0; d < length; d++)
                painter.Dot(x, y - 30 * k + d, d < 3 ? White : d < length * 0.5 ? colors[5] : colors[3],
                    (1 - (double)d / length) * (1 - k));
        }

        private void DrawImpact(double age)
        {
            if (age < 0 || age >= 0.36) return;
            double t = Min(1, age / 0.05) - 1;
            double pop = 1 + 3.6 * Pow(t, 3) + 2.6 * Pow(t, 2);
            double u = Clamp((age - 0.16) / 0.2, 0, 1);
            double fade = 1 - u * u * (3 - 2 * u);
            double scale = pop * (0.35 + 0.65 * fade);
            if (scale > 0.08)
            {
                // Sample the turn from the original angles so a seek never accumulates rotation.
                for (int i = 0; i < spikes.Length; i++) spikes[i].Angle = baseAngles[i] + age * 1.2;
                ImpactShapes.DrawStar(painter, spikes, Y, scale * 1.12, 1, outline, outline, outline, outline, 2.4, X);
                ImpactShapes.DrawStar(painter, spikes, Y, scale, 1, colors[2], colors[4], colors[3],
                    age < 0.05 ? White : colors[6], 2.4, X);
            }
            painter.Glow(X, Y, 30, colors[4], 0.45 * fade);
            if (age < 0.02 || age >= 0.24) return;
            double k = (age - 0.02) / 0.22, radius = 7 + 17 * (1 - Pow(1 - k, 3));
            double thickness = Max(1, 2.2 * (1 - k));
            uint ink = k < 0.25 ? White : k < 0.5 ? colors[5] : k < 0.75 ? colors[4] : colors[3];
            for (double a = 0; a < Tau; a += 0.6 / radius)
            for (double offset = 0; offset < thickness; offset += 0.5)
                painter.Dot(X + Cos(a) * (radius - offset), Y + Sin(a) * (radius - offset), ink, 1.15 - k);
            if (age >= 0.2 || bursts == null) return;
            k = (age - 0.02) / 0.18;
            foreach (var b in bursts)
            {
                double start = b.Radius + 10 * (1 - Pow(1 - k, 3)), end = start + b.Length * (1 - k);
                double dx = Cos(b.Angle), dy = Sin(b.Angle);
                painter.Line(X + dx * start, Y + dy * start, X + dx * end, Y + dy * end,
                    k < 0.4 ? White : colors[5], 1.1 - k);
            }
        }

        private void DrawLight(double k, double radius, uint ink, double power)
        {
            if (k > 0) painter.Glow(X, Y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }
    }
}

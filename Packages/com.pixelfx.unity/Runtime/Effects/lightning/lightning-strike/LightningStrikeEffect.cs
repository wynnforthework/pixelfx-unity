using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/lightning-strike.js. Leader, flicker and
    // cooling channel adapted from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez.
    internal sealed partial class LightningStrikeEffect : ExplosionParticles
    {
        internal const int Width = 240, Height = 264, OriginX = 120, OriginY = 228;
        internal const float Duration = 3;
        private const int Top = -224, Meet = -30, Steps = 9;
        private const double First = 0.76, LeaderStart = 0.48;
        private static readonly (double Start, double Power)[] Strikes = { (First, 1), (1.04, 0.8), (1.26, 0.55) };
        private static readonly double[] Flicker = { 1, 0.72, 0.3, 0.95, 0.5, 0.8, 0.22 };
        private readonly PixelPainter painter;
        private readonly LightningBolt bolt;
        private readonly LightningBolt.Path[] main;
        private readonly (double X, double Y)[][] channels = new (double, double)[Strikes.Length][];
        private readonly double[] gone;
        private readonly double startX;
        private readonly int effectSeed;
        private readonly uint[] colors;

        private LightningStrikeEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            effectSeed = timeline.Settings.seed;
            var (width, height, x, y) = timeline.Definition.Canvas;
            x += timeline.Definition.TargetFootX;
            painter = new PixelPainter(width, height, x, y) { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, width, height, x, y);
            startX = random.Range(8, 18) * (Chance(0.5) ? 1 : -1);
            bolt.Zigzag(ref random, startX, Top, 0, -1, 0.17, 0.5);
            main = bolt.CapturePaths(OriginX - 5, Top + 6, -3);
            var trunk = channels[0] = main[0].Points;
            gone = new double[trunk.Length];
            for (int i = 1; i < channels.Length; i++)
            {
                channels[i] = new (double, double)[trunk.Length];
                for (int j = 0; j < trunk.Length; j++)
                {
                    var p = trunk[j];
                    channels[i][j] = (p.X + 1.5 * i * Sin(PI * p.Y / Top), p.Y);
                }
            }
            BuildCracks();
            for (int i = 0; i < trunk.Length; i++)
                gone[i] = Strikes[Strikes.Length - 1].Start + 0.25 + 0.75 *
                    (0.55 * PixelFxRandom.At(effectSeed, i, 5) + 0.45 * (1 - trunk[i].Y / Top));
            if (timeline.Quality == PixelFxQuality.Full) hot = new LightningImpact.HotSparks();
            emissionSeed = random;
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            CreateLayerRenderer(timeline, roundRgb: false);

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline, bool roundRgb)
        {
            var effect = new LightningStrikeEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass, roundRgb);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass, bool roundRgb)
        {
            Advance(sample);
            painter.Clear();
            double charge = Pow(Clamp(time / First, 0, 1), 1.5);
            if (pass != PixelFxRenderPass.Front)
            {
                DrawVeil();
                DrawSigil(charge, false);
                if (struck >= 0) DrawCracks();
                if (hot != null) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                int frame = (int)Floor(time * 30 + 1e-4);
                DrawSigil(charge, true);
                if (time > 0.15 && time < First) DrawStatic(frame, charge);
                if (time >= LeaderStart && time < First) DrawLeader(frame);
                if (struck >= 0)
                {
                    double age = time - Strikes[struck].Start;
                    int next = struck + 1;
                    if (next < Strikes.Length && time > Strikes[next].Start - 0.06) DrawDart(next);
                    else
                    {
                        int flash = (int)Floor(age * 30 + 1e-4);
                        if (flash < Flicker.Length) DrawStrike(age, Flicker[flash] * Strikes[struck].Power);
                        else DrawCooling(age);
                    }
                    if (age < 0.4) DrawGroundArcs(frame, age);
                }
                if (hot != null)
                {
                    DrawParticles(painter, false);
                    hot.Draw(painter);
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb);
        }

        private void DrawStatic(int frame, double charge)
        {
            var r = new PixelFxRandom(effectSeed, 61, frame);
            for (int i = 0; i < Round(1 + 4 * charge); i++)
            {
                double a = r.Range(0, Tau), x = Cos(a) * Radius, y = Sin(a) * Radius * Tilt;
                double tx = x + r.Range(-2.5, 2.5), ty = y - r.Range(4, 9) * (0.6 + charge);
                bolt.Zigzag(ref r, x, y, tx, ty, 0.45, 0.3);
                bolt.Crackle(0.45 + 0.4 * charge, 0.3);
            }
            painter.Glow(0, -2, 36, colors[4], 0.12 + 0.3 * charge);
        }

        private void DrawLeader(int frame)
        {
            double progress = Clamp((time - LeaderStart) / (First - LeaderStart), 0, 1) * Steps;
            int step = Min(Steps, (int)Floor(progress) + 1);
            double fresh = 1 - progress % 1;
            double reach = Top + (Meet - Top) * Pow(step / (double)Steps, 1.2);
            double previous = Top + (Meet - Top) * Pow((step - 1.0) / Steps, 1.2);
            foreach (var path in main)
            {
                bool trunk = path.Weight >= 1;
                for (int i = 0; i < path.Points.Length - 1; i++)
                {
                    var a = path.Points[i];
                    var b = path.Points[i + 1];
                    if (b.Y > reach)
                    {
                        if (a.Y <= reach && i > 0)
                        {
                            painter.Dot(a.X, a.Y, White);
                            painter.Glow(a.X, a.Y, 7, colors[5], 0.5 * fresh + 0.15);
                        }
                        break;
                    }
                    bool young = b.Y > previous;
                    int shade = young ? (fresh > 0.4 ? (trunk ? 6 : 5) : 4) : trunk ? 3 : 2;
                    painter.Line(a.X, a.Y, b.X, b.Y, colors[shade]);
                    if (i % 4 == 0 && a.Y > Top + 14)
                        painter.Glow(a.X, a.Y, young ? 8 : 5, colors[4], young ? 0.3 * fresh + 0.1 : 0.12);
                }
            }
            if (time <= 0.62) return;
            double left = 1 - (time - 0.62) / (First - 0.62);
            var r = new PixelFxRandom(effectSeed, 77, frame);
            double x = r.Range(-2, 2), y = -Max(3, -Meet * (1 - left * left));
            bolt.Zigzag(ref r, 0, -1, x, y, 0.3, 0.3);
            bolt.Crackle(0.85, 0.45);
            painter.Dot(x, y, White);
            painter.Glow(x, y, 9, colors[5], 0.5);
        }

        private void DrawDart(int next)
        {
            var path = channels[next];
            int end = (int)Floor((time - (Strikes[next].Start - 0.06)) / 0.06 * path.Length);
            int start = Max(0, end - 18);
            for (int i = 0; i < path.Length - 1; i++)
            {
                var a = path[i];
                var b = path[i + 1];
                painter.Line(a.X, a.Y, b.X, b.Y, colors[3]);
            }
            for (int i = start; i < Min(end, path.Length - 1); i++)
            {
                var a = path[i];
                var b = path[i + 1];
                painter.Line(a.X, a.Y, b.X, b.Y, colors[6]);
                if ((i - start) % 4 == 0 && a.Y > Top + 14) painter.Glow(a.X, a.Y, 9, colors[4], 0.35);
            }
        }

        private void DrawStrike(double age, double power)
        {
            bool flash = struck == 0 && age < 1.0 / 30;
            if (struck == 0) bolt.LoadPaths(main);
            else bolt.LoadTrunk(channels[struck], channels[struck].Length);
            bolt.Stroke(power, struck == 0 ? 1.5 : 1.2, flash, power > 0.6 ? (flash ? 1.2 : 0.8) : 0, Top + 14);
            double radius = 4.5 * power;
            painter.Circle(0, -1, radius + 1.5, colors[2]);
            painter.Circle(0, -1, radius + 0.5, colors[5]);
            painter.Circle(0, -1, radius * 0.65, White);
            if (age < 0.07)
                ExplosionDrawing.Sparkle(painter, 0, -2, Round(12 * power * (1 - age / 0.07)), colors[6], colors[4], 0.25);
            painter.Glow(0, -16, 96, colors[3], 0.42 * power);
            painter.Glow(0, -3, 22, colors[5], 0.3 * power);
            if (flash) painter.Glow(startX * 0.5, -110, 170, colors[3], 0.3);
        }

        private void DrawCooling(double age)
        {
            bool crumble = struck == Strikes.Length - 1;
            var path = channels[struck];
            for (int i = 0; i < path.Length - 1; i++)
            {
                if (crumble && time >= gone[i]) continue;
                double life = crumble ? gone[i] - Strikes[struck].Start - 0.23 : 0.45;
                double heat = 1 - Clamp((age - 0.23) / life, 0, 1);
                var a = path[i];
                var b = path[i + 1];
                painter.Line(a.X, a.Y, b.X, b.Y, colors[heat > 0.7 ? 5 : heat > 0.4 ? 4 : heat > 0.15 ? 3 : 2]);
                if (i % 6 == 0 && heat > 0.3 && a.Y > Top + 14)
                    painter.Glow(a.X, a.Y, 6, colors[4], 0.15 * heat);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/zap-hit.js. Arc inking, flicker and strobe
    // adapted from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ZapHitEffect : ExplosionParticles
    {
        internal const int Width = 144, Height = 112, OriginX = 76, OriginY = 56;
        internal const float Duration = 0.9f;
        private const double Snap = 0.05;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly uint[] colors;
        private readonly int effectSeed;
        private readonly double sourceY;
        private readonly List<(int Start, int End, bool Main)> branches = new List<(int, int, bool)>();
        private readonly List<(double X, double Y, double Distance)> points =
            new List<(double, double, double)>();

        private ZapHitEffect(PixelFxTimeline timeline)
            : base(timeline.Settings.seed, default, 0, default, hasGround: false)
        {
            effectSeed = timeline.Settings.seed;
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            for (int i = 0; i < 6; i++)
                Grow(0, 0, i / 6.0 * Tau + random.Range(-0.35, 0.35), random.Range(18, 32), 0, 0);
            sourceY = random.Range(-14, 6);
            emissionSeed = random;
            if (timeline.Quality == PixelFxQuality.Full)
            {
                sparks = new Spark[16];
                trails = new (double, double)[sparks.Length, TrailLength];
            }
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ZapHitEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        // Reserve each branch's span before recursing. Children are inked first
        // so the main frond stays bright where the paths meet.
        private void Grow(double x, double y, double angle, double length, double distance, int depth)
        {
            int start = points.Count;
            points.Add((x, y, distance));
            for (double s = 0; s < length; s += 1.4) points.Add(default);
            int end = points.Count - 1, side = Side();
            double step = 0;
            for (int i = start + 1; i <= end; i++, step += 1.4)
            {
                angle += random.Range(-0.3, 0.3);
                x += Cos(angle) * 1.4;
                y += Sin(angle) * 1.4;
                distance += 1.4;
                points[i] = (x, y, distance);
                if (depth >= 2 || step <= 2 || !Chance(0.24)) continue;
                side = -side;
                Grow(x, y, angle + side * random.Range(0.55, 1.05),
                    (length - step) * random.Range(0.3, 0.55), distance, depth + 1);
            }
            branches.Add((start, end, depth == 0));
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front && time >= Snap)
            {
                DrawBurn();
                if (sparks != null) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                int frame = (int)Floor(time * 30 + 1e-4);
                if (time < 0.32) DrawIncoming(frame);
                if (time >= Snap && time < 0.45) DrawImpact(frame);
                if (sparks != null) DrawSparks();
                if (time >= Snap)
                {
                    double strobe = 0.45 * Exp(-(time - Snap) * 5) * ((frame & 1) == 0 ? 1 : 0.7);
                    painter.Glow(0, 0, 40 * Max(0, 1 - time / 0.85), colors[3], strobe);
                    DrawLight(60, colors[4], 0.7, 0.3);
                    DrawLight(14, White, 0.5, 0.07);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private static double Smooth(double start, double end, double t)
        {
            double u = Clamp((t - start) / (end - start), 0, 1);
            return u * u * (3 - 2 * u);
        }

        private void DrawBurn()
        {
            double cool = Smooth(0.45, 0.85, time), fade = 1 - Smooth(0.78, 0.88, time);
            if (fade <= 0) return;
            foreach (var branch in branches)
            {
                for (int i = branch.Start + 1; i <= branch.End; i++)
                {
                    var a = points[i - 1];
                    var b = points[i];
                    double age = time - Snap - b.Distance / 260;
                    if (age < 0) break;
                    double k = Exp(-age / 0.22) - cool * 0.3;
                    uint ink = k > 0.75 ? White : colors[k > 0.45 ? 6 : k > 0.25 ? 5 : k > 0.1 ? 4 : k > -0.05 ? 2 : 1];
                    painter.Line(a.X, a.Y, b.X, b.Y, ink, fade);
                    if (branch.Main && b.Distance < 9)
                        painter.Line(a.X + 1, a.Y, b.X + 1, b.Y, colors[k > 0.45 ? 5 : 2], fade);
                    if ((i - branch.Start) % 4 == 0 && k > 0)
                        painter.Glow(b.X, b.Y, 5, colors[5], 0.35 * k * fade);
                }
            }
        }

        private void DrawIncoming(int frame)
        {
            var stream = new PixelFxRandom(effectSeed, 2, frame);
            bolt.Zigzag(ref stream, -66, sourceY, 0, 0, 0.22, 0.35);
            if (time < Snap)
            {
                var head = bolt.DrawLeader(time / Snap, 0.95);
                painter.Circle(head.X, head.Y, 2, White);
                painter.Glow(head.X, head.Y, 14, colors[5], 0.6);
                return;
            }
            double power = time < 0.2 ? ((frame & 1) == 0 ? 1 : 0.7) : 0.55 * (1 - (time - 0.2) / 0.12);
            bool flash = time < Snap + 0.034;
            bolt.Stroke(power, flash ? 0.95 : 0.7, flash);
        }

        private void DrawImpact(int frame)
        {
            double age = (time - Snap) / 0.4, radius = 8 * (1 - age * 0.6);
            var stream = new PixelFxRandom(effectSeed, 5, frame);
            int count = Round(11 * (1 - age * 0.5));
            for (int i = 0; i < count; i++)
            {
                double a = stream.Range(0, Tau), r0 = stream.Range(0.5, radius * 0.5);
                double b = a + stream.Range(-1.2, 1.2), r1 = stream.Range(radius * 0.55, radius);
                bolt.Zigzag(ref stream, Cos(a) * r0, Sin(a) * r0, Cos(b) * r1, Sin(b) * r1, 0.5, 0);
                bolt.Crackle(0.75 * (1 - age) + 0.25, 0.25);
            }
            painter.Circle(0, 0, 3 * (1 - age) + 1, colors[5]);
            painter.Circle(0, 0, 2 * (1 - age) + 0.5, White);
            painter.Glow(0, 0, 20, colors[4], 0.55 * (1 - age));
            if (time < Snap + 0.07) painter.Glow(0, 0, 9, White, 0.4);
        }

        private void DrawLight(double radius, uint ink, double power, double life)
        {
            double k = 1 - lightAge / life;
            if (k > 0) painter.Glow(0, 0, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }
    }
}

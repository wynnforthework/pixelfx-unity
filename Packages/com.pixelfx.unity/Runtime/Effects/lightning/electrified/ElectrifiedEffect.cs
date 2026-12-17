using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/electrified.js. Arcs and jolts adapted
    // from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ElectrifiedEffect
    {
        internal const int Width = 108, Height = 92, OriginX = 54, OriginY = 76;
        internal const float Duration = 2;
        private const int Fps = 30;
        private const double Tau = PI * 2;
        private static readonly (int Frame, double Power)[] Jolts = { (3, 1), (22, 0.7), (41, 0.9) };
        private static readonly double[] Lift = { 1.1, 0.6, -0.2 };
        private static readonly double[] FrameTimes = BuildFrameTimes();

        private readonly PixelFxTimeline timeline;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly int seed;
        private readonly uint[] colors, sparks;
        private readonly PixelFxActorMask previewMask;
        private readonly List<(double X, double Y)> edge = new List<(double, double)>(256);
        private readonly List<(int X, int Y)> outline = new List<(int, int)>(256);
        private readonly List<(int X, int Y, uint Ink, double Luma)> body =
            new List<(int, int, uint, double)>(1024);
        private Matrix4x4 lastProjection;
        private int maskVersion = -1;

        private ElectrifiedEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                sparks = Array.ConvertAll(settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            if (timeline.PreviewActor && timeline.ActorMask == null)
                previewMask = HitFlashPreviewActor.CreateMask();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new ElectrifiedEffect(timeline);
            return (pixels, _, sample, _) => effect.Render(pixels, sample, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ElectrifiedEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)Duration * Fps];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / Fps;
            return times;
        }

        private void ProjectActor()
        {
            var mask = timeline.ActorMask ?? previewMask;
            if (mask == null) return;
            var matrix = previewMask == null ? timeline.ActorToSurface : Matrix4x4.identity;
            if (maskVersion == mask.Version && lastProjection.Equals(matrix)) return;
            maskVersion = mask.Version;
            lastProjection = matrix;
            body.Clear();
            edge.Clear();
            outline.Clear();
            if (!mask.TryProject(matrix, out var projection)) return;

            // Enumerate the projected raster top to bottom. The random arc endpoints
            // index this list, so ordering and pixel centers must match edgeOf().
            for (int y = -OriginY; y < Height - OriginY; y++)
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                var c = projection.Sample(px, py);
                if (c.a == 0)
                {
                    if (projection.IsOuterEdge(px, py)) outline.Add((x, y));
                    continue;
                }
                double luma = (0.299 * c.r + 0.587 * c.g + 0.114 * c.b) / 255;
                body.Add((x, y, Rgb(c.r, c.g, c.b), luma));
                if (projection.IsInnerEdge(px, py)) edge.Add((px, py));
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            int frame = (int)Round(sample * Fps) % FrameTimes.Length;
            double power = 0;
            int age = 0;
            foreach (var jolt in Jolts)
            {
                if (frame < jolt.Frame || frame >= jolt.Frame + Lift.Length) continue;
                power = jolt.Power;
                age = frame - jolt.Frame;
                break;
            }

            ProjectActor();
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                var r = new PixelFxRandom(seed, 4, frame);
                uint ink = colors[power > 0 ? 4 : r.Range(0, 1) < 0.5 ? 2 : 1];
                foreach (var p in outline) painter.Dot(p.X, p.Y, ink);
                painter.Glow(0, -18, 30, colors[3], power > 0 ? 0.55 * power : r.Range(0.16, 0.26));
                painter.Glow(0, -2, 22, colors[4], 0.18);
            }
            if (pass == PixelFxRenderPass.Combined && previewMask != null)
                foreach (var p in body) painter.Dot(p.X, p.Y, p.Ink);
            if (pass != PixelFxRenderPass.Back)
            {
                if (power > 0)
                {
                    foreach (var p in body)
                    {
                        int shade = (int)Floor(0.4 + p.Luma * 6 + Lift[age] * power + 0.5);
                        painter.Dot(p.X, p.Y, colors[1 + Clamp(shade, 0, 6)]);
                    }
                    painter.Glow(0, -19, 26, colors[5], 0.5 * power * (1 - age / 3.0));
                }
                DrawArcs(frame, power > 0);
                if (sparks != null && edge.Count > 0) DrawSparks(FrameTimes[frame]);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private (double X, double Y) Pick(ref PixelFxRandom r) => edge[(int)r.Range(0, edge.Count)];

        private static double DistanceSquared((double X, double Y) a, (double X, double Y) b)
        {
            double dx = a.X - b.X, dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        private void DrawArcs(int frame, bool jolt)
        {
            var r = new PixelFxRandom(seed, 7, frame >> 1);
            int count = 2 + (jolt ? 2 : (int)r.Range(0, 2));
            for (int i = 0; i < count && edge.Count > 0; i++)
            {
                var a = Pick(ref r);
                double angle = r.Range(0, Tau), distance = r.Range(6, 14);
                var b = (X: a.X + Cos(angle) * distance, Y: a.Y + Sin(angle) * distance);
                for (int trial = 0; trial < 10; trial++)
                {
                    var candidate = Pick(ref r);
                    if (DistanceSquared(candidate, b) < 25 && DistanceSquared(candidate, a) > 16) b = candidate;
                }
                double strength = (frame % 2 == 1 ? 0.75 : 0.95) * r.Range(0.6, 1);
                var shape = new PixelFxRandom(seed, 8, frame, i);
                bolt.Zigzag(ref shape, a.X, a.Y, b.X, b.Y, 0.42, 0.35);
                bolt.Crackle(strength, 0.4);
                foreach (var p in edge)
                    if (DistanceSquared(p, a) < 12.25 || DistanceSquared(p, b) < 9)
                        painter.Dot(p.X - 0.5, p.Y - 0.5, colors[5]);
            }
            if (r.Range(0, 1) >= (jolt ? 0.9 : 0.35)) return;
            int side = r.Range(0, 1) < 0.5 ? -1 : 1;
            double x = side * r.Range(3, 8);
            var ground = new PixelFxRandom(seed, 9, frame);
            bolt.Zigzag(ref ground, x, -1.5, x + side * r.Range(5, 12), -0.5, 0.45, 0.3);
            bolt.Crackle(0.7, 0.35);
            painter.Glow(x, -1, 10, colors[5], 0.35);
        }

        private void DrawSparks(double time)
        {
            foreach (var jolt in Jolts)
            {
                double age = ((time - jolt.Frame / (double)Fps) % Duration + Duration) % Duration;
                if (age >= 0.4) continue;
                for (int i = 0; i < 9; i++)
                {
                    var r = new PixelFxRandom(seed, 21, jolt.Frame, i);
                    double life = r.Range(0.18, 0.4);
                    if (age >= life) continue;
                    var p = Pick(ref r);
                    double a = Atan2(p.Y + 19, p.X) + r.Range(-0.7, 0.7);
                    double speed = r.Range(60, 150) * jolt.Power;
                    bolt.DrawSpark(p.X, p.Y, Cos(a) * speed, Sin(a) * speed - 30, age, life, sparks);
                }
            }
            int stream = unchecked(seed + 3);
            for (int i = 0; i < 8; i++)
            {
                var timing = new PixelFxRandom(stream, i, 911);
                double age = ((time - timing.Range(0, Duration)) % Duration + Duration) % Duration;
                double life = timing.Range(0.15, 0.3);
                if (age >= life) continue;
                var r = new PixelFxRandom(stream, i);
                var p = Pick(ref r);
                double a = Atan2(p.Y + 19, p.X) + r.Range(-0.6, 0.6), speed = r.Range(50, 110);
                bolt.DrawSpark(p.X, p.Y, Cos(a) * speed, Sin(a) * speed - 20, age, life, sparks);
            }
        }
    }
}

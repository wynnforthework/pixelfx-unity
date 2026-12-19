using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/petrified.js, status/_lib.js and core/sim.js.
    // Freeze front, cracks and shattering debris adapted from Sprite Fusion ice.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class PetrifiedEffect : ExplosionParticles
    {
        internal const int Width = 120, Height = 74, OriginX = 60, OriginY = 64;
        internal const double Period = 3.8;
        private const double Creep = 0.95, Crack = 1.75, Shatter = 2.2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly List<(int X, int Y, double Up, uint Color)> body =
            new List<(int, int, double, uint)>(512);
        private readonly double[] edge = new double[Width];
        private readonly (double X, double Y)[,] paths = new (double, double)[64, 15];
        private readonly int[] lengths = new int[64], order = new int[64];
        private int pathCount, branches, centerX, centerY;
        private PixelFxRandom afterLayout;
        private bool settled, broken;
        private double lockLight, burstLight, flash;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PetrifiedEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private PetrifiedEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (colors[7], colors[6], colors[5], colors[4]))
        {
            this.timeline = timeline;
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            shape = new StatusShape(timeline);
            painter.LightStrength = timeline.Settings.glow;
            afterLayout = random;
        }

        private void Rebuild()
        {
            if (time > 0) Advance(0);
            int seed = timeline.Settings.seed;
            random = new PixelFxRandom(seed);
            body.Clear();
            pathCount = branches = 0;
            if (shape.HasBody && shape.FitsCanvas)
            {
                for (int x = 0; x < shape.Width; x++)
                    edge[x] = 0.06 * SciFiNoise.TileFbm(x * 0.4, 0.5, 0, 0, seed, 2);
                for (int y = 0; y < shape.Height; y++)
                for (int x = 0; x < shape.Width; x++)
                {
                    if (!shape.Covered(x, y)) continue;
                    double tone = Max(0, Min(1, (shape.Luma(x, y) - 0.06) / 0.78));
                    double mottle = SciFiNoise.TileFbm(x * 0.32, y * 0.32, 0, 0, seed + 5, 2);
                    int i = 1 + Round(tone * 4.6 + mottle * 1.1);
                    if (!shape.Covered(x - 1, y) || !shape.Covered(x, y - 1)) i++;
                    else if (!shape.Covered(x + 1, y) || !shape.Covered(x, y + 1)) i--;
                    body.Add((x, y, 1 - (y + 0.5) / shape.Height, colors[Max(1, Min(6, i))]));
                }
                centerX = Round(shape.Width * 0.55);
                centerY = Round(shape.Height * 0.42);
                for (int i = 0; i < 7; i++)
                    Walk(centerX, centerY, i / 7.0 * Tau + random.Range(-0.3, 0.3), 14);
            }
            afterLayout = random;
            ResetEmission();
        }

        private void Walk(double x, double y, double angle, double length)
        {
            int id = pathCount++, n = 1;
            paths[id, 0] = (x, y);
            for (int s = 0; s < length; s++)
            {
                angle += random.Range(-0.55, 0.55);
                x += Cos(angle) * random.Range(1.4, 2.4);
                y += Sin(angle) * random.Range(1.4, 2.4);
                if (!shape.Covered((int)Floor(x), (int)Floor(y))) break;
                paths[id, n++] = (x, y);
                if (n > 3 && branches < 16 && Chance(0.14))
                    Walk(x, y, angle + Side() * random.Range(0.6, 1.2), length / 2);
            }
            // The source appends a branch after its children. Particle picks depend on this order.
            lengths[id] = n;
            order[branches++] = id;
        }

        protected override void ResetEmission()
        {
            random = afterLayout;
            settled = broken = false;
            lockLight = burstLight = flash = 0;
            pieceCount = 0;
        }

        private double Level()
        {
            if (time >= Creep) return 1.2;
            double u = time / Creep;
            return 1.2 * (u * u * (3 - 2 * u)) + 0.025 * Sin(u * Tau * 3);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (shape.Refresh()) Rebuild();
            Advance(seconds);
            painter.Clear();
            if (full && pass != PixelFxRenderPass.Front) DrawParticles(painter, true);
            if (pass != PixelFxRenderPass.Back)
            {
                timeline.HasReplacement = body.Count != 0 && seconds >= Creep;
                if (!timeline.HasReplacement) shape.DrawTint(painter, 0, 0);
                if (body.Count != 0 && !broken) DrawStatue();
                DrawPieces();
                if (full) DrawParticles(painter, false);
                double top = body.Count > 0 ? shape.Top : -38, h = body.Count > 0 ? shape.Height : 38;
                Light(top + h * 0.5, 34, colors[6], 0.35, lockLight / 0.3);
                Light(top + h * 0.45, 46, colors[6], 0.7, burstLight / 0.5);
                Light(top + h * 0.45, 30, White, 0.7, flash / 0.12);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Light(double y, double radius, uint ink, double strength, double k)
        {
            if (k > 0) painter.Glow(0, y, radius * (0.55 + 0.45 * k), ink, strength * k * k);
        }

        private void DrawStatue()
        {
            int shake = time >= Crack ? Round(Sin(time * 90) * Min(1, (time - Crack) / (Shatter - Crack)) * 1.2) : 0;
            bool white = time > Shatter - 0.035;
            double level = Level();
            foreach (var p in body)
            {
                double d = level + edge[p.X] - p.Up;
                if (d < 0) continue;
                uint ink = white ? White : p.Color;
                if (time < Creep && d < 0.07)
                    ink = colors[d < 0.035 ? (PixelFxRandom.At(p.X, p.Y, (int)Floor(time * 24)) < 0.5 ? 7 : 6) : 5];
                painter.Dot(shape.Left + p.X + shake, shape.Top + p.Y, ink);
            }
            if (time < Creep)
                for (int x = 0; x < shape.Width; x += 2)
                {
                    int y = (int)Floor((1 - (level + edge[x])) * shape.Height);
                    if (shape.Covered(x, y)) painter.Glow(shape.Left + x, shape.Top + y, 5, colors[6], 0.18);
                }
            if (time < Crack) return;
            double k = Min(1, (time - Crack) / 0.3);
            for (int j = 0; j < branches; j++)
            {
                int id = order[j], n = (int)Floor(lengths[id] * k);
                for (int i = 0; i < n; i++)
                {
                    var p = paths[id, i];
                    double x = Floor(shape.Left + p.X) + shake, y = Floor(shape.Top + p.Y);
                    bool fresh = i > n - 3;
                    painter.Dot(x, y, fresh ? White : colors[0]);
                    if (!fresh) painter.Dot(x, y - 1, colors[6]);
                }
            }
            painter.Glow(shape.Left + centerX, shape.Top + centerY, 12, colors[6], 0.25 * k);
        }
    }
}

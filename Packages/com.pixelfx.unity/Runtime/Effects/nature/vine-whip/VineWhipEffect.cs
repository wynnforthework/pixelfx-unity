using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/vine-whip.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class VineWhipEffect : NatureEffect
    {
        internal const int Width = 216, Height = 128, OriginX = 60, OriginY = 114;
        internal const double Period = 1.4;
        private const int Segments = 24;
        private const double Length = 3.3, Lash = 0.36, Lag = 0.0052, Decay = 0.055, Omega = Tau / 0.21;
        private static readonly double Crack = Lash + Lag * Segments + (PI - Atan(Omega * Decay)) / Omega;
        private static readonly int[] LeafIndices = { 7, 13, 18 };
        private readonly (double x, double y)[][] history = new (double, double)[12][];
        private readonly (double x, double y)[] quad = new (double, double)[4];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new VineWhipEffect(timeline).Render;

        private VineWhipEffect(PixelFxTimeline timeline) : base(timeline, -1, timeline.Quality == PixelFxQuality.Full ? 9 : 0)
        {
            for (int i = 0; i < history.Length; i++) history[i] = new (double, double)[Segments + 1];
            Array.Copy(colors, 12, soil, 0, 8);
            if (full)
            {
                Array.Copy(colors, sap, 8);
                facets = new NatureStone();
                drops = new NatureDrops(Land);
                shapes = new (double, double)[rocks.Length][];
                for (int i = 0; i < shapes.Length; i++) shapes[i] = new (double, double)[7];
            }
            ResetEmission();
        }

        protected override void Draw(PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                double fade = 1 - Smooth(1.15, 1.35, time);
                for (int x = -5; x <= 5; x++)
                    painter.Dot(x, 0, soil[Abs(x) < 3 ? 0 : 1], fade * (1 - Abs(x) / 7.0));
                for (int i = 0; i < spotCount; i++)
                {
                    var s = spots[i];
                    double age = time - s.start;
                    double alpha = (1 - Smooth(0.25, 0.6, age)) * (1 - Smooth(1.2, 1.35, time));
                    for (int x = (int)Floor(s.x - s.width); x <= Ceiling(s.x + s.width); x++)
                        painter.Dot(x, 0, colors[age < 0.1 ? 6 : 4], alpha);
                }
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            var pose = history[0];
            Pose(time, pose);
            if (time > Lash + 0.04 && time < Crack + 0.1) Smear();
            Stem(pose);
            double glow = Smooth(Lash, Crack, time) * (1 - Smooth(Crack, Crack + 0.35, time));
            if (glow > 0)
                for (int i = 6; i <= Segments; i += 6) painter.Glow(pose[i].x, pose[i].y, 12, colors[5], 0.18 * glow);
            double elapsed = time - Crack;
            if (elapsed >= 0 && elapsed < 0.12) Flash(pose[Segments].x, pose[Segments].y, 1 - elapsed / 0.12);
            if (full)
            {
                for (int i = 0; i < chipCount; i++)
                {
                    ref var c = ref rocks[i];
                    if (c.Life > 0) facets.Draw(painter, soil, c.X, c.Y, c.Size, c.Angle, shapes[i], corners[i], Min(1, c.Life / 0.25));
                }
                foreach (var l in leaves)
                    if (l.Life > 0) NatureLeaf.Draw(painter, l.X, l.Y, 6, 2, l.Angle, l.Flip,
                        (colors[1], colors[3], colors[5], colors[6]), Min(1, l.Life / 0.3));
                drops.Draw(painter, sap);
                DrawParticles(painter, false);
            }
            lights.Draw(painter);
        }

        private void Flash(double x, double y, double k)
        {
            for (int i = 0; i < 7; i++)
            {
                double a = i / 7.0 * Tau + 0.3, start = 4 + 10 * (1 - k), end = start + 5 * k;
                painter.Line(x + Cos(a) * start, y + Sin(a) * start, x + Cos(a) * end, y + Sin(a) * end,
                    k > 0.5 ? White : colors[6]);
            }
            double r = 3 + 8 * (1 - k);
            painter.Shade(x - r, y - r, x + r, y + r, (x, y, outer: Sq(r), inner: Sq(r - 1), ink: colors[7], k),
                static (px, py, s) =>
                {
                    double d = Sq(px - s.x) + Sq(py - s.y);
                    return (d >= s.inner && d <= s.outer ? s.ink : 0u, s.k);
                });
            ExplosionDrawing.Sparkle(painter, x, y, 7 * k, colors[7], colors[5], 0.4);
        }
    }
}

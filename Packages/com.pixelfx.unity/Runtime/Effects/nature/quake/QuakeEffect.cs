using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/quake.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class QuakeEffect : NatureEffect
    {
        internal const int Width = 288, Height = 104, OriginX = 144, OriginY = 88;
        internal const double Period = 3.1;
        internal const float DefaultReach = 118, MinReach = 32, MaxReach = 128;
        private const double Close = 2.2;
        private static readonly (double X, double Y)[] Tile =
            { (-1, -0.38), (1, -0.42), (1.02, 0.4), (-0.98, 0.38) };
        private readonly NatureStone facets = new NatureStone();
        private readonly double reach;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new QuakeEffect(timeline).Render;

        private QuakeEffect(PixelFxTimeline timeline) : base(timeline, -1, timeline.Quality == PixelFxQuality.Full ? 20 : 0)
        {
            reach = timeline.Settings.reach;
            dust = Mix(colors[6], Hex(0x8c8494), 0.4);
            fine = Mix(colors[5], Hex(0x6c6474), 0.35);
            rift = new (double, int)[(int)Ceiling(2 * reach / 2.5) + 1];
            slabs = new Slab[(int)Ceiling(2 * reach / 12)];
            // The three diminishing shocks eject 8, 7 and 5 chunks.
            fragments = new (double, double)[rocks.Length][];
            corners = new int[rocks.Length];
            for (int i = 0; i < fragments.Length; i++) fragments[i] = new (double, double)[7];
            ResetEmission();
        }

        private double Opening => Cubic(Unit((time - Jolts[0]) / 0.45)) * reach *
            (0.55 + 0.45 * Smooth(Jolts[1], Jolts[1] + 0.3, time));

        private double Shake()
        {
            double dx = 0;
            for (int i = 0; i < Jolts.Length; i++)
            {
                double elapsed = time - Jolts[i];
                if (elapsed > 0) dx += Exp(-elapsed * 9) * Sin(elapsed * 80) * (1.6 - i * 0.3);
            }
            return dx;
        }

        protected override void Draw(PixelFxRenderPass pass)
        {
            double dx = Shake();
            if (pass != PixelFxRenderPass.Front)
            {
                if (time > Jolts[0]) DrawRift(dx);
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            double sink = Smooth(Close, Close + 0.6, time);
            if (sink < 1)
            {
                for (int i = 0; i < slabCount; i++)
                {
                    ref var s = ref slabs[i];
                    if (s.Rest && s.Angle == 0 && s.Y == 0) continue;
                    facets.Draw(painter, colors, s.X + dx, s.Y - 1.5 + sink * 4, s.Size, s.Angle, Tile, 4, 1 - sink);
                }
            }
            if (full)
            {
                for (int i = 0; i < chunkCount; i++)
                {
                    ref var r = ref rocks[i];
                    if (r.Life > 0) facets.Draw(painter, colors, r.X, r.Y, r.Size, r.Angle,
                        fragments[i], corners[i], Min(1, r.Life / 0.4));
                }
                DrawParticles(painter, false);
            }
            lights.Draw(painter);
        }

        private void DrawRift(double dx)
        {
            double length = Opening, fade = 1 - Smooth(Close + 0.3, Close + 0.7, time);
            double heat = Smooth(0, 0.3, time) * (1 - Smooth(1.4, Close + 0.3, time)) * (0.8 + 0.2 * Sin(time * 17));
            double close = 1 - Smooth(Close, Close + 0.5, time);
            double open = 0.6 + 0.4 * Smooth(Jolts[1], Jolts[2] + 0.2, time);
            for (int i = 1; i < pointCount; i++)
            {
                var (x0, d0) = rift[i - 1];
                if (Abs(x0) > length) continue;
                var (x1, d1) = rift[i];
                for (int x = (int)Ceiling(x0); x < x1; x++)
                {
                    double u = (x - x0) / (x1 - x0), px = x + dx;
                    int depth = Round(d0 + (d1 - d0) * u);
                    double w = close * (1 + 2.6 * (1 - Abs(x) / reach)) * open;
                    if (w < 0.4)
                    {
                        painter.Dot(px, depth, colors[1], fade);
                        continue;
                    }
                    painter.Dot(px, depth - 1, colors[6], fade);
                    double deep = PixelFxRandom.At((int)Floor(x / 3.0), 41) + (w - 1.5) * 0.35;
                    double hot = heat * Unit(deep - 0.35) * 1.6;
                    for (int y = 0; y < w; y++)
                    {
                        int tone = 0;
                        if (y > w / 2 - 1 && hot > 0.08)
                            tone = hot <= 0.25 ? 9 : hot > 0.9 && PixelFxRandom.At(x, (int)Floor(time * 12)) < 0.6 ? 11 : 10;
                        painter.Dot(px, depth + y, colors[tone], fade);
                    }
                    painter.Dot(px, depth + Ceiling(w), colors[2], fade);
                }
                if (i % 3 == 0 && heat > 0)
                    painter.Glow(x1 + dx, d1 + 1, 9, colors[10], 0.35 * heat * (1 - Abs(x1) / (reach * 1.2)));
            }
        }
    }
}

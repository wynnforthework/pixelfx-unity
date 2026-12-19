using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/bleeding.js and status/_lib.js.
    // Beads, drops, splats and crowns adapted from Sprite Fusion blood, MIT (c) 2026 Hugo Duprez.
    internal sealed partial class BleedingEffect
    {
        internal const int Width = 60, Height = 56, OriginX = 30, OriginY = 46, DefaultSeed = 5;
        internal const double Period = 2.4;
        private const double Beat = Period / 2, Gravity = 900;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly int seedOffset;
        private readonly Wound[] wounds = new Wound[3];

        private readonly struct Wound
        {
            internal readonly int Column, Start, End, Side, Drops;
            internal readonly double X, Phase;

            internal Wound(StatusShape shape, (int X, int Y) cell, int drops, double phase)
            {
                Column = cell.X;
                X = shape.Left + Column + 0.5;
                Start = shape.Top + cell.Y;
                int run = 1;
                while (run < 3 && shape.Covered(Column, cell.Y + run + 1)) run++;
                End = Start + run + 1;
                Side = Column < shape.Width / 2.0 ? -1 : 1;
                Drops = drops;
                Phase = phase;
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BleedingEffect(timeline).Render;

        private BleedingEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            // The original uses fixed random streams. Variants can vary the spray without moving wounds.
            seedOffset = unchecked(timeline.Settings.seed - DefaultSeed);
        }

        private (int X, int Y) FrontWound()
        {
            for (int y = 0; y < shape.Height * 0.62; y++)
            {
                if (y <= shape.Height * 0.5) continue;
                for (int x = 0; x < shape.Width * 0.75; x++)
                    if (x > shape.Width * 0.55 && shape.Covered(x, y) && shape.Covered(x, y + 3))
                        return (x, y);
            }
            return shape.Edge(0.55, 1);
        }

        private static double Wrap(double time, double length) => (time % length + length) % length;

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (shape.Refresh() && shape.HasBody)
            {
                wounds[0] = new Wound(shape, shape.Edge(0.57, -1), 3, 0);
                wounds[1] = new Wound(shape, FrontWound(), 2, 0.35);
                wounds[2] = new Wound(shape, shape.Edge(0.60, 1), 2, 0.7);
            }
            painter.Clear();
            double time = seconds % Period, phase = Wrap(time, Beat);
            if (pass != PixelFxRenderPass.Front)
                DrawPool(shape.HasBody ? (wounds[0].X + wounds[2].X) / 2 - 1 : 0, phase);
            if (pass != PixelFxRenderPass.Back && shape.HasBody)
            {
                double hurt = Max(0, 1 - phase / 0.12);
                shape.DrawTint(painter, colors[4], 0.26 * hurt);
                foreach (var wound in wounds) DrawWound(wound, time);
                if (full && phase < 0.5) DrawSpray(wounds[0], phase);
                painter.Glow(wounds[0].X, wounds[0].Start, 6, colors[4], 0.25 * hurt);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawPool(double center, double phase)
        {
            const double radius = 6.5;
            for (int x = (int)Floor(center - radius - 1); x <= center + radius + 1; x++)
            {
                double q = Abs(x + 0.5 - center) / radius;
                if (q > 1.1) continue;
                painter.Dot(x, -1, colors[q > 0.85 ? 2 : 1]);
                if (q < 0.8) painter.Dot(x, 0, colors[q < 0.5 ? 1 : 0]);
                if (q < 0.45) painter.Dot(x, 1, colors[0]);
            }
            painter.Dot(center - 2, -1, colors[4]);
            painter.Dot(center - 1, -1, colors[3]);
            painter.Dot(center + 3, -1, colors[3]);
            painter.Glow(center, -1, 8, colors[3], 0.06 + 0.04 * Exp(-phase / 0.25));
        }
    }
}

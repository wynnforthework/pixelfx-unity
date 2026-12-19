using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/thorns.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ThornsEffect : NatureEffect
    {
        internal const int Width = 232, Height = 92, OriginX = 48, OriginY = 78;
        internal const double Period = 2.4;
        // Ten leaves the final thorn time to sink before the end of the fixed animation.
        internal const int DefaultCount = 6, MinCount = 2, MaxCount = 10;
        private struct Thorn
        {
            internal double X, Height, Width, Lean, Hook, At, Sink;
            internal int Seed;
            internal bool Up, Down;
        }

        private static readonly (int side, double angle, double size)[] Collar =
            { (-1, -2.5, 1), (1, -0.55, 0.9), (-1, -1.9, 0.7) };
        private readonly Thorn[] thorns;
        private readonly uint[] soil = new uint[8];
        private readonly NatureStone facets;
        private readonly (double X, double Y)[][] shapes;
        private readonly int[] corners;
        private int chipCount;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ThornsEffect(timeline).Render;

        private ThornsEffect(PixelFxTimeline timeline) : base(timeline, -1, timeline.Quality == PixelFxQuality.Full ? timeline.Settings.thornCount * 12 : 0)
        {
            thorns = new Thorn[timeline.Settings.thornCount];
            Array.Copy(colors, 12, soil, 0, 8);
            if (full)
            {
                facets = new NatureStone();
                shapes = new (double, double)[rocks.Length][];
                corners = new int[rocks.Length];
                for (int i = 0; i < rocks.Length; i++) shapes[i] = new (double, double)[7];
            }
            ResetEmission();
        }

        protected override void Draw(PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                double reach = thorns[thorns.Length - 1].X + 8;
                double run = Cubic(Unit((time - 0.04) / 0.5)) * reach, fade = 1 - Smooth(1.9, 2.3, time);
                for (int x = -2; x <= run; x++)
                {
                    double hot = Unit(1 - (run - x) / 18) * (1 - Smooth(0.6, 1.2, time));
                    double grain = PixelFxRandom.At(x, 31);
                    painter.Dot(x, 0, hot > 0.4 ? colors[11] : hot > 0.1 ? colors[10] : soil[0], fade);
                    if (grain < 0.5) painter.Dot(x, 1, soil[1], fade * 0.8);
                    if (grain < 0.15) painter.Dot(x, -1, soil[4], fade);
                    if (hot > 0.3 && (x & 3) == 0) painter.Glow(x, 0, 6, colors[10], 0.3 * hot);
                }
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            foreach (var s in thorns)
            {
                double age = time - s.At, u = Unit(age / 0.11), sink = Smooth(s.Sink, s.Sink + 0.36, time);
                if (u <= 0 || sink >= 1) continue;
                double growth = u >= 1 ? 1 : 1 + 3.4 * Pow(u - 1, 3) + 2.4 * Pow(u - 1, 2);
                Hook(s, s.Height * growth, sink * s.Height * 1.05, age < 0.035);
                if (age < 0.3)
                    painter.Glow(s.X, -s.Height * 0.5 * growth, s.Height * 0.6 + 6, colors[10], 0.35 * (1 - age / 0.3));
                double k = Unit((age - 0.04) / 0.18) * (1 - sink);
                if (k > 0.05)
                {
                    foreach (var leaf in Collar)
                    {
                        double a = leaf.angle + leaf.side * 0.25 * (1 - k) + Sin(time * 4 + s.X) * 0.06;
                        double length = (5 + s.Width * 0.45) * leaf.size * k;
                        NatureLeaf.Draw(painter, s.X + leaf.side * s.Width * 0.5 + Cos(a) * length * 0.5,
                            -1 + Sin(a) * length * 0.5, length, 1.4 + s.Width * 0.1 * leaf.size, a, 0.35,
                            (colors[8], colors[9], colors[10], colors[11]));
                    }
                }
                painter.Glow(s.X, -2, s.Width + 6, colors[10], 0.18 * k);
            }
            if (full)
            {
                for (int i = 0; i < chipCount; i++)
                {
                    ref var c = ref rocks[i];
                    if (c.Life > 0) facets.Draw(painter, soil, c.X, c.Y, c.Size, c.Angle, shapes[i],
                        corners[i], Min(1, c.Life / 0.25));
                }
                DrawParticles(painter, false);
            }
            lights.Draw(painter);
        }

        private void Hook(Thorn s, double height, double bottom, bool white)
        {
            if (height < 1.5) return;
            double Center(double u) => s.X + s.Lean * u + s.Hook * Pow(u, 2.4);
            double Radius(double u) => s.Width / 2 * Pow(1 - u, 0.9) + 0.25;
            bool Inside(int x, int y)
            {
                double u = (bottom - (y + 0.5)) / height;
                return y < 0 && u >= 0 && u <= 1 && Abs(x + 0.5 - Center(u)) <= Radius(u);
            }

            int left = (int)Floor(s.X - s.Width - 6);
            int right = (int)Ceiling(s.X + s.Width / 2 + Abs(s.Lean) + Abs(s.Hook) + 2);
            for (int y = (int)Floor(bottom - height) - 1; y <= 0; y++)
            for (int x = left; x <= right; x++)
            {
                if (!Inside(x, y))
                {
                    if (Inside(x - 1, y) || Inside(x + 1, y) || Inside(x, y + 1) || Inside(x, y - 1))
                        painter.Dot(x, y, colors[0]);
                    continue;
                }
                if (white)
                {
                    painter.Dot(x, y, White);
                    continue;
                }
                double u = (bottom - (y + 0.5)) / height, r = Radius(u), q = (x + 0.5 - (Center(u) - r)) / (2 * r);
                int shade = q < 0 ? 4 : q < 0.16 ? 6 : q < 0.36 ? 5 : q < 0.46 ? 7 : q < 0.7 ? 4 : q < 0.86 ? 3 : 2;
                if (u > 0.86) shade = q < 0.6 ? 7 : 5;
                if (shade < 7 && shade > 2 && PixelFxRandom.At(x, (int)Floor((y + 0.5 - bottom) / 3), s.Seed) < 0.12)
                    shade--;
                painter.Dot(x, y, colors[shade]);
            }
            if (white || height <= 14) return;
            double y0 = bottom - 0.34 * height, y1 = bottom - 0.46 * height;
            if (y0 > 0) return;
            double e0 = Center(0.34) - Radius(0.34), e1 = Center(0.46) - Radius(0.46);
            double length = s.Width * 0.45, tipX = e1 - length, tipY = y1 - length * 0.7;
            painter.Triangle((e0 + 0.5, y0), (e1 + 0.5, y1), (tipX, tipY), colors[3]);
            painter.Line(e1, y1, tipX, tipY, colors[6]);
            painter.Dot(tipX, tipY, colors[7]);
            painter.Line(e0, y0 + 1, tipX + 1, tipY + 1, colors[0]);
        }
    }
}

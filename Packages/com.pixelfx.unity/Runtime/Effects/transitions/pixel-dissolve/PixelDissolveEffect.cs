using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/pixel-dissolve.js. See NOTICE.txt for MIT attribution.
    internal sealed class PixelDissolveEffect : ScreenTransition
    {
        internal const double Period = 2.2;
        private const int Cell = 20;
        private const double Blink = 0.17;
        private struct Block
        {
            internal int X, Y, Size, CornerX, CornerY;
            internal double Enter, Exit, Spin, Length;
            internal bool Shines;
        }
        private readonly Block[] blocks;
        private readonly (int Index, double U, int Direction)[] glints;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PixelDissolveEffect(timeline).Render;

        private PixelDissolveEffect(PixelFxTimeline timeline) : base(timeline)
        {
            var layout = new System.Collections.Generic.List<Block>();
            for (int row = 0; row < Height / Cell; row++)
            for (int col = 0; col < Width / Cell; col++)
            {
                double h = PixelFxRandom.At(col, row, seed);
                int n = h < 0.32 ? 1 : h < 0.74 ? 2 : 4, size = Cell / n;
                for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int x = col * Cell + i * size, y = row * Cell + j * size;
                    layout.Add(new Block
                    {
                        X = x, Y = y, Size = size,
                        Shines = full && PixelFxRandom.At(x, y, seed + 3) < (size >= 10 ? 0.32 : 0.1),
                        CornerX = x + (PixelFxRandom.At(x, y, seed + 4) < 0.5 ? 0 : size),
                        CornerY = y + (PixelFxRandom.At(x, y, seed + 5) < 0.5 ? 0 : size),
                        Spin = (PixelFxRandom.At(x, y, seed + 6) - 0.5) * 3,
                        Length = size == Cell && PixelFxRandom.At(x, y, seed + 8) < 0.45
                            ? 9 + 6 * PixelFxRandom.At(x, y, seed + 9) : 2.5 + size * 0.32
                    });
                }
            }
            blocks = layout.ToArray();
            if (full) glints = new (int, double, int)[blocks.Length];
            var order = new int[blocks.Length];
            var keys = new double[blocks.Length];
            Rank(order, keys, true);
            Rank(order, keys, false);
        }

        private void Rank(int[] order, double[] keys, bool entering)
        {
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                double x = (b.X + b.Size * 0.5) / 64, y = (b.Y + b.Size * 0.5) / 64;
                double offset = entering ? (b.Size == 20 ? 0.12 : b.Size == 5 ? -0.08 : 0)
                    : (b.Size == 20 ? -0.14 : b.Size == 5 ? 0.1 : 0);
                keys[i] = TransitionNoise.Fbm(x, y, entering ? seed : seed + 7, 3)
                    + 0.22 * PixelFxRandom.At(b.X, b.Y, entering ? seed + 1 : seed + 2) + offset;
                order[i] = i;
            }
            Array.Sort(order, (a, b) => keys[a] == keys[b] ? a.CompareTo(b) : keys[a].CompareTo(keys[b]));
            for (int i = 0; i < order.Length; i++)
            {
                double rank = (float)(i / (double)(order.Length - 1));
                if (entering) blocks[order[i]].Enter = 0.04 + rank * (0.8 - 0.04);
                else blocks[order[i]].Exit = 1.12 + rank * (1.85 - 1.12);
            }
        }

        protected override void Draw(double t)
        {
            int frame = (int)Floor(t * 15), count = 0;
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                double enter = (t - b.Enter) / Blink, exit = (t - b.Exit) / Blink;
                if (enter < 0 || exit >= 1.6) continue;
                double x = b.X + b.Size * 0.5, y = b.Y + b.Size * 0.5;
                if (exit < 0)
                {
                    if (enter >= 1) Rect(b.X, b.Y, b.Size, b.Size, ink);
                    else
                    {
                        double v = enter / 0.35 - 1;
                        double g = enter <= 0 ? 0.35 : enter < 0.35 ? 0.35 + 0.65 * (1 + 2.70158 * Pow(v, 3) + 1.70158 * Pow(v, 2)) : 1;
                        double h = b.Size * g;
                        uint rim = enter < 0.45 ? White : colors[enter < 0.6 ? 6 : enter < 0.75 ? 5 : enter < 0.9 ? 4 : 3];
                        Square(x - h / 2, y - h / 2, h, enter > 0.2, rim);
                        if (enter < 0.3 && b.Size >= 10) Mote(x - 0.5, y - 0.5, White, colors[6]);
                        painter.Glow(x, y, b.Size * 0.8 + 4, colors[5], 0.45 * (1 - enter));
                    }
                    if (b.Shines && enter > 0.15 && enter < 1.6) glints[count++] = (i, (enter - 0.15) / 1.45, 1);
                    if (full && enter < 1.4 && PixelFxRandom.At(frame, i, 9) < 0.35) Dust(b, frame, i, true);
                }
                else
                {
                    if (exit < 0.35)
                    {
                        double q = exit / 0.35;
                        Square(b.X, b.Y, b.Size, true, colors[q < 0.4 ? 4 : q < 0.75 ? 5 : 6]);
                        painter.Glow(x, y, b.Size * 0.8 + 3, colors[4], 0.35 * q);
                    }
                    else if (exit < 0.75)
                    {
                        double q = (exit - 0.35) / 0.4, h = b.Size * (1 - q * q * 0.85);
                        Square(x - h / 2, y - h / 2, h, false, q < 0.5 ? White : colors[6]);
                        painter.Glow(x, y, b.Size * 0.8 + 4, colors[5], 0.45 * (1 - q * 0.5));
                    }
                    else if (exit < 1)
                    {
                        double q = (exit - 0.75) / 0.25;
                        Mote(x - 0.5, y - 0.5, White, q < 0.5 ? colors[6] : 0);
                        painter.Glow(x, y, b.Size * 0.5 + 3, colors[5], 0.35 * (1 - q));
                    }
                    if (b.Shines && exit > 0.3) glints[count++] = (i, (exit - 0.3) / 1.3, -1);
                    if (full && exit > 0.3 && exit < 1.5 && PixelFxRandom.At(frame, i, 13) < 0.3) Dust(b, frame, i, false);
                }
            }
            for (int i = 0; i < count; i++)
            {
                var (index, u, direction) = glints[i];
                if (u <= 0 || u >= 1) continue;
                var b = blocks[index];
                double length = b.Length * Pow(Sin(PI * u), 0.7);
                Glint(b.CornerX, b.CornerY, length, b.Spin * u * direction + 0.4, colors[5], colors[4]);
                if (b.Length > 8) painter.Glow(b.CornerX, b.CornerY, 18 + length, colors[5], 0.25 * Sin(PI * u));
            }
        }

        private void Square(double left, double top, double size, bool fill, uint rim)
        {
            int x = RoundPixel(left), y = RoundPixel(top), s = Max(1, RoundPixel(size));
            if (fill) Rect(x, y, s, s, ink);
            if (s <= 2) return;
            Rect(x, y, s, 1, rim);
            Rect(x, y + s - 1, s, 1, rim);
            Rect(x, y, 1, s, rim);
            Rect(x + s - 1, y, 1, s, rim);
        }

        private void Dust(Block b, int frame, int index, bool entering)
        {
            int key = entering ? 10 : 14;
            double x = b.X + PixelFxRandom.At(frame, index, key) * (b.Size + 6) - 3;
            double y = b.Y + PixelFxRandom.At(frame, index, key + 1) * (b.Size + 6) - 3;
            uint c = PixelFxRandom.At(frame, index, key + 2) < 0.5 ? White : colors[6];
            Mote(x, y, c, PixelFxRandom.At(frame, index, entering ? 17 : 18) < 0.25 ? c : 0);
        }

        private void Mote(double x, double y, uint center, uint cross)
        {
            painter.Dot(x, y, center);
            if (cross == 0) return;
            painter.Dot(x + 1, y, cross);
            painter.Dot(x - 1, y, cross);
            painter.Dot(x, y + 1, cross);
            painter.Dot(x, y - 1, cross);
        }
    }
}

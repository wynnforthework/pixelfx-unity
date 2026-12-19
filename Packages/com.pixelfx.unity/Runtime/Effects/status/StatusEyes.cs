using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/_lib.js. Cache eye regions until the projected sprite changes.
    internal sealed class StatusEyes
    {
        internal sealed class Eye
        {
            internal int Left, Right, Top, Bottom, Count;
            internal uint Skin;
            internal readonly (int X, int Y)[] Pixels = new (int, int)[14];
        }

        private static readonly (int X, int Y)[] Neighbours =
            { (1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0) };
        private readonly Eye[] eyes = { new Eye(), new Eye() };
        private readonly uint[] swatches = new uint[84];
        private readonly int[] votes = new int[84];
        private bool[] seen = Array.Empty<bool>();
        private int[] stack = Array.Empty<int>();
        internal int Count { get; private set; }
        internal Eye this[int i] => eyes[i];

        // Actor 2 has an unmarked visor. Only use the upstream eye coordinates on its own artwork.
        private static bool Stock(StatusShape shape, bool mirror)
        {
            if (shape.Width != 24 || shape.Height != 38) return false;
            uint At(int x, int y) => shape.ColorAt(mirror ? 23 - x : x, y);
            return At(15, 9) == Hex(0xf53cd1) && At(11, 0) == Hex(0x0e0c14)
                && At(10, 2) == Hex(0xe4e6ec) && At(12, 3) == Hex(0xb6b9c3);
        }

        internal void Refresh(StatusShape shape)
        {
            Count = 0;
            if (!shape.HasBody) return;
            bool flipped = Stock(shape, true);
            if (flipped || Stock(shape, false))
            {
                for (int i = 0; i < 2; i++)
                {
                    var e = eyes[i];
                    int x = (flipped ? 8 : 13) + 2 * i;
                    e.Left = e.Right = x;
                    e.Top = 3;
                    e.Bottom = 4;
                    e.Skin = shape.ColorAt(x, 3);
                    e.Pixels[0] = (x, 3);
                    e.Pixels[1] = (x, 4);
                    e.Count = 2;
                }
                Count = 2;
                return;
            }

            int width = shape.Width, capacity = width * shape.Height;
            if (seen.Length < capacity)
            {
                seen = new bool[capacity];
                stack = new int[capacity];
            }
            else Array.Clear(seen, 0, capacity);

            bool Dark(int x, int y) => shape.Covered(x, y) && y < shape.Height * 0.4 && shape.Luma(x, y) < 0.15
                && shape.Covered(x - 1, y) && shape.Covered(x + 1, y) && shape.Covered(x, y - 1) && shape.Covered(x, y + 1);

            for (int row = 0; row < shape.Height * 0.4; row++)
            for (int col = 0; col < width; col++)
            {
                int start = row * width + col;
                if (seen[start] || !Dark(col, row)) continue;
                int pending = 1, length = 0, left = col, right = col, top = row, bottom = row;
                seen[start] = true;
                stack[0] = start;
                var candidate = candidates;
                while (pending > 0)
                {
                    int p = stack[--pending], x = p % width, y = p / width;
                    if (length < candidate.Length) candidate[length] = (x, y);
                    length++;
                    left = Min(left, x);
                    right = Max(right, x);
                    top = Min(top, y);
                    bottom = Max(bottom, y);
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + Neighbours[d].X, ny = y + Neighbours[d].Y, next = ny * width + nx;
                        if (!shape.Covered(nx, ny) || seen[next] || !(Dark(nx, ny) || shape.Luma(nx, ny) > 0.95)) continue;
                        seen[next] = true;
                        stack[pending++] = next;
                    }
                }
                if (length < 2 || length > 14 || right - left > 4 || bottom - top > 5) continue;
                uint skin = SkinColor(shape, length);
                if (skin == 0) continue;
                if (Count == 2)
                {
                    Count = 0;
                    return;
                }
                var eye = eyes[Count++];
                eye.Left = left;
                eye.Right = right;
                eye.Top = top;
                eye.Bottom = bottom;
                eye.Count = length;
                eye.Skin = skin;
                Array.Copy(candidate, eye.Pixels, length);
            }
            if (Count == 2 && eyes[0].Left > eyes[1].Left)
                (eyes[0], eyes[1]) = (eyes[1], eyes[0]);
        }

        private readonly (int X, int Y)[] candidates = new (int, int)[14];

        private uint SkinColor(StatusShape shape, int count)
        {
            int colors = 0;
            for (int i = 0; i < count; i++)
            foreach (var delta in Neighbours)
            {
                int x = candidates[i].X + delta.X, y = candidates[i].Y + delta.Y;
                double luma = shape.Luma(x, y);
                if (luma <= 0.5 || luma >= 0.95) continue;
                uint ink = shape.ColorAt(x, y);
                int j = 0;
                while (j < colors && swatches[j] != ink) j++;
                if (j == colors)
                {
                    swatches[colors++] = ink;
                    votes[j] = 0;
                }
                votes[j]++;
            }
            int best = 0;
            for (int i = 1; i < colors; i++) if (votes[i] > votes[best]) best = i;
            return colors > 0 ? swatches[best] : 0;
        }
    }
}

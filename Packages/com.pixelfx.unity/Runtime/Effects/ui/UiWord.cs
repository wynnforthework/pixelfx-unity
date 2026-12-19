using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/font.js and ui/_lib.js. See NOTICE.txt.
    internal sealed class UiWord
    {
        internal static readonly Dictionary<char, string> Big = new Dictionary<char, string>
        {
            ['A'] = ".###.|#...#|#...#|#####|#...#|#...#|#...#",
            ['B'] = "####.|#...#|#...#|####.|#...#|#...#|####.",
            ['C'] = ".###.|#...#|#....|#....|#....|#...#|.###.",
            ['D'] = "####.|#...#|#...#|#...#|#...#|#...#|####.",
            ['E'] = "#####|#....|#....|####.|#....|#....|#####",
            ['F'] = "#####|#....|#....|####.|#....|#....|#....",
            ['G'] = ".###.|#...#|#....|#.###|#...#|#...#|.####",
            ['H'] = "#...#|#...#|#...#|#####|#...#|#...#|#...#",
            ['I'] = "###|.#.|.#.|.#.|.#.|.#.|###",
            ['J'] = "..###|...#.|...#.|...#.|...#.|#..#.|.##..",
            ['K'] = "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#",
            ['L'] = "#....|#....|#....|#....|#....|#....|#####",
            ['M'] = "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#",
            ['N'] = "#...#|#...#|##..#|#.#.#|#..##|#...#|#...#",
            ['O'] = ".###.|#...#|#...#|#...#|#...#|#...#|.###.",
            ['P'] = "####.|#...#|#...#|####.|#....|#....|#....",
            ['Q'] = ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#",
            ['R'] = "####.|#...#|#...#|####.|#.#..|#..#.|#...#",
            ['S'] = ".####|#....|#....|.###.|....#|....#|####.",
            ['T'] = "#####|..#..|..#..|..#..|..#..|..#..|..#..",
            ['U'] = "#...#|#...#|#...#|#...#|#...#|#...#|.###.",
            ['V'] = "#...#|#...#|#...#|#...#|#...#|.#.#.|..#..",
            ['W'] = "#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#.",
            ['X'] = "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#",
            ['Y'] = "#...#|#...#|.#.#.|..#..|..#..|..#..|..#..",
            ['Z'] = "#####|....#|...#.|..#..|.#...|#....|#####",
            ['0'] = ".###.|#...#|#..##|#.#.#|##..#|#...#|.###.",
            ['1'] = ".#.|##.|.#.|.#.|.#.|.#.|###",
            ['2'] = ".###.|#...#|....#|...#.|..#..|.#...|#####",
            ['3'] = "#####|...#.|..#..|...#.|....#|#...#|.###.",
            ['4'] = "...#.|..##.|.#.#.|#..#.|#####|...#.|...#.",
            ['5'] = "#####|#....|####.|....#|....#|#...#|.###.",
            ['6'] = "..##.|.#...|#....|####.|#...#|#...#|.###.",
            ['7'] = "#####|....#|...#.|..#..|.#...|.#...|.#...",
            ['8'] = ".###.|#...#|#...#|.###.|#...#|#...#|.###.",
            ['9'] = ".###.|#...#|#...#|.####|....#|...#.|.##..",
            ['!'] = "#|#|#|#|#|.|#",
            ['?'] = ".###.|#...#|....#|...#.|..#..|.....|..#..",
            ['+'] = ".....|..#..|..#..|#####|..#..|..#..|.....",
            ['-'] = "....|....|....|####|....|....|....",
            ['.'] = ".|.|.|.|.|.|#",
            [','] = "..|..|..|..|..|.#|#.",
            [':'] = ".|.|#|.|.|#|.",
            ['/'] = "....#|....#|...#.|..#..|.#...|#....|#....",
            ['%'] = "##...|##..#|...#.|..#..|.#...|#..##|...##",
            ['x'] = ".....|.....|#...#|.#.#.|..#..|.#.#.|#...#",
            ['*'] = ".....|..#..|#.#.#|.###.|#.#.#|..#..|.....",
            ['\''] = "#|#|.|.|.|.|.",
            ['<'] = "...#|..#.|.#..|#...|.#..|..#.|...#",
            ['>'] = "#...|.#..|..#.|...#|..#.|.#..|#...",
            ['='] = "....|....|####|....|####|....|....",
            ['('] = "..#|.#.|#..|#..|#..|.#.|..#",
            [')'] = "#..|.#.|..#|..#|..#|.#.|#..",
            ['#'] = ".#.#.|.#.#.|#####|.#.#.|#####|.#.#.|.#.#.",
        };

        private static readonly Dictionary<char, string> Mini = new Dictionary<char, string>
        {
            ['A'] = ".#.|#.#|###|#.#|#.#",
            ['B'] = "##.|#.#|##.|#.#|##.",
            ['C'] = ".##|#..|#..|#..|.##",
            ['D'] = "##.|#.#|#.#|#.#|##.",
            ['E'] = "###|#..|##.|#..|###",
            ['F'] = "###|#..|##.|#..|#..",
            ['G'] = ".##|#..|#.#|#.#|.##",
            ['H'] = "#.#|#.#|###|#.#|#.#",
            ['I'] = "###|.#.|.#.|.#.|###",
            ['J'] = "..#|..#|..#|#.#|.#.",
            ['K'] = "#.#|#.#|##.|#.#|#.#",
            ['L'] = "#..|#..|#..|#..|###",
            ['M'] = "#.#|###|###|#.#|#.#",
            ['N'] = "##.|#.#|#.#|#.#|#.#",
            ['O'] = ".#.|#.#|#.#|#.#|.#.",
            ['P'] = "##.|#.#|##.|#..|#..",
            ['Q'] = ".#.|#.#|#.#|##.|.##",
            ['R'] = "##.|#.#|##.|#.#|#.#",
            ['S'] = ".##|#..|.#.|..#|##.",
            ['T'] = "###|.#.|.#.|.#.|.#.",
            ['U'] = "#.#|#.#|#.#|#.#|###",
            ['V'] = "#.#|#.#|#.#|#.#|.#.",
            ['W'] = "#.#|#.#|###|###|#.#",
            ['X'] = "#.#|#.#|.#.|#.#|#.#",
            ['Y'] = "#.#|#.#|.#.|.#.|.#.",
            ['Z'] = "###|..#|.#.|#..|###",
            ['0'] = "###|#.#|#.#|#.#|###",
            ['1'] = ".#.|##.|.#.|.#.|###",
            ['2'] = "##.|..#|.#.|#..|###",
            ['3'] = "##.|..#|.#.|..#|##.",
            ['4'] = "#.#|#.#|###|..#|..#",
            ['5'] = "###|#..|##.|..#|##.",
            ['6'] = ".##|#..|###|#.#|###",
            ['7'] = "###|..#|.#.|.#.|.#.",
            ['8'] = "###|#.#|###|#.#|###",
            ['9'] = "###|#.#|###|..#|##.",
            ['+'] = "...|.#.|###|.#.|...",
            ['-'] = "...|...|###|...|...",
            ['!'] = "#|#|#|.|#",
            ['?'] = "##.|..#|.#.|...|.#.",
            ['.'] = ".|.|.|.|#",
            [','] = "..|..|..|.#|#.",
            [':'] = ".|#|.|#|.",
            ['/'] = "..#|..#|.#.|#..|#..",
            ['%'] = "#.#|..#|.#.|#..|#.#",
            ['x'] = "...|#.#|.#.|#.#|...",
            ['*'] = "#.#|.#.|#.#|...|...",
            ['\''] = "#|#|.|.|.",
            ['('] = ".#|#.|#.|#.|.#",
            [')'] = "#.|.#|.#|.#|#.",
            ['<'] = "..#|.#.|#..|.#.|..#",
            ['>'] = "#..|.#.|..#|.#.|#..",
            ['='] = "...|###|...|###|...",
            ['_'] = "...|...|...|...|###",
            ['#'] = "#.#|###|#.#|###|#.#",
        };

        internal struct Letter
        {
            internal string Glyph;
            internal int Left, Width;
            internal double X, Y, ScaleX, ScaleY, Alpha, Flash, Slant;

            internal void Place(double x, double y, double sx, double sy, double alpha = 1, double flash = 0, double slant = 0)
            {
                X = x;
                Y = y;
                ScaleX = sx;
                ScaleY = sy;
                Alpha = alpha;
                Flash = flash;
                Slant = slant;
            }

            internal bool Has(int x, int y) => x >= 0 && x < Width && y >= 0
                && y * (Width + 1) + x < Glyph.Length && Glyph[y * (Width + 1) + x] == '#';
            internal bool Open(int x, int y) => !Has(x, y) && !Has(x - 1, y) && !Has(x + 1, y);
        }

        internal readonly Letter[] Letters;
        internal readonly int Width, Height;
        private int[] ids = new int[4096];
        private byte[] edges = new byte[4096];
        private int left, top, right, bottom, stride;

        internal UiWord(string text, bool big = false)
        {
            Height = big ? 7 : 5;
            var font = big ? Big : Mini;
            text ??= string.Empty;
            int x = 0, count = 0;
            for (int i = 0; i < text.Length; i++, count++)
                if (char.IsSurrogatePair(text, i)) i++;
            Letters = new Letter[count];
            for (int i = 0, j = 0; i < text.Length; i++, j++)
            {
                char ch = text[i];
                if (char.IsSurrogatePair(text, i)) i++;
                if (!font.TryGetValue(ch, out string glyph)) font.TryGetValue(char.ToUpperInvariant(ch), out glyph);
                int width = glyph == null ? (big ? 3 : 2) : glyph.IndexOf('|');
                Letters[j] = new Letter { Glyph = glyph, Left = x, Width = width };
                x += width + 1;
            }
            Width = Max(0, x - 1);
        }

        internal void Place(double x, double y, double scale, double alpha = 1, double flash = 0)
        {
            for (int i = 0; i < Letters.Length; i++)
                Letters[i].Place(x + Letters[i].Left * scale, y, scale, scale, alpha, flash);
        }

        private int At(int x, int y) => x < left || y < top || x >= right || y >= bottom ? 0 : ids[(y - top) * stride + x - left];

        private bool Stamp(int outline)
        {
            left = top = int.MaxValue;
            right = bottom = int.MinValue;
            foreach (var it in Letters)
            {
                if (it.Glyph == null || it.ScaleX <= 0 || it.ScaleY <= 0) continue;
                double lean = Abs(it.Slant) * Height;
                left = Min(left, (int)Floor(it.X - lean) - 1 - outline);
                top = Min(top, (int)Floor(it.Y) - 1 - outline);
                right = Max(right, (int)Ceiling(it.X + it.Width * it.ScaleX + lean) + 2 + outline);
                bottom = Max(bottom, (int)Ceiling(it.Y + Height * it.ScaleY) + 3 + outline);
            }
            if (left >= right || top >= bottom) return false;
            stride = right - left;
            int area = stride * (bottom - top);
            if (area > ids.Length)
            {
                ids = new int[area * 2];
                edges = new byte[ids.Length];
            }
            else Array.Clear(ids, 0, area);
            for (int k = 0; k < Letters.Length; k++)
            {
                var it = Letters[k];
                if (it.Glyph == null || it.ScaleX <= 0 || it.ScaleY <= 0) continue;
                double end = it.Y + Height * it.ScaleY;
                for (int y = (int)Floor(it.Y); y < Ceiling(end); y++)
                {
                    int gy = (int)Floor((y + 0.5 - it.Y) / it.ScaleY);
                    if ((uint)gy >= Height) continue;
                    int shift = (int)Floor((end - y - 0.5) / it.ScaleY * it.Slant + 0.5);
                    double ry = y + 0.5 - it.Y - gy * it.ScaleY;
                    for (int x = (int)Floor(it.X + shift) - 1; x <= Ceiling(it.X + shift + it.Width * it.ScaleX); x++)
                    {
                        double fx = x + 0.5 - it.X - shift;
                        int gx = (int)Floor(fx / it.ScaleX);
                        if (!it.Has(gx, gy)) continue;
                        int index = (y - top) * stride + x - left;
                        if ((uint)index >= area) continue;
                        ids[index] = k + 1;
                        edges[index] = (byte)((ry < 1 && it.Open(gx, gy - 1) ? 1 : 0)
                            | (ry >= it.ScaleY - 1 && it.Open(gx, gy + 1) ? 2 : 0)
                            | (fx - gx * it.ScaleX < 1 && !it.Has(gx - 1, gy) ? 4 : 0));
                    }
                }
            }
            return true;
        }

        internal void Draw(PixelPainter painter, uint[] fill, uint edge, uint under, uint outline, uint shadow = 0,
            int border = 1, double? shine = null, double? shineY = null, uint glint = White)
        {
            if (!Stamp(border)) return;
            for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
            {
                int id = At(x, y);
                if (id != 0)
                {
                    var it = Letters[id - 1];
                    double v = (y + 0.5 - it.Y) / (Height * it.ScaleY);
                    int i = Min(fill.Length - 1, Max(0, (int)Floor((1 - v) * fill.Length)));
                    byte e = edges[(y - top) * stride + x - left];
                    uint c = (e & 1) != 0 ? edge : (e & 2) != 0 ? under
                        : (e & 4) != 0 && i < fill.Length - 1 ? fill[i + 1] : fill[i];
                    if (shine.HasValue)
                    {
                        double d = Abs(x + 0.5 - (y + 0.5 - (shineY ?? top)) * 0.6 - shine.Value);
                        if (d < 1.1) c = White;
                        else if (d < 2.4) c = glint;
                    }
                    if (it.Flash > 0.6 || (it.Flash > 0.25 && v < 0.5)) c = White;
                    painter.Dot(x, y, c, it.Alpha);
                    continue;
                }
                int neighbor = 0;
                for (int dy = -border; dy <= border && neighbor == 0; dy++)
                for (int dx = -border; dx <= border && neighbor == 0; dx++)
                    if (border < 2 || Abs(dx) + Abs(dy) < 4) neighbor = At(x + dx, y + dy);
                if (neighbor != 0)
                {
                    if (outline != 0) painter.Dot(x, y, outline, Letters[neighbor - 1].Alpha);
                    continue;
                }
                if (shadow == 0) continue;
                int s = At(x - border, y - 1 - border);
                if (s == 0) s = At(x + 1 - border, y - 1 - border);
                if (s == 0) s = At(x - border, y - border);
                if (s != 0) painter.Dot(x, y, shadow, Letters[s - 1].Alpha * 0.9);
            }
        }
    }
}

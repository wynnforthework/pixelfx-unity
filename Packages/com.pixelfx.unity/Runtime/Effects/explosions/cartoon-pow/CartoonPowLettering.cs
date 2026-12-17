using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/font.js (BIG) and explosions/cartoon-pow.js. See NOTICE.txt.
    internal sealed partial class CartoonPowEffect
    {
        private const int Zoom = 3;
        private static readonly Dictionary<char, string> Font = new Dictionary<char, string>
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

        private static readonly (int X, int Y)[] Outline =
        {
            (-2, 0), (2, 0), (0, -2), (0, 2), (-1, -1), (1, -1), (-1, 1), (1, 1)
        };

        private readonly (string Glyph, int X)[] letters;

        private static (string, int)[] Layout(string word)
        {
            var result = new (string Glyph, int X)[word.Length];
            int width = 0, count = 0;
            for (int i = 0; i < word.Length; i++)
            {
                char ch = word[i];
                if (char.IsSurrogatePair(word, i)) i++;
                if (!Font.TryGetValue(ch, out string glyph)) Font.TryGetValue(char.ToUpperInvariant(ch), out glyph);
                result[count++] = (glyph, width);
                // Unknown characters occupy one space in the upstream font.
                width += ((glyph?.IndexOf('|') ?? 3) + 1) * Zoom;
            }
            int left = Round(-(width - Zoom) / 2.0);
            for (int i = 0; i < count; i++) result[i].X += left;
            return result;
        }

        private void DrawWord(int sx, int sy)
        {
            double away = Max(0, (time - Exit) / (End - Exit - 0.04));
            if (away >= 1) return;
            for (int i = 0; i < letters.Length; i++)
            {
                double u = (time - Slam - 0.04 - i * 0.05) / 0.12;
                if (u <= 0) break;
                var (glyph, offset) = letters[i];
                if (glyph == null) continue;
                double t = Min(1, u) - 1;
                double drop = 14 * (3.4 * t * t * t + 2.4 * t * t);
                int x = offset + sx, y = Round(-11 + drop - i * 1.5 + sy + away * 6);
                double alpha = 1 - away;
                // Inked extrusion, deep red sides, thick edge and finally the three-tone face.
                Stamp(glyph, x + 4, y + 4, alpha, 0, 1);
                for (int d = 3; d > 0; d--) Stamp(glyph, x + d, y + d, alpha, d == 3 ? 0 : 1);
                foreach (var edge in Outline) Stamp(glyph, x + edge.X, y + edge.Y, alpha, 0);
                Stamp(glyph, x, y, alpha, -1);
            }
        }

        private void Stamp(string glyph, int x, int y, double alpha, int colorIndex, int border = 0)
        {
            int row = 0, column = 0;
            foreach (char cell in glyph)
            {
                if (cell == '|')
                {
                    row++;
                    column = 0;
                    continue;
                }
                if (cell == '#')
                {
                    uint ink = colors[colorIndex >= 0 ? colorIndex : row < 4 ? 6 : row < 6 ? 5 : 4];
                    for (int dy = -border; dy < Zoom + border; dy++)
                    for (int dx = -border; dx < Zoom + border; dx++)
                        painter.Dot(x + column * Zoom + dx, y + row * Zoom + dy, ink, alpha);
                }
                column++;
            }
        }
    }
}

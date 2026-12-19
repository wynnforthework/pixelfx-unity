using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/_lib.js. Original 5 by 7 sigils, see NOTICE.txt.
    internal static class ArcaneSigils
    {
        private static readonly string[][] Symbols =
        {
            new[] { "..#..", ".#.#.", "#.#.#", "..#..", ".###.", "..#..", ".#.#." },
            new[] { "#...#", ".#.#.", "..#..", ".###.", "..#..", ".#.#.", "#...#" },
            new[] { "#....", "##...", "#.#..", "#..#.", "#.#..", "##...", "#...." },
            new[] { "..#..", "#.#.#", ".###.", "..#..", "..#..", ".#.#.", "#...#" },
            new[] { "#.#.#", "#.#.#", "#####", "..#..", "..#..", "..#..", ".###." },
            new[] { "#...#", "##.##", "#.#.#", "#...#", "#.#.#", "##.##", "#...#" },
            new[] { "..#..", ".#.#.", "#...#", ".#.#.", "..#..", "..#..", "..#.." },
            new[] { "#..#.", "#.#..", "##...", "#....", "##...", "#.#..", "#..#." },
        };

        internal static void Draw(PixelPainter painter, int index, double x, double y, uint color, uint edge, double alpha = 1)
        {
            var symbol = Symbols[index % Symbols.Length];
            int left = (int)Floor(x + 0.5) - 2, top = (int)Floor(y + 0.5) - 3;
            if (edge != 0)
            {
                Stamp(left + 1, top, edge);
                Stamp(left - 1, top, edge);
                Stamp(left, top + 1, edge);
                Stamp(left, top - 1, edge);
            }
            Stamp(left, top, color);

            void Stamp(int px, int py, uint ink)
            {
                for (int row = 0; row < symbol.Length; row++)
                for (int col = 0; col < symbol[row].Length; col++)
                    if (symbol[row][col] == '#') painter.Dot(px + col, py + row, ink, alpha);
            }
        }
    }
}

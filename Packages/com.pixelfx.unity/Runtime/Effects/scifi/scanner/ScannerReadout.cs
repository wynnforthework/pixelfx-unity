using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ScannerEffect
    {
        // Patch PixelFX 5294518 core/font.js MINI characters used by the scanner.
        private static readonly string[] Glyphs =
        {
            "####.##.##.####", // 0
            ".#.##..#..#.###", // 1
            "##...#.#.#..###", // 2
            "##...#.#...###.", // 3
            "#.##.####..#..#", // 4
            "####..##...###.", // 5
            ".###..####.####", // 6
            "###..#.#..#..#.", // 7
            "####.#####.####", // 8
            "####.####..###.", // 9
            "#.#..#.#.#..#.#", // %
            ".#.#.##.##.#.#.", // O
            "#.##.###.#.##.#", // K
        };
        private readonly int[] label = new int[4];

        private void DrawBrackets(double t, double spread)
        {
            bool flash = (t > Lock && t < Lock + 0.07) || (t > Done && t < Done + 0.05)
                || (t > Done + 0.12 && t < Done + 0.17);
            uint ink = flash ? White : colors[5];
            double x0 = left - 4 - spread, x1 = right + 3 + spread;
            double y0 = top - 4 - spread, y1 = bottom + 3 + spread;
            Bracket(x0, y0, 1, 1, ink);
            Bracket(x1, y0, -1, 1, ink);
            Bracket(x0, y1, 1, -1, ink);
            Bracket(x1, y1, -1, -1, ink);
        }

        private void Bracket(double x, double y, int sx, int sy, uint ink)
        {
            painter.Line(x, y, x + sx * 7, y, ink);
            painter.Line(x, y, x, y + sy * 7, ink);
            painter.Line(x + sx, y + sy, x + sx * 3, y + sy, ink, 0.6);
            painter.Dot(x, y, White);
            painter.Glow(x, y, 6, colors[4], 0.35);
        }

        private void DrawLockFlash(double progress)
        {
            double e = 3 + 10 * (1 - Pow(1 - progress, 3));
            uint ink = progress < 0.25 ? White : progress < 0.5 ? colors[6] : progress < 0.75 ? colors[5] : colors[3];
            double x0 = left - 4 - e, x1 = right + 3 + e, y0 = top - 4 - e, y1 = bottom + 3 + e;
            painter.Line(x0, y0, x1, y0, ink);
            painter.Line(x0, y1, x1, y1, ink);
            painter.Line(x0, y0, x0, y1, ink);
            painter.Line(x1, y0, x1, y1, ink);
        }

        private void DrawReadout(double t, double spread, double progress)
        {
            double lead = Clamp((t - Lock) / 0.1);
            double x = right + 3 + spread, y = top - 4 - spread;
            double px = x + 6, py = y + 2;
            painter.Line(x, y, x + (px - 1 - x) * lead, y + (py + 4 - y) * lead, colors[3]);
            if (lead < 1) return;
            painter.Line(px - 1, py + 4, px + 1, py + 4, colors[3]);
            bool ok = t > Done;
            double remaining = 1 - Clamp((t - Release) / 0.25);
            int count = 0;
            if (ok)
            {
                label[count++] = 11;
                label[count++] = 12;
            }
            else
            {
                int percent = (int)Floor(progress * 100);
                if (percent == 100) label[count++] = 1;
                if (percent >= 10) label[count++] = percent / 10 % 10;
                label[count++] = percent % 10;
                label[count++] = 10;
            }

            int tx = (int)Floor(px + 2.5), ty = (int)Floor(py + 0.5);
            int visible = (int)Ceiling(count * remaining);
            bool blink = ok && (int)Floor((t - Done) * 8) % 2 == 0 && t < Done + 0.5;
            Text(tx + 1, ty + 1, visible, colors[1]);
            Text(tx, ty, visible, blink ? White : colors[6]);
            for (int i = 0; i < 10 * remaining; i++)
            {
                bool on = (i + 1) / 10.0 <= progress + 1e-6 || ok;
                Block(tx + i * 3, ty + 13, 3, on ? (ok ? colors[6] : colors[5]) : colors[2]);
            }
            painter.Glow(px + 16, py + 6, 18, colors[4], 0.2);
        }

        private void Text(int x, int y, int count, uint ink)
        {
            for (int i = 0; i < count; i++)
            {
                string glyph = Glyphs[label[i]];
                for (int j = 0; j < glyph.Length; j++)
                    if (glyph[j] == '#') Block(x + i * 8 + j % 3 * 2, y + j / 3 * 2, 2, ink);
            }
        }

        private void Block(int x, int y, int height, uint ink)
        {
            for (int row = 0; row < height; row++)
            {
                painter.Dot(x, y + row, ink);
                painter.Dot(x + 1, y + row, ink);
            }
        }
    }
}

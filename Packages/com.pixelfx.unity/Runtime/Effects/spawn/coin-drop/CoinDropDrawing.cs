using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/coin-drop.js. See NOTICE.txt.
    internal sealed partial class CoinDropEffect
    {
        // Palette indices for the rim, raised mark and highlights. Dots are transparent.
        private static readonly string[] Face =
        {
            "..1111..", ".166541.", "16544431", "16436431",
            "15436431", "15444431", ".133331.", "..1111.."
        };
        private static readonly string[] Flat = { ".56665.", "1544431", ".13331." };

        private static double EaseOut(double k) => 1 - Pow(1 - k, 3);

        private void DrawPoof()
        {
            if (puffs != null && time < 0.85)
            {
                // Draw all bases first, then the faces, then the top-lit highlights.
                for (int layer = 0; layer < 3; layer++)
                foreach (var p in puffs)
                {
                    if (p.Life <= 0) continue;
                    double k = p.Life / p.MaxLife;
                    double r = p.Size * (0.6 + 0.6 * EaseOut(Min(1, (p.MaxLife - p.Life) / 0.2))) * Min(1, k / 0.35);
                    if (r < 0.6) continue;
                    if (layer == 0)
                        painter.SoftDisc(p.X + r * 0.15, p.Y + r * 0.2, r, smoke[1], 0.8, 0);
                    else if (layer == 1)
                        painter.SoftDisc(p.X - r * 0.06, p.Y - r * 0.08, r * 0.86, smoke[p.Y > CenterY + 2 ? 1 : 2], 0.85, 0);
                    else if (p.Y < CenterY + 2)
                        painter.SoftDisc(p.X - r * 0.28, p.Y - r * 0.34, r * 0.4, smoke[3], 0.85, 0);
                }
            }
            if (time >= 0.07) return;
            double age = time / 0.07;
            painter.Circle(0, CenterY, 8 + 2 * age, gold[6]);
            painter.Circle(0, CenterY, 6 + 2 * age, White);
            ExplosionDrawing.Flare(painter, 0, CenterY, 16 * (1 - age * 0.5), 1 - age, gold[6], gold[5]);
        }

        private void DrawCoin(in Coin coin)
        {
            if (time < coin.Born || time > coin.Exit + 0.12) return;
            double x = coin.X;
            if (time > coin.Exit)
            {
                double k = (time - coin.Exit) / 0.12;
                ExplosionDrawing.Sparkle(painter, x, -2, 5 * (1 - k), White, gold[5], 0.5);
                double radius = 2 + 5 * EaseOut(k), inner = radius - 1;
                painter.Shade(x - radius, -3 - radius, x + radius, -3 + radius,
                    (x, low: inner * inner, high: radius * radius, ink: gold[6], alpha: 1.1 - k), static (px, py, s) =>
                    {
                        double dx = px - s.x, dy = py + 3, d2 = dx * dx + dy * dy;
                        return d2 >= s.low && d2 <= s.high ? (s.ink, s.alpha) : default;
                    });
            }
            else if (coin.RestAt > 0)
            {
                double left = Floor(x + 0.5) - 3;
                for (int row = 0; row < Flat.Length; row++)
                for (int col = 0; col < Flat[row].Length; col++)
                {
                    char c = Flat[row][col];
                    if (c != '.') painter.Dot(left + col, row - 3, gold[c - '0']);
                }
                painter.Glow(x, -2, 6, gold[5], 0.25);
                double glint = ((time - coin.RestAt + coin.Glint) % 0.95) / 0.95;
                if (glint < 0.2)
                    ExplosionDrawing.Sparkle(painter, x - 1, -3, 3 * Sin(glint / 0.2 * PI), White, gold[5], 0.4);
            }
            else
            {
                double cosine = Cos(coin.Phase);
                DrawSpinning(x, coin.Y, cosine);
                painter.Glow(x, coin.Y, 8, gold[4], 0.3);
                if (Abs(cosine) > 0.96) painter.Dot(x - 1, coin.Y - 2, White);
            }
        }

        private void DrawSpinning(double x, double y, double cosine)
        {
            double scale = Abs(cosine);
            if (scale < 0.28)
            {
                for (int dy = -3; dy <= 3; dy++)
                    painter.Dot(x, y + dy, gold[Abs(dy) == 3 ? 1 : dy < 0 ? 6 : 5]);
                if (scale > 0.12)
                    for (int dy = -2; dy <= 2; dy++) painter.Dot(x + (cosine > 0 ? 1 : -1), y + dy, gold[3]);
                return;
            }
            double half = 4 * scale;
            for (int px = (int)Floor(x - half); px < x + half; px++)
            {
                int col = (int)Floor((px + 0.5 - x) / scale + 4);
                if (col < 0 || col > 7) continue;
                if (cosine < 0) col = 7 - col;
                for (int row = 0; row < Face.Length; row++)
                {
                    char c = Face[row][col];
                    if (c != '.') painter.Dot(px, Floor(y - 4 + row + 0.5), gold[c - '0']);
                }
            }
        }
    }
}

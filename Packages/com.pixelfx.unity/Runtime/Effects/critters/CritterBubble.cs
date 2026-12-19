using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/_lib.js, adapted from Sprite Fusion bubbles.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal static class CritterBubble
    {
        internal static void Draw(PixelPainter painter, double x, double y, double r, uint hi, uint lit, uint rim,
            uint shade, double alpha, double wobble = 0)
        {
            if (r < 0.9)
            {
                painter.Dot(x, y, r < 0.7 ? rim : lit, alpha);
                return;
            }
            if (r < 1.5)
            {
                double px = Floor(x), py = Floor(y);
                painter.Dot(px, py, hi, alpha);
                painter.Dot(px + 1, py, lit, alpha);
                painter.Dot(px, py + 1, rim, alpha);
                painter.Dot(px + 1, py + 1, shade, alpha);
                painter.Glow(x + 0.5, y + 0.5, 3, lit, 0.12 * alpha);
                return;
            }
            double rx = r * (1 + wobble), ry = r * (1 - wobble);
            for (int py = (int)Floor(y - ry - 1); py <= Ceiling(y + ry + 1); py++)
            for (int px = (int)Floor(x - rx - 1); px <= Ceiling(x + rx + 1); px++)
            {
                double dx = (px + 0.5 - x) / rx, dy = (py + 0.5 - y) / ry, d = Sqrt(dx * dx + dy * dy) * r;
                if (d > r + 0.5 || d <= r - 0.6) continue;
                double k = (-dx - dy) / Sqrt(2) / Max(0.01, d / r);
                painter.Dot(px, py, k > 0.45 ? lit : k < -0.55 ? shade : rim, alpha);
            }
            double hx = Floor(x - rx * 0.45 + 0.5), hy = Floor(y - ry * 0.45 + 0.5);
            painter.Dot(hx, hy, hi, alpha);
            if (r >= 2.5)
            {
                painter.Dot(hx + 1, hy, lit, alpha);
                painter.Dot(hx, hy + 1, lit, alpha);
            }
            if (r >= 2) painter.Dot(Floor(x + rx * 0.5 + 0.5), Floor(y + ry * 0.5 + 0.5), lit, alpha);
            painter.Glow(x, y, r * 2.4 + 2, rim, 0.14 * alpha);
        }
    }
}

using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/_lib.js. Shaded icons adapted from Sprite Fusion heal,
    // MIT License, copyright (c) 2026 Hugo Duprez.
    internal static class StatusIcon
    {
        internal static bool Heart(double x, double y) =>
            (x + 0.5) * (x + 0.5) + (y + 0.32) * (y + 0.32) <= 0.55 * 0.55 ||
            (x - 0.5) * (x - 0.5) + (y + 0.32) * (y + 0.32) <= 0.55 * 0.55 ||
            (y >= -0.32 && y <= 1 && Abs(x) <= 1.04 * Pow(1 - (y + 0.32) / 1.32, 0.75));

        internal static void Draw(PixelPainter painter, double x, double y, int extent, string[] bitmap,
            uint outline, uint shadow, uint body, uint highlight, double alpha = 1, double heartSize = 0)
        {
            int cx = (int)Floor(x + 0.5), cy = (int)Floor(y + 0.5);
            bool Inside(int dx, int dy)
            {
                if (heartSize > 0) return Heart((dx + 0.5) / heartSize, (dy + 0.5) / heartSize);
                int col = dx + bitmap[0].Length / 2, row = dy + bitmap.Length / 2;
                return (uint)col < bitmap[0].Length && (uint)row < bitmap.Length && bitmap[row][col] != '.';
            }

            for (int dy = -extent - 1; dy <= extent + 1; dy++)
            for (int dx = -extent - 1; dx <= extent + 1; dx++)
            {
                bool top = Inside(dx, dy - 1), left = Inside(dx - 1, dy);
                bool bottom = Inside(dx, dy + 1), right = Inside(dx + 1, dy);
                if (Inside(dx, dy))
                    painter.Dot(cx + dx, cy + dy, !top || !left ? highlight : !bottom || !right ? shadow : body, alpha);
                else if (top || left || bottom || right) painter.Dot(cx + dx, cy + dy, outline, alpha);
            }
        }
    }
}

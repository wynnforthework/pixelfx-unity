using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/_lib.js. See NOTICE.txt.
    internal static class CritterShadow
    {
        internal static void Draw(PixelPainter painter, double x, double y, double rx, double ry, uint color, double alpha)
        {
            if (rx <= 0 || ry <= 0 || alpha <= 0) return;
            for (int py = (int)Floor(y - ry); py <= Ceiling(y + ry); py++)
            for (int px = (int)Floor(x - rx); px <= Ceiling(x + rx); px++)
            {
                double dx = (px + 0.5 - x) / rx, dy = (py + 0.5 - y) / ry, d = dx * dx + dy * dy;
                if (d < 1) painter.BlendPixel(px, py, color, alpha * Pow(1 - d, 0.7));
            }
        }
    }
}

using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/_lib.js drawLeaf. See NOTICE.txt.
    internal static class NatureLeaf
    {
        internal static void Draw(PixelPainter painter, double x, double y, double length, double width,
            double angle, double flip, (uint Edge, uint Rib, uint Dark, uint Light) palette, double alpha = 1)
        {
            double cs = Cos(angle), sn = Sin(angle), tilt = Cos(flip), w = Max(0.55, Abs(tilt) * width);
            int radius = (int)Ceiling(length / 2 + 2), cx = (int)Floor(x + 0.5), cy = (int)Floor(y + 0.5);

            bool Inside(int i, int j, out double u, out double v)
            {
                u = (i + 0.5) * cs + (j + 0.5) * sn + length / 2;
                v = -(i + 0.5) * sn + (j + 0.5) * cs;
                return u >= 0 && u <= length && Abs(v) <= w * Pow(Sin(PI * u / length), 0.75);
            }

            for (int j = -radius; j <= radius; j++)
            for (int i = -radius; i <= radius; i++)
            {
                if (!Inside(i, j, out double u, out double v))
                {
                    if (Inside(i - 1, j, out _, out _) || Inside(i + 1, j, out _, out _) ||
                        Inside(i, j - 1, out _, out _) || Inside(i, j + 1, out _, out _))
                        painter.Dot(cx + i, cy + j, palette.Edge, alpha);
                    continue;
                }
                bool rib = Abs(v) < 0.5 && u > length * 0.12 && u < length * 0.88 && w > 1.2;
                uint color = rib ? palette.Rib : (v < 0) != (tilt < 0) ? palette.Light : palette.Dark;
                painter.Dot(cx + i, cy + j, color, alpha);
            }
            painter.Dot(cx - cs * (length / 2 + 1), cy - sn * (length / 2 + 1), palette.Rib, alpha);
        }
    }
}

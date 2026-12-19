using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/_lib.js. Rasterize at pixel centers.
    internal static class TransitionPolygon
    {
        internal readonly struct Point
        {
            internal readonly double X, Y;
            internal Point(double x, double y) { X = x; Y = y; }
        }

        internal static bool Span(Point[] points, int count, int row, out int left, out int right)
        {
            double low = double.PositiveInfinity, high = double.NegativeInfinity, y = row + 0.5;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                var a = points[i];
                var b = points[j];
                if ((a.Y > y) == (b.Y > y)) continue;
                double x = a.X + (y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                low = Min(low, x);
                high = Max(high, x);
            }
            left = (int)Min(ScreenTransition.Width, Max(0, Ceiling(low - 0.5)));
            right = (int)Max(-1, Min(ScreenTransition.Width - 1, Floor(high - 0.5)));
            return left <= right;
        }

        internal static void Fill(PixelPainter painter, Point[] points, int count, uint color)
        {
            double low = ScreenTransition.Height, high = -1;
            for (int i = 0; i < count; i++)
            {
                low = Min(low, points[i].Y);
                high = Max(high, points[i].Y);
            }
            int top = Max(0, (int)Ceiling(low - 0.5)), bottom = Min(ScreenTransition.Height - 1, (int)Floor(high - 0.5));
            for (int y = top; y <= bottom; y++)
            {
                if (!Span(points, count, y, out int left, out int right)) continue;
                for (int x = left; x <= right; x++) painter.Dot(x, y, color);
            }
        }
    }
}

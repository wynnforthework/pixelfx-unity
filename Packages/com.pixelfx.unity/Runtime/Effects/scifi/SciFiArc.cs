using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/shapes.js bolt and scifi/_lib.js strokeArc.
    // Adapted from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SciFiArc
    {
        private readonly (double X, double Y)[] points;

        internal int Count => points.Length;
        internal (double X, double Y) this[int index] => points[index];

        internal SciFiArc(int depth = 4) => points = new (double, double)[(1 << depth) + 1];

        internal void Build(ref PixelFxRandom rng, double x0, double y0, double x1, double y1, double jag)
        {
            // Subdivide breadth first, preserving the upstream random draw order.
            int segments = points.Length - 1;
            points[0] = (x0, y0);
            points[segments] = (x1, y1);
            for (int stride = segments; stride > 1; stride /= 2)
                for (int i = 0; i < segments; i += stride)
                {
                    var a = points[i];
                    var b = points[i + stride];
                    double offset = rng.Range(-1, 1) * jag;
                    points[i + stride / 2] = ((a.X + b.X) / 2 - (b.Y - a.Y) * offset,
                        (a.Y + b.Y) / 2 + (b.X - a.X) * offset);
                }
        }

        internal void Draw(PixelPainter painter, uint halo, uint body, uint glow, double strength, double weight)
        {
            // Stroke the whole path before switching ink so joins keep their white core.
            for (int pass = 0; pass < (strength > 0.3 ? 3 : 2); pass++)
            {
                double radius = weight * (pass == 0 ? (strength > 0.6 ? 1.6 : 1.1) : (strength > 0.6 ? 0.9 : 0.6));
                for (int i = 1; i < points.Length; i++)
                {
                    var a = points[i - 1];
                    double dx = points[i].X - a.X, dy = points[i].Y - a.Y;
                    double length = Max(1, Sqrt(dx * dx + dy * dy));
                    for (double d = 0; d <= length; d += 0.5)
                    {
                        double x = a.X + dx * d / length, y = a.Y + dy * d / length;
                        if (pass == 2) painter.Dot(x, y, PixelPainter.White);
                        else painter.Circle(x, y, radius, pass == 0 ? halo : body);
                    }
                    if (pass == 0 && i % 3 == 0) painter.Glow(a.X, a.Y, 9 * weight, glow, 0.45 * strength);
                }
            }
        }
    }
}

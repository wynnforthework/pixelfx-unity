using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal readonly struct ImpactStone
    {
        internal readonly uint Light, Body, Shade, Dust, Lip;
        internal ImpactStone(uint color)
        {
            Body = color;
            Light = Mix(Scale(color, 1.35), White, 0.08);
            Shade = Scale(color, 0.64);
            Dust = Mix(Scale(color, 1.2), Rgb(150, 140, 150), 0.3);
            Lip = Mix(Scale(color, 1.55), White, 0.12);
        }
    }

    // Rasterizers shared by the impacts derived from the upstream impacts/_lib.js.
    internal static class ImpactShapes
    {
        private static readonly uint Outline = Hex(0x1a1422);
        private static readonly double LightAngle = Atan2(-1, -1);

        internal static void DrawRock(PixelPainter painter, ImpactStone stone, double x, double y,
            double size, double life, double turn, double[] outlineRadii)
        {
            double radius = 0.75 + size * 0.8, fade = Min(1, life / 0.5);
            double cos = Cos(turn), sin = Sin(turn);
            painter.Shade(x - radius - 2, y - radius - 2, x + radius + 2, y + radius + 2,
                (X: x, Y: y, Angle: turn, OutlineRadii: outlineRadii, radius, fade, cos, sin, stone), static (px, py, s) =>
                {
                    double dx = px - s.X, dy = py - s.Y;
                    double u = dx * s.cos + dy * s.sin, v = -dx * s.sin + dy * s.cos;
                    double distance = Sqrt(u * u + v * v), angle = Atan2(v, u);
                    if (angle < 0) angle += (2 * PI);
                    var radii = s.OutlineRadii;
                    double vertex = angle / (2 * PI) * radii.Length, fraction = vertex - Floor(vertex);
                    int i = (int)vertex % radii.Length;
                    double edge = s.radius * (radii[i] * (1 - fraction) + radii[(i + 1) % radii.Length] * fraction);
                    if (distance > edge + 0.85) return default;
                    if (distance > edge) return (Outline, s.fade);
                    double lit = Cos((i + 0.5) / radii.Length * (2 * PI) + s.Angle - LightAngle);
                    if (distance < edge * 0.42) return (lit > 0.55 ? s.stone.Light : s.stone.Body, s.fade);
                    return (lit > 0.35 ? s.stone.Light : lit < -0.4 ? s.stone.Shade : s.stone.Body, s.fade);
                });
        }

        internal static void DrawStar(PixelPainter painter, (double Angle, double Length, double Width)[] rays,
            double y, double scale, double thickness, uint rim, uint body, uint inner, uint core, double heart, double x = 0)
        {
            // Draw the rim of every ray before the body or core so intersecting rays stay bright.
            for (int pass = 0; pass < 3; pass++)
            foreach (var ray in rays)
            {
                double cos = Cos(ray.Angle), sin = Sin(ray.Angle), length = ray.Length * scale;
                double end = pass == 2 ? length * 0.55 : length;
                for (double d = 0; d <= end; d += 0.5)
                {
                    double width = ray.Width * thickness * (1 - d / length) * Min(1, 0.5 + d / 3);
                    double halfWidth = pass == 0 ? width + 0.8 : pass == 1 ? width : width * 0.45;
                    uint color = pass == 0 ? rim : pass == 2 ? core : d < length * 0.35 ? inner : body;
                    for (double offset = -halfWidth; offset <= halfWidth; offset += 0.5)
                        painter.Dot(x + cos * d - sin * offset, y + sin * d + cos * offset, color);
                }
            }
            double radius = heart * scale * Sqrt(thickness);
            painter.Circle(x, y, radius + 0.8, inner);
            painter.Circle(x, y, radius, core);
        }

        internal static void DrawBrokenRing(PixelPainter painter, (double Angle, double Gap, double Drift, double Width)[] arcs,
            double centerY, double radius, double thickness, double breakup, uint outer, uint inner, double alpha)
        {
            foreach (var arc in arcs)
            {
                double span = (2 * PI) / arcs.Length * (1 - arc.Gap * breakup) + 0.02;
                double arcRadius = radius * (1 + arc.Drift * breakup);
                int samples = Max(4, (int)Ceiling(arcRadius * span * 1.8));
                for (int i = 0; i <= samples; i++)
                {
                    double u = i / (double)samples, angle = arc.Angle + (u - 0.5) * span;
                    double halfWidth = Max(0.5, thickness * arc.Width * (1 - breakup * Pow(Abs(2 * u - 1), 1.6))) / 2;
                    double cos = Cos(angle), sin = Sin(angle);
                    for (double offset = -halfWidth; offset <= halfWidth + 0.01; offset += 0.5)
                    {
                        double y = centerY + sin * (arcRadius + offset);
                        if (y < 0) painter.Dot(cos * (arcRadius + offset), y,
                            offset > -0.26 ? outer : inner, alpha);
                    }
                }
            }
        }
    }
}

using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class HologramEffect
    {
        private static readonly (double X, double Y, double Z)[] Model = BuildModel();
        private readonly (double X, double Y, double Z)[] points = new (double, double, double)[8];
        private readonly (int A, int B, double Depth)[] edges = new (int, int, double)[18];

        private static (double, double, double)[] BuildModel()
        {
            var vertices = new (double, double, double)[8];
            vertices[0] = (0, 1.45, 0);
            vertices[1] = (0, -1.45, 0);
            for (int i = 0; i < 6; i++)
            {
                double a = i / 6.0 * Tau;
                vertices[i + 2] = (Cos(a) * 0.9, 0.12, Sin(a) * 0.9);
            }
            return vertices;
        }

        private void DrawCrystal(double phase)
        {
            double turn = phase * Tau, sin = Sin(turn), cos = Cos(turn);
            double tiltSin = Sin(0.32), tiltCos = Cos(0.32);
            for (int i = 0; i < Model.Length; i++)
            {
                var (x, y, z) = Model[i];
                double horizontal = x * cos + z * sin, depth = -x * sin + z * cos;
                points[i] = (cx + horizontal * Radius, cy - (y * tiltCos - depth * tiltSin) * Radius,
                    y * tiltSin + depth * tiltCos);
            }
            scanY = cy + Radius * 1.5 - Radius * 3 * ((phase * 2 % 1) / 0.8);
            for (int i = 0; i < 6; i++)
            {
                int a = i + 2, b = (i + 1) % 6 + 2;
                DrawFace(0, a, b);
                DrawFace(1, b, a);
                InsertEdge(3 * i, 0, a);
                InsertEdge(3 * i + 1, 1, a);
                InsertEdge(3 * i + 2, a, b);
            }
            foreach (var edge in edges) DrawEdge(edge.A, edge.B, edge.Depth);
            foreach (var point in points)
            {
                if (point.Z < -0.15) continue;
                Put(point.X, point.Y, White);
                painter.Glow(point.X, point.Y, 4, colors[5], 0.3);
            }

            // The data ring belongs to the projected model. Its far arc is dimmer.
            for (int i = 0; i < 64; i++)
            {
                if (i / 3 % 3 == 2) continue;
                double angle = i / 64.0 * Tau + turn * 2, depth = Sin(angle);
                uint ink = depth > 0 ? (i % 9 == 0 ? White : colors[5]) : colors[3];
                Put(cx + Cos(angle) * (Radius + 9), cy + 3 + depth * 4, ink, depth > 0 ? 1 : 0.6);
            }
        }

        private void DrawFace(int i, int j, int k)
        {
            var a = points[i];
            var b = points[j];
            var c = points[k];
            if ((b.X - a.X) * (c.Y - a.Y) >= (b.Y - a.Y) * (c.X - a.X)) return;
            double shade = 0.3 + 0.7 * ((a.Z + b.Z + c.Z) / 3 + 0.5);
            uint ink = shade > 0.6 ? colors[4] : colors[3];
            painter.Shade(Min(a.X, Min(b.X, c.X)), Min(a.Y, Min(b.Y, c.Y)),
                Max(a.X, Max(b.X, c.X)), Max(a.Y, Max(b.Y, c.Y)),
                (A: a, B: b, C: c, Ink: ink, Hot: colors[6], Scan: scanY, Flicker: flicker),
                static (x, y, face) =>
                {
                    int row = (int)Floor(y);
                    double distance = Abs(y - face.Scan);
                    if (distance >= 1.5 && (row % 3 != 0 || (face.Flicker && (row & 1) != 0))) return default;
                    bool inside = Crosses(x, y, face.A, face.C) ^ Crosses(x, y, face.B, face.A)
                        ^ Crosses(x, y, face.C, face.B);
                    return inside ? (distance < 2 ? face.Hot : face.Ink, 1) : default;
                });
        }

        private static bool Crosses(double x, double y, (double X, double Y, double Z) a,
            (double X, double Y, double Z) b) =>
            (a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X;

        // Preserve source order at equal depths without allocating a sort buffer each frame.
        private void InsertEdge(int index, int a, int b)
        {
            double depth = (points[a].Z + points[b].Z) / 2;
            while (index > 0 && edges[index - 1].Depth > depth)
            {
                edges[index] = edges[index - 1];
                index--;
            }
            edges[index] = (a, b, depth);
        }

        private void DrawEdge(int i, int j, double depth)
        {
            var a = points[i];
            var b = points[j];
            double dx = b.X - a.X, dy = b.Y - a.Y, length = Sqrt(dx * dx + dy * dy);
            for (double d = 0; d <= length; d += 0.5)
            {
                double f = d / length, x = a.X + dx * f, y = a.Y + dy * f;
                bool hot = Abs(y - scanY) < 1.5;
                if (depth < -0.15) Put(x, y, hot ? colors[5] : colors[3], 0.7);
                else Put(x, y, hot ? White : depth > 0.4 ? colors[6] : colors[5]);
            }
        }
    }
}

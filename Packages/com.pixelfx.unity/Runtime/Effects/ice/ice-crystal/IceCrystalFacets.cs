using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class IceCrystalEffect
    {
        private const int Sides = 6, Top = 2 * Sides, Bottom = Top + 1, VertexCount = Bottom + 1;
        private const double Radius = 8, Tilt = 0.28;
        private static readonly double CosTilt = Cos(Tilt), SinTilt = Sin(Tilt);
        private static readonly (double X, double Y, double Z) Light = Normalize(-0.55, -0.75, -0.45);
        private static readonly (double X, double Y, double Z) HalfVector = Normalize(Light.X, Light.Y, Light.Z - 1);

        private struct Face
        {
            internal int A, B, C, D;
            internal double Lit, Spec, X, Y;
        }

        private readonly (double X, double Y, double Z)[] vertices = new (double, double, double)[VertexCount];
        private readonly Face[] faces = new Face[Sides * 3];
        private int faceCount, visible;
        private readonly (double X, double Y)[] sorted = new (double, double)[VertexCount];
        private readonly (double X, double Y)[] hull = new (double, double)[2 * VertexCount];

        private static (double X, double Y, double Z) Normalize(double x, double y, double z)
        {
            double length = Sqrt(x * x + y * y + z * z);
            return (x / length, y / length, z / length);
        }

        private static (double X, double Y, double Z) Project(double x, double y, double z) =>
            (x, y * CosTilt - z * SinTilt, y * SinTilt + z * CosTilt);

        private void BuildFaces(double rotation)
        {
            vertices[Top] = Project(0, -Radius * 2.2, 0);
            vertices[Bottom] = Project(0, Radius * 1.7, 0);
            for (int i = 0; i < Sides; i++)
            {
                double angle = rotation + i * Tau / Sides;
                double x = Cos(angle) * Radius, z = Sin(angle) * Radius;
                vertices[i] = Project(x, -Radius * 0.45, z);
                vertices[i + Sides] = Project(x, Radius * 0.45, z);
            }

            faceCount = visible = 0;
            for (int i = 0; i < Sides; i++)
            {
                int j = (i + 1) % Sides;
                AddFace(Top, j, i);
                AddFace(i, j, j + Sides, i + Sides);
                AddFace(i + Sides, j + Sides, Bottom);
            }
        }

        private void AddFace(int a, int b, int c, int d = -1)
        {
            var p = vertices[a];
            var q = vertices[b];
            var r = vertices[c];
            double ux = q.X - p.X, uy = q.Y - p.Y, uz = q.Z - p.Z;
            double vx = r.X - p.X, vy = r.Y - p.Y, vz = r.Z - p.Z;
            var n = Normalize(uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx);
            // The prism is centered at the origin. Orient the normal outward before culling.
            if (n.X * p.X + n.Y * p.Y + n.Z * p.Z < 0) n = (-n.X, -n.Y, -n.Z);
            if (n.Z >= -0.02) return;

            visible |= (1 << a) | (1 << b) | (1 << c);
            double x = p.X + q.X + r.X, y = p.Y + q.Y + r.Y;
            if (d >= 0)
            {
                visible |= 1 << d;
                x += vertices[d].X;
                y += vertices[d].Y;
            }
            int count = d < 0 ? 3 : 4;
            faces[faceCount++] = new Face
            {
                A = a, B = b, C = c, D = d, X = x / count, Y = y / count,
                Lit = Max(0, n.X * Light.X + n.Y * Light.Y + n.Z * Light.Z),
                Spec = Max(0, n.X * HalfVector.X + n.Y * HalfVector.Y + n.Z * HalfVector.Z),
            };
        }

        private void DrawCrystal(double phase, double y)
        {
            // One sixth of a turn brings the next identical facet into place.
            BuildFaces(Tau / Sides * phase);
            DrawRim(y);
            for (int i = 0; i < faceCount; i++)
            {
                var face = faces[i];
                uint fill = face.Spec > 0.985 ? White : colors[Min(7, (int)Floor(1.5 + Pow(face.Lit, 1.4) * 6.6))];
                var a = Point(face.A, y);
                var c = Point(face.C, y);
                painter.Triangle(a, Point(face.B, y), c, fill);
                if (face.D >= 0) painter.Triangle(a, c, Point(face.D, y), fill);
            }

            // Both adjacent faces draw their shared edge in source order.
            for (int i = 0; i < faceCount; i++)
            {
                var face = faces[i];
                uint edge = colors[face.Lit > 0.6 ? 7 : face.Lit > 0.3 ? 6 : 4];
                Edge(face.A, face.B, y, edge);
                Edge(face.B, face.C, y, edge);
                if (face.D < 0) Edge(face.C, face.A, y, edge);
                else
                {
                    Edge(face.C, face.D, y, edge);
                    Edge(face.D, face.A, y, edge);
                }
            }

            for (int i = 0; i < faceCount; i++)
            {
                var face = faces[i];
                if (face.Spec > 0.96)
                    ExplosionDrawing.Sparkle(painter, face.X, face.Y + y, 2 + (face.Spec - 0.96) * 150, colors[6], colors[4], 0.5);
            }
            double flash = phase * 2 % 1;
            if (flash < 0.12)
                ExplosionDrawing.Sparkle(painter, 0, y + vertices[Top].Y, 5 * Sin(flash / 0.12 * PI), colors[6], colors[4], 0.6);
        }

        private (double X, double Y) Point(int i, double y) => (vertices[i].X, vertices[i].Y + y);

        private void Edge(int i, int j, double y, uint ink) =>
            painter.Line(vertices[i].X, vertices[i].Y + y, vertices[j].X, vertices[j].Y + y, ink);

        private void DrawRim(double y)
        {
            // Sort only vertices used by visible faces, then build both halves of the convex hull.
            int count = 0;
            for (int i = 0; i < VertexCount; i++)
            {
                if ((visible & (1 << i)) == 0) continue;
                var p = Point(i, 0);
                int j = count++;
                while (j > 0 && sorted[j - 1].CompareTo(p) > 0)
                {
                    sorted[j] = sorted[j - 1];
                    j--;
                }
                sorted[j] = p;
            }
            int length = 0;
            for (int i = 0; i < count; i++) AppendPoint(sorted[i], 0, ref length);
            int last = length - 1;
            for (int i = count - 2; i >= 0; i--) AppendPoint(sorted[i], last, ref length);
            length--; // Omit the repeated starting point.

            double mx = 0, my = 0;
            for (int i = 0; i < length; i++)
            {
                mx += hull[i].X;
                my += hull[i].Y;
            }
            mx /= length;
            my /= length;
            for (int i = 0; i < length; i++)
            {
                var p = hull[i];
                double dx = p.X - mx, dy = p.Y - my, d = Sqrt(dx * dx + dy * dy);
                hull[i] = (p.X + dx / d * 1.2, p.Y + y + dy / d * 1.2);
                if (i >= 2) painter.Triangle(hull[0], hull[i - 1], hull[i], colors[1]);
            }
        }

        private void AppendPoint((double X, double Y) p, int start, ref int length)
        {
            while (length >= start + 2)
            {
                var a = hull[length - 2];
                var b = hull[length - 1];
                if ((b.X - a.X) * (p.Y - a.Y) > (b.Y - a.Y) * (p.X - a.X)) break;
                length--;
            }
            hull[length++] = p;
        }
    }
}

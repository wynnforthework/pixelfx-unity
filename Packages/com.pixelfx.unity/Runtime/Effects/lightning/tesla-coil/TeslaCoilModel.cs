using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Geometry and shading from Patch PixelFX 5294518 lightning/tesla-coil.js.
    internal sealed partial class TeslaCoilEffect
    {
        private const double RingY = -57, RingRadius = 12, TubeRadius = 3.6, Tilt = 0.45;
        private static readonly uint[] Iron =
        {
            Hex(0x120f18), Hex(0x1e1a27), Hex(0x2c2637), Hex(0x3f374d), Hex(0x5a5068)
        };

        private void DrawCoil(double left, double right)
        {
            // Include the extra bottom row visited by the original painter.
            painter.Shade(-13, -7, 13, 1, Iron, static (x, y, iron) =>
            {
                int edge = x < -12 ? 2 : x > 12 ? 0 : 1;
                int band = y < -6 ? 4 : y < -5 ? 3 : y > -1 ? 0 : Min(2, edge + (y < -3 ? 1 : 0));
                return (iron[band], 1);
            });
            for (int x = -10; x <= 10; x += 20)
            {
                painter.Dot(x, -4, Iron[4]);
                painter.Dot(x, -3, Iron[0]);
            }
            DrawTurn(-10.5, false);
            DrawTurn(-13.5, false);
            painter.Shade(-5, -50, 5, -11, (coil: this, left, right), static (x, y, state) =>
            {
                double nx = (x + 5.5) / 11 * 2 - 1;
                bool wire = ((int)Floor(y) & 1) == 0;
                double lit = nx < 0 ? state.left : state.right;
                if (wire && Abs(nx) > 0.75 && lit > 0.25)
                    return (state.coil.colors[lit > 0.6 ? 6 : 4], 1);
                double shade = 0.62 - 0.55 * nx - 0.35 * nx * nx + (Abs(nx + 0.35) < 0.12 ? 0.3 : 0);
                if (!wire) shade -= 0.32;
                return (state.coil.copper[Clamp((int)Floor(shade * 5 + 0.5), 0, 5)], 1);
            });
            painter.Line(-5, -51, 5, -51, Iron[3]);
            painter.Line(-4, -52, 4, -52, Iron[2]);
            DrawTurn(-10.5, true);
            DrawTurn(-13.5, true);
        }

        private void DrawTurn(double height, bool front)
        {
            for (double angle = 0; angle < Tau; angle += 0.04)
            {
                double sin = Sin(angle);
                if ((sin >= 0) != front) continue;
                double cos = Cos(angle), x = cos * 10, y = height + sin * 2.2;
                double shade = 0.5 - 0.4 * cos + (front ? 0.25 : -0.2);
                int band = (int)Floor(shade * 5 + 0.5);
                painter.Dot(x, y, copper[Clamp(band, 0, 5)]);
                painter.Dot(x, y + 1, copper[Clamp(band - 2, 0, 5)]);
            }
        }

        // The viewpoint is fixed. Cache the visible steel band and its response
        // to left and right arcs once, while keeping all palette choices live.
        private struct RingPixel
        {
            internal int X, Y, Band;
            internal double Left, Right;
        }

        private static readonly RingPixel[] Torus = BuildTorus();

        private static RingPixel[] BuildTorus()
        {
            const int x0 = -17, y0 = -68, width = 36, height = 23;
            double cosine = Sqrt(1 - Tilt * Tilt);
            var depth = new float[width * height];
            var normals = new (float X, float Y, float Z)[depth.Length];
            Array.Fill(depth, float.NegativeInfinity);
            for (int i = 0; i < 480; i++)
            {
                double phi = i / 480.0 * Tau, cp = Cos(phi), sp = Sin(phi);
                for (int j = 0; j < 96; j++)
                {
                    double psi = j / 96.0 * Tau, cs = Cos(psi), ss = Sin(psi);
                    double radius = RingRadius + TubeRadius * cs, y = TubeRadius * ss, z = radius * sp;
                    int px = (int)Floor(radius * cp) - x0;
                    int py = (int)Floor(RingY - y * cosine + z * Tilt) - y0;
                    int index = py * width + px;
                    double d = z * cosine + y * Tilt;
                    if (d <= depth[index]) continue;
                    depth[index] = (float)d;
                    normals[index] = ((float)(cs * cp), (float)ss, (float)(cs * sp));
                }
            }

            static (double X, double Y, double Z) Unit(double x, double y, double z)
            {
                double length = Sqrt(x * x + y * y + z * z);
                return (x / length, y / length, z / length);
            }
            var key = Unit(-0.55, 0.75, 0.45);
            var half = Unit(key.X, key.Y + Tilt, key.Z + cosine);
            var pixels = new RingPixel[depth.Length];
            int count = 0;
            for (int i = 0; i < depth.Length; i++)
            {
                if (float.IsNegativeInfinity(depth[i])) continue;
                int x = i % width + x0, y = i / width + y0;
                var n = normals[i];
                double diffuse = Max(0, n.X * key.X + n.Y * key.Y + n.Z * key.Z);
                double spec = Pow(Max(0, n.X * half.X + n.Y * half.Y + n.Z * half.Z), 28);
                double inner = n.X * (x + 0.5) < 0 && Abs(x + 0.5) < RingRadius ? 0.75 : 1;
                bool outline = float.IsNegativeInfinity(depth[i + width]) && n.Y < 0.3;
                int band = spec > 0.55 ? 6 : Clamp((int)Floor((0.12 + 0.8 * diffuse * inner + spec) * 5.99), 0, 5);
                pixels[count++] = new RingPixel
                {
                    X = x, Y = y, Band = outline ? 0 : band,
                    Left = outline ? 0 : Max(0, -n.X * 0.85 + n.Y * 0.25 + n.Z * 0.45),
                    Right = outline ? 0 : Max(0, n.X * 0.85 + n.Y * 0.25 + n.Z * 0.45)
                };
            }
            Array.Resize(ref pixels, count);
            return pixels;
        }

        private uint Reflect(uint ink, double light) =>
            light > 0.88 ? colors[6] : light > 0.62 ? Mix(ink, colors[5], 0.6) :
            light > 0.38 ? Mix(ink, colors[4], 0.3) : ink;

        private void DrawTorus(double left, double right)
        {
            foreach (var pixel in Torus)
            {
                uint ink = Reflect(steel[pixel.Band], pixel.Left * Min(1, left));
                painter.Dot(pixel.X, pixel.Y, Reflect(ink, pixel.Right * Min(1, right)));
            }
        }
    }
}

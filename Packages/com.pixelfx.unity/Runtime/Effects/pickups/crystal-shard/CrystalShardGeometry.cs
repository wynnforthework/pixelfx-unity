using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/crystal-shard.js. See NOTICE.txt.
    internal sealed partial class CrystalShardEffect
    {
        private const double Tilt = 0.18, Lean = 0.2;
        private static readonly (double x, double y, double z)[][] Cracks =
        {
            new (double, double, double)[] { (0.5, -9, 0.3), (-0.8, -5, 0.5), (0.6, -1, 0.2), (-0.4, 3, 0.6), (1.4, 6.5, 0.4), (2.2, 8.5, 0.6) },
            new (double, double, double)[] { (0.6, -1, 0.2), (2.4, 1.5, 1), (3.4, 4.2, 1.2) },
            new (double, double, double)[] { (-0.4, 3, 0.6), (-2, 6.5, 0.4), (-2.6, 10.5, 0.2), (-2.4, 14.5, 0.1) },
            new (double, double, double)[] { (-0.8, -5, 0.5), (-2.8, -3, 0.8) }
        };

        private static PickupGem.Plane[] BuildShard()
        {
            var planes = new PickupGem.Plane[22];
            double[] jitter = { 0, 8, -6, 4, -9, 5 }, radial = { 1, 0.86, 1.08, 0.94, 0.82, 1.04 };
            double[] lower = { 6.5, 5.5, 7, 6, 5, 6.8 };
            for (int i = 0; i < 6; i++)
            {
                double a = (i * 60 + jitter[i]) * (PI / 180), x = Cos(a), z = Sin(a), r = 4.8 * radial[i];
                double top = Atan2(13, r), bottom = Atan2(lower[i], r);
                planes[i * 3] = Roll(x, 0, z, r, 6);
                planes[i * 3 + 1] = Roll(Sin(top) * x, Cos(top), Sin(top) * z, Sin(top) * r + Cos(top) * 6, 7);
                planes[i * 3 + 2] = Roll(Sin(bottom) * x, -Cos(bottom), Sin(bottom) * z, Sin(bottom) * r + Cos(bottom) * 6, 8);
            }
            double length = PickupGem.Length(0.7, 0.62, 0.34);
            planes[18] = Roll(0.7 / length, 0.62 / length, 0.34 / length, 0.62 / length * 7.2 - 0.7 / length * 0.6, 9);
            planes[19] = Chip(-0.7, -0.25, 0.65, 4);
            planes[20] = Chip(0.75, 0.15, 0.6, 3.9);
            planes[21] = Chip(-0.55, 0.5, 0.3, 6.8);
            return planes;
        }

        private static PickupGem.Plane Chip(double x, double y, double z, double distance)
        {
            double length = PickupGem.Length(x, y, z);
            return Roll(x / length, y / length, z / length, distance, 10);
        }

        private static PickupGem.Plane Roll(double x, double y, double z, double distance, int kind) =>
            new PickupGem.Plane(x * Cos(Lean) - y * Sin(Lean), x * Sin(Lean) + y * Cos(Lean), z, distance, kind);

        private static (double x, double y) Project((double x, double y, double z) point, double spin, double cy)
        {
            double x = point.x * Cos(Lean) - point.y * Sin(Lean), y = point.x * Sin(Lean) + point.y * Cos(Lean);
            double z = x * Sin(spin) + point.z * Cos(spin);
            return (x * Cos(spin) - point.z * Sin(spin), cy - (y * Cos(Tilt) - z * Sin(Tilt)));
        }

        private void DrawCracks(double spin, double cy, double pulse)
        {
            foreach (var path in Cracks)
            for (int i = 1; i < path.Length; i++)
            {
                var a = Project(path[i - 1], spin, cy);
                var b = Project(path[i], spin, cy);
                double dx = b.x - a.x, dy = b.y - a.y;
                int steps = (int)Ceiling(Sqrt(dx * dx + dy * dy) * 2);
                for (int j = 0; j <= steps; j++)
                {
                    double t = j / (double)steps, x = a.x + dx * t, y = a.y + dy * t;
                    uint ink = shard.Layer[(int)Floor(x), (int)Floor(y)];
                    if (ink == 0 || ink == colors[0]) continue;
                    double h = Lerp(path[i - 1].y, path[i].y, t), u = ((h + 9) / 22 - pulse) / 0.14;
                    double intensity = 0.3 + Exp(-u * u);
                    painter.Dot(x, y, intensity > 0.9 ? White : colors[intensity > 0.55 ? 6 : 5]);
                    if (j % 4 == 0 && intensity > 0.5)
                        painter.Glow(x + 0.5, y + 0.5, 2 + 3 * intensity, colors[5], 0.16 * intensity);
                }
            }
        }
    }
}

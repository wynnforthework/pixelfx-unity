using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Pixel art and crack paths from Patch PixelFX 5294518 shadow/curse.js.
    internal sealed partial class CurseEffect
    {
        private const int Columns = 17, Rows = 18;

        private static readonly string[] Skull =
        {
            "......kkkkk......",
            "....kkhhhhlkk....",
            "...khhhhhhlllk...",
            "..khhhhhllllllk..",
            ".khhhhlllllllmmk.",
            ".khhhllllllllmmk.",
            "khhllllllllllmmdk",
            "khlldddllldddmmdk",
            "khleeeeelleeeeedk",
            "kleeeeeelleeeeedk",
            "kleeeeeemleeeeedk",
            "kmleeeelmmleeedkk",
            ".kmmlllmnnmlmddk.",
            "..kmmlmnnnnmddk..",
            "..kdmlllmmlmddk..",
            "...kgtgtgtgtgk...",
            "...kdgtgtgtgdk...",
            "....kkkkkkkkk....",
        };

        private static readonly double[] Cracks = BuildCracks();

        private static bool InSkull(int u, int v) => (uint)u < Columns && (uint)v < Rows && Skull[v][u] != '.';

        private static double[] BuildCracks()
        {
            var result = new double[Columns * Rows];
            System.Array.Fill(result, 1.0);
            Path((8, 1), (7, 3), (8, 5), (6, 6), (5, 7));
            Path((9, 1), (10, 3), (10, 4), (12, 6), (12, 7));
            Path((4, 3), (3, 5), (2, 6));
            Path((13, 4), (14, 6));
            return result;

            void Path(params (int X, int Y)[] points)
            {
                int length = points.Length - 1;
                for (int i = 0; i < length; i++)
                {
                    var (x, y) = points[i];
                    int dx = points[i + 1].X - x, dy = points[i + 1].Y - y;
                    int steps = Max(Abs(dx), Abs(dy));
                    for (int j = 0; j <= steps; j++)
                    {
                        int u = (int)Floor(x + (double)(dx * j) / steps + 0.5);
                        int v = (int)Floor(y + (double)(dy * j) / steps + 0.5);
                        if (result[v * Columns + u] == 1)
                            result[v * Columns + u] = (i + (double)j / steps) / length;
                    }
                }
            }
        }

        private uint BoneInk(int u, int v, bool flash, double crack)
        {
            char cell = Skull[v][u];
            if (flash) return cell == 'e' || cell == 'n' ? colors[5] : White;
            if (Cracks[v * Columns + u] < crack)
                return crack > 0.55 && (u + v) % 2 != 0 ? colors[6] : bones[0];
            switch (cell)
            {
                case 'e': case 'n': return colors[0];
                case 'h': return bones[4];
                case 'l': case 't': return bones[3];
                case 'm': return bones[2];
                case 'd': return bones[1];
                default: return bones[0];
            }
        }

        private void DrawSkull(double t)
        {
            double u = (t - Stamp) / 0.1, land = t - Stamp - 0.1;
            double scale = u < 1 ? 1.7 - 0.7 * (u * u) : 1;
            double squash = land > 0 ? 1 - 0.16 * Exp(-land * 18) * Cos(land * 40) : 1;
            double shake = Max(0, t - Crack) * 4, crack = Smooth(Crack, Break, t);
            double cx = Floor(Sin(t * 61) * shake + 0.5);
            double cy = SkullY + (land > 0 ? Floor(Sin(t * 3.4) * 1.2 + 0.5) : 0);
            double w = Columns * 0.5 * scale + 1, h = Rows * 0.5 * scale * squash + 1;
            painter.Shade(cx - w, cy - h, cx + w, cy + h,
                (effect: this, cx, cy, scale, sy: scale * squash, flash: t < Stamp + 0.067, crack),
                static (x, y, s) =>
                {
                    int col = (int)Floor((x - s.cx) / s.scale + Columns * 0.5);
                    int row = (int)Floor((y - s.cy) / s.sy + Rows * 0.5);
                    return InSkull(col, row) ? (s.effect.BoneInk(col, row, s.flash, s.crack), 1.0) : default;
                });
            double burn = Smooth(Stamp + 0.1, Stamp + 0.25, t) * (1 + 0.4 * crack);
            if (burn > 0)
            {
                EyeFire(cx - 3.5, cy + 1.5, t, burn, 0);
                EyeFire(cx + 3.5, cy + 1.5, t, burn, 1);
            }
            if (u < 1.2) ExplosionDrawing.Sparkle(painter, 0, SkullY, 14 * (1 - u / 1.2), colors[7], colors[5], 0.6);
            painter.Glow(0, SkullY, 26, colors[4], 0.25);
        }

        private void EyeFire(double x, double y, double t, double burn, int eye)
        {
            for (int i = 0; i < 2; i++)
            {
                double offset = i == 0 ? -0.6 : 0.7;
                double h = (1.5 + 3 * (0.5 + 0.5 * FireDrawing.Noise(t * 8 + offset * 3.1 + eye * 7, 4))) * burn;
                double sway = FireDrawing.Noise(t * 4 + offset * 2 + eye * 3, 8) * 1.2;
                for (double d = 1; d <= h; d += 0.5)
                {
                    double u = d / h;
                    uint ink = colors[u < 0.3 ? 7 : u < 0.6 ? 6 : u < 0.85 ? 5 : 4];
                    painter.Dot(x + offset + sway * u * u, y - d, ink, u < 0.75 ? 1 : (1 - u) * 4);
                }
            }
            painter.Dot(x, y, White);
            painter.Dot(x - 1, y, colors[6]);
            painter.Glow(x, y, 8, colors[5], 0.5 * burn);
        }

        private void ShadeBone()
        {
            // Upstream shadows use the stationary grid, even while the skull shakes.
            for (int v = 0; v < Rows; v++)
            for (int u = 0; u < Columns; u++)
                if (InSkull(u, v) && Skull[v][u] != 'e')
                    painter.AttenuateLight(u - 9, (int)SkullY + v - 9, 0.2);
        }
    }
}

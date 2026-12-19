using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/storm.js and weather/_lib.js.
    // Sprite Fusion lightning and rain, MIT, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormEffect
    {
        private void Bolt(double t, double flash)
        {
            if (t < First)
            {
                double steps = Floor((t - Lead) / (First - Lead) * 9) / 9;
                double reach = RootY + (HitY - RootY) * Pow(steps, 1.25);
                foreach (var path in channel)
                {
                    if (!full && path.Weight < 1) continue;
                    var points = path.Points;
                    for (int i = 0; i < points.Length - 1; i++)
                    {
                        var a = points[i];
                        var b = points[i + 1];
                        if (b.Y > reach) break;
                        painter.Line(a.X, a.Y, b.X, b.Y, bolt[path.Weight >= 1 ? 2 : 1]);
                        if (i % 4 == 0) painter.Glow(a.X, a.Y, 6, bolt[3], 0.22 * path.Weight);
                    }
                }
                return;
            }

            var paths = t >= Second ? restrike : channel;
            double age = t - (t >= Second ? Second : First);
            if (flash > 0)
            {
                for (int pass = 0; pass < 3; pass++)
                    foreach (var path in paths) Stroke(path, pass, flash);
            }
            else if (age < 0.5)
            {
                foreach (var point in paths[0].Points)
                    painter.Dot(point.X, point.Y, bolt[1], (1 - age / 0.5) * 0.9);
            }
        }

        private void Stroke(Path path, int pass, double k)
        {
            bool trunk = path.Weight >= 1;
            if (!trunk && (k < 0.4 || pass == 0 && path.Weight < 0.5 || !full && path.Weight < 0.55)) return;
            var points = path.Points;
            for (int i = 0; i < points.Length - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                double dx = b.X - a.X, dy = b.Y - a.Y, length = Max(1, Sqrt(dx * dx + dy * dy));
                for (double d = 0; d <= length; d += 0.5)
                {
                    double x = a.X + dx * d / length, y = a.Y + dy * d / length;
                    if (pass == 0) painter.Circle(x, y, trunk ? (k > 0.6 ? 2.3 : 1.7) : 1.2, bolt[k > 0.6 ? 2 : 1]);
                    else if (pass == 1) painter.Circle(x, y, trunk ? (k > 0.6 ? 1.4 : 0.9) : 0.6, bolt[trunk ? 4 : 3]);
                    else if (trunk)
                    {
                        painter.Dot(x, y, k > 0.3 ? White : bolt[4]);
                        if (k > 0.85) painter.Dot(x + 1, y, White);
                    }
                    else if (path.Weight > 0.4 && k > 0.6) painter.Dot(x, y, bolt[4]);
                }
                if (pass == 0 && i % 3 == 0 && (full || trunk))
                    painter.Glow(a.X, a.Y, trunk ? 18 : 8, bolt[3], (trunk ? 0.5 : 0.3) * k * path.Weight);
            }
        }

        private void Crawler(double t)
        {
            double age = t - Sheet - 0.22;
            if (age < 0 || age > 0.17) return;
            double reach = -150 + 130 * Min(1, (Floor(age * 30) + 1) / 3), k = age < 0.1 ? 1 : 0.5;
            foreach (var path in crawler)
            {
                if (!full && path.Weight < 1) continue;
                var points = path.Points;
                for (int i = 0; i < points.Length - 1; i++)
                {
                    var a = points[i];
                    var b = points[i + 1];
                    if (a.X > reach) break;
                    painter.Line(a.X, a.Y, b.X, b.Y, bolt[path.Weight >= 1 && k > 0.6 ? 4 : 3]);
                    if (path.Weight >= 1) painter.Dot(a.X, a.Y + 1, bolt[2], k);
                    if (i % 3 == 0) painter.Glow(a.X, a.Y, 10, bolt[3], 0.35 * k * path.Weight);
                }
            }
        }

        private void Strike(double t, double flash)
        {
            double age = t - First;
            if (age < 0 || age > 1.8) return;
            if (flash > 0)
            {
                if (full)
                {
                    int frame = (int)Floor(t * 30 + 0.001);
                    int index = t < Second ? frame - RoundPixel(First * 30) : frame - RoundPixel(Second * 30) + FirstFlash.Length;
                    foreach (var path in arcs[index])
                    {
                        var p = path.Points;
                        uint ink = bolt[flash > 0.6 && path.Weight > 0.5 ? 4 : 3];
                        for (int j = 0; j < p.Length - 1; j++)
                            painter.Line(p[j].X, p[j].Y, p[j + 1].X, p[j + 1].Y, ink);
                        var mid = p[p.Length / 2];
                        painter.Glow(mid.X, mid.Y, 8, bolt[3], 0.3 * flash);
                    }
                }
                painter.Circle(HitX, HitY - 1, 2 + 3 * flash, bolt[4]);
                painter.Circle(HitX, HitY - 1, 1 + 2 * flash, White);
                painter.Glow(HitX, HitY - 12, 95, bolt[2], 0.55 * flash);
                painter.Glow(HitX, HitY - 4, 40, bolt[3], 0.5 * flash);
                painter.Glow(HitX, HitY - 2, 14, White, 0.6 * flash);
            }
            if (full) particles.Draw(age);
            if (age < 1.6) painter.Glow(HitX, HitY, 16, bolt[2], 0.4 * Square(1 - age / 1.6));
        }
    }
}

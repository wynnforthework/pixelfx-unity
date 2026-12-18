using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/force-field.js and core/shapes.js forks. See NOTICE.txt.
    internal sealed partial class ForceFieldEffect
    {
        private struct CrackSegment
        {
            internal double X0, Y0, X1, Y1, Progress;
            internal bool Glow;
        }

        private List<CrackSegment> cracks;

        private void BuildCracks()
        {
            cracks = new List<CrackSegment>(144);
            var rng = new PixelFxRandom(unchecked(seed * 13 + 5));
            var path = new SciFiArc();
            var fork = new SciFiArc(3);
            for (int i = 0; i < 5; i++)
            {
                double a = i / 5.0 * Tau + rng.Range(-0.35, 0.35), length = rng.Range(0.42, 0.8);
                double lon = Heavy.Longitude, lat = Heavy.Latitude;
                path.Build(ref rng, lon, lat, lon + Cos(a) * length / Cos(lat), lat + Sin(a) * length, 0.2);
                ProjectCrack(path, 0, 1);
                int branches = (int)rng.Range(0, 3);
                for (int j = 0; j < branches; j++)
                {
                    int index = 1 + (int)rng.Range(0, path.Count - 2);
                    var start = path[index];
                    var prev = path[index - 1];
                    double angle = Atan2(start.Y - prev.Y, start.X - prev.X)
                        + (rng.Range(0, 1) < 0.5 ? -1 : 1) * 0.9 * rng.Range(0.4, 1);
                    double size = length * 0.5 * rng.Range(0.4, 1);
                    fork.Build(ref rng, start.X, start.Y, start.X + Cos(angle) * size, start.Y + Sin(angle) * size, 0.25);
                    ProjectCrack(fork, index / (double)(path.Count - 1), 0.5);
                }
            }
        }

        private void ProjectCrack(SciFiArc path, double start, double span)
        {
            // Fractures travel in angular coordinates. A fork starts when its parent reaches the branch.
            (double X, double Y, double Facing) prev = default;
            for (int i = 0; i < path.Count; i++)
            {
                var p = path[i];
                if (p.Y < 0.03 || p.Y > 1.52 || Abs(p.X) > 1.5) break;
                var next = Project(p.X, p.Y);
                if (prev.Facing >= 0.05 && next.Facing >= 0.05)
                    cracks.Add(new CrackSegment
                    {
                        X0 = prev.X, Y0 = prev.Y, X1 = next.X, Y1 = next.Y,
                        Progress = start + span * i / (path.Count - 1), Glow = i % 3 == 0
                    });
                prev = next;
            }
        }

        private void DrawCracks(double age)
        {
            double v = Clamp((age - 0.35) / (0.9 - 0.35)), fade = 1 - v * v * (3 - 2 * v), reach = Clamp(age / 0.09);
            for (int pass = age < 0.32 ? 0 : 1; pass <= 1; pass++)
            foreach (var c in cracks)
            {
                double u = c.Progress;
                if (u > reach) continue;
                double k = fade * (1.2 - u * 0.4);
                if (pass == 0)
                {
                    uint halo = age < 0.12 ? colors[6] : colors[5];
                    double alpha = k * (1 - age / 0.32);
                    for (int offset = 1; offset >= -1; offset -= 2)
                    {
                        painter.Line(c.X0 + offset, c.Y0, c.X1 + offset, c.Y1, halo, alpha);
                        painter.Line(c.X0, c.Y0 + offset, c.X1, c.Y1 + offset, halo, alpha);
                    }
                    continue;
                }
                uint ink = age < 0.12 + u * 0.08 ? White : age < 0.3 + u * 0.1 ? colors[6] : colors[5];
                painter.Line(c.X0, c.Y0, c.X1, c.Y1, ink, k);
                if (c.Glow) painter.Glow(c.X1, c.Y1, 6, colors[4], 0.35 * fade * (1 - u * 0.5));
            }
        }

        private void ScheduleParticles()
        {
            var rng = new PixelFxRandom(seed);
            Scatter(ref rng, Heavy, true);
            Scatter(ref rng, Light, false);
            for (int r = 0; r < 12; r++)
            for (int q = -14; q <= 14; q++)
            {
                if (!Glints(q, r)) continue;
                double lon = Root3 * (q + r / 2.0) / Grid, lat = 1.5 * r / (Grid * Stretch);
                var p = Project(lon, lat);
                if (p.Facing < 0.25 || lat < 0.15 || lat > 1.45 || Abs(lon) > 1.3) continue;
                particles.Star(GlintTime(q, r) + 0.03, p.X, p.Y, -3, 0.4, colors[6], 1.4 + PixelFxRandom.At(q, r, 9));
            }
        }

        private void Scatter(ref PixelFxRandom rng, Shot shot, bool heavy)
        {
            var hit = Project(shot.Longitude, shot.Latitude);
            double x = hit.X, y = hit.Y, n = heavy ? 1 : 0.55;
            for (int i = 0; i < 24 * n; i++)
            {
                double a = (heavy ? -0.9 : -0.55) + rng.Range(-0.7, 0.65), speed = rng.Range(100, 280) * (0.7 + 0.3 * n);
                particles.Spark(shot.Time + rng.Range(0, 0.02), x, y, Cos(a) * speed, Sin(a) * speed - 30, rng.Range(0.25, 0.75));
            }
            for (int i = 0; i < 7 * n; i++)
            {
                double a = -0.9 + rng.Range(-1.2, 1.2), speed = rng.Range(30, 90);
                double born = shot.Time + rng.Range(0, 0.05), life = rng.Range(0.3, 0.6);
                int choice = (int)rng.Range(0, 3);
                particles.Mote(born, x, y, Cos(a) * speed, Sin(a) * speed - 15, life,
                    colors[choice == 0 ? 5 : choice == 1 ? 6 : 4], 0.7);
            }
            for (int i = 0; i < 3 * n; i++)
                particles.Star(shot.Time + 0.04 + i * 0.07, x + rng.Range(-6, 6), y + rng.Range(-5, 5),
                    -4, rng.Range(0.3, 0.5), colors[6], rng.Range(1, 2));
            for (int i = 0; i < 3 * n; i++)
                particles.Smoke(shot.Time + 0.03 + i * 0.04, x + 2 + rng.Range(-2, 2), y - 1,
                    rng.Range(8, 22), rng.Range(-14, -4), rng.Range(0.9, 1.3), Hex(0x5b5f78), rng.Range(2.2, 3.4));
        }
    }
}

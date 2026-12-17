using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class LightningStrikeEffect
    {
        private const double Radius = 28, Tilt = 0.22, Reach = 52;
        private readonly List<Branch> tree = new List<Branch>();
        private readonly (double X, double Y)[] arc = new (double, double)[13];

        private sealed class Branch
        {
            internal bool Main;
            internal readonly List<(double X, double Y, double Distance)> Points =
                new List<(double, double, double)>();
        }

        private void BuildCracks()
        {
            for (int i = 0; i < 6; i++)
                Grow(random.Range(-1, 1), random.Range(0, 1),
                    i % 2 == 1 ? random.Range(-0.5, 0.7) : PI + random.Range(-0.7, 0.5),
                    Reach * random.Range(0.55, 1), 0, 0);
        }

        // Finish each side branch before its parent to preserve both RNG and ink order.
        private void Grow(double x, double y, double angle, double length, double distance, int depth)
        {
            var branch = new Branch { Main = depth == 0 };
            branch.Points.Add((x, y, distance));
            for (double s = 0; s < length; s += 1.5)
            {
                angle += random.Range(-0.32, 0.32);
                x += Cos(angle) * 1.5;
                y = Clamp(y + Sin(angle) * 0.45, 0, 5);
                distance += 1.5;
                branch.Points.Add((x, y, distance));
                if (depth < 2 && s > 3 && Chance(0.09))
                    Grow(x, y, angle + Side() * random.Range(0.5, 1.2),
                        (length - s) * random.Range(0.3, 0.6), distance, depth + 1);
            }
            tree.Add(branch);
        }

        private static double Smooth(double from, double to, double t)
        {
            double q = Clamp((t - from) / (to - from), 0, 1);
            return q * q * (3 - 2 * q);
        }

        private void DrawVeil()
        {
            double dark = 0.5 * Smooth(0.46, 0.66, time) * (1 - Smooth(First - 0.01, First + 0.02, time));
            if (dark <= 0.01) return;
            for (int y = -OriginY; y < Height - OriginY; y++)
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double dx = x / (double)OriginX, dy = (y + 96) / 132.0;
                double alpha = dark * (1 - Smooth(0.55, 1, Sqrt(dx * dx + dy * dy)));
                if (alpha > 0.01) painter.BlendPixel(x + 0.5, y + 0.5, Hex(0x04030a), alpha);
            }
        }

        private void DrawSigil(double charge, bool near)
        {
            double reveal = Clamp(time / 0.22, 0, 1), spin = time * 0.8, age = time - First;
            if (age > 0.45) return;
            double fade = age < 0.07 ? 1 : 1 - (age - 0.07) / 0.38;
            bool hotRing = age > 0 && age < 0.07;
            uint ink = hotRing ? White : colors[near ? (charge > 0.7 ? 6 : 5) : charge > 0.7 ? 4 : 3];
            for (int i = 0; i < 22; i++)
            {
                double a = i / 22.0 * Tau + spin;
                if ((Sin(a) >= 0) != near || Abs(((a - PI / 2) % Tau + Tau + PI) % Tau - PI) / PI > reveal) continue;
                for (int j = 0; j < 3; j++)
                {
                    double x = Cos(a + j * 0.06) * Radius, y = Sin(a + j * 0.06) * Radius * Tilt;
                    painter.Dot(x, y, ink, fade);
                    if (near) painter.Dot(x, y + 1, hotRing ? colors[6] : colors[2], fade);
                }
                if (i % 3 == 0)
                    painter.Glow(Cos(a) * Radius, Sin(a) * Radius * Tilt, 5, colors[4], 0.3 * charge * fade);
            }
            for (int j = 0; j < 4 && reveal >= 1; j++)
            {
                double a = -0.5 * spin + j * Tau / 4 + PI / 4;
                if ((Sin(a) >= 0) != near) continue;
                painter.Line(Cos(a) * (Radius - 5), Sin(a) * (Radius - 5) * Tilt,
                    Cos(a) * (Radius + 5), Sin(a) * (Radius + 5) * Tilt, hotRing ? White : near ? colors[6] : colors[4], fade);
            }
            if (time > 0.3)
                for (double a = 0; a < Tau; a += 0.09)
                    if ((Sin(a) >= 0) == near)
                        painter.Dot(Cos(a) * 14, Sin(a) * 14 * Tilt, hotRing ? White : near ? colors[4] : colors[2],
                            fade * Clamp((time - 0.3) / 0.12, 0, 1));
            if (!near || age > 0) return;
            double pulse = 0.6 + 0.4 * Sin(time * (10 + 30 * charge));
            painter.Dot(0, 0, charge > 0.5 ? White : colors[6]);
            painter.Dot(1, 0, colors[5]);
            painter.Dot(-1, 0, colors[5]);
            painter.Dot(0, -1, colors[5]);
            painter.Glow(0, -1, 10 + 10 * charge, colors[5], 0.3 + 0.4 * charge * pulse);
        }

        private static double CrackFront(double age) => Reach * (1 - Pow(1 - Clamp(age / 0.35, 0, 1), 3));

        private void DrawCracks()
        {
            double front = CrackFront(time - First), fade = 1 - Smooth(2.3, 2.95, time);
            double age = time - Strikes[struck].Start;
            double electric = age < 0.14 ? Strikes[struck].Power * (1 - age / 0.14) : 0;
            double temperature = 0;
            for (int i = 0; i <= struck; i++)
                temperature = Max(temperature, Strikes[i].Power * Pow(Clamp(1 - (time - Strikes[i].Start) / 1.6, 0, 1), 1.4));

            foreach (var branch in tree)
            foreach (var (x, y, distance) in branch.Points)
            {
                if (distance > front) break;
                double q = distance / Reach, noise = PixelFxRandom.At(Round(x * 2), Round(y * 2), 9);
                bool fresh = distance > front - 6 && front < Reach;
                double heat = temperature * (1.15 - q) * (branch.Main ? 1 : 0.8) - noise * 0.25;
                uint ink = fresh || (electric > 0.3 && noise < 0.85) ? (q < 0.5 ? White : colors[6])
                    : heat > 0.06 ? LightningImpact.HeatColor(heat) : Hex(0x1c1522);
                painter.Dot(x, y + 1, Hex(0x110c16), fade);
                painter.Dot(x, y, ink, fade);
                if (branch.Main && distance < 9) painter.Dot(x, y + 2, Hex(0x110c16), fade);
                if ((Round(distance) & 3) != 0) continue;
                if (fresh || electric > 0.3) painter.Glow(x, y, 7, colors[5], 0.4);
                else if (heat > 0.2) painter.Glow(x, y, 5, ink, 0.2 * heat);
            }
            LightningImpact.Scorch(painter, 0, 12, temperature, fade);
            if (temperature > 0) painter.Glow(0, -2, 34, LightningImpact.HeatColor(0.55), 0.3 * temperature);
        }

        private void DrawGroundArcs(int frame, double age)
        {
            var r = new PixelFxRandom(effectSeed, 91, frame);
            double reach = struck == 0 ? CrackFront(age) : Reach * Clamp(age / 0.22, 0, 1);
            foreach (var branch in tree)
            {
                if (!branch.Main || r.Range(0, 1) < 0.3) continue;
                int end = 0;
                while (end < branch.Points.Count && branch.Points[end].Distance <= reach) end++;
                int start = Max(0, end - (int)r.Range(7, 14));
                for (int i = start; i < end; i++)
                {
                    var p = branch.Points[i];
                    arc[i - start] = (p.X + r.Range(-0.6, 0.6), p.Y - 1.5 - r.Range(0, 2.5));
                }
                if (end - start < 2) continue;
                bolt.LoadTrunk(arc, end - start);
                bolt.Crackle(0.9 * (1 - age / 0.4) + 0.1, 0.35);
            }
        }
    }
}

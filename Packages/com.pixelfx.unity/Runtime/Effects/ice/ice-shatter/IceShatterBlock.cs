using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-shatter.js and ice/_lib.js.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceShatterEffect
    {
        private static readonly Point[] Front = { (-16, 0), (-16, -28), (12, -28), (12, 0) };
        private static readonly Point[] Top = { (-16, -28), (-8, -34), (20, -34), (12, -28) };
        private static readonly Point[] SideFace = { (12, 0), (12, -28), (20, -34), (20, -6) };
        private static readonly Point[] Outline = { (-16, 0), (-16, -28), (-8, -34), (20, -34), (20, -6), (12, 0) };
        private static readonly Point[] Rim = { (-17, 1), (-17, -28.5), (-8.3, -35.2), (21, -35.2), (21, -5.6), (12.5, 1) };
        private static readonly Point[] Plane = { (-16, -21), (-5, -28), (3, -13), (-16, -9) };
        private static readonly Point[] Shade = { (5, -28), (12, -28), (12, -10) };

        private struct Crack
        {
            internal Point Start, End;
            internal double From, To;
            internal bool Glow;
        }

        private readonly List<Crack> first = new List<Crack>(64), second = new List<Crack>(192);
        private readonly List<Point> veins = new List<Point>(27);
        private readonly (int X, int Y, bool Big)[] bubbles = new (int, int, bool)[5];

        private void BuildBlock()
        {
            veins.Clear();
            for (int k = 0; k < 3; k++)
            {
                double x = random.Range(-12, 8), y = random.Range(-24, -6), angle = random.Range(0, Tau);
                for (int i = 0; i < 9; i++)
                {
                    angle += random.Range(-0.6, 0.6);
                    x += Cos(angle) * 1.5;
                    y += Sin(angle) * 1.2;
                    if (x < -14 || x > 10 || y < -26 || y > -2) break;
                    veins.Add((Floor(x), Floor(y)));
                }
            }
            for (int i = 0; i < bubbles.Length; i++)
                bubbles[i] = ((int)Floor(random.Range(-12, 9)), (int)Floor(random.Range(-23, -3)), Chance(0.4));
            Fractures(first, 4, 8, -0.9, 1.9);
            Fractures(second, 6, 18, -1.3, 2.7);
        }

        private void Fractures(List<Crack> cracks, int count, int length, double direction, double spread)
        {
            cracks.Clear();
            for (int i = 0; i < count; i++)
            {
                double angle = direction + i / (double)count * spread + random.Range(-0.3, 0.3) * (spread / Tau);
                Walk(cracks, (HitX + 1, HitY), 0, angle, length, 0);
            }
        }

        // Forks draw before the path that spawned them. Keep the original random walk order on rewind.
        private void Walk(List<Crack> cracks, Point p, double distance, double angle, int length, int depth)
        {
            System.Span<Crack> path = stackalloc Crack[18];
            int steps = 0;
            for (; steps < length; steps++)
            {
                angle += random.Range(-0.55, 0.55);
                double step = random.Range(1.6, 2.6);
                Point next = (p.X + Cos(angle) * step, p.Y + Sin(angle) * step);
                if (!Inside(Outline, next.X, next.Y)) break;
                path[steps] = new Crack
                {
                    Start = p, End = next, From = distance, To = distance + step, Glow = (steps & 1) == 0
                };
                p = next;
                distance += step;
                if (depth < 2 && steps >= 1 && Chance(0.16))
                    Walk(cracks, p, distance, angle + Side() * random.Range(0.6, 1.2), (length + 1) / 2, depth + 1);
            }
            for (int i = 0; i < steps; i++) cracks.Add(path[i]);
        }

        private void DrawCracks(List<Crack> cracks, double reach, int offset)
        {
            for (int pass = 0; pass < 2; pass++)
            foreach (var line in cracks)
            {
                if (line.From >= reach) continue;
                double u = Min(1, (reach - line.From) / Max(0.01, line.To - line.From));
                double x = line.Start.X + offset, y = line.Start.Y;
                double endX = x + (line.End.X - line.Start.X) * u, endY = y + (line.End.Y - y) * u;
                if (pass == 0)
                {
                    painter.Line(x, y + 1, endX, endY + 1, colors[2]);
                    continue;
                }
                bool tip = reach - line.To < 3;
                painter.Line(x, y, endX, endY, tip ? White : colors[6]);
                if (tip || line.Glow) painter.Glow(endX, endY, tip ? 5 : 3, colors[5], tip ? 0.5 : 0.18);
            }
        }

        private void DrawBlock()
        {
            int jolt = time < Hit ? 0 : time < Hit + 0.05 ? 2 : time < Hit + 0.12 ? 1 :
                time >= Shiver && time < Flash ? (int)Floor(time * 40) % 2 : 0;
            double sweep = -40 + 70 * Clamp((time - 0.04) / (0.3 - 0.04));
            bool white = time >= Flash;
            for (int py = -36; py < 1; py++)
            for (int px = -17; px < 21; px++)
            {
                double x = px + 0.5, y = py + 0.5;
                uint ink = Inside(Rim, x, y) ? colors[0] : 0;
                if (white)
                {
                    if (Inside(Outline, x, y)) ink = White;
                }
                else if (Inside(SideFace, x, y))
                    ink = colors[x < 13.5 || (Abs(x - 16.5) < 0.6 && y < -8) ? 3 : y > (x - 12) * -0.75 - 3 ? 1 : 2];
                else if (Inside(Top, x, y))
                    ink = colors[y > -29.5 ? 7 : y < -32.5 ? 5 : PixelFxRandom.At(px + jolt, py, 3) < 0.08 ? 7 : 6];
                else if (Inside(Front, x, y)) ink = FrontInk(x, y, sweep);
                if (ink != 0) painter.Dot(px + jolt, py, ink);
            }
            if (white) return;
            foreach (var v in veins) painter.Dot(v.X + jolt, v.Y, colors[5]);
            foreach (var b in bubbles)
            {
                painter.Dot(b.X + jolt, b.Y, colors[6]);
                if (!b.Big) continue;
                painter.Dot(b.X + jolt + 1, b.Y, colors[5]);
                painter.Dot(b.X + jolt, b.Y + 1, colors[5]);
            }
            void Edge(int x, int y, int x1, int y1, uint ink) => painter.Line(x + jolt, y, x1 + jolt, y1, ink);
            Edge(-16, -28, 12, -28, White);
            Edge(-16, -28, -8, -34, colors[6]);
            Edge(-8, -34, 20, -34, colors[5]);
            Edge(12, -28, 20, -34, colors[7]);
            Edge(-16, -1, -16, -28, colors[5]);
            Edge(12, -1, 12, -28, colors[6]);
            Edge(20, -6, 20, -34, colors[3]);
            Edge(13, -1, 20, -6, colors[1]);
            if (time >= Hit) DrawCracks(first, (time - Hit) * 170, jolt);
            if (time >= Crack2) DrawCracks(second, (time - Crack2) * 200, jolt);
        }

        private uint FrontInk(double x, double y, double sweep)
        {
            double d = x + y * 0.8;
            if (Abs(d - sweep) < 1.3 && y < -6) return White;
            if (y < -9 && (Abs(d + 21) < 1.1 || Abs(d + 16.5) < 0.6)) return colors[6];
            if (((Abs(x + 7.5) < 0.5 && y < -6) || (Abs(y + 5.5) < 0.5 && x > -8)) &&
                ((int)Floor(x) + (int)Floor(y)) % 2 == 0) return colors[5];
            if (Inside(Plane, x, y)) return colors[y < -25.5 ? 6 : 5];
            if (Inside(Shade, x, y)) return colors[3];
            return colors[y < -25.5 ? 5 : y < -8 ? 4 : y < -2.5 ? 3 : 2];
        }
    }
}

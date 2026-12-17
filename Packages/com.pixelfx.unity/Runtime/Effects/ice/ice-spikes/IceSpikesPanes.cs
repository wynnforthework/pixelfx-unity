using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/_lib.js blade, splitPoly and solid Panes.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceSpikesEffect
    {
        private void DrawBlade(Blade b, int shake, double growth, bool flash, double glint)
        {
            double bx = b.X + shake, tx = b.X + b.Lean * growth + shake, ty = -b.Height * growth;
            double dx = tx - bx, length = Sqrt(dx * dx + ty * ty);
            if (length < 1.5) return;
            double ux = dx / length, uy = ty / length, half = b.Width / 2, pad = half + 2;
            uint Ink(int i) => colors[b.Back ? Max(0, i - 1) : i];
            int left = (int)Floor(Min(bx, tx) - pad), right = (int)Ceiling(Max(bx, tx) + pad);
            for (int y = (int)Floor(ty - pad); y <= 0; y++)
            for (int x = left; x <= right; x++)
            {
                double rx = x + 0.5 - bx, ry = y + 0.5;
                double u = (rx * ux + ry * uy) / length, s = -rx * uy + ry * ux;
                if (u < 0) continue;
                double span = half * (1 - Min(u, 1));
                double l = span + 0.35, r = span * (b.Jag >= 0 && u > b.Jag ? 0.55 : 1) + 0.35;
                if (u > 1 || s < -l || s > r)
                {
                    if (u < 1 + 1 / length && Max((u - 1) * length, s < -l ? -l - s : s - r) < 1)
                        painter.Dot(x, y, colors[0]);
                    continue;
                }
                if (flash) { painter.Dot(x, y, White); continue; }
                double ridge = -b.Width * 0.12 * (1 - u);
                uint ink;
                if (u > 0.88) ink = White;
                else if (Abs(s - ridge) < 0.55) ink = Ink(6);
                else if (s < ridge) ink = Ink(s + l < 1 ? 6 : (s + l) / Max(1, ridge + l) > 0.55 ? 5 : 4);
                else ink = Ink(r - s < 1.1 ? 1 : (s - ridge) / Max(1, r - ridge) > 0.5 ? 2 : 3);
                if (b.Jag >= 0 && Abs(u - b.Jag) * length < 0.8 && s > ridge) ink = Ink(6);
                else if (s < ridge && ink != Ink(6) && unchecked((x * 73856093) ^ (y * 19349663)) % 997 < 30)
                    ink = Ink(7);
                if (glint >= 0 && s <= ridge + 0.6)
                {
                    double d = Abs(u - glint) * length;
                    if (d < 0.8) ink = White;
                    else if (d < 1.8) ink = Ink(6);
                }
                painter.Dot(x, y, ink);
            }
        }

        private struct Point
        {
            internal double X, Y;
            internal Point(double x, double y) { X = x; Y = y; }
            internal Point Toward(Point tip, double u) => new Point(X + (tip.X - X) * u, Y + (tip.Y - Y) * u);
        }

        private struct Pane
        {
            internal int First, Count, HitsLeft;
            internal double X, Y, Vx, Vy, Turn, Spin, Tilt, Tumble, Lit, Ridge, Crumble, Life;
            internal bool Rest;
        }

        // Three cross sections per blade at most. Store corners locally, reusing scratch space for projection.
        private readonly List<Pane> panes = new List<Pane>(81);
        private readonly Point[] vertices = new Point[27 * 11], corners = new Point[4];
        private int vertexCount;

        private void BreakBlade(Blade b)
        {
            double ax = b.X + b.Lean - b.X, ay = -b.Height, length = Sqrt(ax * ax + ay * ay);
            double nx = -ay / length, ny = ax / length, half = b.Width / 2;
            var left = new Point(b.X - nx * half, -ny * half);
            var tip = new Point(b.X + b.Lean, ay);
            var right = new Point(b.X + nx * half, ny * half);
            // Both cuts are perpendicular to the blade, so splitPoly reduces to paired edge intersections.
            if (b.Height > 9) Cut(0.4);
            if (b.Height > 22) Cut((0.72 - 0.4) / 0.6);
            AddPane(b, left, tip, right, default, 3);
            if (full) Scatter(b.X, ax, ay, b.Height);

            void Cut(double fraction)
            {
                Point a = left.Toward(tip, fraction), d = right.Toward(tip, fraction);
                AddPane(b, left, a, d, right, 4);
                left = a;
                right = d;
            }
        }

        private void AddPane(Blade blade, Point a, Point b, Point c, Point d, int size)
        {
            double x = (a.X + b.X + c.X + d.X) / size, y = (a.Y + b.Y + c.Y + d.Y) / size;
            int first = vertexCount;
            vertices[vertexCount++] = new Point(a.X - x, a.Y - y);
            vertices[vertexCount++] = new Point(b.X - x, b.Y - y);
            vertices[vertexCount++] = new Point(c.X - x, c.Y - y);
            if (size == 4) vertices[vertexCount++] = new Point(d.X - x, d.Y - y);
            panes.Add(new Pane
            {
                First = first, Count = size, X = x, Y = y,
                Vx = random.Range(-25, 60), Vy = -random.Range(40, 130) * (0.5 + Clamp(-y / 40)),
                Spin = random.Range(-8, 8), Tilt = random.Range(-0.7, 0.7), Tumble = random.Range(-6, 6),
                Lit = blade.Back ? 0.45 : 0.75, Ridge = Atan2(-blade.Height, blade.Lean),
                HitsLeft = blade.Height > 30 ? 2 : 1, Crumble = random.Range(0.12, 0.4), Life = random.Range(1, 1.4)
            });
        }

        private double Project(Pane q)
        {
            double ca = Cos(q.Turn), sa = Sin(q.Turn), k = Cos(q.Tilt), low = double.NegativeInfinity;
            for (int j = 0; j < q.Count; j++)
            {
                var v = vertices[q.First + j];
                double y = v.Y * k;
                corners[j] = new Point(q.X + v.X * ca - y * sa, q.Y + v.X * sa + y * ca);
                low = Max(low, corners[j].Y);
            }
            return low;
        }

        private void AdvancePanes(double remaining)
        {
            for (int i = panes.Count - 1; i >= 0; i--)
            {
                var q = panes[i];
                q.Life -= Step;
                if (q.Life <= 0) { panes.RemoveAt(i); continue; }
                if (q.Rest)
                {
                    if ((q.Crumble -= Step) < 0)
                    {
                        if (full) Crumble(q.X);
                        panes.RemoveAt(i);
                        continue;
                    }
                    q.X += q.Vx * Step;
                    q.Vx -= q.Vx * 7 * Step;
                    q.Turn += q.Spin * Step;
                    q.Spin -= q.Spin * 9 * Step;
                    q.Tumble -= q.Tumble * 9 * Step;
                    q.Tilt += q.Tumble * Step;
                    q.Y -= Project(q) + 0.5;
                }
                else
                {
                    q.Vy += Gravity * 0.9 * Step;
                    q.Vx -= q.Vx * 0.6 * Step;
                    q.Vy -= q.Vy * 0.6 * Step;
                    q.X += q.Vx * Step;
                    q.Y += q.Vy * Step;
                    q.Turn += q.Spin * Step;
                    q.Tilt += q.Tumble * Step;
                    double low = Project(q);
                    if (low >= -0.5 && q.Vy > 0)
                    {
                        q.Y -= low + 0.5;
                        if (q.Vy > 70)
                        {
                            if (full && q.Vy >= 110) Land(q.X, q.Vx);
                            if (--q.HitsLeft == 0) { panes.RemoveAt(i); continue; }
                            q.Vy *= -0.3;
                            q.Vx *= 0.75;
                            q.Spin *= 0.6;
                            q.Tumble *= 0.5;
                        }
                        else { q.Rest = true; q.Vy = 0; }
                    }
                }
                q.Life = Min(q.Life, remaining);
                panes[i] = q;
            }
        }

        private void DrawPanes()
        {
            foreach (var q in panes)
            {
                Project(q);
                double alpha = Min(1, q.Life / 0.35), tilt = Cos(q.Tilt), face = Abs(tilt);
                bool flash = face > 0.97 && !q.Rest;
                double cx = 0, cy = 0;
                int top = 0;
                for (int i = 0; i < q.Count; i++)
                {
                    cx += corners[i].X;
                    cy += corners[i].Y;
                    if (corners[i].Y < corners[top].Y) top = i;
                }
                cx /= q.Count;
                cy /= q.Count;
                if (face > 0.25) DrawFace(q, tilt, flash, alpha);
                for (int i = 0; i < q.Count; i++)
                {
                    Point a = corners[i], b = corners[(i + 1) % q.Count];
                    double nx = b.Y - a.Y, ny = a.X - b.X;
                    if (nx * ((a.X + b.X) / 2 - cx) + ny * ((a.Y + b.Y) / 2 - cy) < 0) { nx = -nx; ny = -ny; }
                    double len = Sqrt(nx * nx + ny * ny);
                    double lit = len == 0 ? 0 : (-nx * 0.55 - ny * 0.84) / len;
                    painter.Line(a.X, a.Y, b.X, b.Y, colors[face < 0.25 || lit > 0.35 ? 7 : lit > -0.25 ? 6 : 1], alpha);
                }
                if (face > 0.7) painter.Dot(corners[top].X, corners[top].Y, White, alpha);
                painter.Glow(cx, cy, 5, colors[5], (flash ? 0.5 : 0.14) * alpha);
            }
        }

        private void DrawFace(Pane q, double tilt, bool flash, double alpha)
        {
            double cr = Cos(q.Ridge), sr = Sin(q.Ridge), ca = Cos(q.Turn), sa = Sin(q.Turn);
            double nx = -(cr * sa + sr * tilt * ca), ny = cr * ca - sr * tilt * sa;
            if (nx * -0.55 + ny * -0.84 < 0) { nx = -nx; ny = -ny; }
            double light = q.Lit * (0.35 + 0.65 * Abs(tilt));
            uint lit = colors[flash ? 7 : Round(3 + light * 3)], deep = colors[Round(1 + light * 2)];
            double left = q.X, right = q.X, top = q.Y, bottom = q.Y;
            for (int i = 0; i < q.Count; i++)
            {
                var v = corners[i];
                left = Min(left, v.X); right = Max(right, v.X);
                top = Min(top, v.Y); bottom = Max(bottom, v.Y);
            }
            for (int y = (int)Floor(top); y <= bottom; y++)
            for (int x = (int)Floor(left); x <= right; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                bool inside = false;
                for (int i = 0, j = q.Count - 1; i < q.Count; j = i++)
                {
                    Point a = corners[i], b = corners[j];
                    if ((a.Y > py) != (b.Y > py) && px < (b.X - a.X) * (py - a.Y) / (b.Y - a.Y) + a.X)
                        inside = !inside;
                }
                if (!inside) continue;
                double d = (px - q.X) * nx + (py - q.Y) * ny;
                painter.Dot(x, y, d > 0.6 ? lit : d > -0.6 ? colors[6] : deep, alpha);
            }
        }
    }
}

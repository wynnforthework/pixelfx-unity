using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/shatter-wipe.js. See NOTICE.txt for MIT attribution.
    internal sealed partial class ShatterWipeEffect : ScreenTransition
    {
        internal const double Period = 2.8;
        private const double Land = 0.55, Acceleration = 2 * Height / (Land * Land);
        private const double Strike = 1.32, Break = 1.62;
        private static readonly (double Time, double Speed, double Duration)[] Bounces = MakeBounces();
        private static readonly (int Offset, int Width, double Alpha)[] Reflections =
            { (0, 16, 0.05), (22, 3, 0.1), (30, 1, 0.12) };
        private readonly Pattern pattern;
        private readonly Glass glass;
        private readonly int[] falling;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ShatterWipeEffect(timeline).Render;

        private ShatterWipeEffect(PixelFxTimeline timeline) : base(timeline)
        {
            pattern = new Pattern(seed);
            glass = new Glass(seed, pattern, colors, full);
            falling = new int[pattern.Cells.Count];
        }

        private static (double, double, double)[] MakeBounces()
        {
            var result = new (double, double, double)[3];
            double t = Land, v = Acceleration * Land * 0.3;
            for (int i = 0; i < result.Length; i++)
            {
                double duration = 2 * v / Acceleration;
                result[i] = (t, v, duration);
                t += duration;
                v *= 0.3;
            }
            return result;
        }

        private static double PaneY(double t)
        {
            if (t < Land) return -Height + 0.5 * Acceleration * t * t;
            foreach (var b in Bounces)
            {
                double u = t - b.Time;
                if (t < b.Time + b.Duration) return -(b.Speed * u - 0.5 * Acceleration * (u * u));
            }
            return 0;
        }

        protected override void Draw(double seconds)
        {
            glass.Advance(seconds);
            double t = glass.Time;
            if (t < Break)
            {
                DrawPane(t);
                if (t >= Strike) DrawCracks(t);
            }
            else
            {
                int count = 0;
                var fragments = glass.Fragments;
                for (int i = 0; i < fragments.Length; i++)
                {
                    var f = fragments[i];
                    if (!f.Released) DrawShard(pattern.Cells[i], f);
                    else if (!f.Gone)
                    {
                        int j = count++;
                        while (j > 0 && fragments[falling[j - 1]].Depth < f.Depth)
                        {
                            falling[j] = falling[j - 1];
                            j--;
                        }
                        falling[j] = i;
                    }
                }
                for (int k = 0; k < count; k++)
                {
                    int index = falling[k];
                    DrawShard(pattern.Cells[index], fragments[index]);
                }
            }
            glass.Draw(painter);
        }

        private void DrawPane(double t)
        {
            double bottom = PaneY(t) + Height;
            int rows = Min(Height, (int)Floor(bottom));
            if (rows <= 0) return;
            Rect(0, 0, Width, rows, ink);
            double u = Unit((t - 0.98) / (1.22 - 0.98)), shine = 1 - u * u * (3 - 2 * u);
            if (shine <= 0) return;
            foreach (var band in Reflections)
            for (int y = 0; y < rows; y++)
            {
                double center = Width * 0.18 + band.Offset + (Height - (y - (bottom - Height))) * 0.7;
                int left = Max(0, (int)Floor(center - band.Width * 0.5));
                int right = Min(Width, (int)Ceiling(center + band.Width * 0.5));
                for (int x = left; x < right; x++) painter.BlendPixel(x, y, colors[6], band.Alpha * shine);
            }
            int stage = shine > 0.66 ? 0 : shine > 0.33 ? 1 : 2;
            Rect(0, rows - 1, Width, 1, colors[6 - stage * 2]);
            Rect(0, rows - 2, Width, 1, colors[4 - stage]);
            Rect(0, rows - 3, Width, 1, colors[Max(1, 2 - stage)]);
            double gx = Width * Unit(t / (Land + 0.25)) * 1.2 - 20;
            for (int x = 0; x < Width; x++)
            {
                double k = Max(0, 1 - Abs(x - gx) / 28);
                if (k > 0)
                {
                    painter.Dot(x, rows - 1, k > 0.5 ? White : colors[6]);
                    painter.Light(x, rows - 1, colors[6], 0.5 * k);
                }
                for (int d = 0; d < 14 && rows + d < Height; d++)
                    painter.Light(x, rows + d, colors[5], 0.3 * shine * Pow(1 - d / 14.0, 2) * (0.6 + 0.8 * k));
            }
            if (t < Land + 0.25 && gx > 0 && gx < Width)
                ExplosionDrawing.Sparkle(painter, gx, rows - 1, 6, colors[6], colors[4], 0.5);
        }

        private void DrawCracks(double t)
        {
            foreach (var c in pattern.Cracks)
            {
                if (c.Start > t) break;
                double age = t - c.Start;
                painter.Dot(c.X + 1, c.Y + 1, colors[1]);
                painter.Dot(c.X, c.Y, age < 0.04 ? White : age < 0.18 ? colors[6] : colors[5]);
                if (age < 0.3) painter.Light(c.X, c.Y, colors[5], 0.55 * (1 - age / 0.3));
            }
            double u = (t - Strike) / 0.22;
            if (u < 1)
            {
                ExplosionDrawing.Flare(painter, pattern.X, pattern.Y, 30 * Pow(1 - u, 1.5), 1 - u, colors[6], colors[5]);
                painter.Glow(pattern.X, pattern.Y, 50, White, 0.7 * (1 - u));
            }
            double flash = (t - (Break - 0.07)) / 0.07;
            if (flash <= 0) return;
            foreach (var c in pattern.Cracks)
            {
                painter.Dot(c.X, c.Y, White);
                painter.Light(c.X, c.Y, colors[6], 0.4 * flash);
            }
        }

        private void DrawShard(Cell cell, Fragment f)
        {
            var points = cell.Points;
            uint face = ink;
            bool sliver = false;
            double reflection = 0;
            if (f.Released)
            {
                double cp = Cos(f.Tilt), sp = Sin(f.Tilt), ci = Cos(f.Axis), si = Sin(f.Axis);
                double ca = Cos(f.Spin), sa = Sin(f.Spin), scale = 1 / (1 + f.Depth);
                for (int i = 0; i < points.Length; i++)
                {
                    double x = points[i].X - cell.X, y = points[i].Y - cell.Y;
                    double u = x * ci + y * si, v = (-x * si + y * ci) * cp;
                    double qx = u * ci - v * si, qy = u * si + v * ci;
                    cell.Projected[i] = new TransitionPolygon.Point(f.X + (qx * ca - qy * sa) * scale,
                        f.Y + (qx * sa + qy * ca) * scale);
                }
                points = cell.Projected;
                double nx = si * sp * ca + ci * sp * sa, ny = si * sp * sa - ci * sp * ca;
                reflection = Pow(Abs(nx * -0.42 + ny * -0.56 + cp * 0.71), 6);
                double graze = Pow(Unit(1 - Abs(cp) / 0.3), 2);
                face = Mix(Mix(ink, colors[2], 0.12 + 0.4 * reflection), colors[3], 0.55 * graze);
                sliver = Abs(cp) < 0.2;
                if (Abs(cp) * cell.Radius < 1.5) face = colors[5];
            }
            TransitionPolygon.Fill(painter, points, points.Length, face);
            double area = 0;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                area += points[j].X * points[i].Y - points[i].X * points[j].Y;
            int sign = area > 0 ? 1 : -1;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                var a = points[j];
                var b = points[i];
                double dx = b.X - a.X, dy = b.Y - a.Y, length = Length(dx, dy);
                if (length < 0.5) continue;
                double mx = dy / length * sign, my = -dx / length * sign, edge = mx * -0.6 + my * -0.8;
                if (!f.Released) painter.Line(a.X, a.Y, b.X, b.Y, colors[edge > 0 ? 5 : 4]);
                else if (edge > 0.2 || sliver)
                {
                    painter.Line(a.X - mx, a.Y - my, b.X - mx, b.Y - my, colors[4]);
                    painter.Line(a.X, a.Y, b.X, b.Y, reflection > 0.5 || sliver ? White : colors[6]);
                    painter.Glow((a.X + b.X) / 2, (a.Y + b.Y) / 2, Min(12, 4 + length * 0.3), colors[5], 0.12 + 0.3 * reflection);
                }
                else painter.Line(a.X, a.Y, b.X, b.Y, colors[edge > -0.3 ? 4 : 2]);
            }
        }
    }
}

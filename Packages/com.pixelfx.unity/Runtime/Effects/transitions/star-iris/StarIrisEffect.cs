using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/star-iris.js. See NOTICE.txt for MIT attribution.
    internal sealed class StarIrisEffect : ScreenTransition
    {
        internal const double Period = 2.2;
        private const double Close = 0.98, Open = 1.16, End = 2, Maximum = 430;
        private readonly double fx, fy;
        private readonly TransitionPolygon.Point[] points = new TransitionPolygon.Point[10];
        private readonly double[] intersections = new double[10];
        private readonly Twinkles twinkles;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new StarIrisEffect(timeline).Render;

        private StarIrisEffect(PixelFxTimeline timeline) : base(timeline)
        {
            fx = timeline.Settings.focus.x;
            fy = timeline.Settings.focus.y;
            twinkles = new Twinkles(this);
        }

        private static double Cubic(double u) => u < 0.5 ? 4 * u * u * u : 1 - Pow(-2 * u + 2, 3) / 2;

        private static (double Radius, double Angle) StarAt(double t)
        {
            if (t < Close)
            {
                double u = t / Close;
                double q = u < 0.5 ? 2 * u * u : 1 - Pow(-2 * u + 2, 2) / 2;
                return (Maximum * Pow(1 - q, 1.3), -PI / 2 + Cubic(u) * 1.6 * (2 * PI));
            }
            if (t < Open) return (0, 0);
            double v = Cubic(Unit((t - Open) / (End - Open)));
            return (Maximum * Pow(v, 1.15), -PI / 2 - v * 1.6 * (2 * PI));
        }

        protected override void Draw(double seconds)
        {
            twinkles.Advance(seconds);
            double t = twinkles.Time;
            var (r, angle) = StarAt(t);
            if (t >= Close && t < Open) Rect(0, 0, Width, Height, ink);
            else if (r < Maximum - 2)
            {
                for (int i = 0; i < points.Length; i++)
                {
                    double a = angle + i * PI / 5, radius = (i & 1) == 0 ? r : r * 0.46;
                    points[i] = new TransitionPolygon.Point(fx + Cos(a) * radius, fy + Sin(a) * radius);
                }
                DrawCover();
                for (int i = 0, j = 9; i < 10; j = i++) DrawRim(points[j], points[i]);
                for (int i = 0; i < 10; i += 2)
                {
                    var p = points[i];
                    if (p.X < 2 || p.Y < 2 || p.X > Width - 2 || p.Y > Height - 2) continue;
                    Glint(p.X, p.Y, 5 + 3 * Sin(t * 13 + i), t * 2 + i, colors[6], colors[5]);
                }
                if (r < 140) painter.Glow(fx, fy, r * 0.7 + 8, colors[5], 0.35 * (1 - r / 140));
            }
            double u = t - Close, v = t - Open;
            if (u > -0.05 && u < 0.2) Glint(fx, fy, 14 * (1 - Abs(u) / 0.2), u * 4, colors[6], colors[5]);
            if (v >= 0 && v < 0.16)
            {
                Glint(fx, fy, 18 * (1 - v / 0.16), 0.3 - v * 5, colors[6], colors[5]);
                painter.Glow(fx, fy, 50, White, 0.5 * (1 - v / 0.16));
            }
            twinkles.Draw(painter);
        }

        private void DrawCover()
        {
            // A concave star can expose several disjoint intervals on a scanline.
            for (int y = 0; y < Height; y++)
            {
                int count = 0;
                double row = y + 0.5;
                for (int i = 0, j = 9; i < 10; j = i++)
                {
                    var a = points[i];
                    var b = points[j];
                    if ((a.Y > row) == (b.Y > row)) continue;
                    double hit = a.X + (row - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                    int k = count++;
                    while (k > 0 && intersections[k - 1] > hit)
                    {
                        intersections[k] = intersections[k - 1];
                        k--;
                    }
                    intersections[k] = hit;
                }
                int x = 0;
                for (int k = 0; k + 1 < count; k += 2)
                {
                    int left = Max(0, Min(Width, RoundPixel(intersections[k])));
                    if (left > x) Rect(x, y, left - x, 1, ink);
                    x = Max(x, Min(Width, RoundPixel(intersections[k + 1])));
                }
                if (x < Width) Rect(x, y, Width - x, 1, ink);
            }
        }

        private void DrawRim(TransitionPolygon.Point a, TransitionPolygon.Point b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, length = Sqrt(dx * dx + dy * dy);
            if (length < 0.5) return;
            double ux = dx / length, uy = dy / length, nx = -uy, ny = ux;
            bool lit = nx * -0.6 + ny * -0.8 > 0.1;
            for (double s = 0; s <= length; s += 0.5)
            {
                double x = a.X + ux * s, y = a.Y + uy * s;
                if (x < -4 || y < -4 || x > Width + 4 || y > Height + 4) continue;
                for (double d = 0; d < 4; d += 0.5)
                {
                    uint color = d < 1 ? (lit ? White : colors[6]) : d < 2 ? colors[5] : d < 3 ? colors[4] : colors[3];
                    painter.Dot(x + nx * d, y + ny * d, color);
                }
                if (s % 2 == 0) painter.Light(x, y, colors[5], 0.5);
            }
        }

        private sealed class Twinkles : ExplosionParticles
        {
            private readonly StarIrisEffect iris;
            private readonly TransitionLights lights = new TransitionLights();
            private bool shut, opened;
            private double previousAngle;
            internal double Time => time;

            internal Twinkles(StarIrisEffect iris)
                : base(iris.seed, default, 0, (White, iris.colors[6], iris.colors[5], iris.colors[4]), false)
            {
                this.iris = iris;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                previousAngle = StarAt(0).Angle;
                shut = opened = false;
                lights.Reset();
            }

            protected override void Emit()
            {
                var (radius, angle) = StarAt(time);
                double spin = (angle - previousAngle) / Step;
                uint[] c = iris.colors;
                if (iris.full && radius > 2)
                {
                    for (int i = 0; i < 10; i += 2)
                    {
                        double a = angle + i * PI / 5, x = iris.fx + Cos(a) * radius, y = iris.fy + Sin(a) * radius;
                        if (x < 0 || y < 0 || x >= Width || y >= Height || !Chance(0.35)) continue;
                        double v = spin * radius * 0.25;
                        Spawn(Chance(0.6) ? Kind.Star : Kind.Mote, x, y, -Sin(a) * v + Cos(a) * 20, Cos(a) * v + Sin(a) * 20,
                            Min(random.Range(0.25, 0.55), Period - 0.05 - time), Chance(0.5) ? c[6] : c[5], random.Range(0.6, 1.8));
                    }
                }
                if (!shut && time >= Close)
                {
                    shut = true;
                    lights.Add(iris.fx, iris.fy, 60, c[5], 0.7, 0.3);
                }
                if (!opened && time >= Open)
                {
                    opened = true;
                    lights.Add(iris.fx, iris.fy, 120, c[5], 0.7, 0.4);
                    lights.Add(iris.fx, iris.fy, 40, White, 0.8, 0.12);
                    if (iris.full) for (int i = 0; i < 24; i++)
                    {
                        double a = random.Range(0, Tau), speed = random.Range(60, 200);
                        Spawn(Kind.Star, iris.fx, iris.fy, Cos(a) * speed, Sin(a) * speed,
                            random.Range(0.3, 0.6), Chance(0.5) ? White : c[6], random.Range(0.6, 2));
                    }
                }
                previousAngle = angle;
                lights.Update(Step);
            }

            internal void Draw(PixelPainter p)
            {
                DrawParticles(p);
                lights.Draw(p);
            }
        }
    }
}

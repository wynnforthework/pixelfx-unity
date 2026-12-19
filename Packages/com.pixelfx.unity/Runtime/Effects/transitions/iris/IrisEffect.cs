using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/iris.js. See NOTICE.txt for MIT attribution.
    internal sealed class IrisEffect : ScreenTransition
    {
        internal const double Period = 2.2;
        private const double Close = 0.62, Snap = 0.9, Shut = 0.99, Pop = 1.2, Open = 1.75;
        private readonly double fx, fy, outer;
        private readonly Sparks sparks;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new IrisEffect(timeline).Render;

        private IrisEffect(PixelFxTimeline timeline) : base(timeline)
        {
            fx = timeline.Settings.focus.x;
            fy = timeline.Settings.focus.y;
            double dx = Max(fx, Width - fx), dy = Max(fy, Height - fy);
            outer = Sqrt(dx * dx + dy * dy) + 7;
            sparks = new Sparks(this);
        }

        private double Radius(double t)
        {
            if (t < Close)
            {
                double u = t / Close;
                return 24 + (outer - 24) * (u < 0.5 ? 1 - 4 * u * u * u : Pow(-2 * u + 2, 3) / 2);
            }
            if (t < Snap) return 24 + Sin((t - Close) * 22) * 0.8 * (1 - (t - Close) / (Snap - Close));
            if (t < Shut)
            {
                double u = (t - Snap) / (Shut - Snap);
                return 24 * (1 - u * u * u);
            }
            return t < Pop ? 0 : outer * (1 - Pow(1 - Unit((t - Pop) / (Open - Pop)), 4));
        }

        protected override void Draw(double seconds)
        {
            sparks.Advance(seconds);
            double t = sparks.Time, r = Radius(t);
            double hot = t >= Pop ? 1 - Smooth(Pop, Open, t) : t < Snap ? 0.45 + 0.25 * Smooth(Close - 0.2, Close, t) : 0.7;
            if (t >= Shut && t < Pop) Rect(0, 0, Width, Height, ink);
            else if (t < Open + 0.05) DrawRim(r, hot, 5 + (t >= Pop ? 3 * hot : 0));
            if (r > 0 && r < 80 && t < Shut)
            {
                double k = 1 - r / 80;
                painter.Glow(fx, fy, r * 1.15 + 6, colors[5], 0.18 + 0.32 * k);
                painter.Glow(fx, fy, r * 0.6 + 3, colors[6], 0.25 * k);
            }
            if (t > 0.08 && t < Snap)
            {
                double a = -2.4 + (t - 0.08) / (Snap - 0.08) * (2 * PI);
                double x = fx + Cos(a) * (r + 1), y = fy + Sin(a) * (r + 1);
                if (x > 2 && y > 2 && x < Width - 2 && y < Height - 2)
                    Glint(x, y, 7 + 3 * Sin(t * 9), t * 3, colors[6], colors[5], 0.9);
            }
            double s = t - Shut;
            if (s > -0.06 && s < 0.22) Glint(fx, fy, 14 * (1 - Abs(s + 0.01) / 0.23), s * 4, colors[6], colors[5]);
            double u = t - Pop;
            if (u >= 0 && u < 0.18)
            {
                Glint(fx, fy, 20 * (1 - u / 0.18), 0.4 - u * 3, colors[6], colors[5]);
                painter.Glow(fx, fy, 60, White, 0.6 * (1 - u / 0.18));
            }
            sparks.Draw(painter);
        }

        private static double Smooth(double a, double b, double t)
        {
            double u = Unit((t - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        private void DrawRim(double r, double hot, double width)
        {
            for (int y = 0; y < Height; y++)
            {
                double dy = y + 0.5 - fy, half = Sqrt(Max(0, (r + width) * (r + width) - dy * dy));
                if (half <= 0)
                {
                    Rect(0, y, Width, 1, ink);
                    continue;
                }
                int left = Max(0, (int)Floor(fx - half)), right = Min(Width, (int)Ceiling(fx + half));
                Rect(0, y, left, 1, ink);
                Rect(right, y, Width - right, 1, ink);
                double inner = r > 16 ? Sqrt(Max(0, (r - 16) * (r - 16) - dy * dy)) : 0;
                for (int x = left; x < right; x++)
                {
                    double dx = x + 0.5 - fx;
                    if (Abs(dx) < inner) continue;
                    double d = Sqrt(dx * dx + dy * dy) - r;
                    if (d >= 0)
                    {
                        double q = d / width, lit = 0.5 - 0.5 * (dx * 0.7 + dy * 0.7) / (r + d + 0.01);
                        double h = hot * (0.55 + 0.6 * lit);
                        painter.Dot(x, y, q >= 1 ? ink : q < 0.2 ? (h > 0.5 ? White : h > 0.3 ? colors[6] : colors[5])
                            : q < 0.4 ? colors[h > 0.38 ? 6 : 5] : q < 0.65 ? colors[h > 0.3 ? 5 : 4] : colors[q < 0.85 ? 3 : 2]);
                        if (q < 0.5) painter.Light(x, y, colors[5], 0.45 * h * (1 - q * 2));
                    }
                    else if (d > -16) painter.Light(x, y, colors[5], (0.18 + 0.3 * hot) * Pow(1 + d / 16, 2));
                }
            }
        }

        private sealed class Sparks : ExplosionParticles
        {
            private readonly IrisEffect iris;
            private readonly TransitionLights lights = new TransitionLights();
            private double previous;
            private bool shut, popped;
            internal double Time => time;

            internal Sparks(IrisEffect iris)
                : base(iris.seed, default, 0, (White, iris.colors[6], iris.colors[5], iris.colors[4]), false)
            {
                this.iris = iris;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                previous = iris.outer;
                shut = popped = false;
                lights.Reset();
            }

            protected override void Emit()
            {
                double r = iris.Radius(time), x = iris.fx, y = iris.fy;
                uint[] c = iris.colors;
                if (iris.full && time > Close - 0.25 && time < Snap && Chance(0.25))
                {
                    double a = random.Range(0, Tau), d = Sqrt(random.Range(0, 1)) * r * 0.9;
                    Spawn(Kind.Ember, x + Cos(a) * d, y + Sin(a) * d, random.Range(-6, 6), -random.Range(4, 14), random.Range(0.4, 0.8));
                }
                if (iris.full && time > Close - 0.1 && time < Snap && Chance(0.3))
                {
                    double a = random.Range(0, Tau);
                    Spawn(Kind.Star, x + Cos(a) * (r + 1), y + Sin(a) * (r + 1), 0, 0,
                        random.Range(0.2, 0.4), Chance(0.5) ? White : c[6], random.Range(1, 2.4));
                }
                if (!shut && time >= Shut)
                {
                    shut = true;
                    lights.Add(x, y, 50, c[5], 0.7, 0.3);
                }
                if (!popped && time >= Pop)
                {
                    popped = true;
                    lights.Add(x, y, 140, c[5], 0.7, 0.45);
                    lights.Add(x, y, 50, White, 0.9, 0.12);
                    if (iris.full) for (int i = 0; i < 40; i++)
                    {
                        double a = random.Range(0, Tau), speed = random.Range(150, 420);
                        Spawn(Kind.Spark, x + Cos(a) * 3, y + Sin(a) * 3, Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.5));
                    }
                }
                if (iris.full && time > Pop && time < Open - 0.1)
                {
                    double speed = (r - previous) / Step;
                    for (int i = 0; i < 2; i++)
                    {
                        if (!Chance(0.6)) continue;
                        double a = random.Range(0, Tau), px = x + Cos(a) * r, py = y + Sin(a) * r;
                        if (px < 0 || py < 0 || px >= Width || py >= Height) continue;
                        Spawn(Kind.Mote, px, py, Cos(a) * speed * 0.35, Sin(a) * speed * 0.35,
                            Min(random.Range(0.2, 0.45), Period - 0.05 - time), Chance(0.5) ? c[6] : c[5], 0.7);
                    }
                }
                previous = r;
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

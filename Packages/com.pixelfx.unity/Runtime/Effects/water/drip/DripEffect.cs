using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/drip.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class DripEffect : WaterEffect
    {
        internal const int Width = 72, Height = 88, OriginX = 36, OriginY = 78;
        internal const double Period = 1.6;
        internal const float DefaultHeight = 62, MinHeight = 8, MaxHeight = OriginY - 14;
        private const double Release = 0.78, Gravity = 760, Ratio = 0.28;
        private static readonly (int Vx, int Vh)[] Crown = { (-26, 70), (24, 64), (-6, 90) };
        private readonly double height, landing;
        private readonly bool source;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new DripEffect(timeline).Render;

        private DripEffect(PixelFxTimeline timeline) : base(timeline)
        {
            height = timeline.Settings.height;
            landing = Release + Sqrt(2 * height / Gravity);
            source = timeline.Settings.dripSource;
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period, age = t - landing, fall = t - Release;
            if (pass != PixelFxRenderPass.Front)
            {
                Puddle();
                Ripples(age, -1);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (source) Stone();
            if (t < Release) Swell(t);
            else if (fall < 0.15)
            {
                double k = fall / 0.15;
                Ellipse(-height + 0.8, 1.2 * (1 - k * 0.6), 1 + Sin(k * PI) * 0.8, false);
            }
            if (fall > 0 && t < landing)
            {
                double y = -height + 3 + 0.5 * Gravity * fall * fall;
                Bead(0, y, 0, Gravity * fall, 3);
                painter.Glow(0, y, 6, colors[5], 0.2);
            }
            if (age >= 0) Splash(age);
            int shimmer = Sin(t * 20) > 0 ? 0 : 1;
            painter.Dot(-1 + shimmer, 2, colors[4]);
            if (fall > 0 && t < landing) painter.Dot(shimmer, Min(4, 2 + 0.5 * Gravity * fall * fall * 0.04), colors[5]);
            painter.Glow(0, -height + 2, 8, colors[5], 0.16);
            painter.Glow(0, 0, 26, colors[3], 0.14);
        }

        private void Stone()
        {
            double top = -height - 14;
            painter.Shade(-24, Floor(top), 23, -height + 1, (height, top), static (x, y, s) =>
            {
                double under = s.top + 7 + Sin(x * 0.45) * 1.2 + Sin(x * 1.3 + 1) * 0.6 - Abs(x + 4) * 0.12;
                double bottom = Max(under, -s.height - Abs(x) * 1.25), span = x < 0 ? 24 : 22;
                if (y > bottom || Abs(x) > span - Max(0, s.top + 3 - y) * 4) return default;
                bool rim = y > bottom - 1 || Abs(x) > span - 1;
                double lx = (x + 24) / 46, v = (y - s.top) / 14;
                if (rim || (Abs(x - 9 - (y - s.top) * 0.4) < 0.5 && v > 0.3 && v < 0.7)) return (Rock[0], 1);
                return (Rock[v < 0.25 ? 1 : y > under && Abs(x) < 6 ? (x < 0 ? 4 : 2) : lx < 0.3 ? 4 : lx < 0.62 ? 3 : 2], 1);
            });
            for (double y = -height - 7; y < -height; y++) painter.Dot(-1, y, y > -height - 3 ? Hex(0x9fb6d6) : Hex(0x5d6a86));
            painter.Dot(-1, -height - 2, White);
        }

        private void Puddle()
        {
            const double ry = 20 * Ratio;
            for (int row = (int)Floor(-ry); row < ry; row++)
            for (int col = -20; col < 20; col++)
            {
                double x = col + 0.5, y = row + 0.5, d = Pow(x / 20, 2) + Pow(y / ry, 2);
                if (d <= 1) painter.BlendPixel(x, y, colors[1], 0.72 * Min(1, (1 - d) * 5));
            }
            for (int col = -17; col < 17; col++)
            {
                double x = col + 0.5, y = -Sqrt(1 - Pow(x / 20, 2)) * ry;
                painter.Dot(x, y + 0.5, colors[Abs(x) < 10 ? 4 : 3], 0.95);
            }
        }

        private void Swell(double t)
        {
            double k = t / Release, r = 0.7 + 2.3 * (k * k), wobble = 0.15 * Sin(t * 26) * k;
            double neck = Smooth(0.82, 1, k) * 2.5, y = -height + r + neck;
            if (neck > 0.2) painter.Line(0, -height, 0, y - r, colors[5]);
            Ellipse(y, r * (1 - wobble), r * (1 + wobble) + 0.3 * k, true);
            if (r > 1) painter.Dot(-r * 0.4, y - r * 0.45, White);
            painter.Glow(0, y, 4 + r * 2, colors[5], 0.14 + 0.14 * k);
        }

        private void Ellipse(double y, double rx, double ry, bool shaded)
        {
            painter.Shade(-rx, y - ry, rx, y + ry, (y, rx, ry, shaded, colors), static (px, py, s) =>
            {
                double dx = px / s.rx, dy = (py - s.y) / s.ry, d = Sqrt(dx * dx + dy * dy);
                if (d > 1) return default;
                if (!s.shaded) return (s.colors[4], 1);
                if (d > 0.72) return (s.colors[dx < 0 && dy / d < 0.3 ? 5 : 3], 1);
                return (s.colors[d < 0.35 && dx > 0 ? 6 : 4], 1);
            });
        }

        private void Ripples(double age, int half)
        {
            if (age < 0) return;
            Ring(0, 0, 2 + 17 * (1 - Pow(1 - age / 0.75, 3)), Ratio, 1.1 * (1 - age / 0.75),
                2, 2.5, half, age < 0.08, age < 0.5 ? 1 - age * 2 : 0, 1, 0.4);
            if (half < 0) ReboundRing(age - 0.06 - 0.2, half);
        }

        private void ReboundRing(double t, int half)
        {
            if (t >= 0) Ring(0, 0, 1.5 + 9 * (1 - Pow(1 - t / 0.5, 3)), Ratio, 0.9 * (1 - t / 0.5),
                1, half: half, hot: t < 0.06, pattern: 2);
        }

        private void Splash(double age)
        {
            Ripples(age, 1);
            if (age < 0.06)
            {
                painter.Dot(0, 0, White);
                painter.Dot(-1, 0, colors[6]);
                painter.Dot(1, 0, colors[6]);
                painter.Glow(0, -1, 10, colors[5], 0.5 * (1 - age / 0.06));
            }
            if (full && age < 0.3) foreach (var fleck in Crown)
            {
                double rise = fleck.Vh * age - 0.5 * Gravity * age * age;
                if (rise > 0) painter.Dot(fleck.Vx * age, -rise, age < 0.1 ? White : colors[6]);
            }
            double r = age - 0.06, h = 52 * r - 0.5 * Gravity * r * r;
            if (r > 0 && h > 0)
            {
                painter.Line(0, -1, 0, -h + 1, colors[5]);
                painter.Circle(0, -h, 1.1, colors[6]);
                painter.Dot(0, -h - 1, White);
            }
            ReboundRing(r - 0.2, 1);
            painter.Glow(0, 0, 18, colors[4], 0.22 * (1 - Unit(age / 0.6)));
        }
    }
}

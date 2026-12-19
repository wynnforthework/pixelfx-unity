using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/tornado.js and nature/_lib.js and core/shapes.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class TornadoEffect : PixelFxSampledEffect
    {
        internal const int Width = 196, Height = 168, OriginX = 98, OriginY = 152;
        internal const double Period = 2;
        internal const float DefaultHeight = 112, MinHeight = 48, MaxHeight = 120;
        private const double Tilt = 0.28;
        private readonly double height;
        private double phase;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new TornadoEffect(timeline).Render;

        private TornadoEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            height = timeline.Settings.height;
            if (full) facets = new NatureStone();
        }

        private double Axis(double u) => 8.5 * Sin(phase - 2.6 * u) * (0.2 + 0.8 * u)
            + 3 * Sin(2 * phase + 1.3 - 4.5 * u) * u;

        private static double Radius(double u) => 3 + 20 * Pow(u, 1.5) + 17 * Pow(Smooth(0.78, 1, u), 2);

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            phase = Tau * t / Period;
            double q = t / Period;
            double flash = Max(0, 1 - Abs(q - 0.62) / 0.025) + 0.6 * Max(0, 1 - Abs(q - 0.69) / 0.015);
            if (pass != PixelFxRenderPass.Front)
            {
                if (full) Skirt(t, seed * 5 + 1, true);
                Crown(t, seed * 7 + 2, true, flash);
                Bands(t, seed * 3 + 5, true);
                if (full) Debris(t, seed * 11 + 3, true);
                Body(t);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Bands(t, seed * 3 + 5, false);
            Crown(t, seed * 7 + 2, false, flash);
            if (full)
            {
                Skirt(t, seed * 5 + 1, false);
                Debris(t, seed * 11 + 3, false);
            }
            double cx = Axis(1);
            painter.GlowLine(Axis(0.1), -height * 0.1, cx, -height * 0.9, 26, colors[5], 0.08);
            painter.Glow(Axis(0), -2, 30, colors[11], 0.12);
            if (flash > 0.05) Lightning(t, flash, cx);
        }

        private void Body(double t)
        {
            for (int y = -(int)Ceiling(height) + 2; y <= 0; y++)
            {
                double u = -y / height, cx = Axis(u), r = Radius(u);
                double rotation = Tau * (PixelFxRandom.At(y, seed) < 0.35 ? 3 : 2) * t / Period;
                double fade = Min(1, u * 8 + 0.25) * (1 - Smooth(0.9, 1.02, u));
                for (int x = (int)Floor(cx - r); x <= Ceiling(cx + r); x++)
                {
                    double c = (x + 0.5 - cx) / r;
                    if (Abs(c) > 1) continue;
                    double n = SciFiNoise.TileNoise((Acos(c) + rotation) * 6 / Tau, y * 0.34, 6, 0, seed);
                    double v = -c * 0.55 + 0.15 + n * 0.55;
                    uint ink = colors[v > 0.6 ? 6 : v > 0.28 ? 5 : v > -0.05 ? 4 : v > -0.4 ? 3 : 2];
                    if (u < 0.3) ink = Mix(ink, colors[v > 0.3 ? 11 : v > -0.2 ? 10 : 9], 0.7 * (1 - u / 0.3));
                    painter.BlendPixel(x, y, ink, (0.14 + 0.36 * Sqrt(1 - c * c)) * fade);
                }
            }
        }

        private void Bands(double t, int key, bool back)
        {
            for (int j = 0; j < 58; j += full ? 1 : 2)
            {
                var rng = new PixelFxRandom(key, j);
                double u = (j + rng.Range(0.1, 0.9)) / 58;
                if (u > 0.97) continue;
                int turns = (int)rng.Range(2, 5);
                double span = rng.Range(0.7, 2.1), level = rng.Range(0, 1), cx = Axis(u);
                double r = Radius(u) * rng.Range(1, 1.1), y0 = -u * height, head = rng.Range(0, Tau) + Tau * turns * t / Period;
                for (double s = 0; s <= span; s += 0.5 / Max(2, r))
                {
                    double a = head - s, sn = Sin(a);
                    if ((sn > 0) == back) continue;
                    double k = s / span, cs = Cos(a), x = cx + r * cs, y = y0 + r * Tilt * sn;
                    bool lit = cs < 0.2;
                    int shade = level < 0.18 ? 2 : k < 0.15 && level > 0.55 ? 7 : k < 0.45 ? (lit ? 6 : 5) : lit ? 5 : 4;
                    if (back) shade = Max(1, shade - 2);
                    if (k < 0.5) painter.Dot(x, y, colors[shade]);
                    else painter.BlendPixel(x, y, colors[shade], 2 * (1 - k));
                }
                if (!back && level > 0.6 && Sin(head) > 0)
                {
                    double x = cx + r * Cos(head), y = y0 + r * Tilt * Sin(head);
                    painter.Dot(x, y, White);
                    painter.Glow(x, y, 5, colors[6], 0.3);
                }
            }
        }

        private void Blob(double cx, double cy, double rx, double ry, uint ink, double alpha)
        {
            for (int y = (int)Floor(cy - ry); y <= Ceiling(cy + ry); y++)
            for (int x = (int)Floor(cx - rx); x <= Ceiling(cx + rx); x++)
            {
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                if (dx * dx + dy * dy <= 1) painter.BlendPixel(x, y, ink, alpha);
            }
        }

        private void Crown(double t, int key, bool back, double flash)
        {
            double cx = Axis(1), radius = Radius(1), y0 = -height - 3;
            uint Lit(int index) => Mix(colors[index], colors[7], flash * 0.6);
            if (back)
            {
                Blob(cx, y0 + 1, radius * 0.85, 6, colors[1], 0.6);
                Blob(cx - 4, y0 - 3, radius * 0.6, 3.5, Lit(3), 0.45);
            }
            int dim = back ? 1 : 0;
            for (int j = 0; j < 16; j++)
            {
                var rng = new PixelFxRandom(key, j);
                double r = radius * rng.Range(0.4, 1.15);
                int turns = (int)rng.Range(1, 3);
                double span = rng.Range(1.4, 2.8), head = rng.Range(0, Tau) + Tau * turns * t / Period;
                double size = rng.Range(3.2, 6), lift = rng.Range(-4, 3) - (1 - r / (radius * 1.15)) * 5;
                for (double s = 0; s <= span; s += 0.6 / r)
                {
                    double a = head - s, sn = Sin(a);
                    if ((sn > 0) == back) continue;
                    double k = s / span, cs = Cos(a), x = cx + r * cs, y = y0 + lift + r * Tilt * sn;
                    int thickness = Max(1, RoundPixel(size * Sin(PI * Pow(1 - k, 0.7))));
                    for (int i = 0; i < thickness; i++)
                    {
                        uint ink = i == 0 ? Lit((cs < 0.3 ? 6 : 5) - dim)
                            : i == thickness - 1 && thickness > 2 ? colors[1] : Lit((i == 1 ? 4 : 3) - dim);
                        painter.BlendPixel(x, y - thickness / 2.0 + i, ink, (0.55 + 0.35 * (1 - k)) * (back ? 0.75 : 1));
                    }
                }
            }
        }
    }
}

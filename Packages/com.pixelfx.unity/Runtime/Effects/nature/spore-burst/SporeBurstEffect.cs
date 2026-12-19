using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/spore-burst.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SporeBurstEffect : NatureEffect
    {
        internal const int Width = 212, Height = 132, OriginX = 106, OriginY = 118;
        internal const double Period = 3.2;
        private const double Grow = 0.32, Puff = 0.8, Sink = 2.15;
        private static readonly (double x, double y, double radius)[] Spots =
        {
            (-0.45, 0.45, 1.4), (0.1, 0.72, 1.8), (0.55, 0.38, 1.2),
            (-0.12, 0.25, 1), (0.3, 0.12, 0.9), (-0.7, 0.16, 0.8)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SporeBurstEffect(timeline).Render;

        private SporeBurstEffect(PixelFxTimeline timeline) : base(timeline)
        {
            ResetEmission();
        }

        protected override void Draw(PixelFxRenderPass pass)
        {
            double charge = Smooth(Grow, Puff, time);
            if (pass != PixelFxRenderPass.Front)
            {
                double k = charge * (1 - Smooth(Puff + 0.2, Puff + 1.2, time));
                if (k > 0)
                    for (int x = -20; x <= 20; x++)
                        painter.Dot(x, 0, colors[Abs(x) < 10 ? 5 : 4], k * (1 - Abs(x) / 21.0));
                painter.Glow(0, -2, 30, colors[4], 0.25 * k);
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            double e = time - Puff;
            Mushroom(charge, e);
            var cloud = gas.Draw(painter, time, colors[2], colors[4], colors[6], colors[7], 0.62, colors[6], full);
            if (cloud.weight > 0.2)
                painter.Glow(cloud.x, cloud.y, 46, colors[5], Min(0.32, 0.03 * cloud.weight));
            if (e > 0 && e < 0.1)
                ExplosionDrawing.Sparkle(painter, 0, -20, 10 * (1 - e / 0.1), colors[7], colors[6], 0.6);
            if (full) DrawParticles(painter, false, haze: colors[5]);
            lights.Draw(painter);
        }

        private void Mushroom(double charge, double elapsed)
        {
            double u = Unit(time / Grow), v = Unit((time - Sink) / 0.45), sink = v * v * v;
            double g = (u <= 0 ? 0 : u >= 1 ? 1 : 1 + 2.6 * Pow(u - 1, 3) + 1.6 * Pow(u - 1, 2)) * (1 - sink);
            if (g < 0.05) return;
            double sx, sy, glow;
            if (elapsed < 0)
            {
                double j = Sin(time * 70) * 0.04 * charge;
                sx = 1 + 0.28 * charge + j;
                sy = 1 + 0.22 * charge - j;
                glow = charge * (0.75 + 0.25 * Sin(time * (20 + 30 * charge)));
            }
            else
            {
                double spring = Exp(-elapsed * 7) * Cos(elapsed * 26);
                sx = 1 + 0.25 * spring;
                sy = 1 - 0.35 * spring;
                glow = Max(0, 1 - elapsed * 1.5);
            }

            double h = 17 * g, cw = 17 * sx * g, ch = 13 * sy * g, top = sink * 20 - h;
            for (int y = (int)Floor(top); y <= 0; y++)
            for (int x = -4; x <= 4; x++)
            {
                double w = 3 + (y - top) / h;
                if (Abs(x + 0.5) > w) continue;
                double q = (x + 0.5 + w) / (2 * w);
                painter.Dot(x, y, colors[Abs(x + 0.5) > w - 0.8 ? 15 : q < 0.4 ? 18 : q < 0.7 ? 17 : 16]);
            }
            double ring = top + h * 0.3;
            if (ring <= 0)
                for (int x = -5; x <= 5; x++)
                    painter.Dot(x, ring + (Abs(x) > 3 ? 1 : 0), colors[Abs(x) > 4 ? 15 : 17]);
            double gy = top + 1;
            if (gy <= 0)
            {
                for (int x = (int)Floor(-cw); x <= Ceiling(cw); x++)
                {
                    double d = Abs(x + 0.5) / cw;
                    if (d > 0.95) continue;
                    bool odd = (x & 1) != 0;
                    int shade = glow > 0.05 ? (glow > 0.6 && odd ? 7 : 5) : d < 0.3 ? 8 : odd ? 16 : 17;
                    painter.Dot(x, gy, colors[shade]);
                }
            }
            if (glow > 0.05) painter.Glow(0, gy + 2, cw * 1.5 + 6, colors[5], 0.5 * glow);
            // JS visits the inclusive rounded box. The curved lip extends beyond the nominal dome.
            painter.Shade(Floor(-cw - 1), Floor(top - ch - 1), Ceiling(cw + 1) + 0.5, Ceiling(top + 1) + 0.5,
                (cw, top, ch, g, colors), static (x, y, s) =>
            {
                double dx = x / s.cw, dy = (s.top - y) / s.ch, d = dx * dx + dy * dy;
                if (dy < -0.12 || d > 1.12 || y > 0) return default;
                if (d > 1) return (s.colors[8], 1);
                int shade = dx < -0.35 && dy > 0.45 ? 13 : dx < 0.05 && dy > 0.3 ? 12 : dy < 0.18 || dx > 0.55 ? 10 : 11;
                foreach (var spot in Spots)
                {
                    double ex = (dx - spot.x) * s.cw, ey = (dy - spot.y) * s.ch;
                    if (ex * ex + ey * ey * 1.6 < spot.radius * spot.radius * s.g * s.g)
                        shade = ex < 0 && ey > 0 ? 18 : 17;
                }
                return (s.colors[shade], 1);
            });
            painter.Dot(-cw * 0.45, top - ch * 0.8, colors[13]);
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/slowed.js and status/_lib.js. Stepped clock, afterimage and sinking drops.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SlowedEffect
    {
        internal const int Width = 64, Height = 76, OriginX = 32, OriginY = 68;
        internal const double Period = 2.4;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private const double Step = Period / 4, Tau = 2 * PI;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SlowedEffect(timeline).Render;

        private SlowedEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            shape.Refresh();
            double t = seconds % Period;
            int top = shape.HasBody ? shape.Top : -38;
            var hand = Hand(t);
            double lag = Exp(-(((t - Step * 0.72) % Step + Step) % Step) * 4);
            double glow = Max(hand.Flash, lag);
            if (pass != PixelFxRenderPass.Front)
            {
                Dial(top + 3, t, hand.Angle, hand.Flash, glow);
                if (shape.HasBody && lag > 0.05) Outline(lag);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                shape.DrawTint(painter, colors[5], 0.08 + 0.12 * glow);
                if (full) DrawDrops(top, t);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private static (double Angle, double Flash) Hand(double t)
        {
            double k = Floor(t / Step), phase = (t - k * Step) / Step, angle = -PI / 2 + k * Tau / 4;
            if (phase < 0.62) return (angle, 0);
            if (phase < 0.72) return (angle - 0.1 * Sin((phase - 0.62) / 0.1 * PI * 0.5), 0);
            double s = (phase - 0.72) / 0.28, v = Min(1, s / 0.35) - 1;
            double snap = 1 + 3.2 * Pow(v, 3) + 2.2 * Pow(v, 2), wobble = Exp(-s * 6) * Sin(s * 22) * 0.05;
            return (angle - 0.1 * (1 - Min(1, s / 0.2)) + Tau / 4 * snap + wobble, Exp(-s * 5));
        }

        private void Dial(int cy, double t, double angle, double flash, double glow)
        {
            painter.SoftDisc(0, cy, 17, colors[2], 0.2, 0);
            painter.SoftDisc(-4.5, cy - 5.4, 9, colors[4], 0.08, 0);
            Rim(cy, 19, 1, 0, 1);
            Rim(cy, 18, 2, -1, 1, glow);
            Rim(cy, 14.5, 1, 3, 0.6);
            for (int i = 0; i < 60; i++)
            {
                if (i % 5 == 0) continue;
                double a = i / 60.0 * Tau;
                painter.Dot(Cos(a) * 15.4, cy + Sin(a) * 15.4, colors[4], 0.8);
            }
            for (int i = 0; i < 12; i++)
            {
                double a = i / 12.0 * Tau, c = Cos(a), s = Sin(a);
                bool big = i % 3 == 0;
                double length = big ? 12 : 13.5;
                painter.Line(c * 15.5, cy + s * 15.5, c * length, cy + s * length, colors[big ? 6 : 5]);
            }
            double shortAngle = -PI / 2 + 2.2 + flash * Sin(t * 60) * 0.06;
            Pointer(cy, Cos(shortAngle) * 18 * 0.5, cy + Sin(shortAngle) * 18 * 0.5, 1.1, false);
            double tx = Cos(angle) * 14, ty = cy + Sin(angle) * 14;
            Pointer(cy, tx, ty, 1.2, true);
            painter.Circle(0, cy, 2, colors[6]);
            painter.Dot(0, cy, colors[1]);
            painter.Glow(0, cy, 26, colors[4], 0.14 + 0.2 * glow);
            painter.GlowRing(0, cy, 18, 3, colors[5], 0.12 + 0.35 * glow);
            painter.Glow(tx, ty, 5, colors[6], 0.3 + 0.3 * flash);
            if (flash <= 0.02) return;
            double ripple = 20 + 10 * (1 - flash);
            Rim(cy, ripple, 1, 5, flash);
            painter.GlowRing(0, cy, ripple, 3, colors[4], 0.3 * flash);
        }

        private void Rim(int cy, double radius, double width, int ink, double alpha, double glow = 0)
        {
            double inner = radius - width;
            painter.Shade(-radius, cy - radius, radius, cy + radius, (cy, radius, inner, ink, alpha, glow, colors),
                static (x, y, s) =>
                {
                    double dy = y - s.cy, d = x * x + dy * dy;
                    if (d > s.radius * s.radius || d < s.inner * s.inner) return default;
                    int c = s.ink;
                    if (c < 0)
                        c = Sin(Atan2(dy, x) + 0.8) < -0.3 ? (s.glow > 0.4 ? 7 : 6)
                            : (Sqrt(d) - s.inner) / (s.radius - s.inner) > 0.5 ? 5 : 4;
                    return (s.colors[c], s.alpha);
                });
        }

        private void Pointer(int cy, double tx, double ty, double radius, bool bright)
        {
            double dy = ty - cy, length = tx * tx + dy * dy;
            painter.Shade(Min(0, tx) - radius, Min(cy, ty) - radius, Max(0, tx) + radius, Max(cy, ty) + radius,
                (cy, tx, dy, length, radius, bright, colors), static (x, y, s) =>
                {
                    double u = Max(0, Min(1, (x * s.tx + (y - s.cy) * s.dy) / s.length));
                    double px = s.tx * u - x, py = s.cy + s.dy * u - y;
                    if (px * px + py * py > s.radius * s.radius) return default;
                    return (s.colors[s.bright ? (u > 0.8 ? 7 : 6) : 5], 1.0);
                });
        }

        private void Outline(double lag)
        {
            double left = shape.Left - 1 - Floor(2 * lag + 0.5);
            for (int y = -1; y <= shape.Height; y++)
            for (int x = -1; x <= shape.Width; x++)
                if (!shape.Covered(x, y) && (shape.Covered(x - 1, y) || shape.Covered(x + 1, y)
                    || shape.Covered(x, y - 1) || shape.Covered(x, y + 1)))
                    painter.Dot(left + x, shape.Top + y, colors[5], 0.55 * lag);
        }

        private void DrawDrops(int top, double t)
        {
            for (int i = 0; i < 6; i++)
            {
                var cycle = new PixelFxRandom(seed + 3, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(1.6, 2.2);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 3, i);
                double x = (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(10, 17);
                double start = top + r.Range(6, 22), speed = r.Range(18, 30);
                double Y(double a) => start + speed * (1 - Exp(-1.1 * a)) / 1.1 + 4 * a;
                double y = Y(age);
                if (y < -1)
                {
                    if (age > 0.22) painter.Dot(x, Y(age - 0.22), colors[4], 0.35);
                    if (age > 0.11) painter.Dot(x, Y(age - 0.11), colors[4], 0.6);
                    painter.Dot(x, y - 1, colors[5]);
                    painter.Dot(x, y, colors[6]);
                    painter.Dot(x, y + 1, colors[5]);
                    painter.Dot(x - 1, y + 1, colors[4]);
                    painter.Dot(x - 1, y, colors[7]);
                    painter.Glow(x, y, 4, colors[5], 0.3 * (1 - age / life));
                    continue;
                }
                double last = age;
                while (last > 0 && Y(last) >= -1) last -= 0.02;
                double s = (age - last) / 0.9;
                if (s >= 1) continue;
                double rx = 1 + 7 * Sqrt(s);
                for (int side = -1; side <= 1; side += 2)
                    painter.Line(x + side * rx, -0.5, x + side * (rx - 1.5), -0.5, colors[s < 0.3 ? 6 : 5], (1 - s) * 1.2);
                for (double dx = -rx + 2; dx <= rx - 2; dx++)
                    painter.Dot(x + dx, -1.5, colors[4], (1 - s) * 0.5 * (1 - Abs(dx) / rx));
                painter.Glow(x, -1, 4 + rx, colors[4], 0.12 * (1 - s));
            }
        }
    }
}

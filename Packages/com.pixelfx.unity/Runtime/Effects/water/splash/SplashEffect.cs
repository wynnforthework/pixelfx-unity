using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/splash.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SplashEffect : WaterEffect
    {
        internal const int Width = 176, Height = 100, OriginX = 88, OriginY = 78;
        internal const double Period = 2.5;
        private const double Hit = 0.16, Sy = 0.22, JetStart = 0.3, Tear = 0.11;
        private readonly (double Angle, double Length)[] tips = new (double, double)[12];
        private readonly Spray spray;
        private readonly bool stone;
        private double angle;

        // The rolling lip stays within 22 px of the origin and 24 px above it.
        private const int Half = 24, Rows = 32;
        private readonly byte[] ranks = new byte[2 * Half * Rows];
        private readonly uint[] inks = new uint[2 * Half * Rows];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SplashEffect(timeline).Render;

        private SplashEffect(PixelFxTimeline timeline) : base(timeline)
        {
            stone = timeline.Settings.splashStone;
            spray = new Spray(this);
        }

        private static double Rise(double u) => 1 - Pow(1 - Unit(u), 3);
        private static double Fall(double u) => Pow(Unit(u), 2);
        private static double CrownHeight(double u) => 19 * Rise(u / 0.09) * (1 - Fall((u - 0.12) / 0.3));
        private static double Foot(double u) => 3 + 7.5 * Rise(u / 0.45);
        private static double Lip(double u) => Foot(u) + CrownHeight(u) * 0.42 + 3 * Rise(u / 0.25);
        private static double JetHeight(double u) => 26 * (Rise(u / 0.12) - Fall((u - 0.15) / 0.28));
        private double Scallop(double a, double h) =>
            h * (0.86 + 0.14 * FireDrawing.Noise(Cos(a) * 2.2 + Sin(a) * 1.3 + angle * 3, seed));

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            spray.Advance(seconds);
            double t = spray.Time, u = t - Hit;
            if (pass != PixelFxRenderPass.Front)
            {
                if (u > 0 && u < 0.26)
                {
                    double r = Foot(u) * 0.85 * (1 - Smooth(0.12, 0.26, u)), ry = r * Sy + 0.6;
                    painter.Shade(-r, -ry, r, ry, (r, ry, colors), static (x, y, s) =>
                    {
                        double dx = x / s.r, dy = y / s.ry;
                        return dx * dx + dy * dy > 1 ? default : (s.colors[y < 0 ? 1 : 2], 1);
                    });
                }
                spray.DrawRipples(-1);
                Crown(u, true);
                spray.DrawDrops(true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            spray.DrawRipples(1);
            if (u > 0.2 && full)
            {
                double r = 4 + 11 * Rise((u - 0.2) / 0.7);
                Lace(0, 0, r, r * Sy + 0.5, Smooth(0.2, 0.32, u) * (1 - Smooth(0.5, 2, u)) * 0.9, t, seed);
            }
            Crown(u, false);
            Jet(u - JetStart);
            spray.Contacts();
            spray.DrawDrops(false);
            if (u >= 0 && u < 0.07)
            {
                painter.Shade(-10, -2.4, 10, 2.4, colors[6], static (x, y, c) =>
                {
                    double d = Sqrt(Pow(x / 10, 2) + Pow(y / 2.4, 2));
                    return d > 1 ? default : (d < 0.6 ? White : c, 1);
                });
                ExplosionDrawing.Sparkle(painter, 0, -3, 5 * (1 - u / 0.07), colors[6], colors[5], 0.5);
            }
            if (stone && t < Hit)
            {
                double v = t / Hit, y = -70 + 70 * (0.4 * v + 0.6 * v * v);
                painter.Line(0, y - 12, 0, y - 3, Rock[4], static (w, c) => (c, w * 0.8));
                painter.Shade(-3.6, y - 3.6, 3.6, y + 3.6, y, static (px, py, cy) =>
                {
                    double dy = py - cy, d = Sqrt(Pow(px * 1.1, 2) + dy * dy), lit = (px + dy) / 2.6;
                    if (d > 2.6 + 0.8) return default;
                    return (Rock[d > 2.6 ? 0 : lit < -0.7 ? 5 : lit < 0.2 ? 4 : lit < 0.8 ? 3 : 2], 1);
                });
            }
            spray.DrawSpray(mistFirst: true);
            if (u <= 0) return;
            painter.Glow(0, -2, 34, colors[4], 0.2 * (1 - Smooth(0, 1.6, u)));
            painter.Glow(0, 2, 64, colors[3], 0.16 * (1 - Smooth(0.1, 2.1, u)));
        }

        private void Jet(double u)
        {
            double h = JetHeight(u);
            if (u < 0 || h < 0.8) return;
            painter.Shade(-5, -2.4, 5, 0, colors, static (x, y, c) =>
            {
                double d = Sqrt(Pow(x / 5, 2) + Pow(y / 2.4, 2));
                return d > 1 ? default : (d < 0.5 ? White : c[x < 0 ? 6 : 5], 1);
            });
            painter.Shade(-3, Floor(-h - 2), 4, 1, (h, colors), static (x, y, s) =>
            {
                double v = Unit((y + s.h) / s.h), q = x / (1.15 + 1.5 * v * v * v);
                if (Abs(q) > 1) return default;
                return (q < -0.5 ? s.colors[6] : q < 0.3 ? White : s.colors[q < 0.72 ? 5 : 4], 1);
            });
            if (u < 0.12)
            {
                painter.Circle(0, -h - 1, 1.7, colors[5]);
                painter.Circle(-0.3, -h - 1.3, 1.1, colors[6]);
                painter.Dot(-1, -h - 2, White);
            }
            painter.GlowLine(0, -1, 0, -h, 7, colors[5], 0.3);
        }

        private void Put(double x, double y, uint ink, byte rank)
        {
            // Each pass resolves overlapping lanes before blending the transparent sheet once.
            int index = ((int)Floor(y) + Half) * (2 * Half) + (int)Floor(x) + Half;
            if (ranks[index] >= rank) return;
            ranks[index] = rank;
            inks[index] = ink;
        }

        private void Crown(double u, bool back)
        {
            double h = CrownHeight(u);
            if (u < 0 || h < 0.7) return;
            double bottom = Foot(u), rim = Lip(u);
            bool white = u < 0.045;
            Array.Clear(ranks, 0, ranks.Length);
            int count = (int)Ceiling(rim * Tau * 1.6);
            for (int i = 0; i < count; i++)
            {
                double a = i / (double)count * Tau, sn = Sin(a), cs = Cos(a);
                if ((sn < 0) != back) continue;
                int lane = (int)Floor((a + angle) * rim / 2.2);
                bool streak = PixelFxRandom.At(lane, 31) < 0.3;
                double top = Scallop(a, h), keep = 1 - Unit((u - 0.13 - 0.14 * PixelFxRandom.At(lane, 7)) / 0.1);
                int steps = (int)Ceiling(top * 1.4) + 2;
                for (int j = 0; j <= steps * keep; j++)
                {
                    double v = j / (double)steps, r = bottom + (rim - bottom) * Pow(v, 2.2);
                    double x = cs * r, y = sn * r * Sy - top * v;
                    if (white) Put(x, y, White, 4);
                    else if (back) Put(x, y, colors[v > 0.72 ? (streak ? 5 : 4) : streak ? 3 : 2], 2);
                    else if (Abs(cs) > 0.9) Put(x, y, cs < 0 ? (Abs(cs) > 0.97 ? White : colors[6]) : colors[4], 3);
                    else if (v < 0.1) Put(x, y, v < 0.05 ? White : colors[6], 3);
                    else if (streak) Put(x, y, colors[cs < -0.2 ? 6 : 5], 2);
                    else Put(x, y, colors[cs < 0 ? 5 : 4], 1);
                }
                if (white || keep < 1) continue;
                double lipX = cs * rim, lipY = sn * rim * Sy - top;
                Put(lipX, lipY, back ? colors[5] : cs < 0.45 ? White : colors[6], 4);
                if (!back && cs < 0.2) Put(lipX, lipY + 1, colors[6], 3);
            }
            for (int i = 0; i < ranks.Length; i++)
            {
                if (ranks[i] == 0) continue;
                int x = i % (2 * Half) - Half, y = i / (2 * Half) - Half;
                if (ranks[i] == 1) painter.BlendPixel(x, y, inks[i], 0.22);
                else painter.Dot(x, y, inks[i]);
            }
            double reach = 1 - Smooth(Tear, Tear + 0.1, u);
            if (reach <= 0) return;
            foreach (var tip in tips)
            {
                double a = tip.Angle, sn = Sin(a);
                if ((sn < 0) != back) continue;
                double length = h * tip.Length * reach, x0 = Cos(a) * rim, y0 = sn * rim * Sy - Scallop(a, h);
                double x1 = x0 + Cos(a) * length * 0.45, y1 = y0 - length;
                if (length >= 1) painter.Line(x0, y0, x1, y1, white ? White : colors[back ? 4 : 6]);
                if (u > 0.04 && u < Tear) Bead(x1 - (back ? 0 : 0.5), y1 - 1, 0, -1, back ? 1 : 2);
                if (!back && sn > 0.3) painter.Glow(x0, y0, 6, colors[5], 0.22 * reach);
            }
        }
    }
}

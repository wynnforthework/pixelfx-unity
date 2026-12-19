using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/wave-crash.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class WaveCrashEffect : WaterEffect
    {
        internal const int Width = 224, Height = 104, OriginX = 112, OriginY = 86;
        internal const double Period = 3.2;
        private const double Crash = 1.2, LipStart = 0.62;
        private const int Edge = 110;
        private static readonly double ImpactX = Lip(1, Crash - 0.001).X;
        private readonly Spray spray;
        private readonly double[] coverage = new double[48 * 64];
        private readonly int[] touched = new int[48 * 64];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WaveCrashEffect(timeline).Render;

        private WaveCrashEffect(PixelFxTimeline timeline) : base(timeline)
        {
            spray = new Spray(this);
        }

        private static double Out(double t) => 1 - Pow(1 - Unit(t), 3);
        private static double Ease(double t) => -(Cos(PI * t) - 1) / 2;
        private static double CrestX(double t) => t < Crash ? -80 + 72 * Ease(t / Crash) : -8 + 30 * Out((t - Crash) / 1.4);
        private static double CrestHeight(double t) => t < Crash
            ? 5 + 33 * Ease(Unit(t / (Crash * 0.92)))
            : 38 * (1 - Out((t - Crash) / 0.45)) + 5 * (1 - Smooth(Crash, Crash + 1.6, t));
        private static double LipProgress(double t) => Unit((t - LipStart) / (Crash - LipStart));

        private static (double X, double Y, double Thickness) Lip(double u, double t)
        {
            double k = LipProgress(t), h = CrestHeight(t);
            return (CrestX(t) + 1 + u * 30 * Pow(k, 0.8),
                -h - 4 * u * (1 - u) * (1 + 4 * k) + u * u * h * (k * k) * 0.98,
                (11 - 8.5 * u) * (0.5 + 0.5 * k));
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            spray.Advance(seconds);
            double t = spray.Time, fade = Smooth(0, 0.25, t) * (1 - Smooth(Period - 0.7, Period - 0.1, t));
            if (pass != PixelFxRenderPass.Front)
            {
                for (int col = -Edge; col < Edge; col++)
                {
                    double x = col + 0.5, a = fade * (1 - Smooth(Edge - 30, Edge, Abs(x)));
                    if (a <= 0.02) continue;
                    double glint = FireDrawing.Noise(x * 0.3 - t * 3, seed + 4);
                    painter.Dot(col, 0, colors[glint > 0.55 ? 6 : 4], a * 1.2);
                    painter.BlendPixel(x, 1.5, colors[2], 0.6 * a);
                    painter.BlendPixel(x, 2.5, colors[1], 0.45 * a);
                }
                spray.DrawRipples(-1);
                spray.DrawDrops(true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            double center = CrestX(t), height = CrestHeight(t);
            Body(t, center, height, fade);
            if (t > LipStart && t < Crash) Curl(t);
            spray.DrawRipples(1);
            if (spray.Crashed)
            {
                double k = 1 - Smooth(Crash + 0.4, Period - 0.15, t);
                for (int col = -20; col < center + 10; col++)
                {
                    double n = 1 - Abs(Noise((col + 0.5) * 0.35, t * 0.8, seed + 7)) * 4;
                    if (n > 1.15 - k * 1.1) painter.Dot(col, 0, n > 1.4 - k ? White : colors[6]);
                    if (n > 1.4 - k * 0.9) painter.Dot(col, 1, colors[5]);
                }
            }
            spray.Whitewater();
            spray.DrawDrops(false);
            double f = (t - Crash) / 0.08;
            if (f >= 0 && f < 1)
            {
                painter.Circle(ImpactX, -3, 8 * (1 - f * 0.4), White);
                painter.Shade(ImpactX - 14, -2.6, ImpactX + 14, 2.6, colors[6], static (x, y, c) =>
                {
                    double d = Sqrt(Pow((x - ImpactX) / 14, 2) + Pow(y / 2.6, 2));
                    return d > 1 ? default : (d < 0.6 ? White : c, 1);
                });
            }
            spray.DrawSpray();
            if (t < Crash)
            {
                painter.Glow(center + 4, -height + 2, 26, colors[4], 0.22 * Smooth(0.2, Crash, t));
                painter.GlowLine(center - 26, -height * 0.45, center, -height, 10, colors[5], 0.14 * Smooth(0.2, Crash, t));
            }
            else painter.Glow(center, -10, 34, colors[4], 0.26 * (1 - Smooth(Crash, Period - 0.3, t)));
        }

        private void Body(double t, double center, double amplitude, double fade)
        {
            double faceWidth = t < Crash ? 24 - 16 * Smooth(0.3, Crash, t) : 8 + 14 * Smooth(Crash, Crash + 0.6, t);
            for (int col = -Edge; col < Edge; col++)
            {
                double x = col + 0.5, dx = x - center, h = amplitude * Exp(-Pow(dx / (dx < 0 ? 30 : faceWidth), 2));
                double edge = 1 - Smooth(Edge - 24, Edge, Abs(x));
                if (h < 0.6 || edge <= 0) continue;
                double near = Exp(-Pow(dx / 9, 2)), blend = Smooth(center - 5, center + 5, x);
                for (int row = (int)Floor(-h); row < 0; row++)
                {
                    double y = row + 0.5, depth = y + h, u = depth / h;
                    uint ink;
                    if (depth < 1)
                        ink = near > 0.5 && amplitude > 14 && FireDrawing.Noise(x * 0.6 + t * 9, seed) > -0.35
                            ? White : colors[x > center ? 5 : 6];
                    else if (depth < 2.4 && near > 0.35 && amplitude > 14)
                        ink = Noise(x * 0.5, y * 0.5 + t * 6, seed + 1) > -0.1 ? White : colors[6];
                    else
                    {
                        double window = near * (1 - u) * 1.6, up = Noise((x * 0.9 - y * 0.35) * 0.8, y * 0.12 + t * 5, seed + 2);
                        double wind = Noise(x * 0.18 - t * 2, y * 0.9, seed + 3);
                        int front = up > 0.55 && u < 0.85 ? 6 : window > 0.8 ? 5 : window > 0.45 || up > 0.3 ? 4
                            : window > 0.2 || up > 0.05 ? 3 : u < 0.6 ? 2 : 1;
                        int back = u < 0.14 || wind > 0.55 ? 4 : wind > 0.25 || u < 0.32 ? 3 : u < 0.7 ? 2 : 1;
                        ink = colors[RoundPixel(back + (front - back) * blend)];
                    }
                    painter.Dot(col, row, ink, fade * edge * 1.4);
                }
            }
        }

        private void Curl(double t)
        {
            double k = LipProgress(t);
            int count = 0, left = (int)Floor(CrestX(t)) - 7;
            // Resolve repeated samples at a cell by keeping the outermost part of the lip.
            // The scratch area moves with the crest and spans its 30 px reach plus both margins.
            for (double u = 0; u <= 1; u += 0.012)
            {
                var a = Lip(u, t);
                var b = Lip(Min(1, u + 0.012), t);
                double tx = b.X - a.X, ty = b.Y - a.Y, length = Sqrt(tx * tx + ty * ty);
                if (length == 0) length = 1;
                double nx = ty / length, ny = -tx / length;
                for (double q = 0; q <= 1; q += 0.5 / Max(1, a.Thickness))
                {
                    double x = a.X + nx * (q - 0.5) * a.Thickness, y = a.Y + ny * (q - 0.5) * a.Thickness;
                    int i = ((int)Floor(y) + 56) * 48 + (int)Floor(x) - left;
                    if (coverage[i] != 0 && (coverage[i] < 0 || q >= coverage[i])) continue;
                    if (coverage[i] == 0) touched[count++] = i;
                    coverage[i] = q == 0 ? -1 : q;
                    uint color = q < 0.18 || (q < 0.36 && u > 0.8) ? White
                        : colors[q < 0.36 ? 6 : q < 0.56 ? 5 : q < 0.76 ? 4 : 3];
                    painter.Dot(x, y, color);
                }
            }
            for (int i = 0; i < count; i++) coverage[touched[i]] = 0;
            for (double u = 0; u <= 1; u += 0.125)
            {
                var p = Lip(u, t);
                painter.Glow(p.X, p.Y, 6 + p.Thickness, colors[5], 0.24 * k);
            }
            var tip = Lip(1, t);
            double g = Sin(PI * Unit((k - 0.55) / 0.45));
            if (g > 0.05) ExplosionDrawing.Sparkle(painter, tip.X, tip.Y, 6 * g, colors[6], colors[5], 0.5 * g);
            var barrel = Lip(0.6, t);
            painter.Glow(barrel.X - 3, barrel.Y + 8, 16, colors[4], 0.25 * k);
        }
    }
}

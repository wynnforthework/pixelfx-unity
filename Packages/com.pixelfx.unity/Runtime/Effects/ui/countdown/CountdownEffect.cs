using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/countdown.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CountdownEffect : UiEffect
    {
        internal const int Width = 152, Height = 136, OriginX = 76, OriginY = 68;
        internal const double Period = 3.1;
        private const double Beat = 0.62, Top = -PI / 2, Tau = PI * 2;
        private readonly double go, exit;
        private readonly UiWord[] digits;
        private readonly UiWord word;
        private readonly uint[] blue, green;
        private readonly (double Angle, double Length)[] rays = new (double, double)[18];
        private readonly Fuse fuse;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CountdownEffect(timeline).Render;

        private CountdownEffect(PixelFxTimeline timeline) : base(timeline)
        {
            int n = Min(3, Max(1, timeline.Settings.countdownFrom));
            go = n * Beat;
            exit = go + 0.78;
            digits = new UiWord[n];
            for (int i = 0; i < n; i++) digits[i] = new UiWord((n - i).ToString(), true);
            word = new UiWord(timeline.Settings.text ?? "GO!", true);
            blue = new[] { colors[4], colors[5], colors[6], colors[7] };
            green = new[] { colors[12], colors[13], colors[14], colors[15] };
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < rays.Length; i++)
                rays[i] = (i / 18.0 * Tau + rng.Range(-0.06, 0.06), i % 2 == 1 ? rng.Range(10, 16) : rng.Range(22, 30));
            fuse = new Fuse(this, rng);
        }

        protected override void Draw(double seconds)
        {
            fuse.Advance(seconds);
            double t = fuse.Time;
            if (t < go) Count(t);
            else StartWord(t);
            fuse.Draw(painter);
        }

        private static double Size(double u, double amount) => 5 + amount * Exp(-u * 26) * Cos(u * 38);
        private static double Flash(double u) => u < 0.035 ? 1 : u < 0.07 ? 0.4 : 0;

        private void Count(double t)
        {
            int i = (int)Floor(t / Beat);
            double u = t - i * Beat, k = u / Beat, r = u / 0.3;
            var (x, y) = Shake(t, 3, i * Beat, 0.22, seed + i);
            if (r < 1) Ring(x, y, 36 + 22 * (1 - Pow(1 - r, 3)), 1.5 * (1 - r) + 1,
                r < 0.3 ? White : colors[5], 1.3 * (1 - r));
            Dial(x, y, 1 - Segment(k, 0.06, 0.97), u < 0.07, t);
            if (u < 0.035) painter.Circle(x, y, 27, White);
            else if (u < 0.07) Ring(x, y, 27, 3, colors[6], 1);
            var digit = digits[i];
            double s = Size(u, 2);
            digit.Place(x - digit.Width * s / 2, y - 7 * s / 2, s, flash: Flash(u));
            digit.Draw(painter, blue, White, colors[3], colors[0], Scale(colors[0], 0.5), 2);
            painter.Glow(x, y, 30, colors[4], 0.22 + (u < 0.12 ? 0.6 * (1 - u / 0.12) : 0));
            painter.Glow(x, y, 38, colors[3], 0.2 * (1 - k) + 0.08);
        }

        private void Dial(int x, int y, double fraction, bool flash, double t)
        {
            painter.Shade(x - 34, y - 34, x + 34, y + 34, (x, y, colors), static (px, py, s) =>
            {
                double dx = px - s.x, dy = py - s.y, d = Sqrt(dx * dx + dy * dy);
                if (d < 26 || d > 34) return default;
                double v = (d - 26) / 8;
                return (s.colors[v < 0.13 || v > 0.87 ? 0 : 1], 1);
            });
            for (int j = 0; j < 40; j++)
            {
                double a = j / 40.0 * Tau + t * 0.6;
                painter.Dot(x + Cos(a) * 24, y + Sin(a) * 24, colors[j % 5 != 0 ? 2 : 4]);
            }
            double head = Top + Tau * (1 - fraction);
            for (int i = 0; i < 12; i++)
            {
                double a = Top + i * Tau / 12, ca = Cos(a), sa = Sin(a);
                bool lit = a >= head - 1e-6 || fraction >= 0.999, near = Abs(a - head) < 0.2 && fraction < 0.999;
                painter.Line(x + ca * 36, y + sa * 36, x + ca * 38, y + sa * 38, flash || near ? White : colors[lit ? 5 : 2]);
            }
            if (fraction <= 0.002) return;
            painter.Shade(x - 32, y - 32, x + 32, y + 32, (x, y, head, fraction, flash, colors), static (px, py, s) =>
            {
                double dx = px - s.x, dy = py - s.y, r = Sqrt(dx * dx + dy * dy);
                if (r < 27 || r > 32) return default;
                double angle = Atan2(dy, dx) - s.head, span = Top + Tau - s.head;
                angle -= Floor(angle / Tau) * Tau;
                if (angle > span) return default;
                double d = angle / span * Tau * s.fraction, v = (r - 27) / 5;
                if (s.flash || d < 0.1) return (White, 1);
                if (d < 0.32) return (v > 0.5 ? White : s.colors[6], 1);
                return (s.colors[v > 0.75 ? 6 : v > 0.4 ? 5 : v > 0.15 ? 4 : 3], 1);
            });
            for (double a = head + 0.25; a < Top + Tau; a += 0.55)
                painter.Glow(x + Cos(a) * 29.5, y + Sin(a) * 29.5, 9, colors[4], 0.12);
            double hx = x + Cos(head) * 29.5, hy = y + Sin(head) * 29.5;
            painter.Glow(hx, hy, 14, colors[5], 0.5);
            if (!flash) ExplosionDrawing.Sparkle(painter, hx, hy, 2 + 1.5 * (0.5 + 0.5 * Sin(t * 40)), colors[6], colors[5], 0.4);
        }

        private void StartWord(double t)
        {
            double u = t - go, b = u / 0.4;
            var (x, y) = Shake(t, 4, go, 0.3, seed + 9);
            if (b < 1)
            {
                double r = 34 + 30 * (1 - Pow(1 - b, 3)), w = Max(1, 7 * (1 - b));
                painter.Shade(-r, -r, r, r, (r, w, b, c: colors[14]), static (px, py, s) =>
                {
                    double d = Sqrt(px * px + py * py);
                    if (d > s.r || d < s.r - s.w) return default;
                    return (s.b < 0.2 || (d - (s.r - s.w)) / s.w > 0.6 ? White : s.c, 1.4 * (1 - s.b));
                });
                painter.GlowRing(0, 0, r - w / 2, 8, colors[13], 0.5 * (1 - b));
            }
            double inner = (u - 0.05) / 0.3;
            if (inner > 0 && inner < 1) Ring(0, 0, 30 + 22 * (1 - Pow(1 - inner, 3)), 1, colors[13], 1.2 * (1 - inner));
            double f = (u >= 0.18 ? 1 : 1 - Pow(2, -10 * (u / 0.18))) * (1 - Pow(Segment(t, exit - 0.25, exit + 0.05), 2));
            if (f > 0.02) foreach (var ray in rays)
            {
                double a = ray.Angle + u * 0.35, ca = Cos(a), sa = Sin(a);
                double r0 = 1 / Sqrt(Pow(ca / 40, 2) + Pow(sa / 23, 2)) + 3 * f, r1 = r0 + ray.Length * 0.7 * f;
                painter.Line(ca * r0, sa * r0, ca * r1, sa * r1, colors,
                    static (q, c) => (q < 0.3 ? White : c[q < 0.65 ? 14 : 13], q < 0.6 ? 1.3 : 1.3 * (1 - q) / 0.4));
            }
            double pop = (t - exit) / 0.06;
            if (pop >= 1)
            {
                double k = (t - exit - 0.06) / 0.22;
                if (k > 0 && k < 1) Ring(0, 0, 8 + 26 * (1 - Pow(1 - k, 3)), 1, k < 0.4 ? White : colors[14], 1.3 * (1 - k));
                return;
            }
            double s = pop > 0 ? 5 * (1 + 0.25 * pop) : Size(u, 3.5), flash = pop > 0 ? 1 : Flash(u);
            double width = word.Width * s, x0 = x - width / 2, y0 = y - 7 * s / 2;
            for (int i = 0; i < word.Letters.Length; i++)
                word.Letters[i].Place(x0 + word.Letters[i].Left * s, y0, s, s, flash: flash, slant: 1);
            double sh = Segment(u, 0.32, 0.56);
            double? shine = sh > 0 && sh < 1 ? x0 - 8 + (width + 22) * ((1 - Cos(PI * sh)) / 2) : (double?)null;
            word.Draw(painter, green, White, colors[11], colors[8], Scale(colors[8], 0.5), 2, shine, y0, colors[14]);
            double v = Segment(u, 0.25, 0.35), throb = Max(0, Sin((u - 0.25) * 9)) * v * v * (3 - 2 * v);
            painter.Glow(x, y, 46, colors[13], 0.25 + 0.15 * throb + (u < 0.12 ? 0.7 * (1 - u / 0.12) : 0));
        }
    }
}

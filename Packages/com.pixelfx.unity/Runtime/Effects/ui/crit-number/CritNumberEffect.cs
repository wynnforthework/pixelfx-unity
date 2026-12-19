using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/crit-number.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CritNumberEffect : UiEffect
    {
        internal const int Width = 152, Height = 120, OriginX = 76, OriginY = 60;
        internal const double Period = 1.5;
        private const double Fold = 0.92, TagOut = 0.98, Pop = 1.06, Stretch = 1.3, Turn = 2 * PI;
        private readonly UiWord value, tag;
        private readonly uint[] fill, label;
        private readonly (double Length, double Dip)[] tips = new (double, double)[13];
        private readonly (double X, double Y)[] vertices = new (double, double)[26];
        private readonly (double Angle, double Radius, double Length)[] lines = new (double, double, double)[18];
        private readonly Impact impact;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CritNumberEffect(timeline).Render;

        private CritNumberEffect(PixelFxTimeline timeline) : base(timeline)
        {
            value = new UiWord(timeline.Settings.text ?? "128!", true);
            tag = new UiWord(timeline.Settings.label ?? "CRIT");
            fill = new[] { colors[5], colors[6], colors[6], colors[7] };
            label = new[] { colors[6], colors[7], colors[7] };
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < tips.Length; i++) tips[i] = (rng.Range(0.86, 1.12), rng.Range(-0.06, 0.06));
            for (int i = 0; i < lines.Length; i++)
                lines[i] = (i / 18.0 * Turn + rng.Range(-0.1, 0.1), rng.Range(31, 34), rng.Range(8, 15));
            impact = new Impact(this, rng);
        }

        private static double Smooth(double a, double b, double t)
        {
            double u = Segment(t, a, b);
            return u * u * (3 - 2 * u);
        }

        protected override void Draw(double seconds)
        {
            impact.Advance(seconds);
            double t = impact.Time;
            var (x, y) = Shake(t, 4, 0, 0.32, seed);
            double grow = t < 0.04 ? 1.25 : 1 + 0.1 * Exp(-(t - 0.04) * 14), u = Segment(t, Fold - 0.12, Fold);
            double fold = 1 - (3.4 * u * u * u - 2.4 * u * u);
            if (fold > 0.02) Starburst(x, y, 31 * grow * fold * (1 + 0.04 * Sin(t * 16)), -PI / 2 + 0.25 * t,
                Unit(1 - (t - 0.035) / 0.12), t < 0.2 ? 0 : (int)Floor(t * 10));
            double k = t / 0.24;
            if (k > 0 && k < 1) foreach (var line in lines)
            {
                double r0 = line.Radius * (1 + 0.5 * (1 - Pow(2, -10 * k))), r1 = r0 + line.Length * (1 - k) + 2;
                double ca = Cos(line.Angle) * 1.2, sa = Sin(line.Angle) * 0.92;
                painter.Line(ca * r0, sa * r0, ca * r1, sa * r1, (k, c: colors[6]),
                    static (v, s) => (v > 0.5 || s.k < 0.3 ? White : s.c, 1));
            }
            Shock(t / 0.26, true);
            impact.Draw(painter);
            if (t < Pop + 0.05) Number(t, x, y);
            else Shock((t - Pop - 0.05) / 0.22, false);
            double hold = Smooth(0, 0.1, t) * (1 - Smooth(Fold - 0.1, Pop + 0.1, t));
            painter.Glow(x, y, 56, colors[4], 0.14 * hold * (1 + 0.2 * Sin(t * 16)));
            if (t < 0.12) painter.Glow(0, 0, 64, White, 0.8 * (1 - t / 0.12));
            impact.Lights.Draw(painter);
        }

        private void Shock(double k, bool slam)
        {
            if (k <= 0 || k >= 1) return;
            double r = (slam ? 30 : 6) + 22 * (1 - Pow(1 - k, 3)), rx = r * Stretch;
            uint c = k < (slam ? 0.35 : 0.4) ? White : colors[6];
            painter.Shade(-rx, -r, rx, r, (rx, r, c, edge: 1 - (slam ? 1.6 : 1.5) / r, alpha: (slam ? 1.2 : 1.3) - k),
                static (px, py, s) =>
                {
                    double x = px / s.rx, y = py / s.r, d = Sqrt(x * x + y * y);
                    return d <= 1 && d > s.edge ? (s.c, s.alpha) : default;
                });
        }

        private void Starburst(double cx, double cy, double r, double rotation, double heat, int frame)
        {
            if (r < 2) return;
            for (int i = 0; i < vertices.Length; i++)
            {
                double angle = rotation + i * PI / tips.Length;
                var tip = tips[i >> 1];
                double radius = r * (i % 2 != 0 ? 0.6 + tip.Dip : tip.Length * (1 + 0.14 * (PixelFxRandom.At(frame, i) - 0.5)));
                vertices[i] = (Cos(angle) * radius, Sin(angle) * radius);
            }
            double m = r * 1.15 + 2;
            painter.Shade(cx - m * Stretch, cy - m, cx + m * Stretch, cy + m, (cx, cy, rotation, heat, vertices, colors),
                static (x, y, s) =>
                {
                    var c = s.colors;
                    double dx = (x - s.cx) / Stretch, dy = y - s.cy, d = Sqrt(dx * dx + dy * dy);
                    if (d < 0.01) return (White, 1);
                    // Equal angular spacing identifies the edge intersected by the ray through this pixel.
                    double nx = dx / d, ny = dy / d, angle = Atan2(ny, nx) - s.rotation;
                    angle -= Floor(angle / Turn) * Turn;
                    int i = Min(25, (int)Floor(angle / (PI / 13)));
                    var a = s.vertices[i];
                    var b = s.vertices[(i + 1) % 26];
                    double ex = b.X - a.X, ey = b.Y - a.Y, det = nx * ey - ny * ex;
                    double limit = Abs(det) < 1e-9 ? Sqrt(a.X * a.X + a.Y * a.Y) : (a.X * ey - a.Y * ex) / det;
                    double gap = (limit - d) * (1 + 0.3 * Abs(nx)), q = d / limit;
                    if (gap < 0) return default;
                    if (s.heat > 0.85) return (gap < 1 ? c[6] : White, 1);
                    if (gap < 1) return (c[1], 1);
                    if (gap < 2.2) return (s.heat > 0.3 ? White : c[6], 1);
                    if (gap < 3.4) return (c[s.heat > 0.3 ? 6 : 5], 1);
                    if (gap >= 6 && gap < 7) return (s.heat > 0.5 ? White : c[4], 1);
                    double spoke = Abs(((Atan2(dy, dx) - s.rotation) / Turn * 13 + 0.5) % 1 - 0.5) * (Turn / 13) * d;
                    if (spoke < 0.6 && q > 0.25) return (s.heat > 0.5 ? White : c[q > 0.6 ? 5 : 4], 1);
                    int band = RoundPixel((q > 0.72 ? 3 : q > 0.45 ? 4 : 5) - s.heat * 5);
                    return (band <= 0 ? White : c[7 - band], 1);
                });
        }

        private void Number(double t, int x, int y)
        {
            double sx = 4 + 3 * Exp(-t * 26) * Cos(t * 38), sy = sx;
            double flash = t < 0.035 ? 1 : t < 0.07 ? 0.5 : 0, pop = (t - Pop) / 0.05, squash = Segment(t, Pop - 0.07, Pop);
            if (squash > 0 && pop <= 0)
            {
                sx = 4 * (1 + 0.14 * squash);
                sy = 4 * (1 - 0.12 * squash);
            }
            if (pop > 0)
            {
                sx = sy = 4 * (1 + 0.25 * pop);
                flash = 1;
            }
            double width = value.Width * sx, h = 7 * sy, left = x - width / 2 - 3, top = y + 5 - h / 2 - 3 * Smooth(0.15, Fold, t);
            for (int i = 0; i < value.Letters.Length; i++)
                value.Letters[i].Place(left + value.Letters[i].Left * sx, top, sx, sy, flash: flash, slant: 1);
            double sh = Segment(t, 0.36, 0.6);
            double? shine = sh > 0 && sh < 1 ? left - 10 + (width + 26) * ((1 - Cos(PI * sh)) / 2) : (double?)null;
            value.Draw(painter, fill, White, colors[4], colors[0], Scale(colors[0], 0.5), 2, shine, top, colors[5]);
            if (shine > left && shine < left + width) painter.GlowLine(shine.Value, top, shine.Value + 0.6 * h, top + h, 8, colors[6], 0.3);
            if (t > 0.06 && t < TagOut) Tag(t, x, top);
            double glint = (t - 0.6) / 0.24;
            if (glint > 0 && glint < 1) ExplosionDrawing.Sparkle(painter, left + width - 2, top + 1, 6 * Sin(glint * PI), colors[6], colors[5], 0.6);
        }

        private void Tag(double t, int x, double top)
        {
            var (dx, dy) = Shake(t, 2, 0.09, 0.15, seed + 3);
            double k = t - 0.06, exit = Segment(t, TagOut - 0.05, TagOut);
            double scale = k < 0.035 ? 3 : k < 0.07 ? 1.8 : 2 * (1 + 0.15 * exit);
            double width = tag.Width * scale, height = 5 * scale, left = x + dx - 8 - width / 2, y = top - 3 - height + dy - 2 * exit;
            painter.Shade(left - 5, y - 4, left + width + 8, y + height + 3,
                (x: left - 4, y: y - 3, w: width + 8, h: height + 5, colors, exit), static (px, py, s) =>
                {
                    double lx = px - s.x - 3 * ((s.y + s.h - py) / s.h);
                    if (py < s.y || py > s.y + s.h || lx < 0 || lx > s.w) return default;
                    if (s.exit > 0.5) return (White, 1);
                    if (lx < 1 || lx > s.w - 1 || py < s.y + 1 || py > s.y + s.h - 1) return (s.colors[0], 1);
                    return (s.colors[py < s.y + 2 ? 4 : py < s.y + s.h * 0.55 ? 3 : 2], 1);
                });
            for (int i = 0; i < tag.Letters.Length; i++)
                tag.Letters[i].Place(left + 1 + tag.Letters[i].Left * scale, y, scale, scale, flash: k < 0.035 ? 1 : 0, slant: 0.5);
            tag.Draw(painter, label, White, colors[5], 0, colors[1]);
        }
    }
}

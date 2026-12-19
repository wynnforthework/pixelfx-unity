using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/slash-wipe.js. See NOTICE.txt for MIT attribution.
    internal sealed partial class SlashWipeEffect : ScreenTransition
    {
        internal const double Period = 1.7;
        private const double Slope = 0.55, Start = 0.06, Sweep = 0.62;
        private const double First = -Height * 0.5 * Slope - 4, Last = Width + Height * 0.5 * Slope + 24;
        private const double Cut = 0.84, Travel = 0.07, Hold = 0.05, Trail = 0.12;
        private const double Slip = Cut + 0.12, Split = Cut + Travel + Hold + Trail;
        private static readonly double Cosine = 1 / Sqrt(1 + Slope * Slope);
        private readonly double ux, uy, nx, ny, cx, cy, length;
        private readonly TransitionPolygon.Point from, to;
        private readonly Half upper, lower;
        private readonly Shower shower;

        private sealed class Half
        {
            internal readonly TransitionPolygon.Point[] Source = new TransitionPolygon.Point[6];
            internal readonly TransitionPolygon.Point[] Projected = new TransitionPolygon.Point[6];
            internal int Count, Side;
            internal double X, Y, Spin;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SlashWipeEffect(timeline).Render;

        private SlashWipeEffect(PixelFxTimeline timeline) : base(timeline)
        {
            var rng = new PixelFxRandom(seed);
            double angle = rng.Range(0.42, 0.56);
            ux = Cos(angle);
            uy = Sin(angle);
            nx = uy;
            ny = -ux;
            cx = Width / 2 + rng.Range(-24, 24);
            cy = Height / 2 + rng.Range(-10, 10);
            from = End(-1);
            to = End(1);
            double dx = to.X - from.X, dy = to.Y - from.Y;
            length = Sqrt(dx * dx + dy * dy);
            upper = Clip(1, rng.Range(0.5, 0.9));
            lower = Clip(-1, rng.Range(0.5, 0.9));
            shower = new Shower(this, rng, colors);
        }

        private static double Edge(double t) => First + (Last - First) * (1 - Pow(1 - Unit((t - Start) / Sweep), 3));
        private static double Speed(double t) => t < Start || t > Start + Sweep ? 0
            : (Last - First) * 3 * Pow(1 - (t - Start) / Sweep, 2) / Sweep;
        private static double Cross(double edge, double y) => edge + (Height / 2 - y) * Slope;

        private TransitionPolygon.Point End(int sign)
        {
            double low = 0, high = 400;
            for (int i = 0; i < 30; i++)
            {
                double m = (low + high) / 2, x = cx + sign * ux * m, y = cy + sign * uy * m;
                if (x >= 0 && x <= Width && y >= 0 && y <= Height) low = m;
                else high = m;
            }
            return new TransitionPolygon.Point(cx + sign * ux * low, cy + sign * uy * low);
        }

        private Half Clip(int sign, double spin)
        {
            var half = new Half { Side = sign, Spin = sign * spin };
            var area = new[] { new TransitionPolygon.Point(-24, -24), new TransitionPolygon.Point(Width + 24, -24),
                new TransitionPolygon.Point(Width + 24, Height + 24), new TransitionPolygon.Point(-24, Height + 24) };
            double Side(TransitionPolygon.Point p) => (p.X - cx) * (sign * nx) + (p.Y - cy) * (sign * ny);
            for (int i = 0; i < area.Length; i++)
            {
                var a = area[i];
                var b = area[(i + 1) % area.Length];
                double sa = Side(a), sb = Side(b);
                if (sa >= 0) half.Source[half.Count++] = a;
                if ((sa >= 0) == (sb >= 0)) continue;
                double k = sa / (sa - sb);
                half.Source[half.Count++] = new TransitionPolygon.Point(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k);
            }
            for (int i = 0; i < half.Count; i++)
            {
                half.X += half.Source[i].X / half.Count;
                half.Y += half.Source[i].Y / half.Count;
            }
            return half;
        }

        protected override void Draw(double seconds)
        {
            shower.Advance(seconds);
            double t = shower.Time;
            if (t < Cut + Travel + Hold + 0.02 || t < Slip) DrawBlade(t);
            if (t >= Slip)
            {
                DrawHalf(upper, t);
                DrawHalf(lower, t);
            }
            if (t >= Cut && t - Cut < Travel + Hold + Trail + 0.25) DrawCut(t);
            shower.Draw(painter);
        }

        private void DrawBlade(double t)
        {
            double edge = Edge(t), speed = Speed(t), smear = Max(1.5, Min(8, speed * 0.0065)), echo = Unit(speed / 900) * 0.6;
            for (int y = 0; y < Height; y++)
            {
                double xe = Cross(edge, y + 0.5);
                int left = Min(Width, Max(0, (int)Floor(xe - (smear + 10) / Cosine)));
                int right = Min(Width, Max(0, (int)Ceiling(xe + 18 / Cosine)));
                Rect(0, y, left, 1, ink);
                for (int x = left; x < right; x++)
                {
                    double d = (xe - (x + 0.5)) * Cosine;
                    if (d < 0)
                    {
                        double u = 1 + d / 18;
                        painter.Light(x, y, colors[5], 0.32 * u * u);
                        if (d > -4) painter.Light(x, y, White, 0.3 * Pow(1 + d / 4, 2));
                        continue;
                    }
                    if (d < 2) painter.Dot(x, y, d < 1 ? White : colors[6]);
                    else
                    {
                        double q = (d - 2) / smear;
                        painter.Dot(x, y, q < 0.3 ? colors[5] : q < 0.55 ? colors[4] : q < 0.8 ? colors[3] : q < 1 ? colors[2] : ink);
                        if (echo > 0 && Abs(d - smear - 7) < 0.5 && (x + y) % 3 == 0) painter.Dot(x, y, colors[4], echo);
                    }
                    if (d < smear + 2) painter.Light(x, y, colors[5], 0.3 * (1 - d / (smear + 2)));
                }
            }
        }

        private void DrawHalf(Half half, double t)
        {
            int sign = half.Side;
            double heat = 1 - Unit((t - Cut - 0.05) / 0.5), u = Max(0, t - Split);
            double slip = 5 * (1 - Pow(1 - Unit((t - Slip) / 0.12), 3)) * (sign > 0 ? 1 : -0.4);
            double gap = 30 * u + 750 * u * u, rotation = half.Spin * u * u;
            double dx = ux * slip + sign * nx * gap, dy = uy * slip + sign * ny * gap;
            double cos = Cos(rotation), sin = Sin(rotation);
            TransitionPolygon.Point Move(TransitionPolygon.Point p)
            {
                double x = p.X - half.X, y = p.Y - half.Y;
                return new TransitionPolygon.Point(half.X + x * cos - y * sin + dx, half.Y + x * sin + y * cos + dy);
            }
            for (int i = 0; i < half.Count; i++) half.Projected[i] = Move(half.Source[i]);
            var a = Move(from);
            var b = Move(to);
            double mx = sign * (nx * cos - ny * sin), my = sign * (nx * sin + ny * cos), depth = Min(4, 1 + gap * 0.5);
            for (int y = 0; y < Height; y++)
            {
                if (!TransitionPolygon.Span(half.Projected, half.Count, y, out int left, out int right)) continue;
                for (int x = left; x <= right; x++)
                {
                    double d = (x + 0.5 - a.X) * mx + (y + 0.5 - a.Y) * my;
                    uint c = ink;
                    if (d < depth)
                    {
                        if (d < 2) painter.Light(x, y, colors[5], 0.4 * heat * (1 - d / 2));
                        c = d < 1 ? (heat > 0.55 ? White : heat > 0.25 ? colors[6] : colors[5])
                            : d < 2 ? colors[heat > 0.4 ? 6 : 4] : d < 3 ? colors[heat > 0.3 ? 5 : 3] : heat > 0.3 ? colors[4] : ink;
                    }
                    painter.Dot(x, y, c);
                }
            }
            if (heat <= 0) return;
            for (int i = 0; i < 8; i++)
            {
                double k = (i + 0.5) / 8;
                painter.Glow(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, 12 + gap * 0.15, colors[5], 0.3 * heat);
            }
        }

        private void DrawCut(double t)
        {
            double u = t - Cut, v0 = Unit(u / Travel), head = length * (v0 >= 1 ? 1 : 1 - Pow(2, -10 * v0));
            double slide = Unit((u - (Travel + Hold)) / (Travel + Hold + Trail - (Travel + Hold)));
            double tail = length * (slide * slide * (3 - 2 * slide)), age = Unit(u / (Travel + Hold + Trail));
            double width = 3.6 * (1 - tail / length * 0.55), span = head - tail, half = (width + 1) / Abs(nx);
            if (span > 1 && tail < length - 1 && t < Split)
            {
                for (int y = 0; y < Height; y++)
                {
                    double x0 = from.X + (y + 0.5 - from.Y) * ux / uy;
                    for (int x = Max(0, (int)Floor(x0 - half)); x < Min(Width, (int)Ceiling(x0 + half)); x++)
                    {
                        double px = x + 0.5 - from.X, py = y + 0.5 - from.Y, v = (px * ux + py * uy - tail) / span;
                        if (v < 0 || v > 1) continue;
                        double w = width * Pow(Sin(PI * Pow(v, 2.2)), 0.6);
                        if (w < 0.35) continue;
                        double q = Abs(px * nx + py * ny) / w;
                        if (q > 1) continue;
                        int index = q < 0.34 && age < 0.5 ? 0 : RoundPixel(q * 7 * 0.75 + age * 2.4 - v * 0.8 + 0.4);
                        painter.Dot(x, y, colors[7 - Max(0, Min(7, index))], Min(1, v / 0.4));
                        if (q < 0.5) painter.Light(x, y, colors[5], 0.4 * (1 - age));
                    }
                }
            }
            if (tail > 2 && t < Split)
                for (double s = 0; s < tail; s += 1.6)
                    painter.Dot(from.X + ux * s, from.Y + uy * s, colors[5], 0.7 * (0.4 + 0.6 * s / length));
            if (u < 0.3) painter.Glow(from.X + ux * head, from.Y + uy * head, 46, colors[4], 0.55 * (1 - u / 0.3));
            double g = u - Travel * 0.6;
            if (g <= 0 || g >= 0.24) return;
            double a = Min(1, g / 0.05) - 1, extent = 1 + 2.70158 * Pow(a, 3) + 1.70158 * Pow(a, 2);
            ExplosionDrawing.Sparkle(painter, to.X - ux * 3, to.Y - uy * 3,
                11 * extent * (1 - g / 0.24), colors[6], colors[4], 0.7);
        }
    }
}

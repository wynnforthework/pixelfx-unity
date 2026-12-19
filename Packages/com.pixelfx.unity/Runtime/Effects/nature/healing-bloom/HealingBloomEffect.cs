using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/healing-bloom.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class HealingBloomEffect : NatureEffect
    {
        internal const int Width = 124, Height = 120, OriginX = 62, OriginY = 108;
        internal const double Period = 3.3;
        private const double Stem = 0.42, Bud = 0.75, Open = 1.05, Lift = 1.7, Wilt = 2.4;
        private const int PetalCount = 6;
        private readonly bool[] detached = new bool[PetalCount];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new HealingBloomEffect(timeline).Render;

        private HealingBloomEffect(PixelFxTimeline timeline) : base(timeline)
        {
            ResetEmission();
        }

        private static double Back(double t, double s) =>
            t <= 0 ? 0 : t >= 1 ? 1 : 1 + (s + 1) * Pow(t - 1, 3) + s * Pow(t - 1, 2);

        private double Growth()
        {
            double t = Unit((time - Wilt) / 0.6);
            return Cubic(Unit(time / Stem)) * (1 - t * t * t);
        }

        private (double x, double y) StemPoint(int index)
        {
            double s = index / 12.0, sway = Sin(time * 2.6) * 1.4 * Smooth(0.2, 0.6, time);
            return (Sin(s * 3.2) * 2.2 * s + sway * s * s, (1 - Growth()) * 36 * 1.1 - s * 36);
        }

        private static double Azimuth(int index) => index / (double)PetalCount * Tau + 0.3;

        protected override void Draw(PixelFxRenderPass pass)
        {
            var top = StemPoint(12);
            if (pass != PixelFxRenderPass.Front)
            {
                FloorLight();
                Petals(top, true);
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (Growth() > 0.02) Shoot(top);
            Petals(top, false);
            if (time > Open - 0.12 && time < Wilt + 0.3)
            {
                double pulse = 0.85 + 0.15 * Sin(time * 9), k = 1 - Smooth(Wilt - 0.3, Wilt + 0.3, time);
                double cy = top.y - 4;
                painter.Circle(top.x, cy, 3.3 * k, colors[13]);
                painter.Circle(top.x - 0.5, cy - 0.5, 2.2 * k, colors[14]);
                painter.Dot(top.x - 1, cy - 1, colors[15]);
                painter.Glow(top.x, cy, 16 * pulse, colors[14], 0.5 * k);
                painter.Glow(top.x, cy, 34, colors[5], 0.2 * k);
            }
            double elapsed = time - Open + 0.12;
            if (elapsed > 0 && elapsed < 0.16)
                ExplosionDrawing.Sparkle(painter, top.x, top.y - 3, 10 * (1 - elapsed / 0.16), colors[15], colors[14], 0.6);

            for (int i = 0; i < flyingCount; i++)
            {
                ref var p = ref flying[i];
                if (p.Life > 0) NatureLeaf.Draw(painter, p.X, p.Y, 6, 2.2, p.Angle, p.Flip,
                    (colors[8], colors[9], colors[10], colors[11]), Min(1, p.Life / 0.3));
            }
            for (int i = 0; i < glyphCount; i++)
            {
                ref var g = ref glyphs[i];
                double k = (time - g.Start) / g.Life;
                if (k <= 1) Cross(g.X + Sin(k * 5 + g.Phase) * 2, g.Y - k * 24, g.Radius,
                    Sin(PI * k), Sin(k * 14 + g.Phase) > 0.8);
            }
            if (full) DrawParticles(painter, false);
            lights.Draw(painter);
        }

        private void FloorLight()
        {
            double bloom = Smooth(Open - 0.15, Open + 0.2, time) * (1 - Smooth(Wilt - 0.2, Wilt + 0.5, time));
            for (int h = 0; h < 70; h += 7)
                painter.Glow(0, -h, 22, colors[5], 0.12 * bloom * (1 - h / 80.0));

            // The original only emits the far arc of the expanding band.
            double k = Unit((time - Open + 0.12) / 0.6);
            if (k > 0 && k < 1)
            {
                double r = 6 + 30 * Cubic(k), thickness = Max(1, 3 * (1 - k));
                int count = (int)Ceiling(r * Tau * 1.2);
                for (int i = 0; i < count; i++)
                {
                    double a = (double)i / count * Tau, sn = Sin(a), cs = Cos(a);
                    if (sn >= 0) continue;
                    for (double d = thickness; d >= 0; d -= 0.5)
                    {
                        double u = d / thickness;
                        painter.Dot(cs * (r - d), 0.5 + sn * (r - d) * 0.18,
                            colors[u < 0.15 ? 15 : u < 0.4 ? 14 : u < 0.7 ? 5 : 3],
                            (1.1 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                    }
                }
            }
            double width = 6 + 16 * Smooth(0, 0.8, time);
            for (int x = (int)Floor(-width); x <= width; x++)
            {
                double u = Abs(x) / width;
                if (u > 1) continue;
                double a = Sqrt(1 - u) * Smooth(0, 0.4, time) * (1 - Smooth(Wilt, Wilt + 0.6, time));
                painter.Dot(x, 0, colors[u < 0.3 ? 6 : u < 0.65 ? 5 : 4], a);
                if (x % 5 == 0) painter.Glow(x, 0, 8, colors[5], 0.2 * a * (1 - u));
            }
        }

        private void Shoot((double x, double y) top)
        {
            var previous = StemPoint(0);
            for (int i = 1; i <= 12; i++)
            {
                var p = StemPoint(i);
                if (p.y <= 0)
                {
                    painter.Line(previous.x, previous.y, p.x, p.y, colors[5]);
                    painter.Line(previous.x + 1, previous.y, p.x + 1, p.y, colors[3]);
                }
                previous = p;
            }
            Leaf(4, true, 0.1);
            Leaf(7, false, 0.22);
            if (time <= Stem - 0.1 || time >= Open - 0.1) return;
            double b = Unit((time - Stem + 0.1) / (Bud - Stem)), w = 2 + 2.5 * b, h = 3.5 + 5 * b;
            double cy = top.y - h * 0.6;
            painter.Shade(top.x - w, cy - h, top.x + w, cy + h, (top.x, cy, w, h, colors), static (x, y, s) =>
            {
                double dx = (x - s.x) / s.w, dy = (y - s.cy) / s.h, d = Sqrt(dx * dx + dy * dy);
                if (d > 1) return default;
                return (s.colors[Cos(Atan2(dy, dx)) < -0.2 ? 10 : d > 0.7 ? 8 : 9], 1);
            });
            painter.Glow(top.x, cy, 8 + 8 * b, colors[14], 0.25 * b);
        }

        private void Leaf(int index, bool left, double delay)
        {
            var p = StemPoint(index);
            double k = Back((time - delay - 0.12) / 0.3, 1.6) * (1 - Smooth(Wilt, Wilt + 0.5, time) * 0.4);
            if (k <= 0 || p.y > -1) return;
            double a = left ? -2.6 + 0.4 * (1 - k) : -0.55 - 0.4 * (1 - k);
            NatureLeaf.Draw(painter, p.x + Cos(a) * 6 * k, p.y + Sin(a) * 6 * k, 12 * k, 3.4, a, 0.25,
                (colors[1], colors[3], colors[5], colors[6]));
        }

        private void Petals((double x, double y) top, bool back)
        {
            if (time <= Bud - 0.05) return;
            double op = Back((time - Bud) / (Open - Bud), 1.4), e = Lerp(0.15, PI / 2 - 0.2, op);
            double dy = -Cos(e), length = Lerp(8, 12, op);
            for (int i = 0; i < PetalCount; i++)
            {
                double angle = Azimuth(i), sn = Sin(angle);
                if (detached[i] || (sn < 0) != back) continue;
                double dx = Sin(e) * Cos(angle), dz = Sin(e) * sn, projected = length * Sqrt(dx * dx + dy * dy);
                if (projected < 1.5) continue;
                NatureLeaf.Draw(painter, top.x + dx * length * 0.5, top.y - 3 + dy * length * 0.5,
                    projected + 1, 3 + (1 - Abs(dz)) * 0.8, Atan2(dy, dx), back ? 0.9 : 0.2,
                    back ? (colors[8], colors[8], colors[9], colors[10]) : (colors[8], colors[9], colors[10], colors[11]));
            }
        }

        private void Cross(double x, double y, int size, double alpha, bool glint)
        {
            int cx = Round(x), cy = Round(y);
            bool Inside(int i, int j) => i == 0 && Abs(j) <= size || j == 0 && Abs(i) <= size;
            for (int j = -size - 1; j <= size + 1; j++)
            for (int i = -size - 1; i <= size + 1; i++)
            {
                if (Inside(i, j))
                    painter.Dot(cx + i, cy + j, glint && i == 0 && j == 0 ? White : colors[j < 0 || i < 0 ? 6 : 5], alpha);
                else if (Inside(i - 1, j) || Inside(i + 1, j) || Inside(i, j - 1) || Inside(i, j + 1))
                    painter.Dot(cx + i, cy + j, colors[2], alpha * 0.8);
            }
            painter.Glow(x, y, 5 + size * 2, colors[6], 0.35 * alpha);
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/butterfly.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ButterflyEffect : CritterEffect
    {
        internal const int Width = 128, Height = 88, OriginX = 64, OriginY = 44;
        internal const double Period = 3.2;
        private readonly CritterGrid grid = new CritterGrid(-22, -20, 44, 40);
        private static readonly (double start, double end)[] Bursts = { (0, 0.95), (1.5, 2.55) };
        private static readonly double[] ForeVeins = { -1.2, -0.75, -0.3 }, HindVeins = { 0.5, 1, 1.45 };
        private static readonly (double x, double y)[] Fore =
            { (0, -1), (3, -6), (8, -11), (13, -12.5), (16.5, -10.5), (16.5, -6), (13, -1.5), (7, 1), (2, 1.5) };
        private static readonly (double x, double y)[] Hind =
            { (0, 1), (6, 1.5), (11, 4), (12.5, 8.5), (10.5, 12.5), (6.5, 13.5), (3, 11), (0.5, 6) };
        private static readonly (double x, double y)[] Spots =
            { (13.2, -10.2), (15.2, -8.4), (14.6, -5.6), (11.6, -11.4) };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ButterflyEffect(timeline).Render;

        private ButterflyEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static (double x, double y) Flight(double t)
        {
            t = Wrap(t, Period);
            double a = t / Period * Tau, lift = 0;
            foreach (var (start, end) in Bursts) lift -= 3 * Sin(PI * Unit((t - start) / (end - start)));
            return (30 * Sin(a) + 6 * Sin(3 * a), 12 * Sin(2 * a + 0.4) + lift);
        }

        private static double Fold(double t)
        {
            t = Wrap(t, Period);
            foreach (var (start, end) in Bursts)
            {
                if (t < start || t >= end) continue;
                double phase = (t - start) / (end - start) * RoundPixel((end - start) * 6.3);
                return 0.14 + 0.86 * (0.5 + 0.5 * Cos(phase * Tau));
            }
            return 1;
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            var (x, y) = Flight(t);
            double fold = Fold(t);
            if (full) Dust(t);
            grid.Clear();
            Wing(Hind, fold, true);
            Wing(Fore, fold, false);
            grid.Ellipse(0, 0.5, 1.6, 2.6, colors, static (nx, ny, c) => c[nx + ny < -0.4 ? 3 : 1]);
            for (int i = 3; i < 10; i++)
            {
                grid.Set(-1, i, colors[i < 6 ? 2 : 1]);
                if (i < 8) grid.Set(0, i, colors[1]);
            }
            grid.Set(-1, -3, colors[3]);
            grid.Set(0, -3, colors[2]);
            grid.Set(-1, -4, colors[2]);
            grid.Set(0, -4, colors[1]);
            for (int s = -1; s <= 1; s += 2)
            {
                int tip = s * 4 - (s > 0 ? 0 : 1);
                grid.Line(s > 0 ? 0 : -1, -5, tip, -9.5, colors[2]);
                grid.Set(tip, -9.5, colors[6]);
            }
            grid.Outline(colors[0]);
            grid.Draw(painter, x, y);
            painter.Glow(x, y, 38, colors[4], 0.16 + 0.14 * fold);
            painter.Glow(x, y, 12, colors[5], 0.12 + 0.1 * fold);
        }

        private void Wing((double x, double y)[] points, double fold, bool hind)
        {
            // Both halves sample the same unfolded wing, mirrored about the thorax.
            for (int py = -15; py <= 16; py++)
            for (int px = 1; px <= 20; px++)
            {
                double u = (px - 0.5) / fold, v = py + 0.5;
                bool inside = false;
                double edge = double.PositiveInfinity;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    var a = points[j];
                    var b = points[i];
                    if ((b.y > v) != (a.y > v) && u < (a.x - b.x) * (v - b.y) / (a.y - b.y) + b.x) inside = !inside;
                    double dx = b.x - a.x, dy = b.y - a.y;
                    double t = Unit(((u - a.x) * dx + (v - a.y) * dy) / (dx * dx + dy * dy));
                    double x = a.x + dx * t - u, y = a.y + dy * t - v;
                    edge = Min(edge, Sqrt(x * x + y * y));
                }
                if (!inside) continue;
                uint ink = Pattern(u, v, edge, hind);
                if (fold < 0.5 && ink != colors[0]) ink = Mix(ink, colors[1], (0.5 - fold) * 1.6);
                grid.Set(px, py, ink);
                grid.Set(-px - 1, py, ink);
            }
        }

        private uint Pattern(double u, double v, double edge, bool hind)
        {
            if (edge < 1) return colors[0];
            double r = Sqrt(u * u + v * v), angle = Atan2(v, u);
            if (!hind && (u - v * 0.45 > 14.2 || (r > 12.5 && v < -4)))
            {
                foreach (var (x, y) in Spots)
                    if (Sqrt((u - x) * (u - x) + (v - y) * (v - y)) < 0.9) return colors[6];
                return colors[0];
            }
            if (hind)
            {
                if (edge < 2 && r > 8) return colors[Sin(angle * 10) > 0.5 ? 5 : 1];
                double d = Sqrt((u - 7.6) * (u - 7.6) + (v - 9.4) * (v - 9.4));
                if (d < 2.2) return colors[d < 0.7 ? 6 : d < 1.4 ? 0 : 9];
            }
            foreach (double vein in hind ? HindVeins : ForeVeins)
                if (Abs(angle - vein) * r < 0.45 && r > 3.5) return colors[1];
            return colors[r < 3 ? 2 : r < 6 ? 3 : !hind && edge < 2.4 && v < -3 ? 5 : 4];
        }

        private void Dust(double t)
        {
            int key = unchecked(seed * 7 + 1);
            for (int i = 0; i < 56; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1, 1.8);
                if (age >= life) continue;
                double born = Wrap(t - age, Period), k = age / life;
                bool flapping = false;
                foreach (var (start, end) in Bursts) flapping |= born >= start && born < end;
                var random = new PixelFxRandom(key, i);
                if (!flapping && random.Range(0, 1) < 0.45) continue;
                var pos = Flight(born);
                double x = pos.x + random.Range(-9, 9) + Sin(age * 3 + i) * 1.5;
                double y = pos.y + random.Range(-4, 8) + 7 * age + 3 * age * age;
                double twinkle = 0.5 + 0.5 * Sin(age * 11 + i * 2.1), a = Min(1, k * 8) * (1 - k);
                painter.Dot(x, y, colors[twinkle > 0.7 ? 6 : random.Range(0, 1) < 0.3 ? 9 : 5], a * 1.2);
                painter.Glow(x, y, 6, colors[4], 0.5 * a * twinkle);
                if (i % 9 == 0 && twinkle > 0.85 && k < 0.5)
                    ExplosionDrawing.Sparkle(painter, x, y, 2, colors[6], colors[5], 0.3 * a);
            }
        }
    }
}

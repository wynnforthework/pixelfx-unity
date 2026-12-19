using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/quest-complete.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class QuestCompleteEffect : UiEffect
    {
        internal const int Width = 204, Height = 92, OriginX = 102, OriginY = 46;
        internal const double Period = 2.6;
        private const double Open = 0.32, Stamp = 0.95, Pop = 2, Roll = 2.08;
        private const int SealX = 64, SealY = 4;
        private readonly UiWord word;
        private readonly uint[] fill;
        private readonly Stars stars;
        private readonly (double X, double Y, double Born, double Duration, double Length)[] glints =
            new (double, double, double, double, double)[7];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new QuestCompleteEffect(timeline).Render;

        private QuestCompleteEffect(PixelFxTimeline timeline) : base(timeline)
        {
            word = new UiWord(timeline.Settings.text ?? "QUEST COMPLETE");
            fill = new[] { colors[4], colors[5], colors[6], colors[7] };
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < glints.Length; i++)
                glints[i] = ((i / 6.0 - 0.5) * 140 + rng.Range(-6, 6), (i % 2 == 0 ? -1 : 1) * rng.Range(15, 22),
                    Stamp + 0.12 + i * 0.12 + rng.Range(0, 0.04), rng.Range(0.3, 0.45), rng.Range(3, 6));
            stars = new Stars(this, rng);
        }

        protected override void Draw(double seconds)
        {
            stars.Advance(seconds);
            double t = stars.Time;
            var (jx, jy) = Shake(t, 2, Stamp, 0.18, seed);
            double length = 66 * (t < Roll ? 1 - Pow(1 - Segment(t, 0, Open), 3) : 1 - Pow(Segment(t, Roll, Roll + 0.26), 3));
            double tail = t < Roll ? Segment(t, Open - 0.02, Open + 0.12) : 0;
            Ribbon(length, 1 + 3 * Pow(tail - 1, 3) + 2 * Pow(tail - 1, 2));
            double shine = Segment(t, 1.2, 1.5);
            if (shine > 0 && shine < 1) for (int y = -7; y < 8; y++)
            {
                double x = -76 + 152 * shine + (y + 8) * 0.6;
                if (Abs(x) >= length - 2) continue;
                painter.Dot(x, y, colors[14]);
                painter.Dot(x + 1, y, colors[13]);
            }
            int order = 0;
            for (int i = 0; i < word.Letters.Length; i++)
            {
                ref var glyph = ref word.Letters[i];
                if (glyph.Glyph == null) continue;
                double age = t - (0.2 + order++ * 0.036), x = -word.Width - 4 + glyph.Left * 2 + jx;
                if (age < 0 || Abs(x + glyph.Width) > length - 3)
                {
                    glyph.ScaleX = 0;
                    continue;
                }
                double s = age < 0.035 ? 2.6 : 2;
                glyph.Place(x - (s - 2) * glyph.Width / 2, -5 + jy - (s - 2) * 5 / 2, s, s, flash: age < 0.07 ? 1 : 0);
            }
            word.Draw(painter, fill, White, colors[3], colors[8], colors[9]);
            StampSeal(t, jx, jy);
            double k = (t - Stamp) / 0.3;
            if (k > 0 && k < 1)
            {
                double r = 12 + 13 * (1 - Pow(1 - k, 3)), rx = r * 1.15;
                painter.Shade(SealX - rx, SealY - r, SealX + rx, SealY + r, (r, rx, k, c: colors[5]), static (x, y, s) =>
                {
                    double dx = (x - SealX) / s.rx, dy = (y - SealY) / s.r, d = Sqrt(dx * dx + dy * dy);
                    return d <= 1 && d > 1 - 1.4 / s.r ? (s.k < 0.3 ? White : s.c, 1.2 - s.k) : default;
                });
            }
            if (full) foreach (var g in glints)
            {
                double u = (t - g.Born) / g.Duration;
                if (u > 0 && u < 1)
                    ExplosionDrawing.Sparkle(painter, g.X, g.Y, g.Length * Pow(Sin(u * PI), 0.7), colors[6], colors[5], 0.5);
            }
            stars.Draw(painter);
            painter.Glow(0, 0, 76, colors[4], 0.2 * Segment(t, 0.2, 0.5) * (1 - Segment(t, Roll, Roll + 0.2)));
            stars.Light(painter);
        }

        private void Ribbon(double length, double tails)
        {
            if (length < 1) return;
            if (tails > 0.02) for (int side = -1; side <= 1; side += 2)
            {
                double drop = 6 * tails, x0 = side * (length - 8), x1 = side * (length + 16 * tails);
                painter.Shade(Min(x0, x1) - 1, drop - 9, Max(x0, x1) + 1, drop + 9, (drop, x0, x1, side, colors),
                    static (x, y, s) =>
                    {
                        double u = (x - s.x0) / (s.x1 - s.x0), v = y - s.drop;
                        if (u < 0 || u > 1 || Abs(v) > 8 || u > 1 - 0.3 * (8 - Abs(v)) / 8) return default;
                        double edge = Min(8 - Abs(v), (1 - u) * (s.x1 - s.x0) * s.side);
                        return (s.colors[edge < 1 || u < 0.02 ? 8 : v < -6 ? 11 : v < 0 ? 10 : 9], 1);
                    });
                painter.Triangle((x0, 8), (side * (length - 1), 8), (x0, 8 + drop), colors[8]);
            }
            painter.Shade(-length - 1, -9, length + 1, 9, (length, colors), static (x, y, s) =>
            {
                double ax = Abs(x);
                if (ax > s.length || Abs(y) > 8) return default;
                if (Min(s.length - ax, 8 - Abs(y)) < 1) return (s.colors[8], 1);
                if (y < -6) return (s.colors[13], 1);
                if (y > 6) return (s.colors[9], 1);
                if ((Abs(y + 5.5) < 0.5 || Abs(y - 4.5) < 0.5) && RoundPixel(x) % 3 != 0 && ax < s.length - 3)
                    return (s.colors[3], 1);
                return (s.colors[y < -1 ? 12 : 11], 1);
            });
            if (tails >= 0.02) return;
            for (int side = -1; side <= 1; side += 2)
            {
                int x = RoundPixel(side * length);
                Rect(x - 2, -10, 4, 20, colors[8]);
                Rect(x - 1, -9, 1, 18, colors[12]);
                Rect(x, -9, 1, 18, colors[10]);
                painter.Dot(x - 1, -9, colors[14]);
            }
        }
    }
}

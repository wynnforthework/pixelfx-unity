using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/glitch-wipe.js. See NOTICE.txt for MIT attribution.
    internal sealed class GlitchWipeEffect : ScreenTransition
    {
        internal const double Period = 1.8;
        private const double Tick = 1.0 / 18, Start = 0.03, Covered = 0.78, Open = 0.98, End = 1.66;
        private readonly Band[] bands = new Band[Height / 5];
        private readonly int count;
        private readonly uint split;
        private struct Band
        {
            internal int Y, Height;
            internal double Offset, Enter, Exit, Span;
            internal bool Forward;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GlitchWipeEffect(timeline).Render;

        private GlitchWipeEffect(PixelFxTimeline timeline) : base(timeline)
        {
            split = colors[8];
            for (int y = 0, i = 0; y < Height; i++)
            {
                double r = PixelFxRandom.At(i, seed), f = PixelFxRandom.At(i, seed + 1);
                int h = Min(Height - y, r < 0.4 ? 5 + (int)(f * 6) : r < 0.85 ? 10 + (int)(f * 10) : 20 + (int)(f * 12));
                double a = Unit(0.5 + 0.55 * FireDrawing.Noise(y / 40.0, seed + 9) + (PixelFxRandom.At(i, seed + 2) - 0.5) * 0.25);
                double b = Unit(0.5 + 0.55 * FireDrawing.Noise(y / 40.0, seed + 19) + (PixelFxRandom.At(i, seed + 3) - 0.5) * 0.25);
                double span = 0.32 + PixelFxRandom.At(i, seed + 6) * 0.12;
                bands[count++] = new Band
                {
                    Y = y, Height = h, Span = span, Forward = PixelFxRandom.At(i, seed + 4) < 0.82,
                    Offset = PixelFxRandom.At(i, seed + 5), Enter = Start + a * (Covered - Start - span),
                    Exit = Open + b * (End - Open - span)
                };
                y += h;
            }
        }

        private static double Tear(Band b, int index, double t, bool opening)
        {
            double start = opening ? b.Exit : b.Enter, end = start + b.Span;
            if (t <= start) return 0;
            if (t >= end) return 1;
            int tick = (int)Floor((t + b.Offset * Tick) / Tick), salt = opening ? 7 : 3;
            while (tick > 0 && PixelFxRandom.At(tick, index, salt) < 0.22) tick--;
            double u = Unit((tick * Tick - b.Offset * Tick - start) / (end - start));
            double k = u < 0.5 ? 2 * u * u : 1 - Pow(-2 * u + 2, 2) / 2;
            return Unit(k + (PixelFxRandom.At(tick, index, salt + 1) - 0.6) * 0.12 * Sin(PI * u));
        }

        protected override void Draw(double t)
        {
            int frame = (int)Floor(t / Tick);
            bool opening = t >= Open;
            for (int i = 0; i < count; i++)
            {
                var b = bands[i];
                double k = Tear(b, i, t, opening);
                if (opening ? k >= 1 : k <= 0) continue;
                bool moving = k > 0 && k < 1, left = b.Forward != opening;
                int slip = moving && PixelFxRandom.At(frame, i, 11) < 0.12
                    ? RoundPixel((PixelFxRandom.At(frame, i, 12) - 0.5) * 18) : 0;
                double edge = (b.Forward ? k * Width : Width - k * Width) + slip;
                int side = left ? 1 : -1;
                for (int y = b.Y; y < b.Y + b.Height; y++)
                {
                    int jag = moving ? RoundPixel((PixelFxRandom.At(frame, y, 14) - 0.5) * 6
                        + (PixelFxRandom.At(frame >> 1, i, 15) - 0.5) * 6) : 0;
                    int x = Max(0, Min(Width, RoundPixel(edge + jag)));
                    if (left) Rect(0, y, x, 1, ink);
                    else Rect(x, y, Width - x, 1, ink);
                    if (!moving) continue;
                    int p = left ? x - 1 : x, gap = 2 + (i + frame) % 3;
                    painter.Dot(p, y, White);
                    painter.Dot(p + side * gap, y, split);
                    painter.Dot(p + side * (gap + 1), y, split);
                    painter.Dot(p - side * (gap + 1), y, colors[5]);
                    painter.Dot(p - side * (gap + 2), y, colors[4]);
                    painter.Light(p, y, White, 0.45);
                    painter.Light(p + side * (gap + 1), y, split, 0.5);
                    painter.Light(p + side * (gap + 3), y, split, 0.22);
                    painter.Light(p - side * (gap + 1), y, colors[5], 0.45);
                    painter.Light(p - side * (gap + 3), y, colors[5], 0.22);
                }
                if (!moving) continue;
                int ex = Max(0, Min(Width, RoundPixel(edge)));
                painter.Glow(ex, b.Y + b.Height * 0.5, b.Height * 0.7 + 7, (i & 1) != 0 ? split : colors[5], 0.28);
                if (full) Scatter(b, i, frame, ex, side);
            }
            if (t <= Covered || t >= Open + 0.05) return;
            for (int s = 0; s < 3; s++)
            {
                if (PixelFxRandom.At(frame, s, 90) > 0.4) continue;
                int y = (int)(PixelFxRandom.At(frame, s, 91) * Height), x = (int)(PixelFxRandom.At(frame, s, 92) * Width);
                int length = 3 + (int)(Pow(PixelFxRandom.At(frame, s, 93), 2) * 40);
                Rect(x, y, length, 1, s == 0 ? colors[4] : s == 1 ? colors[3] : split);
            }
        }

        private void Scatter(Band b, int i, int frame, int edge, int side)
        {
            double R(int salt) => PixelFxRandom.At(frame, i, salt);
            uint Pick(int salt)
            {
                int j = (int)(R(salt) * 4);
                return j == 0 ? White : j == 3 ? split : colors[7 - j];
            }

            for (int s = 0; s < b.Height; s++)
            {
                if (R(100 + s) > 0.55) continue;
                int x = edge + side * RoundPixel(Pow(R(200 + s), 2) * 22 - 4);
                painter.Dot(x, b.Y + Floor(R(300 + s) * b.Height), Pick(400 + s));
            }
            for (int s = 0; s < 4; s++)
            {
                if (R(20 + s) > 0.5) continue;
                int length = 2 + (int)(Pow(R(30 + s), 2) * 60);
                int d = (int)(Pow(R(50 + s), 1.5) * 70) + 4, y = b.Y + (int)(R(60 + s) * b.Height);
                int x = (R(40 + s) < 0.6) == (side > 0) ? edge + d : edge - d - length;
                uint c = Pick(70 + s);
                Rect(x, y, length, 1, c);
                for (int q = 0; q < length; q += 3) painter.Light(x + q, y, c, 0.35);
            }
            if (b.Height < 8 || R(80) >= 0.35) return;
            int w = 6 + (int)(R(81) * 10), h = 3 + (int)(R(82) * Min(6, b.Height - 3));
            int left = edge + side * (int)Floor(R(83) * 24 - 4) - (side < 0 ? w : 0);
            int top = b.Y + (int)(R(84) * (b.Height - h));
            uint color = R(85) < 0.5 ? colors[5] : split;
            Rect(left, top, w, 1, color);
            Rect(left, top + h - 1, w, 1, color);
            Rect(left, top, 1, h, color);
            Rect(left + w - 1, top, 1, h, color);
            for (int q = 0; q < w; q += 2) painter.Light(left + q, top, color, 0.25);
        }
    }
}

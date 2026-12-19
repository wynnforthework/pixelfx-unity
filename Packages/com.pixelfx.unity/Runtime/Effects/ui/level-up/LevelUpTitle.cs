using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class LevelUpEffect
    {
        private void Rays(double t)
        {
            double k = Expo(Segment(t, Landed, Landed + 0.2)) * (1 - Pow(Segment(t, Exit - 0.15, Exit + 0.1), 2));
            if (k <= 0.02) return;
            for (int i = 0; i < 20; i++)
            {
                double a = i / 20.0 * (2 * PI) + 0.08, ca = Cos(a), sa = Sin(a);
                if (Abs(sa) < 0.4) continue;
                double r = 1 / Sqrt(Pow(ca / 52, 2) + Pow(sa / 12, 2)) + 2 * k;
                double length = (i % 2 == 0 ? 15 + 7 * PixelFxRandom.At(i, 9) : 7 + 4 * PixelFxRandom.At(i, 8)) * k;
                if (length < 1) continue;
                double light = 0.75 + 0.25 * Sin(t * 7 + i * 2.1), x = ca * r, y = Baseline - 7 + sa * r;
                painter.Line(x, y, x + ca * length, y + sa * length, (colors, light), static (q, s) =>
                    (s.colors[q < 0.3 ? 7 : q < 0.6 ? 6 : 5], s.light * (q < 0.55 ? 1.3 : 1.3 * (1 - q) / 0.45)));
            }
        }

        private void Title(double t)
        {
            double done = (t - Landed) / 0.12;
            for (int i = 0; i < rise.LetterCount; i++)
            {
                var letter = rise.Letters[i];
                ref var glyph = ref word.Letters[letter.Index];
                double pop = (t - letter.Pop) / 0.07, hop = Segment(t, letter.Pop - 0.1, letter.Pop);
                if (t < letter.Born || pop >= 1)
                {
                    glyph.ScaleX = 0;
                    continue;
                }
                double sx = 2, sy = 2, flash = letter.Flash;
                if (!letter.Landed && letter.Speed > 150)
                {
                    sx = 1.8;
                    sy = 2.3;
                }
                if (letter.Squash > 0)
                {
                    sx = 2 * (1 + 0.22 * letter.Squash);
                    sy = 2 * (1 - 0.22 * letter.Squash);
                }
                if (hop > 0 && pop <= 0)
                {
                    sx = 2 * (1 - 0.1 * hop);
                    sy = 2 * (1 + 0.15 * hop);
                }
                if (pop > 0)
                {
                    sx = sy = 2 * (1 + 0.3 * pop);
                    flash = 1;
                }
                if (done > 0 && done < 1) flash = Max(flash, 1 - done);
                glyph.Place(letter.Center - letter.Width * sx / 2, Baseline + letter.Offset - 7 * sy - 3 * (1 - Pow(1 - hop, 2)),
                    sx, sy, Unit((t - letter.Born) / 0.05), flash);
            }
            double sh = Segment(t, Shine, Shine + 0.34);
            double? shine = sh > 0 && sh < 1 ? -word.Width - 14 + (word.Width * 2 + 30) * ((1 - Cos(PI * sh)) / 2) : (double?)null;
            word.Draw(painter, fill, White, colors[2], colors[0], Scale(colors[0], 0.5), shine: shine, shineY: Baseline - 14, glint: colors[6]);
            if (shine > -word.Width && shine < word.Width) painter.GlowLine(shine.Value, Baseline - 14, shine.Value + 8.4, Baseline, 9, colors[6], 0.3);
            double hold = Smooth(0.9, 1.2, t) * (1 - Smooth(Exit, Exit + 0.4, t));
            if (hold > 0) painter.Glow(0, Baseline - 7, 50, colors[5], 0.22 * hold + (done > 0 && done < 1 ? 0.3 * (1 - done) : 0));
            for (int i = 0; i < rise.LetterCount; i++)
            {
                var letter = rise.Letters[i];
                double u = (t - letter.Pop - 0.07) / 0.16;
                if (u > 0 && u < 1) ExplosionDrawing.Sparkle(painter, letter.Center, Baseline - 7, 6 * (1 - u) * (1 - u), colors[6], colors[5], 0.5);
            }
            double g = (t - Shine - 0.3) / 0.26;
            if (g > 0 && g < 1) ExplosionDrawing.Sparkle(painter, word.Width - 2, Baseline - 13, 7 * Sin(g * PI), colors[6], colors[5], 0.6);
            if (full) foreach (var star in rise.Stars)
            {
                double u = (t - star.Born) / star.Duration;
                if (u > 0 && u < 1) ExplosionDrawing.Sparkle(painter, star.X, star.Y, star.Length * Pow(Sin(u * PI), 0.7), colors[6], colors[5], 0.5);
            }
        }
    }
}

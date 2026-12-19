using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/charmed.js and status/_lib.js. Outlined hearts adapted from Sprite Fusion heal.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CharmedEffect
    {
        internal const int Width = 60, Height = 76, OriginX = 30, OriginY = 68;
        internal const double Period = 2.4;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private static readonly string[] Small = { ".#.#.", "#####", "#####", ".###.", "..#.." };
        private static readonly string[] Large = { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." };
        private readonly StatusEyes eyes = new StatusEyes();

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CharmedEffect(timeline).Render;

        private CharmedEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (shape.Refresh()) eyes.Refresh(shape);
            double t = seconds % Period, beat = Period / 2, phase = (t % beat + beat) % beat;
            double thump = Exp(-Pow((phase - 0.04) / 0.07, 2)) + 0.6 * Exp(-Pow((phase - 0.26) / 0.07, 2));
            int top = shape.HasBody ? shape.Top : -38;
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Glow(0, top - 8, 26 + 8 * thump, colors[3], 0.16 + 0.22 * thump);
                if (full) DrawHearts(top, t, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                shape.DrawTint(painter, 0, 0);
                DrawFace();
                if (full) DrawHearts(top, t, false);
                DrawHeart(top - 10, phase, thump);
                if (full) DrawGlints(top - 10, t);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawFace()
        {
            for (int i = 0; i < eyes.Count; i++)
            {
                var eye = eyes[i];
                for (int j = 0; j < eye.Count; j++)
                {
                    var point = eye.Pixels[j];
                    painter.Dot(shape.Left + point.X, shape.Top + point.Y, colors[point.Y == eye.Top ? 3 : 2]);
                }
                painter.Dot(shape.Left + eye.Left, shape.Top + eye.Top + 1, colors[6]);
                uint blush = Mix(eye.Skin, colors[3], 0.55);
                int x = shape.Left + (eye.Left < shape.Width / 2.0 ? eye.Left - 1 : eye.Right);
                painter.Dot(x, shape.Top + eye.Bottom + 1, blush);
                painter.Dot(x + 1, shape.Top + eye.Bottom + 1, blush);
            }
        }

        private void DrawHearts(int top, double t, bool back)
        {
            for (int i = 0; i < 12; i++)
            {
                if ((i % 3 == 0) != back) continue;
                var cycle = new PixelFxRandom(seed + 4, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period;
                double life = cycle.Range(1.3, 1.9);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 4, i);
                double u = age / life, side = r.Range(0, 1) < 0.5 ? -1 : 1;
                double phase = r.Range(0, 2 * PI);
                bool big = r.Range(0, 1) < 0.3;
                double x = side * r.Range(4, 15) + Sin(age * 4 + phase) * 2.2;
                double y = top + r.Range(8, 30) - age * r.Range(14, 22);
                if (u > 0.88)
                {
                    double k = 1 - (u - 0.88) / 0.12;
                    ExplosionDrawing.Sparkle(painter, x, y, 2 * k, colors[5], colors[4], 0.4 * k);
                    continue;
                }
                double fade = Min(1, u * 6);
                int c = back ? 1 : 2;
                StatusIcon.Draw(painter, x, y, 4, big ? Large : Small, colors[0], colors[c], colors[c + 1], colors[c + 2], fade);
                if (!back) painter.Dot(x - (big ? 2 : 1), y - 1, colors[6]);
                painter.Glow(x, y, 6, colors[3], (back ? 0.12 : 0.22) * fade);
            }
        }

        private void DrawHeart(int y, double phase, double thump)
        {
            double size = 5.6 * (1 + 0.24 * thump);
            DrawRing(y, (phase - 0.04) / 0.5, 1);
            DrawRing(y, (phase - 0.26) / 0.5, 0.6);
            StatusIcon.Draw(painter, 0, y, 9, null, colors[0], colors[2], colors[3], colors[4], heartSize: size);
            double x = -Floor(size * 0.55 + 0.5), row = y - Floor(size * 0.45 + 0.5);
            painter.Dot(x, row, colors[6]);
            painter.Dot(x + 1, row, colors[5]);
            painter.Dot(x, row + 1, colors[5]);
            painter.Glow(0, y, 12 + 6 * thump, colors[4], 0.3 + 0.4 * thump);
            if (thump > 0.5) ExplosionDrawing.Sparkle(painter, size * 0.9, y - size * 0.8,
                3 * thump, colors[5], colors[4], 0.4 * thump);
        }

        private void DrawRing(int y, double u, double power)
        {
            if (u < 0 || u > 1) return;
            double outer = 5.6 * (1.25 + 1.3 * u), inner = outer - 1.3;
            int extent = (int)Ceiling(outer * 1.2) + 1;
            for (int dy = -extent; dy <= extent; dy++)
            for (int dx = -extent; dx <= extent; dx++)
                if (StatusIcon.Heart((dx + 0.5) / outer, (dy + 0.5) / outer) &&
                    !StatusIcon.Heart((dx + 0.5) / inner, (dy + 0.5) / inner))
                    painter.Dot(dx, y + dy, colors[u < 0.3 ? 5 : 4], (1 - u) * power * 1.3);
        }

        private void DrawGlints(int y, double t)
        {
            for (int i = 0; i < 8; i++)
            {
                var cycle = new PixelFxRandom(seed + 2, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(0.3, 0.5);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 2, i);
                double angle = r.Range(0, 2 * PI), d = r.Range(8, 15), f = Sin(PI * (age / life));
                ExplosionDrawing.Sparkle(painter, Cos(angle) * d, y + Sin(angle) * d * 0.8,
                    1.6 * f, colors[5], colors[4], 0.3 * f);
            }
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/sleep.js and status/_lib.js. Shaded letters adapted from Sprite Fusion heal.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SleepEffect
    {
        internal const int Width = 60, Height = 82, OriginX = 26, OriginY = 74;
        internal const double Period = 2.4;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private readonly StatusEyes eyes = new StatusEyes();
        private static readonly string[][] Glyphs =
        {
            new[] { "#####", "...#.", "..#..", ".#...", "#####" },
            new[] { "#######", ".....#.", "....#..", "...#...", "..#....", ".#.....", "#######" },
            new[] { ".#######.", "#########", "......##.", ".....##..", "....##...", "...##....", "..##.....", "#########", ".#######." },
            new[] { ".#########.", "###########", ".......###.", "......###..", ".....###...", "....###....", "...###.....", "..###......", ".###.......", "###########", ".#########." },
        };
        private readonly (int Index, double Age)[] letters = new (int, double)[3];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SleepEffect(timeline).Render;

        private SleepEffect(PixelFxTimeline timeline)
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
            if (pass != PixelFxRenderPass.Back)
            {
                if (shape.Refresh()) eyes.Refresh(shape);
                int left = shape.HasBody ? shape.Left : -12, top = shape.HasBody ? shape.Top : -38;
                int width = shape.HasBody ? shape.Width : 24;
                double t = seconds % Period;
                shape.DrawTint(painter, 0, 0);
                ShutEyes();
                double breath = 0.5 + 0.5 * Sin(t / Period * (2 * PI) * 2);
                painter.Glow(0, top + 10, 24, colors[3], 0.1 + 0.1 * breath);
                if (full) DrawMotes(left, top, width, t);
                DrawLetters(left + width * 0.78, top + 7, t);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void ShutEyes()
        {
            for (int i = 0; i < eyes.Count; i++)
            {
                var eye = eyes[i];
                for (int j = 0; j < eye.Count; j++)
                {
                    var p = eye.Pixels[j];
                    painter.Dot(shape.Left + p.X, shape.Top + p.Y, eye.Skin);
                }
                int y = shape.Top + eye.Bottom - 1;
                for (int x = eye.Left; x <= eye.Right; x++) painter.Dot(shape.Left + x, y, 0xff1f1726u);
                painter.Dot(shape.Left + eye.Left - 1, y - 1, 0xff1f1726u);
                painter.Dot(shape.Left + eye.Right + 1, y - 1, 0xff1f1726u);
            }
        }

        private void DrawMotes(int left, int top, int width, double t)
        {
            for (int i = 0; i < 5; i++)
            {
                var cycle = new PixelFxRandom(seed + 6, i, 911);
                double u = (t - cycle.Range(0, Period) + Period) % Period / Period;
                var r = new PixelFxRandom(seed + 6, i);
                double x = left + width * r.Range(0.3, 1.1) + Sin(u * (2 * PI) + r.Range(0, 2 * PI)) * 3;
                double y = top + r.Range(-6, 8) - u * 10;
                double radius = r.Range(3, 5) * (0.8 + 0.4 * u);
                painter.Glow(x, y, radius * 2.4, colors[3], 0.1 * Sin(PI * u));
            }
            for (int i = 0; i < 14; i++)
            {
                var cycle = new PixelFxRandom(seed + 4, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(1.2, 2);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 4, i);
                double x = left + width * r.Range(0.4, 1.1) + Sin(age * 2 + r.Range(0, 2 * PI)) * 2;
                double y = top + r.Range(0, 10) - age * r.Range(10, 18);
                double tw = Sin(PI * (age / life)) * (0.6 + 0.4 * Sin(age * 9 + r.Range(0, 2 * PI)));
                if (tw < 0.15) continue;
                if (tw > 0.7 && r.Range(0, 1) < 0.4)
                    ExplosionDrawing.Sparkle(painter, x, y, 1, colors[4], colors[3], 0.3 * tw);
                painter.Dot(x, y, colors[tw > 0.6 ? 5 : 4], tw * 1.3);
            }
        }

        private static (double X, double Y, int Size) Letter(double x, double y, int index, double u)
        {
            double side = index % 2 == 1 ? 1 : 0.6;
            return (x + 13 * side * u + 2.5 * Sin(2 * PI * 1.1 * u + index * 2.1),
                y - 32 * (1 - Pow(1 - u, 1.35)), u < 0.18 ? 0 : u < 0.42 ? 1 : u < 0.68 ? 2 : 3);
        }

        private void DrawLetters(double x, double y, double t)
        {
            // Draw the oldest first so new letters cover their dotted trails.
            for (int i = 0; i < 3; i++)
            {
                double age = ((t - i * Period / 3) % Period + Period) % Period / Period;
                int j = i;
                while (j > 0 && letters[j - 1].Age < age)
                {
                    letters[j] = letters[j - 1];
                    j--;
                }
                letters[j] = (i, age);
            }
            foreach (var (index, u) in letters)
            {
                var z = Letter(x, y, index, u);
                if (u > 0.9)
                {
                    double k = (u - 0.9) / 0.1, d = 3 + 6 * Sqrt(k);
                    if (full)
                        for (int j = 0; j < 7; j++)
                        {
                            double angle = j / 7.0 * (2 * PI) + index;
                            painter.Dot(z.X + Cos(angle) * d, z.Y + Sin(angle) * d * 0.8, colors[5 - j % 2], 1.2 - k);
                        }
                    painter.Glow(z.X, z.Y, 10, colors[3], 0.25 * (1 - k));
                    continue;
                }
                if (full)
                    for (int j = 1; j <= 5 && u - j * 0.025 >= 0.05; j += 2)
                    {
                        var q = Letter(x, y, index, u - j * 0.025);
                        painter.Dot(q.X - 1, q.Y + 4 + q.Size, colors[3], (1 - j / 7.0) * 0.9);
                    }
                int c = u > 0.78 ? 0 : 1;
                double alpha = Min(1, u / 0.06);
                StatusIcon.Draw(painter, z.X, z.Y, 7, Glyphs[z.Size], colors[c], colors[c + 1], colors[c + 2], colors[c + 3], alpha);
                if (c == 1) painter.Dot(z.X - 2 - z.Size, z.Y - 2 - z.Size * 0.8, colors[5]);
                painter.Glow(z.X, z.Y, 7 + z.Size * 3, colors[3], (c == 0 ? 0.12 : 0.26) * alpha);
            }
        }
    }
}

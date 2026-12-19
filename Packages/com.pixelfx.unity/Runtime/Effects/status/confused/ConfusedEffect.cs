using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/confused.js and status/_lib.js. Shaded marks adapted from Sprite Fusion heal.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ConfusedEffect
    {
        internal const int Width = 60, Height = 78, OriginX = 30, OriginY = 70;
        internal const double Period = 2.4;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private readonly StatusEyes eyes = new StatusEyes();
        private static readonly string[][] Glyphs =
        {
            new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
            new[] { ".####.", "##..##", "....##", "...##.", "..##..", "..##..", "......", "..##..", "..##.." },
            new[] { ".#####.", "##...##", "##...##", ".....##", "....##.", "...##..", "...##..", ".......", "...##..", "...##.." },
        };
        private static readonly (int X, int Y, double Start, int Size)[] Marks =
            { (-12, -5, 0, 2), (12, -8, 0.8, 1), (1, -17, 1.6, 2) };
        private readonly (double X, double Y)[] arm = new (double, double)[73];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ConfusedEffect(timeline).Render;

        private ConfusedEffect(PixelFxTimeline timeline)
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
            double t = seconds % Period;
            int top = shape.HasBody ? shape.Top : -38;
            if (pass != PixelFxRenderPass.Front) painter.Glow(0, top - 7, 16, colors[3], 0.22);
            if (pass != PixelFxRenderPass.Back)
            {
                shape.DrawTint(painter, 0, 0);
                DrawGaze((int)Floor(t / Period * 6) % 2 == 0);
                DrawSpiral(top - 7, t);
                foreach (var mark in Marks)
                    DrawMark(mark.X, top + mark.Y, mark.Start, mark.Size, t);
                if (full) DrawGlitter(top - 7, t);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawGaze(bool left)
        {
            for (int i = 0; i < eyes.Count; i++)
            {
                var eye = eyes[i];
                for (int j = 0; j < eye.Count; j++)
                {
                    var p = eye.Pixels[j];
                    painter.Dot(shape.Left + p.X, shape.Top + p.Y, 0xff17121fu);
                }
                painter.Dot(shape.Left + (left ? eye.Left : eye.Right), shape.Top + eye.Top, Hex(0xffffff));
            }
        }

        private void DrawSpiral(int cy, double t)
        {
            double phase = t / Period * (2 * PI), breathe = 1 + 0.08 * Sin(phase * 4);
            for (int i = 0; i <= 72; i++)
            {
                double u = i / 72.0, angle = u * 1.8 * (2 * PI) - phase * 2;
                double r = (0.8 + 6.6 * u) * breathe;
                arm[i] = (Cos(angle) * r, cy + Sin(angle) * r * 0.9);
                if (u <= 0.45) continue;
                var a = arm[i - 1];
                painter.Line(a.X + 0.5, a.Y + 0.7, arm[i].X + 0.5, arm[i].Y + 0.7, colors[1]);
            }
            for (int i = 1; i <= 72; i++)
            {
                double u = i / 72.0;
                var a = arm[i - 1];
                var b = arm[i];
                painter.Line(a.X, a.Y, b.X, b.Y, colors[u > 0.88 ? 5 : u > 0.62 ? 4 : u > 0.3 ? 3 : 2]);
                if (i % 6 == 0) painter.Light(b.X, b.Y, colors[3], 0.4 * u);
            }
            ExplosionDrawing.Sparkle(painter, arm[72].X, arm[72].Y, 2, colors[4], colors[3], 0.5);
            painter.Glow(0, cy, 13, colors[3], 0.28);
        }

        private void DrawMark(int cx, int cy, double start, int maxSize, double t)
        {
            double age = ((t - start) % Period + Period) % Period;
            if (age > 1.9) return;
            double v = Min(1, age / 0.16) - 1, pop = 1 + 4 * Pow(v, 3) + 3 * Pow(v, 2);
            double fade = Max(0, Min(1, (age / 1.9 - 0.82) / 0.18));
            int size = Max(0, (int)Floor(maxSize * pop * (1 - fade) + (pop > 1.1 ? 1 : 0) + 0.5));
            if (pop < 0.3 || size == 0 && fade > 0.6) return;
            double x = cx + Sin(age * 3.3 + start) * 0.8;
            double y = cy + Sin(age * 5 + start * 3) * 1.6 - age * 2;
            if (age < 0.2)
            {
                double k = age / 0.2, a = 4 + 7 * k, b = a + 3 * (1 - k);
                if (full)
                    for (int j = 0; j < 8; j++)
                    {
                        double angle = j / 8.0 * (2 * PI) + 0.2, dx = Cos(angle), dy = Sin(angle);
                        painter.Line(x + dx * a, y + dy * a, x + dx * b, y + dy * b, colors[9 - j % 2], 1 - k);
                    }
                painter.Glow(x, y, 16, colors[8], 0.45 * (1 - k));
            }
            StatusIcon.Draw(painter, x, y, 7, Glyphs[Min(2, size)], colors[6], colors[7], colors[8], colors[9]);
            painter.Glow(x, y, 10 + size * 2, colors[8], 0.28 * (1 - fade));
        }

        private void DrawGlitter(int cy, double t)
        {
            for (int i = 0; i < 10; i++)
            {
                var cycle = new PixelFxRandom(seed + 2, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(0.35, 0.6);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 2, i);
                double angle = r.Range(0, 2 * PI), u = age / life, d = 6 + age * r.Range(12, 22);
                double x = Cos(angle) * d, y = cy + Sin(angle) * d * 0.8;
                if (Sin(PI * u) > 0.6 && r.Range(0, 1) < 0.5)
                    ExplosionDrawing.Sparkle(painter, x, y, 1, colors[4], colors[3], 0.3);
                else painter.Dot(x, y, colors[u < 0.5 ? 5 : 4], 1.2 - u);
            }
        }
    }
}

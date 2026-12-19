using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/stunned.js and status/_lib.js. Orbiting shaded icons adapted from Sprite Fusion heal.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StunnedEffect
    {
        internal const int Width = 60, Height = 64, OriginX = 30, OriginY = 56;
        internal const double Period = 2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private const double Tau = 2 * PI;
        private static readonly string[] Star = { "...#...", "..###..", "#######", ".#####.", "..###..", ".##.##.", ".#...#." };
        private readonly char[,] stamp = new char[19, 19];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new StunnedEffect(timeline).Render;

        private StunnedEffect(PixelFxTimeline timeline)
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
            shape.Refresh();
            int top = shape.HasBody ? shape.Top : -38, width = shape.HasBody ? shape.Width : 24;
            double t = seconds % Period;
            if (pass != PixelFxRenderPass.Front) Orbit(t, top + 2, width * 0.62, true);
            if (pass != PixelFxRenderPass.Back)
            {
                shape.DrawTint(painter, 0, 0);
                Orbit(t, top + 2, width * 0.62, false);
                if (full) Twinkles(t, top, width);
                painter.Glow(0, top + 1, 26, colors[4], 0.13);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private uint Ink(int index, bool far) => far ? Mix(colors[index], colors[7], 0.3) : colors[index];

        private void Orbit(double t, double cy, double radius, bool far)
        {
            for (int i = 0; i < 5; i++)
            {
                double angle = Tau * (2 * t / Period + i / 5.0), s = Sin(angle);
                if ((s >= 0) == far) continue;
                double x = Cos(angle) * radius, y = cy + s * 4.5, depth = 0.5 + 0.5 * s;
                if (i % 2 != 0)
                {
                    bool up = Floor(t * 8 + i * 0.5) % 2 == 0;
                    double bob = Sin(t / Period * Tau * 4 + i) * 0.7;
                    Icon(x, y - 3 + bob, far, true, up, 0, 0);
                    continue;
                }
                if (full)
                    for (int k = 1; k <= 12; k++)
                    {
                        double a = angle - k * 0.085;
                        if ((Sin(a) >= 0) == far ||
                            PixelFxRandom.At(i, k, (int)Floor((t / Period * 2 + k * 0.37) * 9)) < 0.25) continue;
                        double tx = Cos(a) * radius, ty = cy - 1 + Sin(a) * 4.5;
                        painter.Dot(tx, ty, Ink(k < 4 ? 6 : k < 8 ? 5 : 4, far), 1.1 - k / 13.0);
                        if (k < 6) painter.Light(tx, ty, colors[4], 0.3 * (1 - k / 6.0));
                    }
                if (depth > 0.55)
                    Icon(x, y - 1, far, false, false, 4 + 0.8 * depth, t / Period * Tau * 3 + i);
                else
                    StatusIcon.Draw(painter, x, y - 1, 5, Star, colors[0], Ink(3, far), Ink(4, far), Ink(5, far));
                painter.Dot(x, y - 1, colors[far ? 5 : 6]);
                painter.Glow(x, y - 1, 11, colors[4], 0.24 + 0.3 * depth);
                painter.Glow(x, y - 1, 4, colors[6], 0.3 * depth);
                double diff = angle - PI / 2;
                double flare = Exp(-Pow(Atan2(Sin(diff), Cos(diff)) / 0.32, 2));
                if (!far && flare > 0.08)
                    ExplosionDrawing.Flare(painter, x, y - 1, 9 * flare, flare, colors[5], colors[4]);
            }
        }

        private static char Bird(int dx, int dy, bool up)
        {
            if (dx == 3 && dy == -2) return 'e';
            if ((dx == 5 || dx == 4) && dy == -1) return dx == 5 ? 'b' : '#';
            bool wing = up
                ? (dx == -1 && (dy == -1 || dy == -2)) || (dx == -2 && (dy == -2 || dy == -3))
                    || (dx == -3 && (dy == -3 || dy == -4))
                : (dx == -1 && (dy == 1 || dy == 2)) || (dx == -2 && (dy == 2 || dy == 3)) || (dx == 0 && dy == 1);
            if (wing) return 'w';
            double x = dx + 0.5, y = dy + 0.5;
            if (Pow(x / 3.3, 2) + Pow((y - 0.6) / 1.9, 2) <= 1 ||
                Pow(x - 2.8, 2) + Pow(y + 1.2, 2) <= 1.7 * 1.7) return '#';
            return (dx == -4 && (dy == -1 || dy == 0)) || (dx == -5 && dy == -1) ? '#' : '.';
        }

        private static char RotatedStar(double x, double y, double radius, double c, double s)
        {
            double u = (x * c + y * s) / radius, v = (-x * s + y * c) / radius;
            double angle = Atan2(v, u) + PI / 2, segment = Tau / 5;
            double k = 1 - Abs((angle % segment + segment) % segment - segment / 2) / (segment / 2);
            return Sqrt(u * u + v * v) <= 1 - (1 - 0.44) * Pow(k, 0.8) ? '#' : '.';
        }

        private void Icon(double x, double y, bool far, bool bird, bool up, double radius, double spin)
        {
            int left = (int)Floor(x + 0.5) - 9, top = (int)Floor(y + 0.5) - 9;
            double c = Cos(spin), s = Sin(spin);
            for (int j = 0; j < 19; j++)
            for (int i = 0; i < 19; i++)
                stamp[i, j] = bird ? Bird(far ? i - 9 : 9 - i, j - 9, up)
                    : RotatedStar(i - 8.5, j - 8.5, radius, c, s);

            int start = bird ? 8 : 3;
            for (int j = 1; j < 18; j++)
            for (int i = 1; i < 18; i++)
            {
                char p = stamp[i, j];
                bool north = stamp[i, j - 1] != '.', south = stamp[i, j + 1] != '.';
                bool west = stamp[i - 1, j] != '.', east = stamp[i + 1, j] != '.';
                if (p == '.')
                {
                    if (north || south || west || east) painter.Dot(left + i, top + j, colors[bird ? 7 : 0]);
                    continue;
                }
                int ink = p == 'b' ? 11 : p == 'w' ? 8 : !north || !west ? start + 2 : !south || !east ? start : start + 1;
                painter.Dot(left + i, top + j, p == 'e' ? colors[7] : Ink(ink, far));
            }
        }

        private void Twinkles(double t, int top, int width)
        {
            for (int i = 0; i < 14; i++)
            {
                var cycle = new PixelFxRandom(seed + 3, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(0.25, 0.5);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 3, i);
                double angle = r.Range(0, Tau), k = Sin(PI * (age / life));
                double x = Cos(angle) * width * r.Range(0.45, 0.95), y = top + 1 + Sin(angle) * 7 - r.Range(0, 9);
                double arm = Floor(r.Range(1, 2.6) * k + 0.5);
                if (arm < 1) painter.Dot(x, y, colors[6], k * 1.4);
                ExplosionDrawing.Sparkle(painter, x, y, arm, colors[5], colors[4], 0.35 * k);
            }
        }
    }
}

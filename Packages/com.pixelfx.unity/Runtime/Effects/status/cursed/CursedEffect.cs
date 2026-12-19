using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/cursed.js and status/_lib.js. Lit smoke and skull adapted from Sprite Fusion poison.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CursedEffect
    {
        internal const int Width = 64, Height = 84, OriginX = 32, OriginY = 76;
        internal const double Period = 2.4;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private readonly StatusEyes eyes = new StatusEyes();
        private static readonly double[] TrailRows = { 0.12, 0.1, 0.5, 0.48 };
        private static readonly string[] Skull =
        {
            "...#####...",
            ".#########.",
            "###########",
            "##eee#eee##",
            "##eEe#eEe##",
            "##eee#eee##",
            "#####.#####",
            ".####.####.",
            "..#######..",
            "..#.#.#.#..",
            "...#####...",
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CursedEffect(timeline).Render;

        private CursedEffect(PixelFxTimeline timeline)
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
            double t = seconds % Period, wave = Sin(t / Period * (2 * PI));
            double tide = 0.3 + 0.12 * wave;
            if (pass != PixelFxRenderPass.Front)
            {
                DrawPool(wave);
                if (full && shape.HasBody) DrawTrails(t, false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                int top = shape.HasBody ? shape.Top : -38, height = shape.HasBody ? shape.Height : 38;
                if (shape.HasBody)
                {
                    shape.DrawTint(painter, 0, 0);
                    DrawStain(t, tide);
                    DrawEyes();
                    if (full) DrawTrails(t, true);
                }
                if (t >= 0.5 && t < 2.1) DrawSkull(top, t);
                painter.Glow(0, top + height * (1 - tide), 24, colors[4], 0.2);
                painter.Glow(0, top + height * 0.45, 30, colors[3], 0.12);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawPool(double wave)
        {
            double cx = 0, rx = 14 + 2 * wave;
            if (shape.HasBody)
            {
                int left = shape.Edge(1, -1, false).X, right = shape.Edge(1, 1, false).X;
                cx = shape.Left + (left + right + 1) / 2.0;
                rx = (right - left) / 2.0 + 7 + 2 * wave;
            }
            for (int x = (int)Floor(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                double q = Abs(x + 0.5 - cx) / rx, n = PixelFxRandom.At(x, 31);
                if (q > 1 + n * 0.12) continue;
                painter.Dot(x, 0, colors[q > 0.8 ? 4 : n < 0.2 ? 3 : 2]);
                if (q < 0.85) painter.Dot(x, 1, colors[1]);
                if (q < 0.55 && n < 0.7) painter.Dot(x, 2, colors[1]);
            }
            for (int y = -4; y < 4; y++)
            for (int x = (int)Floor(cx - rx - 6); x < cx + rx + 6; x++)
            {
                double dx = (x + 0.5 - cx) / (rx + 6), dy = (y + 0.5) / 4;
                double d = Sqrt(dx * dx + dy * dy);
                if (d < 1) painter.Light(x, y, colors[4], 0.2 * (1 - d) * (1 - d));
            }
        }

        private void DrawStain(double t, double tide)
        {
            for (int x = 0; x < shape.Width; x++)
            {
                double level = tide + 0.13 * SciFiNoise.TileFbm(x * 0.35, t / Period * 4, 0, 4, seed, 2);
                for (int y = 0; y < shape.Height; y++)
                {
                    if (!shape.Covered(x, y)) continue;
                    double up = 1 - (y + 0.5) / shape.Height;
                    if (up > level + 0.035) continue;
                    uint c = up > level - 0.02 ? colors[6] : up > level - 0.06 ? colors[4]
                        : Mix(colors[1], colors[3], Min(1, shape.Luma(x, y) * 1.6));
                    painter.Dot(shape.Left + x, shape.Top + y, c);
                }
                int row = (int)Floor((1 - level) * shape.Height);
                if (shape.Covered(x, row)) painter.Glow(shape.Left + x, shape.Top + row, 4, colors[5], 0.14);
            }
        }

        private void DrawEyes()
        {
            for (int i = 0; i < eyes.Count; i++)
            {
                var e = eyes[i];
                for (int j = 0; j < e.Count; j++)
                {
                    var p = e.Pixels[j];
                    painter.Dot(shape.Left + p.X, shape.Top + p.Y, colors[p.Y == e.Top ? 7 : 5]);
                }
                painter.Glow(shape.Left + (e.Left + e.Right + 1) / 2.0,
                    shape.Top + (e.Top + e.Bottom + 1) / 2.0, 5, colors[5], 0.4);
            }
        }

        private static double Smooth(double u)
        {
            u = Min(1, Max(0, u));
            return u * u * (3 - 2 * u);
        }

        private void DrawTrails(double t, bool front)
        {
            int side = front ? -1 : 1;
            for (int j = front ? 0 : 1; j < 4; j += 2)
            {
                var p = shape.Edge(TrailRows[j], side, false);
                int x0 = shape.Left + p.X + (front ? 0 : 1), y0 = shape.Top + p.Y;
                for (int i = 17; i >= 0; i--)
                {
                    double age = ((t - i / 18.0 * Period - j * 0.37) % Period + Period) % Period;
                    double u = age / 1.6;
                    if (u >= 1) continue;
                    double sway = Sin((t - age) / Period * (2 * PI) * 2 + j * 1.7) * 4 * Min(1, u * 1.6);
                    double x = x0 + side * u * 7 + sway + (PixelFxRandom.At(i, j, 71) - 0.5) * 2.5 * u;
                    double y = y0 - age * 19 - 5 * u * u;
                    double r = (1.3 + 3.6 * (1 - Pow(1 - u, 3))) * (0.7 + 0.6 * PixelFxRandom.At(i, j, 72));
                    double k = Smooth(u / 0.12) * (1 - Smooth((u - 0.45) / 0.55)) * (front ? 0.5 : 0.62);
                    uint c = Mix(PixelFxRandom.At(i, j, 70) < 0.5 ? colors[4] : Mix(colors[4], colors[3], 0.4),
                        colors[1], u * 0.85);
                    BlendDisc(x, y, r * 1.08, c, k * 0.4);
                    BlendDisc(x + r * 0.05, y + r * 0.08, r * 0.76, c, k * 0.55);
                    BlendDisc(x - r * 0.22, y - r * 0.3, r * 0.48, Mix(c, colors[6], 0.25), k * 0.38 * (1 - u * 0.6));
                    if (i % 3 == 0) painter.Glow(x, y, r * 1.6, colors[4], 0.08 * k);
                }
            }
        }

        // Match the source painter's weighted channels before truncating each translucent layer.
        private void BlendDisc(double cx, double cy, double radius, uint c, double alpha)
        {
            if (alpha <= 0.004) return;
            if (radius < 0.5)
            {
                painter.BlendPixel(cx, cy, c, alpha);
                return;
            }
            for (int y = (int)Ceiling(cy - radius - 0.5); y + 0.5 <= cy + radius; y++)
            for (int x = (int)Ceiling(cx - radius - 0.5); x + 0.5 <= cx + radius; x++)
            {
                double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                if (dx * dx + dy * dy <= radius * radius) painter.BlendPixel(x, y, c, alpha);
            }
        }

        private void DrawSkull(int top, double t)
        {
            double glitch = t < 0.75 ? 1 - (t - 0.5) / 0.25 : t > 1.85 ? (t - 1.85) / (2.1 - 1.85) : 0;
            int f = (int)Floor(t * 30);
            double y = top - 12 + Sin(t / Period * (2 * PI) * 2) * 1.2;
            if (glitch < 0.15 || PixelFxRandom.At(f, 3) > glitch * 0.6)
            {
                int cy = (int)Floor(y + 0.5);
                if (full && glitch > 0)
                {
                    Stamp(-2, cy, f, glitch, 7, 0, colors[2], colors[2], colors[3], 0.7 * glitch);
                    Stamp(2, cy, f, glitch, 7, 0, colors[6], colors[6], colors[6], 0.5 * glitch);
                }
                Stamp(0, cy, f, glitch, 8, colors[0], colors[4], colors[6], colors[7], 1);
                painter.Glow(-3, y - 1, 5, colors[5], 0.6);
                painter.Glow(3, y - 1, 5, colors[5], 0.6);
                painter.Glow(0, y, 16, colors[4], 0.24 + 0.3 * glitch);
            }
            if (!full || glitch <= 0.1) return;
            for (int k = 0; k < 3; k++)
            {
                double row = y - 5 + Floor(PixelFxRandom.At(f, k, 11) * 11);
                double x = Floor((PixelFxRandom.At(f, k, 12) - 0.5) * 10 + 0.5);
                double half = (3 + Floor(PixelFxRandom.At(f, k, 13) * 8)) / 2;
                painter.Line(x - half, row, x + half, row, colors[k == 1 ? 6 : 4], glitch);
            }
        }

        private void Stamp(int cx, int cy, int frame, double glitch, int extent, uint outline,
            uint shadow, uint body, uint highlight, double alpha)
        {
            int Shift(int row) => glitch > 0 && PixelFxRandom.At(frame, row >> 1, 7) < glitch * 0.8
                ? (int)Floor((PixelFxRandom.At(frame, row, 9) - 0.5) * 6 * glitch + 0.5) : 0;
            static char Read(int x, int y) =>
                (uint)x < 11 && (uint)y < 11 ? Skull[y][x] : '.';

            for (int y = -6; y <= 6; y++)
            {
                int shift = Shift(y + 6), above = Shift(y + 5), below = Shift(y + 7);
                for (int x = -extent - 1; x <= extent + 1; x++)
                {
                    int col = x + 5 - shift, row = y + 5;
                    char value = Read(col, row);
                    bool bright = Read(x + 5 - above, row - 1) == '.' || Read(col - 1, row) == '.';
                    bool dark = Read(x + 5 - below, row + 1) == '.' || Read(col + 1, row) == '.';
                    if (value == '.')
                    {
                        if (outline != 0 && (Read(x + 5 - above, row - 1) != '.' || Read(col - 1, row) != '.'
                            || Read(x + 5 - below, row + 1) != '.' || Read(col + 1, row) != '.'))
                            painter.Dot(cx + x, cy + y, outline, alpha);
                        continue;
                    }
                    uint c = outline != 0 && value == 'e' ? outline : outline != 0 && value == 'E' ? highlight
                        : bright ? highlight : dark ? shadow : body;
                    painter.Dot(cx + x, cy + y, c, alpha);
                }
            }
        }
    }
}

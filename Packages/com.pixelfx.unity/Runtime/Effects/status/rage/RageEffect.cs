using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/rage.js and status/_lib.js. Anger mark and embers adapted from Sprite Fusion heal and fire.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class RageEffect
    {
        internal const int Width = 80, Height = 80, OriginX = 40, OriginY = 70;
        internal const double Period = 1.2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private const double First = 0.05, Second = 0.29, Tau = 2 * PI;
        private readonly PixelFxTimeline timeline;
        private readonly StatusEyes eyes = new StatusEyes();
        private static readonly string[] Small = { "..#.#..", "..#.#..", "##...##", ".......", "##...##", "..#.#..", "..#.#.." };
        private static readonly string[] Large = { "...#.#...", "...#.#...", "..##.##..", "###...###", ".........",
            "###...###", "..##.##..", "...#.#...", "...#.#..." };
        private readonly (double X, double Y)[] path = new (double, double)[10];
        private readonly (double X, double Y, double EndX, double EndY, double Far, bool Glow)[] segments =
            new (double, double, double, double, double, bool)[64];
        private int segmentCount;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RageEffect(timeline).Render;

        private RageEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            this.timeline = timeline;
            BuildCracks();
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (shape.Refresh())
            {
                eyes.Refresh(shape);
                BuildCracks();
            }
            double t = seconds % Period, beat = Pulse(t, First) + 0.65 * Pulse(t, Second), stamp = Since(t, First);
            int top = shape.HasBody ? shape.Top : -38, width = shape.HasBody ? shape.Width : 24;
            if (pass != PixelFxRenderPass.Front)
            {
                if (full) DrawHeat(top, t);
                DrawFloor(beat, stamp);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                bool shake = Since(t, First - 0.02) < 0.13 || Since(t, Second - 0.02) < 0.09;
                timeline.HasReplacement = shake && shape.HasBody && shape.FitsCanvas;
                int dx = shake ? ((int)Floor(t * 60) % 2 == 1 ? 1 : -1) : 0;
                int dy = shake && Since(t, First - 0.02) < 0.06 ? -1 : 0;
                if (!timeline.HasReplacement) shape.DrawTint(painter, 0, 0);
                if (shape.HasBody) DrawFace(timeline.HasReplacement ? dx : 0, timeline.HasReplacement ? dy : 0, beat);
                DrawMark(t, (shape.HasBody ? shape.Left : -12) + width * 0.86 + dx, top + 3 + dy, beat);
                if (full)
                {
                    DrawSteam(t, top, width, First + 0.04, 7, 1);
                    DrawSteam(t, top, width, Second + 0.04, 4, 0.75);
                }
                DrawStress(top, stamp, 8, 7);
                DrawStress(top, Since(t, Second), 6, 5);
                if (full) DrawEmbers(stamp);
                painter.Glow(0, top + 10, 26, colors[4], 0.12 + 0.4 * beat);
                painter.Glow(0, top + 22, 34, colors[3], 0.08 + 0.18 * beat);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private static double Since(double t, double at) => ((t - at) % Period + Period) % Period;

        private static double Pulse(double t, double at, double width = 0.06)
        {
            double d = ((t - at) % Period + Period + Period / 2) % Period - Period / 2;
            return Exp(-Pow(d / width, 2));
        }

        private void BuildCracks()
        {
            var r = new PixelFxRandom(unchecked(seed * 31 + 7));
            int left = shape.HasBody ? shape.Left + shape.Edge(1, -1, false).X : -8;
            int right = shape.HasBody ? shape.Left + shape.Edge(1, 1, false).X : 8;
            segmentCount = 0;
            for (int j = 0; j < 4; j++)
            {
                int dir = j % 2 == 0 ? -1 : 1;
                double x = j == 0 ? left + 2 : j == 1 ? right - 1 : (left + right) * 0.5 + j - 2;
                double y = 0.5;
                path[0] = (x, y);
                int n = (int)r.Range(5, 10);
                for (int i = 0; i < n; i++)
                {
                    x += dir * r.Range(1.2, 2.4);
                    y = Max(0, Min(2.5, y + r.Range(-0.9, 0.9)));
                    path[i + 1] = (x, y);
                    if (i <= 1 || r.Range(0, 1) >= 0.3) continue;
                    double ex = x + dir * r.Range(1, 2);
                    double ey = y + (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(0.6, 1.4);
                    segments[segmentCount++] = (x, y, ex, Max(0, Min(3, ey)), 0.5, true);
                }
                for (int i = 1; i <= n; i++)
                    segments[segmentCount++] = (path[i - 1].X, path[i - 1].Y, path[i].X, path[i].Y, i / (n + 1.0), i % 2 != 0);
            }
        }

        private void DrawHeat(int top, double t)
        {
            for (int i = 0; i < 9; i++)
            {
                var cycle = new PixelFxRandom(seed + 2, i, 911);
                double age = (t - cycle.Range(0, Period) + Period) % Period, life = cycle.Range(0.7, 1.1);
                if (age >= life) continue;
                var r = new PixelFxRandom(seed + 2, i);
                double x = r.Range(-16, 16), y = top + r.Range(10, 40) - age * r.Range(14, 22);
                double len = r.Range(6, 11), phase = r.Range(0, Tau), k = Sin(PI * (age / life)) * 0.55;
                for (int d = 0; d < len; d++)
                    painter.Dot(x - len / 2 + d, y + Floor(Sin(d * 0.9 + phase + age * 12) * 0.8 + 0.5),
                        colors[d % 3 == 0 ? 1 : 2], k * (1 - Abs(d / len - 0.5) * 1.4));
            }
        }

        private void DrawFloor(double beat, double stamp)
        {
            for (int y = -4; y <= 4; y++)
            for (int x = -28; x < 28; x++)
            {
                double dx = (x + 0.5) / 28, dy = y / 4.5, d = Sqrt(dx * dx + dy * dy);
                if (d < 1) painter.Light(x, y, colors[3], (0.2 + 0.3 * beat) * (1 - d) * (1 - d));
            }
            double heat = 0.25 + 0.75 * Exp(-stamp / 0.18);
            for (int i = 0; i < segmentCount; i++)
            {
                var s = segments[i];
                int ink = heat * (1 - s.Far * 0.6) > 0.6 ? 11 : heat * (1 - s.Far * 0.5) > 0.35 ? 10 : 9;
                painter.Line(s.X, s.Y, s.EndX, s.EndY, colors[ink]);
                if (s.Glow) painter.Glow(s.EndX, s.EndY, 4, colors[10], 0.25 * heat * (1 - s.Far * 0.5));
            }
        }

        private void DrawFace(int dx, int dy, double beat)
        {
            int left = shape.Left + dx, top = shape.Top + dy;
            for (int y = 0; y < shape.Height; y++)
            for (int x = 0; x < shape.Width; x++)
            {
                uint c = shape.ColorAt(x, y);
                if (c == 0) continue;
                if (shape.Luma(x, y) > 0.55 && Channel(c, 0) > Channel(c, 16) + 30)
                    painter.Dot(left + x, top + y, Mix(c, colors[4], 0.22 + 0.3 * beat));
                else if (timeline.HasReplacement) painter.Dot(left + x, top + y, c);
            }
            for (int i = 0; i < eyes.Count; i++)
            {
                var eye = eyes[i];
                int dir = eye.Left + eye.Right < shape.Width ? 1 : -1;
                for (int j = 0; j < eye.Count; j++)
                {
                    var p = eye.Pixels[j];
                    painter.Dot(left + p.X, top + p.Y, colors[p.Y == eye.Top ? 7 : p.Y == eye.Top + 1 ? 6 : 4]);
                }
                int inner = dir > 0 ? eye.Right : eye.Left, outer = dir > 0 ? eye.Left : eye.Right;
                painter.Dot(left + outer - dir, top + eye.Top - 2, 0xff1f1726u);
                painter.Dot(left + outer, top + eye.Top - 2, 0xff1f1726u);
                painter.Dot(left + inner, top + eye.Top - 1, 0xff1f1726u);
                painter.Glow(left + (eye.Left + eye.Right + 1) / 2.0, top + eye.Top + 1, 5, colors[5], 0.35 + 0.35 * beat);
            }
        }

        private void DrawMark(double t, double x, double y, double beat)
        {
            bool big = Pulse(t, First + 0.02, 0.05) > 0.35 || Pulse(t, Second + 0.02, 0.04) > 0.6;
            StatusIcon.Draw(painter, x, y, 5, big ? Large : Small, colors[0], colors[3], colors[4], colors[5]);
            int d = big ? 3 : 2;
            painter.Dot(x - d, y - d, colors[6]);
            painter.Glow(x, y, 8, colors[4], 0.25 + 0.4 * beat);
        }

        private void DrawSteam(double t, int top, int width, double at, int count, double power)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < count; i++)
            {
                double age = Since(t, at + i * 0.016), life = 0.22 + 0.12 * PixelFxRandom.At(i, side, 3);
                if (age >= life) continue;
                double u = age / life, angle = -PI / 2 + side * (0.5 + 0.2 * PixelFxRandom.At(i, side, 5));
                double d = (90 + 40 * PixelFxRandom.At(i, side, 7)) * power * (1 - Exp(-7 * age)) / 7;
                double x = side * width * 0.36 + Cos(angle) * d, y = top + 3 + Sin(angle) * d - 8 * age;
                double r = (1 + 3.2 * Sqrt(u)) * (0.8 + 0.4 * PixelFxRandom.At(i, side, 9));
                double k = Min(1, u * 12) * Pow(1 - u, 2);
                painter.SoftDisc(x, y, r, colors[12], 0.7 * k, 0);
                painter.SoftDisc(x - r * 0.2, y - r * 0.25, r * 0.6, White, 0.6 * k, 0);
                if (u < 0.3) painter.Dot(x, y, White, 1 - u / 0.3);
            }
        }

        private void DrawStress(int top, double age, int count, double length)
        {
            if (age > 0.2) return;
            double k = age / 0.2;
            for (int i = 0; i < count; i++)
            {
                double angle = -PI / 2 + ((i + 0.5) / count - 0.5) * 4.4, c = Cos(angle), s = Sin(angle);
                for (int j = 0; j <= 3; j++)
                {
                    double r = 15 + 6 * k + j / 3.0 * length, offset = j % 2 == 1 ? 1.3 : -0.4;
                    path[j] = (c * r - s * offset, top + 12 + s * r + c * offset);
                    if (j == 0) continue;
                    painter.Line(path[j - 1].X, path[j - 1].Y, path[j].X, path[j].Y, (colors, k),
                        static (u, state) => (state.colors[u > 0.66 ? 7 : u > 0.33 ? 5 : 4], 1.2 - state.k));
                }
                painter.GlowLine(path[0].X, path[0].Y, path[3].X, path[3].Y, 3, colors[4], 0.3 * (1 - k));
            }
        }

        private void DrawEmbers(double stamp)
        {
            for (int i = 0; i < 10; i++)
            {
                double life = 0.5 + 0.5 * PixelFxRandom.At(i, 11), age = stamp - 0.02 * PixelFxRandom.At(i, 12);
                if (age < 0 || age > life) continue;
                double left = 1 - age / life;
                if (left < 0.22 && Sin((age + i) * 40) < 0) continue;
                double x = (PixelFxRandom.At(i, 13) - 0.5) * 30 + Sin(age * 9 + i) * 1.5 * age;
                double vy = -(40 + 50 * PixelFxRandom.At(i, 14));
                double y = -1 + (-12.5 * age + (vy + 12.5) * (1 - Exp(-1.6 * age)) / 1.6);
                uint ink = colors[left > 0.5 ? (Sin((age + i) * 22) > -0.2 ? 11 : 10) : left > 0.22 ? 10 : 9];
                painter.Dot(x, y, ink);
                painter.Glow(x, y, 3, ink, 0.32 * left);
            }
            if (stamp > 0.6) return;
            for (int i = 0; i < 12; i++)
            {
                double vx = (PixelFxRandom.At(i, 21) - 0.5) * 90, vy = -(40 + 70 * PixelFxRandom.At(i, 22));
                double x = (PixelFxRandom.At(i, 23) - 0.5) * 18 + vx * stamp;
                double y = -1 + vy * stamp + 380 * stamp * stamp;
                if (y <= 0) painter.Dot(x, y, i % 3 == 0 ? 0xff6a5e72u : colors[2]);
            }
        }
    }
}

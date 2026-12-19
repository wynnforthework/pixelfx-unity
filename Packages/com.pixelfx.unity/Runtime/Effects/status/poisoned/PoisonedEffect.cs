using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/poisoned.js and status/_lib.js. Body sway, branching veins and alternating blisters.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class PoisonedEffect
    {
        internal const int Width = 72, Height = 64, OriginX = 36, OriginY = 54;
        internal const double Period = 1.6;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly StatusShape shape;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private const double Tick = 0.8;
        private readonly PixelFxTimeline timeline;
        private readonly StatusEyes eyes = new StatusEyes();
        private readonly System.Collections.Generic.List<(int X, int Y, double Growth)> veins =
            new System.Collections.Generic.List<(int, int, double)>(96);
        private readonly System.Collections.Generic.List<(int X, int Y)> candidates =
            new System.Collections.Generic.List<(int, int)>(512);
        private readonly (int X, int Y, double Radius)[] blisters = new (int, int, double)[6];
        private readonly (int X, int Y)[] sweat = new (int, int)[4];
        private int woundX, woundY, sweatCount, blisterCount;
        private double lean, wobble, phase;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PoisonedEffect(timeline).Render;

        private PoisonedEffect(PixelFxTimeline timeline)
        {
            shape = new StatusShape(timeline);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = timeline.Settings.seed;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            this.timeline = timeline;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (shape.Refresh() && shape.HasBody && shape.FitsCanvas) Plan();
            double t = seconds % Period;
            phase = (t % Tick + Tick) % Tick;
            if (pass != PixelFxRenderPass.Front)
            {
                Ring(true);
                FloorLight();
            }
            if (pass != PixelFxRenderPass.Back)
            {
                timeline.HasReplacement = shape.HasBody && shape.FitsCanvas;
                if (timeline.HasReplacement)
                {
                    lean = 1.3 * Sin(t / Period * (2 * PI));
                    wobble = phase < 0.12 ? Sin(phase / 0.12 * PI) : 0;
                    DrawBody(t);
                    DrawBlisters((int)Floor(t / Tick) % 2);
                    if (full) DrawSweat(t);
                }
                Ring(false);
                painter.Glow(0, timeline.HasReplacement ? shape.Top + shape.Height * 0.45 : -20.9,
                    26, colors[4], 0.14 + 0.2 * Exp(-phase / 0.18));
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private static int Nearest(double n) => (int)Floor(n + 0.5);

        private void Plan()
        {
            var r = new PixelFxRandom(unchecked(seed * 7 + 3));
            var left = shape.Edge(0.6, -1, false);
            var right = shape.Edge(0.6, 1, false);
            woundX = right.X - 1;
            woundY = right.Y;
            veins.Clear();
            for (int i = 0; i < 4; i++)
                Walk(woundX, woundY, PI + (i / 4.0 - 0.45) * 2.2, 11, 0, ref r);

            candidates.Clear();
            for (int y = 5; y < shape.Height; y++)
            for (int x = 1; x < shape.Width - 1; x++)
                if (shape.Covered(x, y) && shape.Covered(x - 1, y) && shape.Covered(x + 1, y) && shape.Covered(x, y - 1))
                    candidates.Add((x, y));
            blisterCount = candidates.Count == 0 ? 0 : 3;
            for (int i = 0; i < 2 * blisterCount; i++)
            {
                var p = candidates[(int)r.Range(0, candidates.Count)];
                blisters[i] = (p.X, p.Y, r.Range(1.1, 1.8));
            }

            eyes.Refresh(shape);
            sweatCount = 0;
            for (int i = 0; i < eyes.Count; i++)
            {
                var eye = eyes[i];
                sweat[sweatCount++] = (eye.Left < shape.Width / 2.0 ? eye.Left - 1 : eye.Right + 1, eye.Top - 1);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                bool found = false;
                for (int y = shape.Height / 2 + 1; !found && y < shape.Height * 0.7; y++)
                for (int x = 0; x < shape.Width; x++)
                {
                    if (!shape.Covered(x, y) || shape.Covered(x, y + 1) ||
                        (side < 0 ? x > left.X + 1 : x < right.X - 1)) continue;
                    sweat[sweatCount++] = (x, y);
                    found = true;
                    break;
                }
            }
            if (sweatCount > 0) return;
            candidates.Clear();
            for (int pass = 0; pass < 2 && candidates.Count == 0; pass++)
            for (int y = 0; y < shape.Height; y++)
            for (int x = 0; x < shape.Width; x++)
                if (shape.Covered(x, y) && (pass == 1 ||
                    shape.Luma(x, y) > 0.55 && shape.Covered(x - 1, y) && shape.Covered(x + 1, y)))
                    candidates.Add((x, y));
            sweat[sweatCount++] = candidates[(int)r.Range(0, candidates.Count)];
        }

        private void Walk(double x, double y, double angle, double length, int depth, ref PixelFxRandom r)
        {
            // Children are painted before their parent. Rotate each child before its parent without a temporary list.
            int start = veins.Count;
            for (int s = 0; s < length; s++)
            {
                angle += r.Range(-0.5, 0.5);
                x += Cos(angle);
                y += Sin(angle);
                if (!shape.Covered(Nearest(x), Nearest(y))) break;
                veins.Add((Nearest(x), Nearest(y), s / length));
                if (depth >= 2 || s <= 2 || r.Range(0, 1) >= 0.16) continue;
                int branch = veins.Count;
                Walk(x, y, angle + (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(0.6, 1.1), length * 0.55, depth + 1, ref r);
                int added = veins.Count - branch;
                if (added == 0) continue;
                veins.Reverse(start, branch - start);
                veins.Reverse(branch, added);
                veins.Reverse(start, veins.Count - start);
                start += added;
            }
        }

        private int Shift(int y) => Nearest(lean * (1 - y / (double)shape.Height) + wobble * Sin(y * 0.42 + phase * 40));

        private static double Smooth(double u)
        {
            u = Max(0, Min(1, u));
            return u * u * (3 - 2 * u);
        }

        private void DrawBody(double t)
        {
            for (int y = 0; y < shape.Height; y++)
            {
                double wave = 0.5 + 0.5 * Sin(2 * PI * (y / (double)shape.Height * 1.6 + t / Period * 2));
                int left = shape.Left + Shift(y);
                for (int x = 0; x < shape.Width; x++)
                {
                    if (!shape.Covered(x, y)) continue;
                    double light = shape.Luma(x, y);
                    uint sick = colors[1 + Nearest(light * 6.2)];
                    if (wave > 0.85 && light > 0.4) sick = Mix(sick, colors[6], 0.3);
                    painter.Dot(left + x, shape.Top + y, Mix(shape.ColorAt(x, y), sick, 0.22 + 0.4 * wave * wave));
                }
            }
            double grow = Smooth(t / (Period * 0.55)) * (1 - Smooth((t - Period * 0.62) / (Period - Period * 0.62))) * 1.15;
            foreach (var p in veins)
                if (p.Growth < grow)
                    painter.Dot(shape.Left + p.X + Shift(p.Y), shape.Top + p.Y, colors[p.Growth > grow - 0.12 ? 2 : 8]);
            int wx = shape.Left + woundX, wy = shape.Top + woundY;
            painter.Dot(wx + Shift(woundY), wy, colors[6]);
            painter.Dot(wx + Shift(woundY) - 1, wy, colors[3]);
            painter.Glow(wx, wy, 6, colors[5], 0.3);
        }

        private void DrawBlisters(int tick)
        {
            for (int i = 0; i < blisterCount; i++)
            {
                var spot = blisters[tick * 3 + i];
                int x = shape.Left + spot.X + Shift(spot.Y), y = shape.Top + spot.Y;
                if (phase <= 0.38)
                {
                    double grow = Min(1, phase / 0.16), r = spot.Radius * grow;
                    painter.Circle(x, y, r + 0.6, colors[3]);
                    painter.Circle(x - 0.2, y - 0.2, r, colors[5]);
                    if (r > 0.8) painter.Dot(x - 0.5, y - 0.8, White);
                    painter.Glow(x, y, 4, colors[5], 0.3 * grow);
                }
                else if (phase < 0.56)
                {
                    double k = (phase - 0.38) / 0.18, d = spot.Radius + 0.5 + k * 3.5;
                    if (full)
                        for (int j = 0; j < 6; j++)
                        {
                            double a = j / 6.0 * (2 * PI) + spot.X;
                            painter.Dot(x + Cos(a) * d, y + Sin(a) * d - k * 2, colors[5 + j % 2], 1.2 - k);
                        }
                    painter.Glow(x, y, 6, colors[6], 0.4 * (1 - k));
                }
            }
        }

        private void DrawSweat(double t)
        {
            for (int i = 0; i < sweatCount; i++)
            {
                var p = sweat[i];
                double age = ((t - i * 0.37) % Tick + Tick) % Tick;
                double x = shape.Left + p.X + 0.5 + Shift(p.Y), top = shape.Top + p.Y;
                if (age < 0.35)
                {
                    double u = age / 0.35, y = top + Nearest(u * 2);
                    painter.Dot(x, y, colors[u > 0.5 ? 6 : 5]);
                    if (u > 0.5) painter.Dot(x, y - 1, colors[4]);
                    continue;
                }
                double f = age - 0.35, flight = Sqrt(2 * Max(1, -1 - (top + 2)) / 760);
                if (f < flight)
                {
                    double y = top + 2 + 380 * f * f;
                    painter.Line(x, y - Min(3, 760 * f * 0.012), x, y, colors[4]);
                    painter.Dot(x, y, colors[6]);
                    continue;
                }
                double k = (f - flight) / 0.4;
                if (k > 1) continue;
                painter.Line(x - 1 - k * 2, -1, x + 1 + k * 2, -1, colors[k < 0.4 ? 6 : 4], 1.2 - k);
                for (int j = 0; j < 3; j++)
                    painter.Dot(x + (j - 1) * (2 + 3 * k), -2 - j % 2 - 5 * k * (1 - k), colors[6], 1 - k);
                painter.SoftDisc(x + Sin(k * 6) * 1.5, -3 - k * 6, 1 + 1.5 * k, colors[5], 0.35 * (1 - k), 0);
                painter.Glow(x, -1.5, 5, colors[5], 0.35 * (1 - k));
            }
        }

        private void FloorLight()
        {
            double power = 0.14 + 0.2 * Exp(-phase / 0.2);
            for (int y = -3; y < 4; y++)
            for (int x = -24; x < 24; x++)
            {
                double dx = (x + 0.5) / 24, dy = y / 4.0, d = Sqrt(dx * dx + dy * dy);
                if (d < 1) painter.Light(x, y, colors[4], power * (1 - d) * (1 - d));
            }
        }

        private void Ring(bool back)
        {
            double k = phase / 0.55;
            if (k >= 1) return;
            double radius = 5 + 22 * Sqrt(k), width = Max(1, 2.5 * (1 - k));
            int n = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int j = 0; j < n; j++)
            {
                double angle = j / (double)n * (2 * PI), dx = Cos(angle), dy = Sin(angle);
                if ((dy < 0) != back) continue;
                for (double off = width; off >= 0; off -= 0.5)
                {
                    double u = off / width;
                    painter.Dot(dx * (radius - off), dy * (radius - off) * 0.18,
                        colors[u < 0.15 ? 6 : u < 0.4 ? 5 : u < 0.7 ? 4 : 3], (1 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}

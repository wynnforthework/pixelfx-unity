using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-lance.js and ice/_lib.js. Energy bolt adapted
    // from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class IceLanceEffect
    {
        internal const int Width = 176, Height = 64, OriginX = 146, OriginY = 32;
        private const double Period = 0.8, Tau = 2 * PI;
        private const int FramesPerSecond = 30;
        private static readonly double[] FrameTimes = BuildFrameTimes();
        internal const float Duration = (float)Period;
        // Keep the 16 px point distinct from the fins and leave 100 px for the wake.
        internal const float MinLength = 24, DefaultLength = 40, MaxLength = OriginX - 100;

        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly double length;
        private readonly (double Born, double Life, double X, double Y, double Vx, double Vy)[] puffs;
        private readonly (double Born, double Life, double X, double Y, double Vx, double Vy,
            double Angle, double Spin, double Size)[] shards;
        private readonly (double Born, double Life, double Y, double X, double Speed, double Size)[] streaks;

        // Filled shapes sample fractional pixel centers. Dots and line ends snap to whole cells.
        private double tip;
        private int cell;

        internal IceLanceEffect(PixelFxSettings settings, bool full, PixelPainter painter, int seed)
        {
            this.painter = painter;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            length = settings.lanceLength;
            if (!full) return;

            // cycle() uses separate random streams for timing and motion. Every lifetime fits one period.
            puffs = new (double, double, double, double, double, double)[14];
            for (int i = 0; i < puffs.Length; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                var r = new PixelFxRandom(seed, i);
                puffs[i] = (timing.Range(0, Period), timing.Range(0.35, 0.55),
                    r.Range(-length + 2, -8), r.Range(-2.5, 2.5), -r.Range(150, 230),
                    (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(8, 30));
            }
            seed = unchecked(seed + 1);
            shards = new (double, double, double, double, double, double, double, double, double)[9];
            for (int i = 0; i < shards.Length; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                var r = new PixelFxRandom(seed, i);
                shards[i] = (timing.Range(0, Period), timing.Range(0.4, 0.6),
                    r.Range(-length, -6), r.Range(-3, 3), -r.Range(170, 260), r.Range(-35, 35),
                    r.Range(0, Tau), r.Range(10, 18) * (r.Range(0, 1) < 0.5 ? -1 : 1), r.Range(1.2, 2.2));
            }
            seed = unchecked(seed + 1);
            streaks = new (double, double, double, double, double, double)[12];
            for (int i = 0; i < streaks.Length; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                var r = new PixelFxRandom(seed, i);
                streaks[i] = (timing.Range(0, Period), timing.Range(0.16, 0.26),
                    (r.Range(0, 1) < 0.5 ? -1 : 1) * r.Range(4, 13), r.Range(-20, 0), r.Range(280, 380), r.Range(6, 16));
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            var effect = new IceLanceEffect(timeline.Settings, timeline.Quality == PixelFxQuality.Full,
                painter, timeline.Settings.seed);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        // Like the upstream player, add 1/30 per frame. Recomputing frame / 30
        // changes which side of the pulse boundary a pixel falls on at mid-cycle.
        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)(Period * FramesPerSecond)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / FramesPerSecond;
            return times;
        }

        private void Render(byte[] pixels, double sample)
        {
            int frame = (int)Round(sample * FramesPerSecond) % FrameTimes.Length;
            painter.Clear();
            Draw(FrameTimes[frame], 0);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        internal void Draw(double age, double tipX)
        {
            tip = tipX;
            cell = (int)Floor(tipX + 0.5);
            double time = age % Period;
            double phase = time / Period;
            DrawWake(phase);
            if (puffs != null) DrawParticles(time);
            DrawRings(phase);
            DrawFin(-1, 10, 4);
            DrawFin(1, 9, 4);
            DrawFin(-0.2, 6, 3);
            DrawSpear(phase);
        }

        private void DrawWake(double phase)
        {
            // Evaluate the oscillating ribbon once per column, at upstream pixel centers.
            for (int x = (int)Floor(tip - length - 100); x <= Ceiling(tip - length + 4); x++)
            {
                double u = (-length + 4 - (x + 0.5 - tip)) / 104;
                if (u >= 1) continue;
                double width = 4.5 * Pow(1 - u, 0.7) + 0.5 + 1.5 * Sin(u * 9 - phase * Tau * 2) * u;
                double fade = Pow(1 - u, 1.4);
                for (int y = -12; y <= 12; y++)
                {
                    double v = Abs(y + 0.5) / width;
                    if (v >= 1) continue;
                    double alpha = (1 - v * v) * fade;
                    if (alpha < 0.04) continue;
                    painter.BlendPixel(x, y, colors[v < 0.25 && u < 0.4 ? 6 : v < 0.6 ? 5 : 4], alpha * 0.7);
                    if (alpha > 0.3) painter.Light(x, y, colors[5], 0.12 * alpha);
                }
            }
            painter.GlowLine(tip - length - 60, 0, tip, 0, 14, colors[4], 0.22);
        }

        private void DrawParticles(double time)
        {
            foreach (var p in puffs)
            {
                double age = (time - p.Born + Period) % Period;
                if (age >= p.Life) continue;
                double drag = (1 - Exp(-2.2 * age)) / 2.2;
                double x = p.X + p.Vx * drag, y = p.Y + p.Vy * drag;
                double k = age / p.Life, radius = 1.2 + 5.5 * k;
                DrawPuff(x, y, radius, colors[k < 0.3 ? 6 : 5], 0.5 * Pow(1 - k, 1.3));
                painter.Glow(tip + x, y, radius * 1.6, colors[4], 0.1 * (1 - k));
            }
            foreach (var s in shards)
            {
                double age = (time - s.Born + Period) % Period;
                if (age >= s.Life || (age / s.Life > 0.85 && age * 30 % 2 < 1)) continue;
                double drag = (1 - Exp(-1.2 * age)) / 1.2;
                const double terminal = 60 / 1.2;
                double x = s.X + s.Vx * drag, y = s.Y + terminal * age + (s.Vy - terminal) * drag;
                double angle = s.Angle + age * s.Spin, dx = Cos(angle) * s.Size, dy = Sin(angle) * s.Size;
                painter.Line(cell + x - dx, y - dy, cell + x + dx, y + dy, colors[5]);
                painter.Dot(cell + x + dx, y + dy, White);
                if (Cos(angle * 2) <= 0.9) continue;
                painter.Dot(cell + x + 1, y, colors[6]);
                painter.Dot(cell + x - 1, y, colors[6]);
                painter.Dot(cell + x, y + 1, colors[6]);
                painter.Dot(cell + x, y - 1, colors[6]);
                painter.Glow(tip + x, y, 6, colors[5], 0.45);
            }
            foreach (var s in streaks)
            {
                double age = (time - s.Born + Period) % Period;
                if (age >= s.Life) continue;
                double x = s.X - age * s.Speed;
                painter.Line(cell + x, s.Y, cell + x + s.Size, s.Y, (colors, fade: 1 - age / s.Life),
                    static (u, line) => (line.colors[u > 0.7 ? 6 : 4], u * line.fade * 1.4));
            }
        }

        // Keep distances in local coordinates. Translating the center before the
        // subtraction changes byte rounding when a puff blends over the wake.
        private void DrawPuff(double x, double y, double radius, uint ink, double alpha)
        {
            if (alpha <= 0.004) return;
            for (int row = (int)Floor(y - radius); row <= Ceiling(y + radius); row++)
            for (int col = (int)Floor(tip + x - radius); col <= Ceiling(tip + x + radius); col++)
            {
                double dx = col + 0.5 - tip - x, dy = row + 0.5 - y;
                double distance = Sqrt(dx * dx + dy * dy) / radius;
                if (distance < 1) painter.BlendPixel(col, row, ink, alpha * (1 - distance * distance));
            }
        }

        private void DrawRings(double phase)
        {
            for (int i = 0; i < 3; i++)
            {
                double k = (phase * 3 + i / 3.0) % 1;
                if (k > 0.8) continue;
                double center = -4 - k * (length + 20), ry = 4.5 + k * 8, rx = 1.2 + k * 2.6;
                for (int j = 0; j < 40; j++)
                {
                    double angle = j / 40.0 * Tau, side = Cos(angle);
                    double x = center + side * rx, y = Sin(angle) * ry;
                    if (Abs(y) < 4.6 && x > -length - 2) continue;
                    painter.Dot(cell + x, y, side > 0 ? (k < 0.35 ? White : colors[6]) : colors[k < 0.4 ? 5 : 4]);
                }
                painter.GlowRing(tip + center, 0, ry * 0.75, 3, colors[5], 0.14 * (1 - k));
            }
        }

        private void DrawFin(double side, double span, double width)
        {
            double bx = -length + 3, by = side * 1.5, tx = bx - span, ty = side * (2 + span * 0.5);
            double dx = tx - bx, dy = ty - by, size = Sqrt(dx * dx + dy * dy);
            double ux = dx / size, uy = dy / size, pad = width / 2 + 2;
            for (int y = (int)Floor(Min(by, ty) - pad); y <= Ceiling(Max(by, ty)); y++)
            for (int x = (int)Floor(tip + tx - pad); x <= Ceiling(tip + bx + pad); x++)
            {
                double rx = x + 0.5 - tip - bx, ry = y + 0.5 - by;
                double u = (rx * ux + ry * uy) / size, s = ry * ux - rx * uy;
                if (u < 0) continue;
                double half = width / 2 * (1 - Min(u, 1)) + 0.35;
                if (u > 1 || Abs(s) > half)
                {
                    if (Abs(s) - half < 1 && u < 1 + 1 / size) painter.Dot(x, y, colors[0]);
                    continue;
                }
                double ridge = -width * 0.12 * (1 - u);
                uint ink;
                if (u > 0.88) ink = White;
                else if (Abs(s - ridge) < 0.55) ink = colors[6];
                else if (s < ridge) ink = colors[s + half < 1 ? 6 : (s + half) / Max(1, ridge + half) > 0.55 ? 5 : 4];
                else ink = colors[half - s < 1.1 ? 1 : (s - ridge) / Max(1, half - ridge) > 0.5 ? 2 : 3];
                if (s < ridge && ink != colors[6] && unchecked(((int)Floor(x + 0.5 - tip) * 73856093) ^ (y * 19349663)) % 997 < 30)
                    ink = colors[7];
                painter.Dot(x, y, ink);
            }
        }

        private void DrawSpear(double phase)
        {
            double pulse = -length + phase * 2 % 1 * (length + 6);
            double glint = -((phase * 2 + 0.5) % 1) * length * 1.2;
            painter.Shade(tip - length - 1, -5.5, tip + 1, 5.5, (length, colors, pulse, glint, tip), static (x, y, s) =>
            {
                x -= s.tip;
                if (x > 0 || x < -s.length) return default;
                double half = x > -16 ? 3.5 * (-x / 16) + 0.3
                    : x < -s.length + 3 ? 3.5 * (0.7 + 0.3 * ((x + s.length) / 3)) : 3.5;
                if (Abs(y) > half + 0.5) return Abs(y) < half + 1.5 ? (s.colors[1], 1) : default;
                double v = y / Max(0.5, half);
                if (x > -1.5 || (v > -0.3 && v < 0.35 && Abs(x - s.pulse) < 2.5)
                    || (v < -0.3 && Abs(x - s.glint) < 1) || v < -0.72) return (White, 1);
                return (s.colors[v < -0.36 ? 6 : v < -0.18 ? 7 : v < 0.38 ? 4 : v < 0.78 ? 2 : 1], 1);
            });
            painter.GlowLine(tip - length, 0, tip, 0, 10, colors[4], 0.1);
            painter.Glow(tip + pulse, 0, 8, colors[6], 0.3);
            painter.Glow(tip, 0, 8, White, 0.4);
            painter.Glow(tip - length * 0.4, 0, 30, colors[3], 0.16);
        }
    }
}

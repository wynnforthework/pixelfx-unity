using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/rune-circle.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class RuneCircleEffect : ArcaneEffect
    {
        internal const int Width = 136, Height = 100, OriginX = 68, OriginY = 80;
        internal const double Period = 4;
        private const int Radius = 46, Track = 39, Inner = 23;
        private const double Tilt = 0.3;
        private readonly (int index, double angle, double depth)[] order = new (int, double, double)[12];
        private static readonly string[][] Alphabet =
        {
            new[] { ".#.", "#.#", ".#.", ".#.", "#.#" },
            new[] { "#..", "#.#", "###", "#.#", "..#" },
            new[] { "###", ".#.", "###", ".#.", ".#." },
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RuneCircleEffect(timeline).Render;

        private RuneCircleEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period, phase = t / Period, chase = phase * Tau * 2;
            if (pass != PixelFxRenderPass.Front)
            {
                double pulse = 0.85 + 0.15 * Sin(phase * Tau * 4);
                painter.Glow(0, 0, Radius * 1.4, colors[4], 0.24 * pulse);
                for (int side = -1; side <= 1; side += 2)
                    painter.Glow(side * Radius * 0.55, 1, Radius * 0.7, colors[5], 0.12 * pulse);
                for (int h = 0; h < 66; h += 6)
                    painter.Glow(0, -h, 26, colors[4], 0.11 * pulse * (1 - h / 80.0));
                CirclePass(t, phase, chase, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            CirclePass(t, phase, chase, false);
            for (int i = 0; i < 2; i++)
            {
                var (x, y) = Point(chase + i * PI, Radius);
                ExplosionDrawing.Sparkle(painter, x, y, 2.5 + Sin(t * 30) * 0.8, colors[6], colors[5], 0.5);
                painter.Glow(x, y, 14, colors[5], 0.4);
            }
        }

        private static (double x, double y) Point(double angle, double radius) =>
            (Cos(angle) * radius, Sin(angle) * radius * Tilt);

        private static bool Lit(double angle, double chase, double width)
        {
            double a = angle - chase, b = angle - (chase + PI);
            return Abs(Atan2(Sin(a), Cos(a))) < width || Abs(Atan2(Sin(b), Cos(b))) < width;
        }

        private void CirclePass(double t, double phase, double chase, bool far)
        {
            double spin = phase * Tau / 4;
            FloorRing(Radius, chase, far);
            FloorRing(Inner, chase, far);
            FloorRing(7, chase, far);
            for (int i = 0; i < 16; i++)
            {
                double a = spin + (i + 0.5) * Tau / 16;
                if ((Sin(a) < 0) != far) continue;
                var (x, y) = Point(a, Radius + 3.5);
                bool hot = Lit(a, chase, 0.3);
                painter.Dot(x, y, hot ? White : far ? colors[4] : colors[i % 2 == 1 ? 5 : 6]);
                if (i % 2 != 0) continue;
                uint tip = colors[hot ? 6 : far ? 3 : 4];
                painter.Dot(x + 1, y, tip);
                painter.Dot(x - 1, y, tip);
            }
            Square(spin, far);
            Glyphs(phase, spin, chase, far);
            if (full) Motes(t, far);
        }

        private void FloorRing(double radius, double chase, bool far)
        {
            double height = radius * Tilt;
            painter.Shade(-radius - 1, -height - 1, radius + 1, height + 1,
                (radius, height, chase, far, colors), static (x, y, s) =>
                {
                    double u = x / s.radius, v = y / s.height, distance = Sqrt(u * u + v * v);
                    if (distance < 1e-6 || (v < 0) != s.far) return (0u, 0.0);
                    double dx = u / s.radius, dy = v / s.height, gradient = Sqrt(dx * dx + dy * dy) / distance;
                    if (Abs(distance - 1) / gradient > 0.5) return (0u, 0.0);
                    if (s.radius == Radius)
                    {
                        double angle = Atan2(v, u);
                        if (Lit(angle, s.chase, 0.22)) return (White, 1.0);
                        if (Lit(angle, s.chase, 0.5)) return (s.colors[6], 1.0);
                    }
                    return (s.colors[(s.radius == Inner ? 5 : 6) - (s.far ? 1 : 0)], 1.0);
                });
        }

        private void Square(double spin, bool far)
        {
            for (int i = 0; i < 4; i++)
            {
                var (ax, ay) = Point(-spin + i * Tau / 4 + PI / 4, Inner);
                var (bx, by) = Point(-spin + ((i + 1) % 4) * Tau / 4 + PI / 4, Inner);
                if ((ay < 0) != (by < 0))
                {
                    double crossing = ax + (bx - ax) * (ay / (ay - by));
                    if ((ay < 0) == far) (bx, by) = (crossing, 0);
                    else (ax, ay) = (crossing, 0);
                }
                else if ((ay < 0) != far) continue;
                painter.Line(ax, ay, bx, by, far ? colors[4] : colors[5]);
            }
        }

        private void Glyphs(double phase, double spin, double chase, bool far)
        {
            // Stable insertion by depth keeps the nearer rune readable as two glyphs cross.
            int count = 0;
            for (int i = 0; i < order.Length; i++)
            {
                double angle = spin + (i + 0.5) * Tau / order.Length, depth = Sin(angle);
                if ((depth < 0) != far) continue;
                int j = count++;
                while (j > 0 && order[j - 1].depth > depth)
                {
                    order[j] = order[j - 1];
                    j--;
                }
                order[j] = (i, angle, depth);
            }
            for (int i = 0; i < count; i++)
            {
                var (index, a, _) = order[i];
                var (x, y) = Point(a, Track);
                bool hot = Lit(a, chase, 0.2);
                int left = RoundPixel(x) - 1, top = RoundPixel(y - 1 + Sin(phase * Tau * 4 + 4 * a) * 0.5) - 4;
                string[] rows = Alphabet[index % 3];
                Stamp(rows, left, top + 1, colors[hot ? 5 : far ? 2 : 3]);
                Stamp(rows, left, top, hot ? White : colors[far ? 5 : 6]);
                painter.Glow(x, y - 3, hot ? 10 : 6, colors[5], hot ? 0.5 : far ? 0.12 : 0.22);
                painter.Glow(x, y, 5, colors[4], 0.15);
            }
        }

        private void Stamp(string[] rows, int left, int top, uint ink)
        {
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == '#') painter.Dot(left + x, top + y, ink);
        }

        private void Motes(double t, bool far)
        {
            int key = unchecked(seed * 5 + 1);
            for (int i = 0; i < 76; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(1.1, 1.9);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double start = random.Range(0, Tau);
                int ring = (int)random.Range(0, 5);
                double q = age / life, angle = start + q * random.Range(0.6, 1.4);
                if ((Sin(angle) < 0) != far) continue;
                double r = (ring < 2 ? Radius : ring < 4 ? Track : Inner) * (1 - 0.35 * q);
                double height = 2 + (1 - (1 - q) * (1 - q)) * random.Range(26, 52);
                double fade = Unit((q - 0.65) / (1 - 0.65));
                double alpha = Min(1, q * 5) * (1 - fade * fade * (3 - 2 * fade));
                bool big = random.Range(0, 1) < 0.2;
                uint ink = random.Range(0, 1) < 0.3 ? White : random.Range(0, 1) < 0.6 ? colors[6] : colors[5];
                Mote(Cos(angle) * r, Sin(angle) * r * Tilt - height, -Sin(angle) * r * 0.8, -36 * (1 - q) - 10,
                    ink, big ? 1.1 : random.Range(0.55, 0.9), alpha, big ? 0.5 : 0.3);
            }
            key = unchecked(seed * 5 + 2);
            for (int i = 0; i < 14; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 0.45) continue;
                var random = new PixelFxRandom(key, i);
                double a = random.Range(0, Tau);
                if ((Sin(a) < 0) != far) continue;
                double r = random.Range(8, Radius), k = Sin(age / 0.45 * PI);
                ExplosionDrawing.Sparkle(painter, Cos(a) * r, Sin(a) * r * Tilt - random.Range(6, 34),
                    1 + 2.4 * k, colors[6], colors[5], 0.35 * k);
            }
        }
    }
}

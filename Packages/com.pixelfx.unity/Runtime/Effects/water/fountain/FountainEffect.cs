using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/fountain.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class FountainEffect : WaterEffect
    {
        internal const int Width = 120, Height = 104, OriginX = 60, OriginY = 96;
        internal const double Period = 2;
        private const double Ratio = 0.34, Gravity = 600, Rim = 10, Radius = 36, Inner = 29.5;
        private const double Jet = 54, Base = -Radius * Ratio, Level = Rim - 1.2;
        private readonly Stream[] arcs = new Stream[12];
        private readonly uint[] farColors;

        private readonly struct Stream
        {
            internal readonly double Angle, Cosine, Sine, Speed, Lift, Flight;

            internal Stream(int index, int seed)
            {
                Angle = (index + 0.5) / 12 * Tau + PixelFxRandom.At(index, seed) * 0.25;
                Cosine = Cos(Angle);
                Sine = Sin(Angle);
                Speed = 38 + 14 * PixelFxRandom.At(index, seed + 1);
                Lift = 30 + 26 * PixelFxRandom.At(index, seed + 2);
                Flight = (Lift + Sqrt(Lift * Lift + 2 * Gravity * (Jet - Level))) / Gravity;
            }

            internal (double X, double Y) At(double age)
            {
                double r = Speed * age, height = Jet + Lift * age - 0.5 * Gravity * age * age;
                return (Cosine * r, Base + Sine * r * Ratio - height);
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FountainEffect(timeline).Render;

        private FountainEffect(PixelFxTimeline timeline) : base(timeline)
        {
            for (int i = 0; i < arcs.Length; i++) arcs[i] = new Stream(i, seed);
            farColors = new[] { colors[0], colors[1], colors[2], colors[2], colors[3], colors[4], colors[5], colors[5] };
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period, phase = t / Period, angle = phase * Tau;
            if (pass != PixelFxRenderPass.Front)
            {
                Basin(false);
                Pool(angle);
                foreach (var arc in arcs) if (arc.Sine < 0) Arc(arc, phase, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Spout(phase, angle);
            if (full) Glints(t);
            for (int i = 0; i < 4; i++) painter.Dot(Sin(angle * 3 + i * 1.7) * 2.5, Base - 16 - i % 2, i % 2 != 0 ? colors[6] : White);
            foreach (var arc in arcs) if (arc.Sine >= 0) Arc(arc, phase, false);
            for (int i = 0; i < arcs.Length; i++)
            {
                var q = arcs[i];
                var (x, y) = q.At(q.Flight);
                double f = (phase * 2 + PixelFxRandom.At(i, seed + 9)) % 1;
                Ring(x, y, 2 + f * 8, Ratio, 0.8 * Pow(1 - f, 1.3), 1, half: 1, pattern: i);
                if (!full) continue;
                double g = (phase * 6 + PixelFxRandom.At(i, seed + 10)) % 1;
                if (g < 0.15) painter.Dot(x, y - 1, White);
                if (g < 0.3 && q.Sine > -0.2)
                    painter.Line(x, y - 1, x + (PixelFxRandom.At(i, seed + 11) - 0.5) * 2, y - 1 - 3 * (1 - g / 0.3), colors[6]);
                painter.Glow(x, y, 6, colors[5], 0.18 * (1 - g));
            }
            Basin(true);
            if (full) Mist(t);
            painter.GlowLine(0, Base - 16, 0, Base - Jet, 10, colors[5], 0.18);
            painter.Glow(0, Base - Level - 2, 46, colors[4], 0.26 + 0.03 * Sin(angle * 2));
            painter.Glow(0, Base - Level - 20, 30, colors[5], 0.12);
        }

        private static bool Inside(double x, double y, double r)
        {
            double dx = x / r, dy = (y - (Base - Rim)) / (r * Ratio);
            return dx * dx + dy * dy <= 1;
        }

        private void Basin(bool front)
        {
            const double cy = Base - Rim, ry = Radius * Ratio;
            painter.Shade(-Radius - 1, cy - ry - 1, Radius + 1, 1, front, static (x, y, near) =>
            {
                if (Inside(x, y, Radius))
                {
                    if (Inside(x, y, Inner) || (y > cy) != near) return default;
                    if (!Inside(x, y - 1, Radius) || !Inside(x, y + 1, Radius) ||
                        !Inside(x - 1, y, Radius) || !Inside(x + 1, y, Radius)) return (Rock[0], 1);
                    if (Inside(x, y - 1, Inner) || Inside(x, y + 1, Inner) ||
                        Inside(x - 1, y, Inner) || Inside(x + 1, y, Inner)) return (Rock[y < cy ? 2 : 1], 1);
                    double a = Atan2((y - cy) / ry, x / Radius), lit = -Cos(a) * 0.65 - Sin(a) * 0.45;
                    return (Rock[lit > 0.4 ? 5 : lit > -0.05 ? 4 : lit > -0.45 ? 3 : 2], 1);
                }
                if (!near || Abs(x) >= Radius) return default;
                double dx = x / Radius, top = cy + Sqrt(1 - dx * dx) * ry, bottom = top + Rim;
                if (y < top || y > bottom) return default;
                double u = Asin(Unit(dx)) * Radius * 0.62, row = y - top;
                bool joint = (((u + 40 + (row > Rim * 0.5 ? 4.5 : 0)) / 9) % 1 + 1) % 1 < 0.1;
                if (row >= 1 && row < 2 && !joint) return (Rock[dx < 0 ? 2 : 1], 1);
                if (y > bottom - 1 || Abs(x) > Radius - 1 || row < 1) return (Rock[0], 1);
                return (Rock[joint || Abs(row - Rim * 0.5) < 0.5 ? 1 : dx < -0.4 ? 4 : dx < 0.3 ? 3 : 2], 1);
            });
        }

        private void Pool(double angle)
        {
            const double ry = Inner * Ratio, cy = Base - Level;
            for (int row = (int)Floor(cy - ry); row < cy + ry; row++)
            for (int col = -(int)Ceiling(Inner); col < Inner; col++)
            {
                double x = col + 0.5, y = row + 0.5, dx = x / Inner, dy = (y - cy) / ry, d = dx * dx + dy * dy;
                if (d > 1) continue;
                painter.BlendPixel(x, y, colors[dy < -0.55 ? 3 : 1], dy < -0.55 ? 0.8 : 0.85);
                if (!full) continue;
                double u = x * 0.25 + 1.6 * Sin(y * 0.6 + angle), w = y * 0.7 + 1.6 * Sin(x * 0.14 - angle * 2);
                double light = Max(0, 1 - Abs(Sin(u) + Sin(w)) * 2.6) * (1 - d);
                if (light > 0.35) painter.Light(x, y, colors[5], 0.3 * light);
            }
        }

        private void Spout(double phase, double angle)
        {
            // Both upstream shader rectangles include the cells at their integer extrema.
            painter.Shade(-4, Floor(Base - 16), 5, Ceiling(Base - Level + 0.5) + 1, static (x, y) =>
            {
                double w = y < Base - 14 ? 3.4 : 2.2;
                if (Abs(x) > w) return default;
                return (Rock[Abs(x) > w - 0.8 || y < Base - 15.5 ? 0 : x < -0.6 ? 4 : x < 0.8 ? 3 : 2], 1);
            });
            painter.Shade(-3, Floor(Base - Jet - 1), 4, Ceiling(Base - 16) + 1, (angle, phase, seed, colors), static (x, y, s) =>
            {
                double v = (Base - 16 - y) / (Jet - 16), sway = Sin(s.angle * 2 + v * 5) * 0.5 * v;
                double width = 1.3 + 0.5 * v + 0.3 * Sin(s.angle * 3 + y * 0.4), q = (x - sway) / width;
                if (Abs(q) > 1) return default;
                double n = Noise(x * 0.9, y * 0.15 + s.phase * 16, s.seed, periodY: 16);
                return (q < -0.4 ? s.colors[6] : q < 0.35 ? (n > -0.3 ? White : s.colors[6]) : s.colors[5], 1);
            });
            painter.Circle(0, Base - Jet - 1, 2.4, colors[6]);
            painter.Circle(-0.4, Base - Jet - 1.5, 1.4, White);
            painter.Glow(0, Base - Jet, 22, colors[5], 0.46 + 0.06 * Sin(angle * 4));
            painter.Glow(0, Base - Jet - 1, 8, White, 0.3);
        }

        private void Arc(Stream q, double phase, bool back)
        {
            var previous = q.At(0);
            for (double age = 0.012; age <= q.Flight; age += 0.012)
            {
                double u = age / q.Flight;
                if (u >= 0.66) break;
                var point = q.At(age);
                uint c = back ? colors[u < 0.25 ? 5 : 4] : u < 0.2 ? White : colors[u < 0.45 ? 6 : 5];
                painter.Line(previous.X, previous.Y, point.X, point.Y, c);
                previous = point;
            }
            for (int k = 0; k < 6; k++)
            {
                double u = (phase * 2 + k / 6.0) % 1 * 0.42 + 0.58, age = u * q.Flight;
                var (x, y) = q.At(age);
                double vy = -(q.Lift - Gravity * age) + q.Sine * q.Speed * Ratio;
                Bead(x, y, q.Cosine * q.Speed, vy, !back && k % 3 == 0 ? 2 : 1, ramp: back ? farColors : colors);
            }
            double g = (phase * 4 + q.Angle) % 1 * 0.6;
            var (gx, gy) = q.At(g * q.Flight);
            painter.Dot(gx, gy, White);
            if (!back) painter.Glow(gx, gy, 3, colors[5], 0.3);
        }

        private void Glints(double t)
        {
            for (int i = 0; i < 10; i++)
            {
                var timing = new PixelFxRandom(seed + 30, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.2, 0.35);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 30, i);
                var arc = arcs[(int)rng.Range(0, arcs.Length)];
                if (arc.Sine < -0.3) continue;
                var (x, y) = arc.At(rng.Range(0.1, 0.7) * arc.Flight);
                double k = Sin(PI * age / life);
                painter.Dot(x, y, White);
                if (k > 0.6)
                {
                    painter.Dot(x + 1, y, colors[6]);
                    painter.Dot(x - 1, y, colors[6]);
                    painter.Dot(x, y + 1, colors[6]);
                    painter.Dot(x, y - 1, colors[6]);
                }
                painter.Glow(x, y, 5, colors[5], 0.4 * k);
            }
        }

        private void Mist(double t)
        {
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(seed + 20, i, 911);
                double age = CycleAge(t, Period, ref timing), life = timing.Range(0.8, 1.4);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 20, i);
                double k = age / life, angle = rng.Range(0, Tau), r = rng.Range(4, 20) + k * 6;
                double x = Cos(angle) * r, y = Base - Jet + rng.Range(-4, 16) + k * 10;
                if (k > 0.75 && rng.Range(0, 1) < (k - 0.75) * 4) continue;
                painter.Dot(x, y, rng.Range(0, 1) < 0.4 ? White : colors[6]);
            }
        }
    }
}

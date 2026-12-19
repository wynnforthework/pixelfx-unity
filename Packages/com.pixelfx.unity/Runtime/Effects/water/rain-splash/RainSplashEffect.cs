using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/rain-splash.js and water/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class RainSplashEffect : WaterEffect
    {
        internal const int Width = 176, Height = 80, OriginX = 88, OriginY = 50;
        internal const double Period = 2.4;
        private const double Sy = 0.3, Radius = 92, Gravity = 640, Lamp = 34;
        private readonly Drop[] drops = new Drop[8];
        private readonly int[] rowDrops = new int[8];

        private struct Drop
        {
            internal int Index;
            internal double X, Z, Start, Height, Jet, Spin, Age, Radius, Strength;

            internal void Sample(double t)
            {
                Age = ((t - Start) % Period + Period) % Period;
                Radius = 3 + 34 * Pow(Age / 1.8, 0.7);
                Strength = Age < 1.8 ? 1.3 * Pow(1 - Age / 1.8, 1.3) * Min(1, Age / 0.06) : 0;
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RainSplashEffect(timeline).Render;

        private RainSplashEffect(PixelFxTimeline timeline) : base(timeline)
        {
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i] = new Drop
                {
                    Index = i,
                    X = (PixelFxRandom.At(i, seed) - 0.5) * 120,
                    Z = (PixelFxRandom.At(i, seed + 1) - 0.5) * 50,
                    Start = (i + 0.25 * PixelFxRandom.At(i, seed + 2)) / drops.Length * Period,
                    Height = 10 + 4 * PixelFxRandom.At(i, seed + 3),
                    Jet = 7 + 4 * PixelFxRandom.At(i, seed + 4),
                    Spin = PixelFxRandom.At(i, seed + 5) * Tau,
                };
            }
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            for (int i = 0; i < drops.Length; i++) drops[i].Sample(t);
            if (pass != PixelFxRenderPass.Front)
            {
                Puddle(t / Period);
                foreach (var d in drops) Crown(d, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            foreach (var d in drops) Impact(d);
            foreach (var d in drops)
            {
                if (d.Age < 1.8) Ring(d.X, d.Z * Sy, d.Radius, Sy, 0.75 * d.Strength, 1, half: 1,
                    hot: d.Age < 0.1, pattern: d.Index, wobble: 0.5 + d.Age);
            }
            if (full) FineRain(t);
            painter.Glow(Lamp, -6, 30, colors[4], 0.16);
        }

        // Match the scaled norm used by Math.hypot before evaluating overlapping crests.
        private static double Distance(double dx, double dz)
        {
            double larger = Max(Abs(dx), Abs(dz));
            if (larger == 0) return 0;
            double ratio = Min(Abs(dx), Abs(dz)) / larger;
            return larger * Sqrt(1 + ratio * ratio);
        }

        private double Swell(double x, double z, int count)
        {
            double height = 0;
            for (int i = 0; i < count; i++)
            {
                ref var q = ref drops[rowDrops[i]];
                double dx = x - q.X, dz = z - q.Z;
                if (Abs(dx) > q.Radius + 10) continue;
                double d = Distance(dx, dz) - q.Radius, w = 3.6 + q.Age * 3;
                if (d > 2 * w || d < -3 * w) continue;
                height += q.Strength * Cos(d * 1.1) * Exp(-(d / w * (d / w)));
            }
            return height;
        }

        private void Puddle(double phase)
        {
            const double ry = Radius * Sy;
            for (int row = (int)Floor(-ry); row < ry; row++)
            {
                double y = row + 0.5, z = y / Sy, far = (y + ry) / (2 * ry);
                int count = 0;
                if (full)
                {
                    foreach (var q in drops)
                        if (q.Age < 1.8 && Abs(z - q.Z) <= q.Radius + 12) rowDrops[count++] = q.Index;
                }
                double dash = (1.5 + far * 4) * (0.35 + 0.65 * (0.5 + 0.5 *
                    Sin(row * 1.73 + phase * Tau * 3 + Sin(row * 0.61) * 3)));
                double previous = 0, offset = Sin(y * 0.8 + phase * Tau * 2) * 1.4;
                for (int col = -OriginX; col < Width - OriginX; col++)
                {
                    double x = col + 0.5, dx = x / Radius, dy = y / ry, d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    double edge = Min(1, (1 - d) * 6);
                    painter.BlendPixel(x, y, colors[0], (0.62 + 0.2 * far) * edge);
                    if (far < 0.45) painter.BlendPixel(x, y, colors[2], 0.3 * (1 - far / 0.45) * edge);
                    double h = count > 0 ? Swell(x, z, count) : 0, slope = h - previous;
                    previous = h;
                    if (h > 0.24) painter.BlendPixel(x, y, colors[h > 0.75 ? 5 : 4], Min(0.95, (h - 0.24) * 2.2) * edge);
                    else if (h < -0.4) painter.BlendPixel(x, y, colors[0], Min(0.85, (-h - 0.4) * 1.8) * edge);
                    if (Abs(x - Lamp) > 14) continue;
                    double lx = Abs(x - Lamp - slope * 9 - offset);
                    if (lx >= dash) continue;
                    double k = (1 - lx / dash) * edge;
                    painter.Dot(col, row, k > 0.72 ? White : colors[k > 0.35 ? 6 : 5]);
                    painter.Light(x, y, colors[5], 0.2 * k);
                }
            }
            for (int col = -82; col < 82; col++)
            {
                double x = col + 0.5, dx = x / Radius, y = -Sqrt(Max(0, 1 - dx * dx)) * ry;
                painter.Dot(col, y + 0.5, colors[Abs(x - Lamp) < 10 ? 6 : 3]);
            }
        }

        private static double CrownHeight(double a, double height) => a < 0.3 ? height * Pow(Sin(PI * Unit(a / 0.3)), 0.8) : 0;
        private static double CrownRadius(double a) => 1.5 + 4.5 * Sqrt(Unit(a / 0.3));

        private void Crown(Drop q, bool back)
        {
            double h = CrownHeight(q.Age, q.Height);
            if (h < 1) return;
            double r = CrownRadius(q.Age), cy = q.Z * Sy;
            for (int f = 0; f < 10; f++)
            {
                double a = q.Spin + f / 10.0 * Tau, s = Sin(a);
                if ((s < 0) != back) continue;
                double tip = h * (0.75 + 0.25 * PixelFxRandom.At(q.Index, f, 7)), lean = 0.35 * tip;
                double x = q.X + Cos(a) * (r + lean), y = cy + s * (r + lean) * Sy - tip;
                painter.Line(q.X + Cos(a) * r, cy + s * r * Sy, x, y, (back, colors),
                    static (u, v) => (v.back ? v.colors[u > 0.7 ? 5 : 3] : u > 0.75 ? White : v.colors[u > 0.35 ? 6 : 5], 1));
                if (q.Age > 0.08 && q.Age < 0.17) painter.Dot(x, y - 1, back ? colors[5] : White);
            }
            if (!back) painter.Glow(q.X, cy - h * 0.6, 6 + h * 0.6, colors[5], 0.3 * (h / q.Height));
        }

        private void Impact(Drop q)
        {
            double a = q.Age, cy = q.Z * Sy, pre = Period - a;
            if (pre < 0.14 && cy - pre * 520 - 10 > -48)
            {
                double y = cy - pre * 520;
                painter.Line(q.X, y - 10, q.X, y - 4, colors[4]);
                painter.Line(q.X, y - 4, q.X, y, colors[6]);
            }
            if (a < 0.05)
            {
                painter.Dot(q.X, cy, White);
                painter.Glow(q.X, cy - 2, 12, colors[5], 0.5 * (1 - a / 0.05));
            }
            Crown(q, false);
            if (full && a > 0.16 && a < 0.8) DetachedBeads(q);
            double h = a > 0.26 && a < 0.56 ? q.Jet * Sin(PI * (a - 0.26) / 0.3) : 0;
            if (h > 0.8)
            {
                painter.Line(q.X, cy - 1, q.X, cy - h, colors[6], static (u, c) => (u > 0.6 ? White : c, 1));
                painter.Dot(q.X + 1, cy - 1, colors[5]);
                if (a < 0.41) painter.Circle(q.X, cy - h - 0.5, 1.2, colors[6]);
                painter.Glow(q.X, cy - h * 0.6, 6, colors[5], 0.3);
            }
            double age = a - 0.41, height = q.Jet + 1 + 24 * age - 0.5 * Gravity * age * age;
            if (age > 0 && height > 0)
            {
                painter.Circle(q.X, cy - height, 1.1, colors[6]);
                painter.Dot(q.X, cy - height - 1, White);
            }
        }

        private void DetachedBeads(Drop q)
        {
            for (int f = 0; f < 10; f += 2)
            {
                double a = q.Spin + f / 10.0 * Tau;
                double tip = CrownHeight(0.16, q.Height) * (0.75 + 0.25 * PixelFxRandom.At(q.Index, f, 7));
                double v = 22 + 18 * PixelFxRandom.At(q.Index, f, 8), vh = 40 + 30 * PixelFxRandom.At(q.Index, f, 9);
                double t = q.Age - 0.16, h = tip + vh * t - 0.5 * Gravity * t * t;
                double r = CrownRadius(0.16) + tip * 0.35 + v * t, x = q.X + Cos(a) * r, y = (q.Z + Sin(a) * r) * Sy;
                if (h > 0)
                    Bead(x, y - h, Cos(a) * v, -(vh - Gravity * t) + Sin(a) * v * Sy,
                        PixelFxRandom.At(q.Index, f, 10) < 0.4 ? 2 : 1);
                else
                {
                    double since = t - (vh + Sqrt(vh * vh + 2 * Gravity * tip)) / Gravity;
                    if (since < 0.05) painter.Dot(x, y, White);
                    if (since < 0.35) Ring(x, y, 1 + since * 12, Sy, 1 - since / 0.35, 1, half: 1, pattern: q.Index * 10 + f);
                }
            }
        }

        private void FineRain(double t)
        {
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(seed + 20, i, 911);
                double age = CycleAge(t, Period, ref timing);
                if (age >= 0.5) continue;
                var rng = new PixelFxRandom(seed + 20, i);
                double x = rng.Range(-80, 80), y = rng.Range(-26, 26) * Sy, s = age - 0.1;
                if (s < 0)
                {
                    double yy = y - (0.1 - age) * 600;
                    if (yy - 6 >= -48)
                        painter.Line(x, yy - 6, x, yy, colors, static (u, c) => (c[u > 0.6 ? 5 : 3], 1));
                }
                else if (s < 0.4 && Pow(x / Radius, 2) + Pow(y / (Radius * Sy), 2) < 0.9)
                {
                    if (s < 0.04) painter.Dot(x, y, colors[6]);
                    Ring(x, y, 1 + s * 9, Sy, 0.8 * (1 - s / 0.4), 1, half: 1, pattern: 40);
                }
            }
        }
    }
}

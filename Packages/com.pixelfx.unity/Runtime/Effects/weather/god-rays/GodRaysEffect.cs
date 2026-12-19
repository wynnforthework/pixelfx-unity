using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/god-rays.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class GodRaysEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 10;
        private static readonly double AxisX = Cos(0.94), AxisY = Sin(0.94);
        private static readonly (double Center, double HalfWidth, double Power, int Cycles, double Sway)[] Shafts =
        {
            (-0.27, 0.03, 0.65, 1, 0.006),
            (-0.17, 0.022, 0.55, 2, 0.005),
            (-0.07, 0.05, 1, 1, 0.008),
            (0.03, 0.018, 0.6, 3, 0.004),
            (0.12, 0.042, 0.85, 2, 0.007),
            (0.23, 0.026, 0.6, 1, 0.005),
        };

        private readonly float[] strands = new float[512];
        private readonly uint[] air = new uint[7];
        private readonly (double Center, double HalfWidth, double Power)[] beams =
            new (double, double, double)[Shafts.Length];
        private readonly (float Center, float Inverse, float Power)[] raster =
            new (float, float, float)[Shafts.Length];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GodRaysEffect(timeline).Render;

        private GodRaysEffect(PixelFxTimeline timeline) : base(timeline)
        {
            for (int i = 0; i < air.Length; i++) air[i] = Mix(colors[0], colors[i], 0.75);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (!full && pass == PixelFxRenderPass.Front) return;
            double t = seconds % Period;
            PrepareShafts(t);
            if (pass != PixelFxRenderPass.Front)
            {
                Illuminate();
                if (full)
                {
                    painter.Glow(-168, -178, 130, colors[3], 0.3);
                    painter.Glow(-168, -178, 50, colors[5], 0.35);
                    Motes(t, false);
                }
            }
            if (full && pass != PixelFxRenderPass.Back) Motes(t, true);
        }

        private void PrepareShafts(double t)
        {
            double drift = Tau * t / Period;
            for (int i = 0; i < strands.Length; i++)
            {
                double a = i / 512.0;
                strands[i] = (float)(0.5 + 0.5 * Sin(a * 190 + Sin(drift) * 2 + seed)
                    * Sin(a * 77 - drift + seed * 2.0));
            }
            for (int i = 0; i < Shafts.Length; i++)
            {
                var shaft = Shafts[i];
                double phase = Tau * shaft.Cycles * t / Period;
                double center = shaft.Center + shaft.Sway * Sin(drift + i * 1.3);
                double half = shaft.HalfWidth * (1 + 0.15 * Sin(phase + i));
                double power = shaft.Power * (0.72 + 0.28 * Sin(phase + i * 2.1));
                // Upstream samples motes at double precision but shades the canvas from Float32Array data.
                beams[i] = (center, half, power);
                raster[i] = ((float)center, (float)(1 / half), (float)power);
            }
        }

        private double Strand(double angle) => 0.7 + 0.45 * strands[Max(0, Min(511, (int)((angle + 0.36) * 700)))];

        private void Illuminate()
        {
            const double dx = -OriginX + 0.5 + 230;
            for (int y = -OriginY; y < Height - OriginY; y++)
            {
                bool floor = y >= 0;
                double dy = y + 0.5 + 300;
                double r = dx * AxisX + dy * AxisY, normal = dx * -AxisY + dy * AxisX;
                for (int x = -OriginX; x < Width - OriginX; x++, r += AxisX, normal -= AxisY)
                {
                    double angle = normal / r, energy = 0;
                    foreach (var beam in raster)
                    {
                        double q = (angle - beam.Center) * beam.Inverse;
                        if (q <= -1 || q >= 1) continue;
                        double w = 1 - q * q;
                        energy += beam.Power * w * Sqrt(w);
                    }
                    if (energy > 0) energy *= Unit(1.35 - (r - 200) / 330) * Strand(angle) * (floor ? 1.6 : 1);
                    if (energy < 0.06)
                    {
                        painter.BlendPixel(x, y, colors[0], floor ? 0.8f : 0.66f);
                        continue;
                    }
                    int level = energy > 1.05 ? 6 : energy > 0.78 ? 5 : energy > 0.52 ? 4 : energy > 0.3 ? 3 : 2;
                    painter.BlendPixel(x, y, floor ? colors[level] : air[level],
                        floor ? 0.85f : (float)Min(0.78, 0.12 + energy * 0.5));
                    painter.Light(x, y, colors[4], (float)(energy * (floor ? 0.32 : 0.26)));
                }
            }
        }

        private double LightAt(double x, double y)
        {
            double dx = x + 230, dy = y + 300, r = dx * AxisX + dy * AxisY;
            double angle = (dx * -AxisY + dy * AxisX) / r, energy = 0;
            foreach (var beam in beams)
            {
                double q = Abs(angle - beam.Center) / beam.HalfWidth;
                if (q < 1) energy += beam.Power * Pow(1 - q * q, 1.5);
            }
            return energy * Unit(1.25 - (r - 230) / 420) * Strand(angle);
        }

        private void Motes(double t, bool front)
        {
            for (int i = front ? 0 : 50; i < (front ? 50 : 160); i++)
            {
                double R(int n) => PixelFxRandom.At(seed, i, n);
                double n1 = 1 + Floor(R(1) * 2), n2 = 1 + Floor(R(2) * 2);
                double x = -170 + R(3) * 340 + (8 + R(4) * 14) * Sin(Tau * n1 * t / Period + R(5) * Tau);
                double y = -170 + R(6) * 172 + (6 + R(7) * 10) * Sin(Tau * n2 * t / Period + R(8) * Tau)
                    + 4 * Sin(Tau * 3 * t / Period + i);
                double k = Min(1, LightAt(x, y));
                if (k < 0.12) continue;
                bool big = front && R(9) < 0.5;
                painter.Dot(x, y, k > 0.6 ? White : k > 0.3 ? colors[5] : colors[4]);
                if (big && k > 0.5)
                {
                    painter.Dot(x + 1, y, colors[4]);
                    painter.Dot(x, y + 1, colors[4]);
                }
                painter.Glow(x, y, big ? 6 : 4, colors[4], 0.4 * k);
            }
        }
    }
}

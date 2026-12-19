using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/aurora.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class AuroraEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 180;
        internal const double Period = 12;
        private readonly struct Curtain
        {
            internal readonly double Y, Slope, Amplitude, Wavelength, Fold, FoldLength, Reach, Power, Start, End, Ripple, Hue;
            internal readonly int FoldCycles, HemCycles, RippleCycles;

            internal Curtain(double y, double slope, double amplitude, double wavelength, double fold, double foldLength,
                double reach, double power, double start, double end, double ripple, int foldCycles, int hemCycles,
                int rippleCycles, double hue)
            {
                Y = y;
                Slope = slope;
                Amplitude = amplitude;
                Wavelength = wavelength;
                Fold = fold;
                FoldLength = foldLength;
                Reach = reach;
                Power = power;
                Start = start;
                End = end;
                Ripple = ripple;
                FoldCycles = foldCycles;
                HemCycles = hemCycles;
                RippleCycles = rippleCycles;
                Hue = hue;
            }
        }

        private static readonly Curtain[] Curtains =
        {
            new Curtain(-132, -0.08, 8, 210, 14, 150, 40, 0.6, -210, 210, 1.6, 1, 1, 2, 0.35),
            new Curtain(-88, 0.22, 13, 250, 19, 165, 82, 1.5, -195, 180, 2.4, 1, 2, 3, 0),
            new Curtain(-38, -0.05, 5, 150, 10, 110, 20, 0.45, -210, 210, 1.4, 2, 1, 3, 0),
        };

        private static readonly float[] Profile = BuildProfile();
        private readonly float[] intensity = new float[Width * Height];
        private readonly float[] hue = new float[Width * Height];
        private readonly float[] blurred, temp;
        private readonly WeatherField noise;
        private readonly uint[] middle = new uint[7];
        private readonly System.Collections.Generic.List<(double X, double Hem, double Reach, double Power)> rays =
            new System.Collections.Generic.List<(double, double, double, double)>(128);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new AuroraEffect(timeline).Render;

        private AuroraEffect(PixelFxTimeline timeline) : base(timeline)
        {
            noise = new WeatherField(unchecked(seed * 5 + 1), 256, 128, 8, 16, 32);
            for (int i = 0; i < middle.Length; i++) middle[i] = Mix(colors[i], colors[7 + i], 0.5);
            if (full)
            {
                blurred = new float[Width * Height];
                temp = new float[Width * Height];
            }
        }

        private static float[] BuildProfile()
        {
            var profile = new float[201];
            for (int i = 0; i <= 200; i++)
            {
                double v = i / 200.0;
                profile[i] = (float)(v < 0.035 ? 2.6 : v < 0.22 ? 1.15 - v : Pow(1 - v, 1.5) * 0.9);
            }
            return profile;
        }

        private static double Cycle(double t, int cycles, double phase = 0) => Tau * cycles * t / Period + phase;

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double t = seconds % Period;
            if (full) Stars(t);
            Array.Clear(intensity, 0, intensity.Length);
            Array.Clear(hue, 0, hue.Length);
            rays.Clear();
            double breath = 0.75 + 0.25 * Sin(Cycle(t, 1, -1.2));
            for (int i = 0; i < Curtains.Length; i++) Accumulate(Curtains[i], i, t, breath);
            if (full) Blur();
            ShadeSky();
            foreach (var ray in rays)
            {
                int n = RoundPixel(ray.Reach);
                for (int j = 1; j < n; j++)
                {
                    double u = j / (double)n;
                    painter.BlendPixel(ray.X, ray.Hem - j, u < 0.35 ? colors[5] : u < 0.6 ? middle[5] : colors[12],
                        ray.Power * Pow(1 - u, 1.3));
                }
                painter.Dot(ray.X, ray.Hem, colors[6]);
            }
        }

        private void Accumulate(Curtain c, int n, double t, double breath)
        {
            double fast = 512 * t / Period, slow = 256 * t / Period, previous = 0, earlier = 0, lastX = -999;
            for (double s = c.Start; s < c.End; s += 0.5)
            {
                double x = s + c.Fold * Sin(Tau * s / c.FoldLength + Cycle(t, c.FoldCycles, n * 2))
                    + 5 * Sin(Tau * s / 64 + Cycle(t, c.RippleCycles, n));
                if (x < -OriginX - 2 || x >= Width - OriginX + 1) continue;
                double hem = c.Y + c.Slope * s + c.Amplitude * Sin(Tau * s / c.Wavelength + Cycle(t, c.HemCycles, n * 1.7))
                    + c.Ripple * Sin(Tau * s / 23 - Cycle(t, 7, n));
                double envelope = Smooth(c.Start, c.Start + 60, s) * (1 - Smooth(c.End - 70, c.End, s));
                double r1 = Unit((noise.Sample(s * 5 - fast + n * 40, 10 + n * 30) - 0.38) * 3.2);
                double r2 = Unit((noise.Sample(s * 4.3 + fast * 0.7 + n * 90, 50 + n * 13) - 0.35) * 3);
                double patch = noise.Sample(s * 0.7 + slow + n * 17, 80 + n * 9);
                double k = c.Power * envelope * breath * (0.2 + 0.8 * r1) * (0.3 + 1.4 * Max(0, patch - 0.3));
                if (k < 0.01) continue;
                double h = c.Reach * (0.45 + 0.75 * r2) * (0.75 + 0.5 * patch);
                int col = (int)Floor(x + OriginX);
                double fraction = x + OriginX - col;
                if (full && previous > 0.75 && previous >= earlier && previous >= r1 && Abs(x - lastX) > 2 && k > 0.25)
                {
                    rays.Add((x, hem - 1, h * 0.9, Min(0.85, k * 0.9)));
                    lastX = x;
                }
                earlier = previous;
                previous = r1;
                if (col < -1 || col >= Width) continue;
                int top = Max(0, (int)Floor(hem - h + OriginY)), bottom = Min(Height - 1, (int)Floor(hem + OriginY) + 3);
                double inv = 1 / h, left = k * 0.5 * (1 - fraction), right = k * 0.5 * fraction;
                double v = (hem + OriginY - 0.5 - top) * inv;
                for (int row = top; row <= bottom; row++, v -= inv)
                {
                    double p = v >= 0 ? Profile[Min(200, (int)(v * 200))] : Max(0, 0.45 + v * h * 0.16);
                    if (p <= 0) continue;
                    int index = row * Width + col;
                    double shade = Unit(v + c.Hue);
                    if (col >= 0) AddRay(index, left * p, shade);
                    if (col + 1 < Width) AddRay(index + 1, right * p, shade);
                }
            }
        }

        private void AddRay(int index, double power, double shade)
        {
            // The original accumulates each contribution into Float32Array storage.
            intensity[index] = (float)(intensity[index] + power);
            hue[index] = (float)(hue[index] + power * shade);
        }

        private void Blur()
        {
            const int r = 5, span = 2 * r + 1;
            for (int y = 0; y < Height; y++)
            {
                int start = y * Width;
                double sum = 0;
                for (int x = -r; x < Width; x++)
                {
                    if (x + r < Width) sum += intensity[start + x + r];
                    if (x - r - 1 >= 0) sum -= intensity[start + x - r - 1];
                    if (x >= 0) temp[start + x] = (float)(sum / span);
                }
            }
            for (int x = 0; x < Width; x++)
            {
                double sum = 0;
                for (int y = -r; y < Height; y++)
                {
                    if (y + r < Height) sum += temp[(y + r) * Width + x];
                    if (y - r - 1 >= 0) sum -= temp[(y - r - 1) * Width + x];
                    if (y >= 0) blurred[y * Width + x] = (float)(sum / span);
                }
            }
        }

        private void ShadeSky()
        {
            for (int y = -OriginY; y <= -12; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = (y + OriginY) * Width + x;
                double raw = intensity[i], bloom = full ? blurred[i] : 0;
                double light = bloom > 0.015 ? Min(0.4, bloom * 0.6) : 0;
                uint glow = colors[4];
                if (raw >= 0.03)
                {
                    double e = raw * 1.5 / (1 + raw * 1.5), v = hue[i] / raw;
                    double threshold = e > 0.45 ? Bayer(x, y) * 0.06 : 0;
                    int level = e > 0.86 + threshold ? 6 : e > 0.72 + threshold ? 5 : e > 0.56 + threshold ? 4
                        : e > 0.4 + threshold ? 3 : e > 0.24 ? 2 : 1;
                    if (v > 0.35) level = Min(level, 5);
                    uint ink = v < 0.3 ? colors[level] : v < 0.5 ? middle[level] : colors[7 + level];
                    if (level >= 3)
                    {
                        float opacity = (float)Unit((e - 0.3) * 2.2);
                        if (level < 5) painter.BlendPixel(x - OriginX, y, ink, opacity);
                        else painter.Dot(x - OriginX, y, ink, opacity);
                    }
                    glow = level >= 3 ? (v < 0.4 ? colors[4] : colors[11])
                        : ink == colors[level] ? colors[4] : ink == colors[7 + level] ? colors[11] : middle[4];
                    light += e * (level >= 3 ? 0.28 : 0.72);
                }
                if (light > 0) painter.Light(x - OriginX, y, glow, (float)light);
            }
        }

        private void Stars(double t)
        {
            for (int i = 0; i < 150; i++)
            {
                double x = -OriginX + PixelFxRandom.At(seed, i, 1) * Width, y = -OriginY + PixelFxRandom.At(seed, i, 2) * 175;
                double r = PixelFxRandom.At(seed, i, 3);
                int cycles = 1 + (int)Floor(PixelFxRandom.At(seed, i, 4) * 4);
                double twinkle = 0.5 + 0.5 * Sin(Cycle(t, cycles, PixelFxRandom.At(seed, i, 5) * Tau));
                if (r < 0.6) painter.Dot(x, y, Mix(colors[10], White, 0.2), 0.35 + 0.5 * twinkle);
                else if (r < 0.95)
                {
                    painter.Dot(x, y, r < 0.9 ? Mix(colors[12], White, 0.5) : White);
                    painter.Glow(x + 0.5, y + 0.5, 3, colors[12], 0.25 * twinkle);
                }
                else ExplosionDrawing.Sparkle(painter, x, y, 1 + RoundPixel(twinkle * 2),
                    Mix(colors[12], White, 0.6), colors[11], 0.35 * twinkle);
            }
        }
    }
}

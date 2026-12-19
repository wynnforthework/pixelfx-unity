using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/storm.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 10;
        private const double Lead = 2.62, First = 3, Second = 3.3, Sheet = 6.4, Slant = 0.42;
        private const int RootX = 62, RootY = -136, HitX = 52, HitY = 3;
        private static readonly double[] FirstFlash = { 1, 0.62, 0.95, 0.4, 0.7, 0.22 };
        private static readonly double[] SecondFlash = { 0.92, 0.5, 0.8, 0.3, 0.12 };
        private readonly uint[] bolt = new uint[6];
        private readonly WeatherField veil, cloud, floor, mist;
        private readonly StormParticles particles;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new StormEffect(timeline).Render;

        private StormEffect(PixelFxTimeline timeline) : base(timeline)
        {
            Array.Copy(colors, 8, bolt, 0, bolt.Length);
            veil = new WeatherField(unchecked(seed + 11), 256, 128, 4, 8, 16);
            cloud = new WeatherField(unchecked(seed * 3 + 1), 256, 128, 4, 8, 16, 32);
            floor = new WeatherField(unchecked(seed + 3), 256, 128, 4, 8, 16, 32);
            if (full)
            {
                mist = new WeatherField(unchecked(seed + 4), 256, 128, 4, 8, 16);
                particles = new StormParticles(seed, painter, colors, bolt);
            }
            BuildPaths();
        }

        private static double Envelope(double t, double origin, double[] frames)
        {
            int i = (int)Floor((t - origin) * 30 + 0.001);
            return i >= 0 && i < frames.Length ? frames[i] : 0;
        }

        private static double Square(double v) => v * v;

        private static double SheetFlash(double age)
        {
            if (age < 0 || age > 0.9) return 0;
            double first = Exp(-Square((age - 0.08) / 0.05)), second = Exp(-Square((age - 0.3) / 0.09));
            double tail = age > 0.3 ? Exp(-(age - 0.3) * 6) * 0.5 : 0;
            return Min(1, 0.7 * first + second + tail) * (Floor(age * 30) % 3 == 1 ? 0.75 : 1);
        }

        private static double Blink(double age, double k) => age < 0 || age > 0.3 ? 0 :
            k * (Exp(-Square((age - 0.06) / 0.04)) + 0.65 * Exp(-Square((age - 0.18) / 0.05)));

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = RoundPixel(seconds % Period * 30000) / 30000.0;
            double flash = Max(Envelope(t, First, FirstFlash), Envelope(t, Second, SecondFlash));
            if (pass != PixelFxRenderPass.Front)
            {
                double sheet = SheetFlash(t - Sheet);
                Sky(t, flash, sheet);
                if (full) Rain(t, flash, false);
                if (t > Lead && t < Second + 0.7) Bolt(t, flash);
                Clouds(t, flash, sheet);
                Crawler(t);
                WetFloor(t, flash);
                Strike(t, flash);
            }
            if (pass != PixelFxRenderPass.Back) Rain(t, flash, true);
        }

        private void Sky(double t, double flash, double sheet)
        {
            double k = flash * 0.36;
            uint sky = Mix(bolt[2], bolt[3], 0.6), glow = Mix(colors[3], bolt[3], 0.5);
            double shift = 512 * t / Period;
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double cx = x + 0.5;
                if (k > 0.01)
                {
                    double d = Abs(cx - (RootX + HitX) / 2.0) / 230;
                    double a = k * (0.2 + 0.8 * Pow(Max(0, 1 - d), 2.2));
                    for (int y = -OriginY; y < Height - OriginY; y++) painter.Light(x, y, sky, a);
                }
                for (int y = -OriginY; y <= 0; y++)
                {
                    double cy = y + 0.5;
                    if (sheet > 0.05)
                    {
                        double d = Sqrt(Square(cx + 96) + Square((cy + 150) * 1.3)) / 170;
                        if (d < 1) painter.Light(x, y, bolt[2], sheet * 0.3 * (1 - d) * (1 - d));
                    }
                    double n = veil.Sample((cx - cy * Slant) * 1.9 - shift, cy * 0.16 + 7);
                    double density = Unit(0.45 + (n - 0.5) * 2.6);
                    uint ink = flash > 0.05 ? Mix(colors[1], glow,
                        Min(1, flash * density * 0.7 * Max(0.25, 1 - Abs(cx - HitX) / 220))) : colors[1];
                    painter.BlendPixel(x, y, ink, 0.4 + 0.38 * density);
                }
            }
        }
    }
}

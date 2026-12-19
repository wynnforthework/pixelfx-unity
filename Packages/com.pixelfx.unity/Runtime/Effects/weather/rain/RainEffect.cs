using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/rain.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class RainEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 170;
        internal const double Period = 8;
        internal const float DefaultDensity = 1, MaxDensity = 2;
        private const double Slant = -0.2;
        private static readonly double Ux = Slant / Sqrt(Slant * Slant + 1), Uy = 1 / Sqrt(Slant * Slant + 1);
        private readonly WeatherField gusts, mist;
        private readonly double density;
        private readonly (double Left, double Right, int Y)[] pools = new (double, double, int)[5];

        private static readonly (int Count, int Min, int Max, int Length, int Tail, int Body, int Head,
            double StartZ, double EndZ, double Small, double Large)[] Layers =
        {
            (200, 10, 13, 2, 2, 2, 3, -80, -6, 0, 0),
            (150, 14, 17, 4, 2, 3, 4, -45, -2, 0, 0),
            (96, 19, 23, 7, 3, 4, 5, 0, 1.4, 0.15, 0.4),
            (42, 25, 29, 13, 3, 5, 7, 2, 6.5, 0.6, 1),
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RainEffect(timeline).Render;

        private RainEffect(PixelFxTimeline timeline) : base(timeline)
        {
            density = timeline.Settings.rainDensity;
            gusts = new WeatherField(unchecked(seed + 21), 256, 128, 4, 8, 16);
            if (full) mist = new WeatherField(unchecked(seed + 9), 256, 128, 4, 8, 16, 32);
            for (int i = 0; i < pools.Length; i++)
            {
                double x = -150 + i * 66 + PixelFxRandom.At(seed, i, 61) * 30;
                double width = 16 + PixelFxRandom.At(seed, i, 63) * 26;
                pools[i] = (x, x + width, 3 + (int)Floor(PixelFxRandom.At(seed, i, 62) * 3));
            }
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double t = RoundPixel(seconds % Period * 30000) / 30000.0;
            if (pass != PixelFxRenderPass.Front)
            {
                FloorAndSky(t);
                for (int layer = full ? 0 : 1; layer < 3; layer++) RainLayer(t, layer);
                if (full) Mist(t);
            }
            if (pass != PixelFxRenderPass.Back) RainLayer(t, 3);
        }

        private void RainLayer(double t, int layer)
        {
            var plane = Layers[layer];
            int key = unchecked(seed * 11 + layer), count = RoundPixel(plane.Count * density);
            bool close = layer == 3, ground = layer >= 2;
            int length = plane.Length;
            for (int i = 0; i < count; i += full ? 1 : 2)
            {
                var (u, k, m) = Trip(t, Period, key, i, plane.Min, plane.Max);
                int j = Wrap(k, m);
                double LandingX(int visit) => -166 + PixelFxRandom.At(key, i, visit, 2) * 332;
                double LandingY(int visit) => plane.StartZ + PixelFxRandom.At(key, i, visit, 1) * (plane.EndZ - plane.StartZ);
                if (!ground && PixelFxRandom.At(key, i, j, 7) > 0.35 + 1.3 *
                    (gusts.Sample(LandingX(j) * 0.8 + 256 * t / Period, 9 + layer * 40) - 0.32)) continue;
                double end = LandingY(j), start = -172 - length, y = start + (end - start) * u;
                double x = LandingX(j) - (end - y) * Slant, a = ground ? 1 : Min(1, (1 - u) * 5);
                if (length <= 2)
                {
                    painter.Dot(x, y, colors[plane.Head], a);
                    painter.Dot(x - Ux, y - Uy, colors[plane.Body], a * 0.8);
                }
                else
                {
                    double mx = x - Ux * length * 0.45, my = y - Uy * length * 0.45;
                    painter.Line(x - Ux * length, y - Uy * length, mx, my, (Ink: colors[plane.Tail], Alpha: a),
                        static (v, style) => (style.Ink, style.Alpha * (0.35 + 0.65 * v)));
                    painter.Line(mx, my, x - Ux, y - Uy, colors[plane.Body], a);
                    painter.Dot(x, y, colors[plane.Head], a);
                }
                if (full && close) painter.Glow(x, y - 2, 4, colors[5], 0.12);
                if (!ground) continue;

                // A splash can outlive the current trip, including at the loop boundary.
                double duration = Period / m;
                for (int back = 1; back < 4; back++)
                {
                    double age = u * duration + (back - 1) * duration;
                    if (age > 0.7) break;
                    int visit = Wrap(k - back, m);
                    if (!close && PixelFxRandom.At(key, i, visit, 5) > 0.7) continue;
                    double z = LandingY(visit), xp = LandingX(visit);
                    double size = plane.Small + (z - plane.StartZ) / (plane.EndZ - plane.StartZ) * (plane.Large - plane.Small);
                    if (close && PuddleRings(xp, z, age)) continue;
                    if (Crown(xp, z, age, size, PixelFxRandom.At(key, i, visit, 4)) && close && full && age < 0.1)
                        painter.Glow(xp, z - 1, 5, colors[5], 0.3 * (1 - age / 0.1));
                }
            }
        }

        private void FloorAndSky(double t)
        {
            uint haze = Mix(colors[0], colors[1], 0.6);
            for (int y = -OriginY; y < 0; y++)
            {
                double a = 0.3 + 0.26 * Smooth(-170, 0, y + 0.5);
                for (int x = -OriginX; x < Width - OriginX; x++) painter.BlendPixel(x, y, haze, a);
            }
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                painter.Dot(x, 0, colors[4]);
                painter.Light(x, 0, colors[5], 0.08);
                painter.Dot(x, 1, colors[1]);
                for (int y = 2; y < Height - OriginY; y++) painter.BlendPixel(x, y, colors[0], 0.55);
            }
            for (int i = 0; i < pools.Length; i++)
            {
                var pool = pools[i];
                for (int x = (int)Ceiling(pool.Left - 0.5); x + 0.5 < pool.Right; x++)
                {
                    bool edge = x + 0.5 < pool.Left + 2 || x + 0.5 >= pool.Right - 2;
                    painter.Dot(x, pool.Y, colors[edge ? 3 : 4]);
                    painter.Light(x, pool.Y, colors[5], 0.06);
                }
                int glint = RoundPixel(pool.Left + 3 + (pool.Right - pool.Left - 6) * (0.5 + 0.5 * Sin(Tau * t / Period + i * 1.9)));
                painter.Dot(glint, pool.Y, colors[6]);
                if (full) painter.Glow(glint, pool.Y, 4, colors[5], 0.2);
            }
        }

        private double MistDensity(double x, double y, double drift)
        {
            double profile = Smooth(-22, -4, y) * (1 - Smooth(7, 10, y));
            return profile * (0.62 + (mist.Sample(x * 0.45 + drift, y * 4 + 30) - 0.5) * 2);
        }

        private void Mist(double t)
        {
            double drift = 256 * t / Period;
            uint crest = Mix(colors[4], colors[5], 0.5);
            for (int y = -20; y <= 9; y++)
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double d = MistDensity(x + 0.5, y + 0.5, drift);
                if (d < 0.28) continue;
                double threshold = Bayer(x, y) * 0.06;
                if (d > 0.46 + threshold && MistDensity(x + 0.5, y - 0.5, drift) < 0.43)
                    painter.BlendPixel(x, y, crest, 0.5);
                else painter.BlendPixel(x, y, colors[d > 0.58 + threshold ? 4 : 3], Unit((d - 0.28) * 1.6) * 0.5);
                painter.Light(x, y, colors[4], (d - 0.3) * 0.1);
            }
        }
    }
}

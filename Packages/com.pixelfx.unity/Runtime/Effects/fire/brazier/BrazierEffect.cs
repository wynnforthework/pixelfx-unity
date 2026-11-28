using System;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518. Fire recipes adapt Sprite Fusion fire,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BrazierEffect
    {
        internal const int Width = 112, Height = 148, OriginX = 56, OriginY = 136, Duration = 3;
        private const double Rim = -25, RadiusX = 15, RadiusY = 3, FlameHeight = 32, Spread = 7;
        private static readonly uint[] Iron = { Hex(0x0b0910), Hex(0x1c1924), Hex(0x302c3a), Hex(0x4c4658), Hex(0x78708a) };
        private static readonly (double Width, double Height, int Heat)[] BigLayers =
            { (1, 1, 6), (0.8, 0.9, 5), (0.62, 0.78, 4), (0.44, 0.6, 3), (0.26, 0.4, 1), (0.12, 0.22, 0) };
        private static readonly (double X, double Y, double Height, double Width, bool Back)[] Design =
        {
            (-7, -1.5, 0.5, 2, true), (7.2, -1.5, 0.55, 2, true),
            (-3, -2.5, 0.84, 2.2, true), (3.3, -2.5, 0.86, 2.2, true),
            (-11.5, 0.5, 0.2, 1.5, false), (11.5, 0.5, 0.22, 1.5, false),
            (-8.3, 0, 0.34, 2, false), (8.5, 0, 0.38, 2, false),
            (-4.7, -0.5, 0.6, 2.8, false), (4.9, -0.5, 0.64, 2.8, false), (0, -1, 1, 3.6, false),
        };

        private readonly PixelPainter painter;
        private readonly uint[] heat;
        private readonly uint glow, smokeInk;
        private readonly int seed;
        private readonly bool full;
        private readonly (double X, double Y, double Height, double Width, bool Back, int Seed)[] tongues =
            new (double, double, double, double, bool, int)[Design.Length];

        private BrazierEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            heat = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            Array.Reverse(heat);
            glow = Mix(Mix(heat[3], heat[4], 0.5), White, 0.25);
            smokeInk = Mix(Hex(0x5b5566), heat[6], 0.25);
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
            var r = new PixelFxRandom(seed, 77);
            for (int i = 0; i < tongues.Length; i++)
            {
                var q = Design[i];
                tongues[i] = (q.X + r.Range(-0.3, 0.3), q.Y, 2 + FlameHeight * q.Height * r.Range(0.92, 1.08),
                    q.Width * r.Range(0.92, 1.08), q.Back, unchecked((seed * 7 + i) * 13));
            }
            if (full) InitParticles();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new BrazierEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        private void Render(byte[] pixels, double sample)
        {
            double time = sample >= 0 && sample < Duration ? sample : Wrap(sample);
            double fl = Flicker(time);
            painter.Clear();
            DrawFloorLight(fl);
            DrawStand(fl);
            DrawEllipse(Rim, RadiusX, RadiusY, (Lit: Mix(Iron[3], heat[4], 0.3 * fl), Dark: Iron[0]),
                static (d, y, q) => y < 0 && d > 0.7 ? d > 0.88 ? q.Dark : q.Lit : 0);
            if (full)
            {
                DrawPlume(time);
                GatherPuffs(time);
            }
            DrawTongues(time, true);
            DrawTongues(time, false);
            DrawCoals(time);
            DrawBowl(fl);
            if (full)
            {
                DrawTipFlames(time);
                DrawEmbers(time);
            }
            DrawFlameLight(time, fl);
            if (full) DrawSparks(time);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawStand(double flicker)
        {
            DrawEllipse(-9, 9, 1.8, Iron[2], static (d, _, ink) => d > 0.6 ? ink : 0);
            DrawLeg(-6, -12);
            DrawLeg(4, 10);
            DrawRect(-14, -1, 5, 1, Iron[2]);
            DrawRect(-15, 0, 6, 1, Iron[0]);
            painter.Dot(-15, -1, Iron[3]);
            DrawRect(9, -1, 5, 1, Iron[2]);
            DrawRect(9, 0, 6, 1, Iron[0]);
            painter.Dot(13, -1, Iron[3]);
            DrawRect(-1, -16, 3, 15, Iron[0]);
            DrawRect(0, -16, 1, 15, Mix(Iron[3], heat[4], 0.15 * flicker));
            DrawRect(-2, -1, 5, 1, Iron[2]);
            DrawRect(-2, 0, 5, 1, Iron[0]);
            DrawEllipse(-9, 9, 1.8, Iron, static (d, y, iron) => y > 0 && d > 0.55 ? iron[d > 0.85 ? 0 : 3] : 0);
        }

        private void DrawLeg(int x0, int x1)
        {
            for (int i = 0; i < 3; i++)
                painter.Line(x0 + i, -17, x1 + i, -1, Iron[i == 1 ? 2 : 0]);
        }

        private void DrawRect(int x, int y, int width, int height, uint ink)
        {
            for (int row = y; row < y + height; row++)
            for (int col = x; col < x + width; col++)
                painter.Dot(col, row, ink);
        }

        private void DrawEllipse<T>(double centerY, double rx, double ry, T state, Func<double, double, T, uint> draw)
        {
            painter.Shade(-rx, centerY - ry, rx, centerY + ry, (centerY, rx, ry, state, draw), static (x, y, q) =>
            {
                double dx = x / q.rx, dy = (y - q.centerY) / q.ry, distance = dx * dx + dy * dy;
                return distance > 1 ? default : (q.draw(Sqrt(distance), dy, q.state), 1);
            });
        }

        private void DrawBowl(double flicker)
        {
            painter.Shade(-RadiusX - 1, Rim - 1, RadiusX + 1, Rim + 9, (heat, flicker), static (x, y, q) =>
            {
                double v = (y - Rim) / 9;
                double width = RadiusX * Sqrt(Max(0, 1 - v * v * 0.9)) - (v > 0.5 ? (v - 0.5) * 6 : 0);
                if (Abs(x) > width + 0.5 || y < Rim) return default;
                if (Abs(x) > width - 0.5 || v > 0.92) return (Iron[0], 1);
                if (y < Rim + 1) return (Mix(Iron[3], q.heat[4], 0.5 * q.flicker), 1);
                if (y < Rim + 2) return (Iron[2], 1);
                if (y < Rim + 3)
                    return ((int)Floor(x + 0.5) % 4 == 0 ? Mix(Iron[4], q.heat[4], 0.25 * q.flicker) : Iron[0], 1);
                return (Iron[x < -RadiusX * 0.45 ? 2 : x < RadiusX * 0.25 ? 1 : 0], 1);
            });
        }

        private void DrawCoals(double time)
        {
            painter.Shade(-RadiusX, Rim - 6, RadiusX, Rim + 1, (time, seed, heat, painter), static (x, y, q) =>
            {
                double top = Rim - 1 - 4 * Max(0, 1 - Pow(x / (RadiusX - 1), 2));
                if (y < top || y > Rim + 0.5 || Abs(x) > RadiusX - 0.5) return default;
                bool edge = y < top + 1;
                double lump = PixelFxRandom.At((int)Floor((x + Floor(y) * 1.5) / 3), (int)Floor(y / 2), q.seed + 20);
                if (PixelFxRandom.At((int)Floor(x), (int)Floor(y), q.seed + 21) < 0.16 || (edge && lump < 0.3))
                    return (Iron[0], 1);
                double g = (0.5 + 0.5 * Sin(q.time / Duration * PI * 4 + lump * 40)) * (edge ? 0.7 : 1);
                uint ink = q.heat[g > 0.72 ? 2 : g > 0.5 ? 3 : g > 0.3 ? 4 : g > 0.15 ? 5 : 6];
                q.painter.Light(x, y, ink, 0.3 * g);
                return (ink, 1);
            });
        }

        private void DrawFloorLight(double flicker)
        {
            for (int y = -7; y <= 7; y++)
            for (int x = -40; x < 40; x++)
            {
                double dx = (x + 0.5) / 40, dy = y / 7.0, d = dx * dx + dy * dy;
                if (d >= 1) continue;
                double k = 1 - Sqrt(d);
                painter.Light(x, y, glow, k * k * (0.32 * flicker));
            }
        }

        private void DrawTongues(double time, bool back)
        {
            for (int i = 0; i < tongues.Length; i++)
            {
                var q = tongues[i];
                if (q.Back != back) continue;
                double h = TongueHeight(i, time);
                Tongue(painter, q.X, Rim + q.Y, h, q.Width, Sweep(i, time, h), time, q.Seed, heat,
                    back ? BackLayers : q.Width > 2.2 ? BigLayers : HotLayers, Duration, 1.1 + h * 0.04);
            }
        }

        private void DrawFlameLight(double time, double fl)
        {
            const double radius = 58, strength = 1.4;
            double x = Lean(time) * 12;
            painter.Glow(x, Rim - FlameHeight * 0.35, radius * 1.5, glow, 0.22 * fl * strength);
            painter.Glow(x, Rim - FlameHeight * 0.75, radius, glow, 0.34 * fl * strength);
            painter.Glow(0, Rim - FlameHeight * 0.2, radius * 0.32, heat[2], 0.2 * fl * strength);
            painter.Glow(0, Rim - 2, 8, heat[0], 0.14 * fl * strength);
        }

        private static double Wrap(double time) => (time % Duration + Duration) % Duration;
        private static double NoiseAt(double time, double rate, int stream) => LoopNoise(time, rate, stream, Duration);
        private double Flicker(double time) => 0.74 + 0.16 * NoiseAt(time, 7.3, seed + 1) + 0.1 * NoiseAt(time, 19, seed + 2);
        private double Lean(double time) => NoiseAt(time, 0.67, seed + 90) * 0.1;

        private double TongueHeight(int index, double time)
        {
            var q = tongues[index];
            double leap = Max(0, NoiseAt(time, 2.6, q.Seed + 70) - 0.55) * 1.4;
            return (q.Height + 0.25 * q.Height * NoiseAt(time, 3.3, q.Seed) + q.Height * leap) * (0.9 + 0.1 * Flicker(time));
        }

        private double Sweep(int index, double time, double height)
        {
            var q = tongues[index];
            return NoiseAt(time, 2.2, q.Seed + 40) * (1 + height * 0.08) + Lean(time) * height * 0.9
                - Max(-2.5, Min(2.5, q.X * 0.3));
        }

        private (double X, double Y) Tip(int index, double time)
        {
            double h = TongueHeight(index, time);
            return (tongues[index].X + Sweep(index, time, h) * 0.85, Rim + tongues[index].Y - h * 0.88 + 3);
        }
    }
}

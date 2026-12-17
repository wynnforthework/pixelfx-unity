using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518. Fire recipes adapt Sprite Fusion fire,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BrazierEffect : BurningProp
    {
        internal const int Width = 112, Height = 148, OriginX = 56, OriginY = 136, Duration = 3;
        private const double Rim = -25, RadiusX = 15, RadiusY = 3;
        private static readonly uint[] Iron = { Hex(0x0b0910), Hex(0x1c1924), Hex(0x302c3a), Hex(0x4c4658), Hex(0x78708a) };
        private static readonly (double X, double Y, double Height, double Width, bool Back)[] Design =
        {
            (-7, -1.5, 0.5, 2, true), (7.2, -1.5, 0.55, 2, true),
            (-3, -2.5, 0.84, 2.2, true), (3.3, -2.5, 0.86, 2.2, true),
            (-11.5, 0.5, 0.2, 1.5, false), (11.5, 0.5, 0.22, 1.5, false),
            (-8.3, 0, 0.34, 2, false), (8.5, 0, 0.38, 2, false),
            (-4.7, -0.5, 0.6, 2.8, false), (4.9, -0.5, 0.64, 2.8, false), (0, -1, 1, 3.6, false),
        };

        private BrazierEffect(PixelFxTimeline timeline)
            : base(timeline, Design, Duration, Rim, height: 32, lean: 0.1, spread: 7, wind: 3,
                rates: (Puffs: 8, Licks: 4, Smoke: 14, Embers: 10),
                smoke: (Size: 3, MinLife: 1.6, MaxLife: 2.4), glowRadius: 58, glowStrength: 1.4)
        {
            if (timeline.Quality == PixelFxQuality.Full) InitSparks();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new BrazierEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        protected override void DrawSupport(double flicker)
        {
            DrawFloorLight(flicker);
            DrawStand(flicker);
            DrawEllipse(Rim, RadiusX, RadiusY, (Lit: Mix(Iron[3], heat[4], 0.3 * flicker), Dark: Iron[0]),
                static (d, y, q) => y < 0 && d > 0.7 ? d > 0.88 ? q.Dark : q.Lit : 0);
        }

        protected override void DrawFuel(double time, double flicker)
        {
            DrawCoals(time);
            DrawBowl(flicker);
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
    }
}

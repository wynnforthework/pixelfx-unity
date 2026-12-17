using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 fire/torch.js. The wall anchor sits at the retaining ring.
    // Fire adapted from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class TorchEffect : BurningProp
    {
        internal const int Width = 72, Height = 120, OriginX = 36, OriginY = 94, Duration = 2;
        private const int WrapTop = -16;
        private static readonly uint[] Wood =
            { Hex(0x0e080a), Hex(0x24130f), Hex(0x3b2216), Hex(0x5a3520), Hex(0x8a5a34) };
        private static readonly uint[] Iron =
            { Hex(0x0d0b12), Hex(0x1e1b26), Hex(0x363242), Hex(0x5b5566), Hex(0x8a8396) };
        private static readonly (double X, double Y, double Height, double Width, bool Back)[] Design =
        {
            (-1.9, -1, 0.74, 2, true), (2.1, -1, 0.7, 2, true),
            (-3.4, 0.5, 0.42, 1.6, false), (3.6, 0.5, 0.46, 1.6, false), (0, 0, 1, 2.9, false),
        };

        private TorchEffect(PixelFxTimeline timeline)
            : base(timeline, Design, Duration, WrapTop, height: 20, lean: 0.12, spread: 4, wind: 2,
                rates: (Puffs: 10, Licks: 5, Smoke: 7, Embers: 7),
                smoke: (Size: 2.3, MinLife: 1.3, MaxLife: 2.1), glowRadius: 48, glowStrength: 1.25)
        {
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new TorchEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        protected override void DrawSupport(double flicker)
        {
            uint rivet = Mix(Iron[4], heat[3], 0.35 * flicker);
            uint bevel = Mix(Iron[3], heat[4], 0.3 * flicker);
            // Upstream visits the inclusive right and bottom cells after rounding up.
            painter.Shade(-5.5, -5.5, 6.5, 12.5, (rivet, bevel), static (x, y, colors) =>
            {
                if (Abs(x) > 5 || y < -5 || y > 11) return (Iron[0], 1);
                if (Abs(x) < 0.6 && (Abs(y + 3.5) < 0.6 || Abs(y - 9.5) < 0.6)) return (colors.rivet, 1);
                if (y < -4 || x < -4) return (colors.bevel, 1);
                if (y > 10 || x > 4) return (Iron[1], 1);
                return (y < 2 ? Iron[2] : Iron[1], 1);
            });

            painter.Shade(-3, -12, 3, 15, static (x, y) =>
            {
                double half = 1.3 + Max(0, Min(1, (14 - y) / 26)) * 0.9;
                if (Abs(x) > half + 0.5 || y > 14.5) return default;
                if (Abs(x) > half - 0.5 || y > 13.5) return (Wood[0], 1);
                double grain = PixelFxRandom.At((int)Floor(y / 3), (int)Floor(x + 0.5), 9);
                if (x < -0.3) return (Wood[grain < 0.3 ? 2 : 4], 1);
                return (Wood[grain < 0.4 ? 1 : 2], 1);
            });

            DrawRect(-3, -2, 7, 4, Iron[0]);
            DrawRect(-2, -1, 5, 1, Mix(Iron[4], heat[3], 0.3 * flicker));
            DrawRect(-2, 0, 5, 1, Iron[2]);
        }

        protected override void DrawFuel(double time, double flicker)
        {
            double phase = time / Duration * PI * 4;
            painter.Shade(-6, WrapTop - 2, 6, -9, (phase, heat, painter), static (x, y, state) =>
            {
                double v = (y - (WrapTop - 1.5)) / 7.5;
                double half = 4.6 - v * 1.9;
                if (Abs(x) > half + 0.5 || y < WrapTop - 1.5 || y > -9.5) return default;
                if (Abs(x) > half - 0.5 || y > -10.5) return (Wood[0], 1);
                if (v < 0.45)
                {
                    double charPattern = PixelFxRandom.At((int)Floor(x), (int)Floor(y), 31);
                    if (charPattern >= 0.42) return (Wood[charPattern < 0.75 ? 0 : 1], 1);
                    double pulse = 0.5 + 0.5 * Sin(state.phase + charPattern * 40);
                    uint ink = state.heat[pulse > 0.66 ? 2 : pulse > 0.33 ? 4 : 5];
                    state.painter.Light(x, y, ink, 0.3 * pulse);
                    return (ink, 1);
                }
                if ((int)Floor(y - x * 0.6 + 40) % 3 == 0) return (Iron[2], 1);
                return (Wood[x < -1 ? 3 : x < 1.5 ? 2 : 1], 1);
            });
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/coin-spin.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class CoinSpinEffect : PixelFxSampledEffect
    {
        internal const int Width = 56, Height = 56, OriginX = 28, OriginY = 48;
        internal const double Period = 1.6;
        private readonly PickupLayer coin = new PickupLayer(32, 32);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CoinSpinEffect(timeline).Render;

        private CoinSpinEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double theta = t / Period * Tau, ct = Cos(theta), st = Sin(theta), y = -17 - 2 * st;
            if (pass != PixelFxRenderPass.Front)
                PickupDrawing.Shadow(painter, 0, 2.5 + 4.5 * Abs(ct) + 1.5 * Abs(st), 0.85 - (-y - 17 + 2) * 0.06);
            if (pass == PixelFxRenderPass.Back) return;
            painter.Glow(0, y, 20, colors[4], 0.3 + 0.12 * Abs(ct));
            double flash = DrawCoin(RoundPixel(y), ct, st);
            painter.Glow(-1, y - 1, 12, colors[6], 0.35 * flash);
            if (flash > 0.3) PickupDrawing.Glint(painter, -4, y - 4, 1 + 3.2 * flash, colors[6], 0.5 * flash);
            if (!full) return;
            for (int i = 0; i < 5; i++)
            {
                double age = ((t - i / 5.0 * Period - PixelFxRandom.At(i, seed, 3) * 0.08) % Period + Period) % Period;
                if (age > 0.35) continue;
                double a = PixelFxRandom.At(i, seed, 1) * Tau + i * 2.1;
                double d = 10 + PixelFxRandom.At(i, seed, 2) * 5, k = Sin(age / 0.35 * PI);
                PickupDrawing.Glint(painter, Cos(a) * d, y + Sin(a) * d * 0.85 - age * 8,
                    RoundPixel(2 * k), i % 2 != 0 ? colors[6] : White, 0.35 * k);
            }
        }

        // Project the circular face and the side of the cylinder separately. Each row spans
        // a different chord, so the reeding stays attached to the rim as it turns edge-on.
        private double DrawCoin(int y, double ct, double st)
        {
            const double r = 7, halfDepth = 1.5, lx = -0.55, ly = 0.45, lz = 0.7;
            double normal = st * (ct < 0 ? -1 : 1), facing = Abs(ct), offset = halfDepth * normal;
            double length = Sqrt(lx * lx + ly * ly + lz * lz);
            double hx = lx / length, hz = lz / length + 1, hn = Sqrt(hx * hx + hz * hz);
            int tone = Max(2, Min(5, RoundPixel(2 + (normal * lx + facing * lz) / length * 3.2)));
            double flash = 0, halfBand = halfDepth * Abs(st);
            coin.Begin(-12, y - 12);
            for (int j = -7; j < 7; j++)
            {
                double sy = -(j + 0.5), v = sy / r, s = Sqrt(1 - v * v), half = r * s * facing;
                double rim = (st < 0 ? 1 : -1) * s * r * ct;
                for (int i = -9; i < 9; i++)
                {
                    double sx = i + 0.5;
                    if (Abs(sx - offset) <= half && facing > 0.08)
                    {
                        double fx = (sx - offset) / facing, distance = Sqrt(fx * fx + sy * sy);
                        double tx = normal + (fx / r) * 0.3 * facing;
                        double shine = Pow(Max(0, (tx * hx + facing * hz) / hn / Sqrt(tx * tx + facing * facing)), 130);
                        flash = Max(flash, shine);
                        double lit = (-fx * 0.6 + sy * 0.8) / Max(0.5, distance);
                        int index;
                        if (distance / r > 0.76) index = tone + (lit > 0.75 ? 2 : lit > 0.3 ? 1 : lit < -0.35 ? -1 : 0);
                        else
                        {
                            double q = (Abs(fx) + Abs(sy)) / (r * 0.52);
                            index = q >= 1 ? tone - 1 : q < 0.45 || (fx <= 0 && sy >= 0) ? tone + 1 :
                                fx > 0 && sy < 0 ? tone - 2 : tone;
                        }
                        coin[i, y + j] = shine > 0.8 ? White : colors[shine > 0.5 ? Min(7, index + 2) : Max(2, Min(6, index))];
                    }
                    else if (Abs(sx - rim) <= halfBand + 0.05)
                    {
                        double c = rim < 0 ? -s : s, l = (c * ct * lx + v * ly - c * st * lz) / length;
                        int groove = (int)Floor((Asin(v) + PI) * 9) % 2;
                        bool edge = Abs(sx - rim) > halfBand - 0.6 && Sign(sx - rim) == Sign(offset - rim);
                        coin[i, y + j] = colors[Max(1, Min(6, RoundPixel(2.6 + l * 2.6) - groove + (edge ? 1 : 0)))];
                    }
                }
            }
            coin.Outline(colors[1]);
            coin.Draw(painter);
            return flash;
        }
    }
}

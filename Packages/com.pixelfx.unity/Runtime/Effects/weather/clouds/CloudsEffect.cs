using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/clouds.js and weather/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class CloudsEffect : WeatherEffect
    {
        internal const int Width = 320, Height = 180, OriginX = 160, OriginY = 180;
        internal const double Period = 12;
        private const int MoonX = 92, MoonY = -128, Radius = 12;
        private readonly (double X, double Y, double Radius)[] puffs = new (double, double, double)[10];

        private readonly struct Deck
        {
            internal readonly int Count, WidthMin, WidthMax, HeightMin, HeightMax, LowY, HighY, Speed, Lifetime;
            internal readonly int Belly, Body, Upper, Top;
            internal readonly double Alpha;

            internal Deck(int count, int widthMin, int widthMax, int heightMin, int heightMax, int lowY, int highY,
                int speed, int lifetime, int belly, int body, int upper, int top, double alpha)
            {
                Count = count;
                WidthMin = widthMin;
                WidthMax = widthMax;
                HeightMin = heightMin;
                HeightMax = heightMax;
                LowY = lowY;
                HighY = highY;
                Speed = speed;
                Lifetime = lifetime;
                Belly = belly;
                Body = body;
                Upper = upper;
                Top = top;
                Alpha = alpha;
            }
        }

        private static readonly Deck[] Decks =
        {
            new Deck(7, 40, 70, 6, 11, -150, -110, 3, 8, 2, 3, 4, 5, 0.7),
            new Deck(6, 60, 100, 9, 15, -120, -70, 6, 8, 1, 2, 4, 6, 0.88),
            new Deck(5, 90, 140, 12, 20, -80, -30, 10, 9, 1, 2, 3, 6, 1),
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CloudsEffect(timeline).Render;

        private CloudsEffect(PixelFxTimeline timeline) : base(timeline)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double t = seconds % Period;
            Moon();
            for (int j = 0; j < Decks.Length; j++)
                for (int i = 0; i < Decks[j].Count; i++)
                    Cloud(t, j, i, Decks[j]);
            if (full) painter.Glow(MoonX, MoonY, 110, colors[4], 0.14);
            painter.Glow(MoonX, MoonY, 40, colors[5], 0.25);
            if (full) painter.Glow(MoonX, MoonY, 18, colors[6], 0.3);
        }

        private static double Square(double a) => a * a;

        private void Moon()
        {
            for (int y = -Radius; y < Radius; y++)
            for (int x = -Radius; x < Radius; x++)
            {
                double dx = x + 0.5, dy = y + 0.5, d = Sqrt(dx * dx + dy * dy) / Radius;
                if (d > 1) continue;
                bool sea = Square(dx + 4) + Square(dy + 2) < 14 || Square(dx - 3) + Square(dy - 4) < 9
                    || Square(dx - 5) + Square(dy + 5) < 4;
                uint ink = d > 0.86 ? (dx + dy < 0 ? colors[6] : White) : sea ? colors[5]
                    : d < 0.5 && dx + dy < 0 ? White : colors[7];
                painter.Dot(MoonX + x, MoonY + y, ink);
            }
        }

        private void Cloud(double t, int layer, int index, Deck deck)
        {
            double R(int channel) => PixelFxRandom.At(seed, layer, index, channel);
            double life = deck.Lifetime + R(1) * 3, age = ((t - R(2) * Period) % Period + Period) % Period;
            if (age >= life) return;
            double u = age / life, grow = Min(1, u * 4) * Min(1, (1 - u) * 4);
            double width = (deck.WidthMin + R(3) * (deck.WidthMax - deck.WidthMin)) * (0.6 + 0.4 * grow);
            double x0 = -200 + R(4) * 330 + deck.Speed * age, baseline = deck.LowY + R(5) * (deck.HighY - deck.LowY);
            double height = (deck.HeightMin + R(6) * (deck.HeightMax - deck.HeightMin)) * grow;
            if (height < 1.5) return;

            int count = 4 + (int)Floor(R(7) * 4);
            for (int k = 0; k < count; k++)
            {
                double f = (k + 0.5) / count;
                double r = height * (0.5 + 0.35 * Sin(PI * f)) * (0.75 + 0.5 * R(10 + k))
                    * (1 + 0.06 * Sin(Tau * t / Period + k + index));
                puffs[k] = (x0 + width * (f - 0.5) + (R(20 + k) - 0.5) * 6,
                    baseline - r * 0.3 - R(30 + k) * height * 0.15, r);
            }
            int peaks = 1 + (int)Floor(R(8) * 3);
            for (int k = 0; k < peaks; k++)
            {
                double f = 0.3 + R(40 + k) * 0.4;
                double r = height * (0.75 + 0.35 * R(50 + k)) * (1 + 0.05 * Sin(Tau * t / Period + k * 2 + index));
                puffs[count++] = (x0 + width * (f - 0.5), baseline - height * 0.55 - r * 0.2, r);
            }

            double left = x0 - width / 2 - height, right = x0 + width / 2 + height;
            double alpha = deck.Alpha * Min(1, grow * 1.5);
            for (int x = Max(-OriginX, (int)Floor(left)); x <= Min(Width - OriginX - 1, (int)Ceiling(right)); x++)
            {
                double cx = x + 0.5, top = double.PositiveInfinity, next = double.PositiveInfinity;
                for (int k = 0; k < count; k++)
                {
                    var p = puffs[k];
                    double dx = cx - p.X;
                    if (dx * dx >= p.Radius * p.Radius) continue;
                    double y = p.Y - Sqrt(p.Radius * p.Radius - dx * dx);
                    if (y < top) { next = top; top = y; }
                    else if (y < next) next = y;
                }
                double end = Min(cx - left, right - cx) / height;
                double bottom = baseline + 1.5 + Sin(cx * 0.21 + index) * 0.8 - (end < 1 ? (1 - end) * 4 : 0);
                if (bottom <= top) continue;
                int inner = full && next - top > 2.5 && next < bottom - 2 ? (int)Floor(next) : int.MinValue;
                ShadeColumn(x, top, bottom, inner, alpha, deck);
            }
        }

        private void ShadeColumn(int x, double top, double bottom, int inner, double alpha, Deck deck)
        {
            double dx2 = Square(x + 0.5 - MoonX);
            for (int y = Max(-OriginY, (int)Floor(top)); y < bottom; y++)
            {
                double depth = y + 0.5 - top, v = depth / (bottom - top), threshold = Bayer(x, y) * 0.12;
                double distance = Sqrt(dx2 + Square(y - MoonY));
                int tone = depth < 1 ? deck.Top : v < 0.25 + threshold ? deck.Upper
                    : v < 0.62 + threshold ? deck.Body : deck.Belly;
                if (y == inner) tone = Max(tone, deck.Upper);
                if (bottom - y - 0.5 < 1 && v > 0.5) tone = Max(0, deck.Belly - 1);
                if (distance < 46 && (depth < 2 || y == inner || v < 0.3))
                    tone = Min(7, tone + (distance < 24 ? 2 : 1));
                if (alpha >= 1) painter.Dot(x, y, colors[tone]);
                else painter.BlendPixel(x, y, colors[tone], alpha);
                if (full && depth < 1 && distance < 46)
                    painter.Light(x, y, colors[6], 0.35 * (1 - distance / 46));
            }
        }
    }
}

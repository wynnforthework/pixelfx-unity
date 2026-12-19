using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/eyeball.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class EyeballEffect : CritterEffect
    {
        internal const int Width = 96, Height = 108, OriginX = 48, OriginY = 100;
        internal const double Period = 3.2;
        internal const float DefaultHover = 48, MinHover = 42, MaxHover = 70;
        private const int Radius = 13;
        private static readonly (double time, double x, double y)[] Looks =
        {
            (0, 0, 0), (0.55, 4.2, -1.2), (1.15, -4.4, 0.8), (1.95, 1.2, 3.4), (2.5, -2, -3.4), (3, 0, 0)
        };
        private readonly double hover;
        private readonly CritterGrid eye = new CritterGrid(-18, -18, 36, 38);
        private readonly CritterGrid nerve = new CritterGrid(-20, -70, 40, 64);

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new EyeballEffect(timeline).Render;

        private EyeballEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            hover = timeline.Settings.eyeballHover;
            CreateVeins();
        }

        private static double Dist(double x, double y) => Sqrt(x * x + y * y);

        private static (double x, double y) Look(double t)
        {
            int i = Looks.Length - 1;
            while (i > 0 && t < Looks[i].time) i--;
            var (start, x, y) = Looks[i];
            var prev = Looks[(i + Looks.Length - 1) % Looks.Length];
            double u = Unit((t - start) / 0.08);
            double q = u <= 0 ? 0 : u >= 1 ? 1 : 1 + 3.2 * Pow(u - 1, 3) + 2.2 * Pow(u - 1, 2);
            return (Lerp(prev.x, x, q), Lerp(prev.y, y, q));
        }

        private (double x, double y) Position(double t)
        {
            double a = t / Period * Tau;
            return (1.5 * Sin(a), -hover - 3 * Sin(2 * a + 0.4));
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            var (x, y) = Position(t);
            if (pass != PixelFxRenderPass.Front)
            {
                CritterShadow.Draw(painter, x, 0, 10, 1.5, Hex(0x0d0a12), 0.5);
                for (int dx = -26; dx <= 26; dx += 6)
                    painter.Glow(x + dx, -1, 18, colors[13], 0.15 * (1 - Abs(dx) / 34.0));
            }
            if (pass == PixelFxRenderPass.Back) return;
            Nerve(t);
            var (lx, ly) = Look(t);
            double lid = t > 1.74 && t < 1.92 ? Sin(PI * ((t - 1.74) / 0.18)) : 0;
            Eye(t, lx, ly, lid);
            eye.Draw(painter, x, y);
            double snap = 0;
            foreach (var gaze in Looks)
                snap = Max(snap, 1 - Abs(Wrap(t - gaze.time + Period / 2, Period) - Period / 2) / 0.2);
            painter.Glow(x + lx, y + ly, 15, colors[14], (0.5 + 0.3 * snap) * (1 - lid));
            painter.Glow(x + lx, y + ly, 5, colors[15], 0.4 * (1 - lid));
            painter.Glow(x, y, 50, colors[12], 0.3);
            if (full) Orbit(t, x, y);
        }

        private void Nerve(double t)
        {
            nerve.Clear();
            for (double s = 0; s <= 20; s += 0.5)
            {
                var pos = Position(t - s * 0.035);
                double swing = 2.6 * Pow(s / 20, 1.3) * Sin(t / Period * Tau * 2 - s * 0.16);
                double r = Lerp(2, 0.6, s / 20), cx = pos.x + 1 + swing, cy = pos.y + Radius - 2 + s;
                for (int y = (int)Floor(cy - 1); y <= cy + 1; y++)
                for (int x = (int)Floor(cx - r - 1); x <= cx + r + 1; x++)
                {
                    double v = (x + 0.5 - cx) / Max(0.6, r);
                    if (Abs(v) > 1 || Abs(y + 0.5 - cy) > 0.5) continue;
                    nerve.Set(x, y, colors[v < -0.35 ? 10 : v < 0.4 ? 9 : 8]);
                }
            }
            nerve.Outline(colors[6]);
            nerve.Draw(painter);
        }

        private void Orbit(double t, double cx, double cy)
        {
            for (int i = 0; i < 8; i++)
            {
                int speed = (i % 2 == 1 ? 1 : -1) * (i % 3 != 0 ? 1 : 2);
                double initial = i * Tau / 8, r = 19 + i % 3 * 2, px = 0, py = 0;
                bool previous = false;
                for (int k = 5; k >= 0; k--)
                {
                    double a = t / Period * Tau * speed + initial - speed * k * 0.035, z = Sin(a);
                    double x = cx + Cos(a) * r, y = cy + z * 5 - Cos(a) * 3;
                    if (z < 0 && Dist(x - cx, y - cy) < Radius + 1)
                    {
                        previous = false;
                        continue;
                    }
                    if (previous && k > 0) painter.Line(px, py, x, y, colors[13], 0.4 + (5 - k) * 0.12);
                    if (k == 0)
                    {
                        painter.Dot(x, y, colors[z > 0 ? 15 : 14]);
                        painter.Glow(x, y, 5, colors[14], 0.45);
                    }
                    px = x;
                    py = y;
                    previous = true;
                }
            }
        }
    }
}

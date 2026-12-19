using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/blinds.js. See NOTICE.txt for MIT attribution.
    internal sealed class BlindsEffect : ScreenTransition
    {
        internal const double Period = 2;
        private const int Count = 12, Pitch = Height / Count;
        private const double Shut = 0.08, Open = 1.02, Fade = 1.72, Clear = 1.94;
        private readonly Dust dust;
        private readonly bool[] blocked = new bool[Height];
        private readonly Slat[] slats = new Slat[Count];
        private struct Slat
        {
            internal double Angle, Span;
            internal int Top, Bottom, Center;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BlindsEffect(timeline).Render;

        private BlindsEffect(PixelFxTimeline timeline) : base(timeline)
        {
            if (full) dust = new Dust(seed, colors);
        }

        private static double Progress(int index, double t) => t < Open
            ? Unit((t - Shut - index * 0.038) / 0.42) : Unit((t - Open - index * 0.03) / 0.4);

        private static double Angle(int index, double t)
        {
            double u = Progress(index, t);
            if (t >= Open) return PI / 2 * (u < 0.5 ? 1 - 4 * u * u * u : Pow(2 - 2 * u, 3) / 2);
            if (u == 0 || u == 1) return PI / 2 * u;
            return PI / 2 * (1 + 2.6 * Pow(u - 1, 3) + 1.6 * Pow(u - 1, 2));
        }

        protected override void Draw(double seconds)
        {
            double t = 0;
            for (int i = 0; i < RoundPixel(seconds * 120); i++) t += 1.0 / 120;
            Array.Clear(blocked, 0, Height);
            for (int i = 0; i < Count; i++)
            {
                ref var slat = ref slats[i];
                slat.Angle = Angle(i, t);
                slat.Span = Max(1, (Pitch + 1) * Abs(Sin(slat.Angle)));
                slat.Center = i * Pitch + Pitch / 2;
                slat.Top = Max(0, (int)Ceiling(slat.Center - slat.Span / 2));
                slat.Bottom = Min(Height - 1, (int)Floor(slat.Center + slat.Span / 2));
                for (int y = slat.Top; y <= slat.Bottom; y++) blocked[y] = true;
            }
            if (full)
            {
                dust.Advance(seconds);
                dust.Draw(painter, blocked, colors);
            }
            double brightness = Min(Unit(t / Shut), 1 - Unit((t - Fade) / (Clear - Fade)));
            for (int i = 0; i < Count; i++) DrawSlat(slats[i], i, t, brightness);
        }

        private void DrawSlat(Slat slat, int index, double t, double brightness)
        {
            if (slat.Span < 2.5)
            {
                if (brightness <= 0) return;
                Rect(0, slat.Center, Width, 1, colors[brightness > 0.66 ? 6 : brightness > 0.33 ? 4 : 2]);
                if (slat.Span >= 1.5) Rect(0, slat.Center + 1, Width, 1, colors[brightness > 0.5 ? 3 : 1]);
                for (int x = 0; x < Width; x += 2) painter.Light(x, slat.Center, colors[5], 0.18 * brightness);
                return;
            }

            // The dark underside shows briefly when a slat overshoots the flat position.
            double lit = slat.Angle > PI / 2 ? 0 : Cos(slat.Angle);
            for (int y = slat.Top; y <= slat.Bottom; y++)
            {
                int row = y - slat.Top;
                double face = lit * (1 - row / (double)Max(1, slat.Bottom - slat.Top) * 0.8);
                uint c = row == 0 ? (lit > 0.55 ? White : lit > 0.3 ? colors[6] : lit > 0.12 ? colors[4] : ink)
                    : row == 1 ? (lit > 0.45 ? colors[5] : lit > 0.2 ? colors[3] : ink)
                    : y == slat.Bottom ? ink : face > 0.55 ? colors[3] : face > 0.35 ? colors[2] : face > 0.15 ? colors[1] : ink;
                Rect(0, y, Width, 1, c);
                if (row == 0 && lit > 0.12)
                    for (int x = 0; x < Width; x += 2) painter.Light(x, y, colors[5], 0.35 * lit);
            }
            double gap = Pitch - slat.Span;
            if (gap > 0.5 && slat.Angle > 0.12 && slat.Angle <= PI / 2)
            {
                double k = (0.2 + 0.45 * Pow(1 - gap / Pitch, 1.5)) * Min(1, slat.Angle / 0.4);
                for (int dy = 0; dy < Ceiling(gap) && slat.Bottom + 1 + dy < Height; dy++)
                {
                    double power = k * (1 - Abs((dy + 0.5) / gap - 0.5) * 1.2);
                    if (power <= 0.01) continue;
                    for (int x = 0; x < Width; x++)
                    {
                        painter.Light(x, slat.Bottom + 1 + dy, colors[6], power);
                        painter.Light(x, slat.Bottom + 1 + dy, colors[4], power * 0.5);
                    }
                }
            }
            double u = Progress(index, t);
            if (lit > 0.3 && u > 0.05 && u < 0.95)
                Glint(Width * (t < Open ? u : 1 - u), slat.Top, 6 * Sin(PI * u), u * 3, colors[6], colors[5]);
        }

        private sealed class Dust : ExplosionParticles
        {
            internal Dust(int seed, uint[] c) : base(seed, default, 0, (White, c[6], c[5], c[4]), false) { }
            protected override void ResetEmission() { }

            protected override void Emit()
            {
                if (time >= Fade || !Chance(0.8)) return;
                int i = (int)random.Range(0, Count);
                double angle = Angle(i, time);
                if (angle > 0.2 && angle < 1.45)
                    Spawn(Kind.Ember, random.Range(0, Width), (i + 1) * Pitch + random.Range(-2, 2),
                        random.Range(-8, 8), -random.Range(2, 8), Min(random.Range(0.5, 1), Period - 0.05 - time));
            }

            internal void Draw(PixelPainter p, bool[] closed, uint[] c)
            {
                foreach (var q in particles)
                {
                    int y = (int)Floor(q.Y);
                    if ((uint)y >= Height || closed[y] || q.X < 0 || q.X >= Width) continue;
                    double k = q.Life / q.MaxLife;
                    bool twinkle = q.Seed % 1 < 0.3 && Sin(time * 14 + q.Seed) > 0;
                    p.Dot(q.X, y, twinkle || k > 0.5 ? White : c[5]);
                    if (twinkle)
                    {
                        p.Dot(q.X + 1, y, c[6]);
                        p.Dot(q.X - 1, y, c[6]);
                        if (y > 0 && !closed[y - 1]) p.Dot(q.X, y - 1, c[6]);
                        if (y + 1 < Height && !closed[y + 1]) p.Dot(q.X, y + 1, c[6]);
                    }
                    p.Light(q.X, y, c[6], (twinkle ? 0.7 : 0.4) * k);
                }
            }
        }
    }
}

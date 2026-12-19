using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/_lib.js, blink-in.js and blink-out.js.
    // Sprite Fusion movement, MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal abstract class BlinkEffect : ArcaneEffect
    {
        private readonly PixelFxTimeline timeline;
        protected readonly StatusShape shape;
        protected bool HasMask => shape.HasBody && shape.FitsCanvas;
        protected int BodyHeight => HasMask ? shape.Height : 38;
        protected int Top => HasMask ? shape.Top : -38;
        protected double CenterX => HasMask ? shape.Left + shape.Width / 2.0 : 0;
        protected double CenterY => Top + BodyHeight * 0.55;

        protected BlinkEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
            this.timeline = timeline;
            shape = new StatusShape(timeline);
        }

        // A missing or clipped sprite keeps its renderer. Independent light uses stockActor(2) bounds.
        protected void ShowActor(bool show)
        {
            timeline.HasReplacement = !show && HasMask;
            if (show) shape.DrawTint(painter, 0, 0);
        }

        protected static double OutCubic(double t) => 1 - Pow(1 - t, 3);

        protected void Squeeze(double scale)
        {
            if (!HasMask || scale <= 0.02) return;
            double center = CenterX, half = shape.Width / 2.0 + 1;
            int left = (int)Floor(center - half * scale), right = (int)Ceiling(center + half * scale);
            for (int y = 0; y < shape.Height; y++)
            for (int x = left; x <= right; x++)
            {
                int column = RoundPixel(center + (x + 0.5 - center) / scale - 0.5) - shape.Left;
                if (shape.Covered(column, y))
                    painter.Dot(x, shape.Top + y, shape.Luma(column, y) < 0.24 ? colors[6] : White);
            }
        }

        protected void Illuminate(double t, double k, double power, double chance, double whiteThreshold)
        {
            if (!HasMask) return;
            int frame = (int)Floor(t * 30);
            for (int y = 0; y < shape.Height; y++)
            for (int x = 0; x < shape.Width; x++)
            {
                if (shape.Covered(x, y))
                    painter.Light(shape.Left + x, shape.Top + y, colors[6], k * k * (shape.Luma(x, y) < 0.24 ? 0.3 : power));
                else if ((shape.Covered(x - 1, y) || shape.Covered(x + 1, y) ||
                    shape.Covered(x, y - 1) || shape.Covered(x, y + 1)) && PixelFxRandom.At(x, y, frame) < chance)
                    painter.Dot(shape.Left + x, shape.Top + y,
                        k > whiteThreshold && PixelFxRandom.At(x, y, 7) < 0.5 ? White : colors[6]);
            }
        }

        protected void LineOfLight(double half, double extra, bool sides)
        {
            double mx = CenterX, my = CenterY;
            for (double y = -half - extra; y <= half + extra; y++)
                painter.Dot(mx, my + y, Abs(y) < half ? White : colors[6], Abs(y) < half ? 1 : 0.7);
            if (sides)
                for (double y = -half * 0.7; y <= half * 0.7; y++)
                {
                    painter.Dot(mx - 1, my + y, colors[5], 0.6);
                    painter.Dot(mx + 1, my + y, colors[5], 0.6);
                }
            painter.Glow(mx, my, 30, colors[5], 0.9);
            painter.Glow(mx, my, 8, White, 0.5);
        }

        protected void FloorBand(double k, bool near)
        {
            if (k < 0 || k >= 1) return;
            double radius = 4 + 30 * OutCubic(k), thickness = Max(1, 3 * (1 - k));
            int n = (int)Ceiling(radius * Tau * 1.2);
            for (int i = 0; i < n; i++)
            {
                double a = (double)i / n * Tau, dx = Cos(a), dy = Sin(a);
                if ((dy >= 0) != near) continue;
                for (double d = thickness; d >= 0; d -= 0.5)
                {
                    double u = d / thickness;
                    uint ink = u < 0.15 ? White : u < 0.4 ? colors[6] : u < 0.7 ? colors[5] : colors[3];
                    painter.Dot(dx * (radius - d), dy * (radius - d) * 0.2, ink, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        protected abstract class BlinkSimulation : ExplosionParticles
        {
            protected readonly uint[] palette;
            protected readonly bool detailed;
            protected readonly TransitionLights lights = new TransitionLights();
            protected double mx, my;
            protected int top, height;
            private readonly int key;

            protected BlinkSimulation(int seed, uint[] c, bool full) : base(seed, default, 0, (White, c[6], c[5], c[4]))
            {
                key = seed;
                palette = c;
                detailed = full;
            }

            internal double Sample(BlinkEffect effect, double seconds)
            {
                // Pose changes with the same bounds only change the projected pixels.
                if (mx != effect.CenterX || top != effect.Top || height != effect.BodyHeight)
                {
                    Advance(0);
                    mx = effect.CenterX;
                    my = effect.CenterY;
                    top = effect.Top;
                    height = effect.BodyHeight;
                    random = new PixelFxRandom(key);
                    ResetEmission();
                }
                Advance(seconds);
                return time;
            }

            protected uint PickColor()
            {
                int i = (int)random.Range(0, 5);
                return i == 0 ? White : i < 3 ? palette[6] : palette[8 - i];
            }

            protected void Gather()
            {
                double angle = random.Range(0, Tau), distance = random.Range(22, 44), life = random.Range(0.12, 0.18);
                double speed = distance * 3 / (Exp(3 * life) - 1);
                double x = mx + Cos(angle) * distance, y = Min(-2, my + Sin(angle) * distance);
                double dx = mx - x, dy = my - y, length = Sqrt(dx * dx + dy * dy);
                if (length == 0) length = 1;
                Spawn(Kind.Streak, x, y, dx / length * speed, dy / length * speed, life, Chance(0.5) ? palette[6] : palette[5]);
            }

            protected override void AfterParticles() => lights.Update(Step);

            internal void Draw(PixelPainter target)
            {
                if (detailed) DrawParticles(target);
                lights.Draw(target);
            }
        }
    }
}

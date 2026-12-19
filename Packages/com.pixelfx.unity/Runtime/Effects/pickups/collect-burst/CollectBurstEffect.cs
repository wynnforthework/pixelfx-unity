using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/collect-burst.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class CollectBurstEffect : PixelFxSampledEffect
    {
        internal const int Width = 112, Height = 108, OriginX = 56, OriginY = 94;
        internal const double Period = 1.35;
        private const double Center = -30, Step = 1.0 / 120;
        private readonly TransitionLights lights = new TransitionLights();
        private readonly Star[] stars;
        private readonly (double x, double y, double vy, double life, double delay, double phase)[] motes;
        private int steps;
        private double time;

        private sealed class Star
        {
            internal double X, Y, Angle, Speed, Turn, Life, Age, Size, Phase;
            internal uint Ink;
            internal int Length;
            internal readonly (double x, double y)[] Trail = new (double, double)[4];
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CollectBurstEffect(timeline).Render;

        private CollectBurstEffect(PixelFxTimeline timeline) : base(timeline, 0)
        {
            if (full)
            {
                stars = new Star[14];
                for (int i = 0; i < stars.Length; i++) stars[i] = new Star();
                motes = new (double, double, double, double, double, double)[7];
            }
            Reset();
        }

        private void Reset()
        {
            steps = 0;
            time = 0;
            lights.Reset();
            lights.Add(0, Center, 36, colors[5], 0.85, 0.32);
            lights.Add(0, Center, 14, White, 0.75, 0.08);
            if (!full) return;
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < stars.Length; i++)
            {
                Star s = stars[i];
                s.X = s.Age = s.Length = 0;
                s.Y = Center;
                s.Angle = i / 14.0 * Tau + rng.Range(-0.2, 0.2);
                s.Speed = rng.Range(145, 225) * (i % 3 == 0 ? 1.12 : 0.85);
                s.Turn = (i % 2 != 0 ? 1 : -1) * rng.Range(2.5, 5);
                s.Life = rng.Range(0.75, 1.15);
                s.Size = i % 3 == 0 ? 2.6 : rng.Range(1.2, 2);
                s.Ink = i % 4 == 0 ? White : colors[i % 2 != 0 ? 6 : 5];
                s.Phase = rng.Range(0, Tau);
            }
            for (int i = 0; i < motes.Length; i++)
                motes[i] = (rng.Range(-8, 8), Center + rng.Range(-4, 6), -rng.Range(12, 30),
                    rng.Range(0.5, 0.9), rng.Range(0.05, 0.25), rng.Range(0, Tau));
        }

        private void AdvanceStars()
        {
            foreach (Star s in stars)
            {
                if (s.Age > s.Life) continue;
                s.Age += Step;
                s.Length = Min(4, s.Length + 1);
                for (int i = s.Length - 1; i > 0; i--) s.Trail[i] = s.Trail[i - 1];
                s.Trail[0] = (s.X, s.Y);
                s.Angle += s.Turn * Step * Max(0, 1 - s.Age * 1.5);
                s.Speed -= s.Speed * 4.3 * Step;
                s.X += Cos(s.Angle) * s.Speed * Step;
                s.Y += Sin(s.Angle) * s.Speed * Step + 6 * s.Age * Step;
                if (s.Y <= -2) continue;
                s.Y = -2;
                s.Angle = -Abs(s.Angle);
                s.Speed *= 0.5;
            }
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            int target = (int)Floor(t * 120 + 1e-8);
            if (target < steps) Reset();
            while (steps < target)
            {
                steps++;
                time += Step;
                if (full) AdvanceStars();
                lights.Update(Step);
            }
            if (time < 0.07) painter.Circle(0, Center, 5.5 * (1 - time / 0.07) + 1, White);
            if (time < 0.16)
            {
                double k = 1 - time / 0.16, length = 26 * (1 - Pow(1 - Min(1, time / 0.03 + 0.4), 3)) * k;
                Arm(length, 0, k);
                Arm(-length, 0, k);
                Arm(0, length * 0.6, k);
                Arm(0, -length * 0.6, k);
                painter.Glow(0, Center, 20 * k + 4, colors[5], 0.6 * k);
            }
            double lead = time / 0.32;
            if (lead < 1)
            {
                double r = 3 + 23 * (1 - Pow(2, -10 * lead));
                PickupDrawing.Ring(painter, 0, Center, r, 1, lead < 0.3 ? White : colors[6], 1.3 - lead * 1.2);
                painter.GlowRing(0, Center, r, 4, colors[5], 0.4 * (1 - lead));
            }
            double follow = (time - 0.04) / 0.5;
            if (follow > 0 && follow < 1)
                PickupDrawing.Ring(painter, 0, Center, 2 + 16 * (1 - Pow(1 - follow, 3)), Max(1, 2.6 * (1 - follow)), colors[5], 1 - follow);
            if (full) DrawParticles();
            lights.Draw(painter);
        }

        private void Arm(double x, double y, double k) =>
            painter.Line(0, Center, x, Center + y, (colors, k), static (u, s) =>
                (u < 0.3 ? White : s.colors[u < 0.65 ? 6 : 5], (u < 0.5 ? 1 : (1 - u) * 2) * (0.5 + s.k)));

        private void DrawParticles()
        {
            foreach (Star s in stars)
            {
                if (s.Age > s.Life) continue;
                double k = 1 - s.Age / s.Life, twinkle = 0.65 + 0.35 * Sin(s.Age * 26 + s.Phase);
                for (int i = 1; i < s.Length; i++)
                    painter.Dot(s.Trail[i].x, s.Trail[i].y, colors[i < 2 ? 5 : 4], (1 - i / 4.0) * k * 1.4);
                if (k < 0.3 && Sin(s.Age * 40 + s.Phase) < 0) continue;
                PickupDrawing.Glint(painter, s.X, s.Y, RoundPixel(s.Size * twinkle * Min(1, k * 2.5)), s.Ink, 0.45 * k);
            }
            foreach (var m in motes)
            {
                double age = time - m.delay;
                if (age < 0 || age > m.life) continue;
                double k = 1 - age / m.life, x = m.x + Sin(age * 6 + m.phase) * 1.5, y = m.y + m.vy * age;
                painter.Dot(x, y, colors[k > 0.5 ? 6 : 5], k * 1.5);
                painter.Glow(x + 0.5, y + 0.5, 3, colors[5], 0.3 * k);
            }
        }
    }
}

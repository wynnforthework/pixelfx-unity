using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/exclamation.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ExclamationEffect : UiEffect
    {
        internal const int Width = 84, Height = 104, OriginX = 42, OriginY = 92;
        internal const double Period = 1.4;
        private const double Head = -40, Rest = -45, Pop = 1.1;
        private readonly Spring spring;
        private readonly StatusShape preview;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ExclamationEffect(timeline).Render;

        private ExclamationEffect(PixelFxTimeline timeline) : base(timeline)
        {
            spring = new Spring(this);
            if (timeline.PreviewActor && timeline.ActorMask == null)
            {
                preview = new StatusShape(timeline);
                preview.Refresh();
            }
        }

        protected override void Draw(double seconds)
        {
            preview?.DrawTint(painter, 0, 0);
            spring.Advance(seconds);
            double t = spring.Time;
            Ticks((t - 0.04) / 0.24, 6);
            Ticks((t - 0.48) / 0.24, 4.5);
            double pop = (t - Pop) / 0.06;
            if (pop < 1)
            {
                double up = spring.Speed < 0 ? Min(1, Abs(spring.Speed) / 420) : 0;
                double sx = 1 - 0.3 * up + 0.3 * spring.Squash, sy = 1 + 0.45 * up - 0.28 * spring.Squash;
                if (t < 0.05)
                {
                    sx *= t / 0.05;
                    sy *= t / 0.05;
                }
                if (pop > 0) sx = sy = 1 + 0.3 * pop;
                bool flash = t < 0.06 || pop > 0;
                if (sx > 0.1) Mark(spring.Y, sx, sy, 0.28 * Exp(-t * 4) * Sin(t * 26), flash);
                painter.Glow(0, spring.Y - 13, 20, colors[5], 0.35 + (flash ? 0.3 : 0));
                if (t > 0.6 && t < 0.85)
                    ExplosionDrawing.Sparkle(painter, -3, spring.Y - 22, 3.5 * Sin((t - 0.6) / 0.25 * PI), colors[7], colors[6], 0.4);
            }
            spring.Draw(painter);
        }

        private void Ticks(double u, double length)
        {
            if (u <= 0 || u >= 1) return;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 3; i++)
            {
                double angle = -PI / 2 + side * (0.55 + i * 0.42), r = 14 + 7 * (1 - Pow(1 - u, 3));
                double l = length * Sin(u * PI) * (i == 1 ? 1 : 0.75), ca = Cos(angle), sa = Sin(angle);
                if (l < 0.8) continue;
                painter.Line(ca * r, Rest - 13 + sa * r, ca * (r + l), Rest - 13 + sa * (r + l),
                    colors[5], static (q, c) => (q < 0.5 ? White : c, 1));
            }
        }

        private static double HalfWidth(double v) => 2.3 + (-v - 10) * 0.09;
        private static bool InDot(double u, double v) => u * u + (v + 3.6) * (v + 3.6) < 3.3 * 3.3;
        private static bool Inside(double u, double v) =>
            (v > -24 && v < -9.5 && Abs(u) < HalfWidth(v)) || InDot(u, v);

        private void Mark(double y, double sx, double sy, double angle, bool flash)
        {
            painter.Shade(-16, y - 34, 16, y + 6, (y, sx, sy, ca: Cos(angle), sa: Sin(angle), flash, colors), static (x, py, s) =>
            {
                double dy = py - s.y, u = (x * s.ca + dy * s.sa) / s.sx, v = (-x * s.sa + dy * s.ca) / s.sy;
                var c = s.colors;
                if (!Inside(u, v))
                {
                    double ex = 1 / s.sx, ey = 1 / s.sy;
                    return Inside(u - ex, v) || Inside(u + ex, v) || Inside(u, v - ey) || Inside(u, v + ey) ? (c[0], 1) : default;
                }
                if (s.flash) return (White, 1);
                if (InDot(u, v))
                {
                    if ((u + 1.2) * (u + 1.2) + (v + 4.8) * (v + 4.8) < 1.44) return (White, 1);
                    return (c[u + v + 3.6 < -0.5 ? 6 : u + v + 3.6 < 1.5 ? 5 : 4], 1);
                }
                double w = HalfWidth(v), q = (u + w) / (2 * w);
                if (q < 0.28) return (v < -20 ? White : c[7], 1);
                return (c[q > 0.74 ? 4 : v < -18 ? 6 : 5], 1);
            });
        }

        private sealed class Spring : ExplosionParticles
        {
            private readonly ExclamationEffect effect;
            private readonly TransitionLights lights = new TransitionLights();
            internal double Time => time;
            internal double Y, Speed, Squash;
            private bool landed, sprung, popped;

            internal Spring(ExclamationEffect effect)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false)
            {
                this.effect = effect;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                Y = Head;
                Speed = -420;
                Squash = 0;
                landed = sprung = popped = false;
                lights.Reset();
            }

            protected override void Emit()
            {
                if (time < Pop)
                {
                    Speed += (-(Y - Rest) * 900 - Speed * 14) * Step;
                    Y += Speed * Step;
                    if (!landed && Speed > 0)
                    {
                        landed = true;
                        Squash = 1;
                    }
                }
                Squash = Max(0, Squash - Step / 0.12);
                var c = effect.colors;
                if (!sprung && time >= 0.04)
                {
                    sprung = true;
                    lights.Add(0, Head - 4, 26, c[5], 0.6, 0.25);
                    if (effect.full) for (int i = 0; i < 8; i++)
                    {
                        double a = -PI / 2 + random.Range(-1.3, 1.3), v = random.Range(40, 90);
                        Spawn(Kind.Star, random.Range(-4, 4), Head - 2, Cos(a) * v, Sin(a) * v, random.Range(0.2, 0.4),
                            c[7 - (int)random.Range(0, 3)], i % 3 != 0 ? 0.6 : 1.3);
                    }
                }
                if (!popped && time >= Pop + 0.05)
                {
                    popped = true;
                    lights.Add(0, Rest - 13, 28, c[5], 0.5, 0.2);
                    if (effect.full) for (int i = 0; i < 7; i++)
                    {
                        double a = i / 7.0 * Tau + random.Range(-0.2, 0.2), v = random.Range(30, 60);
                        Spawn(Kind.Star, Cos(a) * 5, Rest - 13 + Sin(a) * 9, Cos(a) * v, Sin(a) * v,
                            Min(random.Range(0.2, 0.35), Period - 0.05 - time), c[7 - (int)random.Range(0, 3)], i % 3 != 0 ? 0.6 : 1.4);
                    }
                }
                lights.Update(Step);
            }

            internal void Draw(PixelPainter p)
            {
                DrawParticles(p);
                lights.Draw(p);
            }
        }
    }
}

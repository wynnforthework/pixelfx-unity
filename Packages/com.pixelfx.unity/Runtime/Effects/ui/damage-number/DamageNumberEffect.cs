using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/damage-number.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class DamageNumberEffect : UiEffect
    {
        internal const int Width = 76, Height = 68, OriginX = 30, OriginY = 52;
        internal const double Period = 1.05;
        private const double Land = -8;
        private readonly UiWord word;
        private readonly uint[] fill;
        private readonly (double Angle, double Length)[] spikes = new (double, double)[9];
        private readonly Bounce bounce;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new DamageNumberEffect(timeline).Render;

        private DamageNumberEffect(PixelFxTimeline timeline) : base(timeline)
        {
            word = new UiWord(timeline.Settings.text ?? "-27", true);
            fill = new[] { colors[3], colors[3], colors[4], colors[5] };
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < spikes.Length; i++)
                spikes[i] = (i / 9.0 * (2 * PI) + rng.Range(-0.2, 0.2), rng.Range(8, 14));
            bounce = new Bounce(this, rng);
        }

        protected override void Draw(double seconds)
        {
            bounce.Advance(seconds);
            double t = bounce.Time;
            if (t < 0.07)
            {
                bool big = t < 0.035;
                for (int i = 0; i < spikes.Length; i++)
                {
                    var (angle, length) = spikes[i];
                    double l = length * (big ? 1 : 1.3), ca = Cos(angle), sa = Sin(angle);
                    if (big)
                    {
                        painter.Line(-sa, -4 + ca, ca * l * 0.7 - sa, -4 + sa * l * 0.7 + ca, colors[4]);
                        painter.Line(sa, -4 - ca, ca * l * 0.7 + sa, -4 + sa * l * 0.7 - ca, colors[4]);
                    }
                    double start = big ? 0 : l * 0.45;
                    painter.Line(ca * start, -4 + sa * start, ca * l, -4 + sa * l, big ? White : colors[i % 2 != 0 ? 6 : 5]);
                }
                if (big) painter.Circle(0, -4, 3.2, White);
            }
            else if (t < 0.16) ExplosionDrawing.Sparkle(painter, 0, -4, 5 * (1 - (t - 0.07) / 0.09), White, colors[5], 0.6);
            double r = t / 0.22;
            if (r < 1) Ring(0, -4, 3 + 10 * (1 - Pow(1 - r, 3)), Max(1, 2 * (1 - r)), r < 0.4 ? White : colors[5], 1.2 - r);
            bounce.Draw(painter);
            double fade = Segment(t, 0.84, Period - 0.04);
            if (fade < 1)
            {
                double s = 2 + 1.4 * Exp(-t * 22) * Cos(t * 30), sx = s, sy = s;
                if (bounce.Squash > 0)
                {
                    sx *= 1 + 0.18 * bounce.Squash;
                    sy *= 1 - 0.2 * bounce.Squash;
                }
                else if (bounce.Stretch)
                {
                    sx *= 0.92;
                    sy *= 1.1;
                }
                double left = bounce.X - word.Width * sx / 2, top = bounce.Y - 7 * sy - 6 * (fade * fade);
                double flash = t < 0.035 ? 1 : t < 0.07 ? 0.4 : 0;
                for (int i = 0; i < word.Letters.Length; i++)
                    word.Letters[i].Place(left + word.Letters[i].Left * sx, top, sx, sy, 1 - fade, flash);
                word.Draw(painter, fill, colors[6], colors[2], colors[0], Scale(colors[0], 0.5));
                painter.Glow(bounce.X, top + 7 * sy / 2, 18, colors[4], 0.3 * (1 - fade) + (t < 0.1 ? 0.4 * (1 - t / 0.1) : 0));
            }
            bounce.Lights.Draw(painter);
        }

        private sealed class Bounce : ExplosionParticles
        {
            private readonly DamageNumberEffect effect;
            private readonly PixelFxRandom initial;
            internal readonly TransitionLights Lights = new TransitionLights();
            internal double X, Y, Squash;
            internal double Time => time;
            internal bool Stretch => hops < 2 && Abs(vy) > 120;
            private double vx, vy;
            private int hops;
            private bool hit;

            internal Bounce(DamageNumberEffect effect, PixelFxRandom rng)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[4], effect.colors[2]), false)
            {
                this.effect = effect;
                initial = rng;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                random = initial;
                X = Squash = hops = 0;
                Y = Land;
                vx = 34;
                vy = -175;
                hit = false;
                Lights.Reset();
            }

            protected override void Emit()
            {
                if (!hit)
                {
                    hit = true;
                    Lights.Add(0, -4, 30, effect.colors[5], 0.7, 0.25);
                    Lights.Add(0, -4, 14, White, 0.6, 0.08);
                    if (effect.full) for (int i = 0; i < 9; i++)
                    {
                        double a = random.Range(-PI * 0.95, -0.05) + (i % 2 != 0 ? PI * 0.08 : 0), v = random.Range(90, 200);
                        Spawn(Kind.Spark, 0, -4, Cos(a) * v, Sin(a) * v, random.Range(0.1, 0.25));
                    }
                }
                if (hops < 2)
                {
                    vy += 900 * Step;
                    vx -= vx * 2 * Step;
                    X += vx * Step;
                    Y += vy * Step;
                    if (Y >= Land && vy > 0)
                    {
                        Y = Land;
                        Squash = 1;
                        hops++;
                        vy = hops < 2 ? -vy * 0.36 : 0;
                        if (effect.full && hops == 1) for (int side = -1; side <= 1; side += 2)
                            Spawn(Kind.Star, X + side * 14, Land + random.Range(-2, 1), side * random.Range(15, 35),
                                -random.Range(5, 20), random.Range(0.2, 0.35), effect.colors[6], random.Range(0.5, 1.2));
                    }
                }
                Squash = Max(0, Squash - Step / 0.09);
                Lights.Update(Step);
            }

            internal void Draw(PixelPainter p) => DrawParticles(p);
        }
    }
}

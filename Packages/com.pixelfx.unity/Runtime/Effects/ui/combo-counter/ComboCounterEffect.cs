using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/combo-counter.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ComboCounterEffect : UiEffect
    {
        internal const int Width = 208, Height = 100, OriginX = 104, OriginY = 50;
        internal const double Period = 1.45;
        private const double Hit = 0.1, Beat = 0.5, Exit = 1.1;
        private readonly UiWord word;
        private readonly int digits;
        private readonly double numberWidth, width, left;
        private readonly uint[] fill, far, near;
        private readonly (double X, double Y)[] rays = new (double, double)[10];
        private readonly Pulse pulse;
        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ComboCounterEffect(timeline).Render;

        private ComboCounterEffect(PixelFxTimeline timeline) : base(timeline)
        {
            var settings = timeline.Settings;
            string number = "x" + settings.comboCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var count = new UiWord(number, true);
            var label = new UiWord(settings.label ?? "COMBO", true);
            word = new UiWord(number + (settings.label ?? "COMBO"), true);
            digits = count.Letters.Length;
            numberWidth = count.Width * 4;
            width = numberWidth + 4 + label.Width * 2;
            left = -width / 2;
            fill = new[] { colors[4], colors[5], colors[6], colors[7] };
            far = new[] { colors[2] };
            near = new[] { colors[3] };
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < rays.Length; i++)
            {
                double a = i / 10.0 * (2 * PI) + rng.Range(-0.15, 0.15), length = rng.Range(14, 24);
                rays[i] = (Cos(a) * 1.4 * length, Sin(a) * length);
            }
            pulse = new Pulse(this, rng);
        }

        private static double Position(double t)
        {
            t = Max(0, t);
            if (t < Hit) return -32 * Pow(1 - t / Hit, 2);
            if (t < Exit) return 7 * Exp(-(t - Hit) * 18) * Sin((t - Hit) * 34);
            double u = Segment(t, Exit, Exit + 0.2), v = (u - 0.3) / 0.7;
            return u < 0.3 ? -4 * (1 - Pow(1 - u / 0.3, 2)) : -4 + 24 * (v * v);
        }

        private void Layout(double dx, double dy, double stretch, double beat, double flash, double alpha)
        {
            double size = 4 * (1 + 0.12 * beat);
            double bx = left + dx - numberWidth * (stretch - 1) / 2;
            double lx = left + dx + numberWidth * stretch + 4;
            for (int i = 0; i < word.Letters.Length; i++)
            {
                ref var l = ref word.Letters[i];
                if (i < digits) l.Place(bx + l.Left * 4 * stretch, 12 - 7 * size + dy, 4 * stretch, size, alpha, flash, 1);
                else l.Place(lx + (l.Left - numberWidth / 4 - 1) * 2 * stretch, -2 + dy, 2 * stretch, 2, alpha, flash, 0.5);
            }
        }

        protected override void Draw(double seconds)
        {
            pulse.Advance(seconds);
            double t = pulse.Time;
            var (sx, sy) = Shake(t, 3, Hit, 0.25, seed);
            double lines = t < Hit ? 1 : t < Exit ? Max(0, 1 - (t - Hit) / 0.35) * 0.9
                : Segment(t, Exit + 0.04, Exit + 0.12) * (1 - Segment(t, Exit + 0.18, Exit + 0.3));
            if (lines > 0.02) SpeedLines((int)Floor(t * 30), lines, t >= Exit);
            Impact(t - Hit, sx, sy);
            pulse.Draw(painter);

            double x = Position(t), beat = Exp(-Pow((t - Beat) / 0.05, 2));
            bool moving = t < Hit || t > Exit + 0.06;
            double stretch = moving ? (t < Hit ? 1.22 : 1.12) : 1;
            double alpha = t > Exit ? 1 - Segment(t, Exit + 0.08, Exit + 0.2) : t < 0.035 ? 0.5 : 1;
            if (moving && alpha > 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    double lag = i == 0 ? 0.03 : 0.015;
                    var trail = i == 0 ? far : near;
                    Layout(Position(t - (t < Hit ? lag : -lag)) + sx, 0, stretch, beat, 0, alpha);
                    word.Draw(painter, trail, trail[0], trail[0], 0);
                }
            }
            if (alpha > 0)
            {
                double sh = Segment(t, 0.62, 0.86);
                double flash = (t >= Hit && t < Hit + 0.07) || beat > 0.6 ? 1 : 0;
                Layout(x + sx, sy, stretch, beat, flash, alpha);
                word.Draw(painter, fill, White, colors[3], colors[0], Scale(colors[0], 0.5), 2,
                    sh > 0 && sh < 1 ? left - 10 + (width + 24) * sh : (double?)null, -16, colors[6]);
                double bar = Segment(t, Hit + 0.1, Hit + 0.2) * (t > Exit ? 0 : 1);
                if (bar > 0)
                {
                    double w = width * bar, remaining = 1 - Segment(t, Hit + 0.2, Exit);
                    double bx = left + x + sx, by = 17 + sy;
                    Rect(bx - 1, by - 1, w + 2, 4, colors[0]);
                    Rect(bx, by, w, 2, colors[1]);
                    if (remaining > 0)
                    {
                        Rect(bx, by, w * remaining, 2, colors[5]);
                        Rect(bx, by, w * remaining, 1, colors[6]);
                        painter.Dot(bx + w * remaining - 1, by, White);
                    }
                }
            }
            painter.Glow(sx - 20, 0, 60, colors[4], 0.2 * alpha
                + (t >= Hit && t < Hit + 0.15 ? 0.5 * (1 - (t - Hit) / 0.15) : 0) + 0.25 * beat);
            double g = (t - 0.86) / 0.22;
            if (g > 0 && g < 1) ExplosionDrawing.Sparkle(painter, left + width - 2, -2, 6 * Sin(g * PI), colors[7], colors[5], 0.5);
            pulse.Lights.Draw(painter);
        }

        private void SpeedLines(int frame, double strength, bool reverse)
        {
            for (int i = 0; i < 18; i++)
            {
                if (PixelFxRandom.At(frame, i, 3) > strength) continue;
                int y = RoundPixel((PixelFxRandom.At(frame, i, 1) - 0.5) * 60);
                double length = 16 + PixelFxRandom.At(frame, i, 2) * 50, x = (PixelFxRandom.At(frame, i, 4) - 0.5) * 190;
                painter.Line(Max(-100, x - length / 2), y, Min(100, x + length / 2), y, (reverse, colors), static (u, s) =>
                {
                    double v = s.reverse ? 1 - u : u;
                    return (v > 0.75 ? White : v > 0.35 ? s.colors[6] : s.colors[4], v < 0.25 ? 0.6 : 1);
                });
            }
        }

        private void Impact(double age, int sx, int sy)
        {
            if (age < 0 || age >= 0.32) return;
            double x = left + numberWidth / 2;
            if (age < 0.07) foreach (var ray in rays)
            {
                if (age < 0.035)
                {
                    double end = x + ray.X, length = (end - x) * (end - x) + ray.Y * ray.Y;
                    painter.Shade(Min(x, end) - 1.5, Min(0, ray.Y) - 1.5, Max(x, end) + 1.5, Max(0, ray.Y) + 1.5,
                        (x, dx: end - x, dy: ray.Y, length, c: colors[6]), static (px, py, s) =>
                        {
                            double u = Unit(((px - s.x) * s.dx + py * s.dy) / s.length);
                            double dx = s.x + s.dx * u - px, dy = s.dy * u - py;
                            return dx * dx + dy * dy > 2.25 ? default : (u < 0.5 ? White : s.c, 1.0);
                        });
                }
                else painter.Line(x + ray.X * 0.5, ray.Y * 0.5, x + ray.X * 1.3, ray.Y * 1.3, colors[5]);
            }
            double k = age / 0.32;
            if (k <= 0) return;
            double r = 20 + 34 * (1 - Pow(1 - k, 3)), rx = r * 1.5, ry = r * 0.75;
            painter.Shade(sx - rx, sy - ry, sx + rx, sy + ry, (sx, sy, rx, ry, k, c: colors[5]), static (px, py, s) =>
            {
                double dx = (px - s.sx) / s.rx, dy = (py - s.sy) / s.ry, d = Sqrt(dx * dx + dy * dy);
                return d <= 1 && d > 1 - 1.5 / s.ry ? (s.k < 0.3 ? White : s.c, 1.25 - s.k) : default;
            });
        }

        private sealed class Pulse : ExplosionParticles
        {
            private readonly ComboCounterEffect effect;
            private readonly PixelFxRandom initial;
            internal readonly TransitionLights Lights = new TransitionLights();
            internal double Time => time;
            private bool hit, leaving;

            internal Pulse(ComboCounterEffect effect, PixelFxRandom rng)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false)
            {
                this.effect = effect;
                random = initial = rng;
            }

            protected override void ResetEmission()
            {
                random = initial;
                hit = leaving = false;
                Lights.Reset();
            }

            protected override void Emit()
            {
                var c = effect.colors;
                if (!hit && time >= Hit)
                {
                    hit = true;
                    Lights.Add(0, 0, 70, c[5], 0.7, 0.4);
                    Lights.Add(-20, 0, 34, White, 0.8, 0.1);
                    if (effect.full) for (int i = 0; i < 26; i++)
                    {
                        double a = random.Range(-1.2, 1.2) + (Chance(0.3) ? PI : 0), v = random.Range(120, 300);
                        Spawn(Kind.Spark, random.Range(-20, 20), random.Range(-8, 8), Cos(a) * v, Sin(a) * v * 0.6 - 20, random.Range(0.12, 0.3));
                    }
                }
                if (effect.full && time > Beat && time < Exit && Chance(0.1))
                    Spawn(Kind.Star, effect.left + random.Range(0, effect.numberWidth), 12 - random.Range(0, 30),
                        random.Range(-10, 10), -random.Range(5, 20), random.Range(0.25, 0.45),
                        Chance(0.5) ? c[7] : c[6], Chance(0.3) ? 1.6 : 0.6);
                if (effect.full && !leaving && time >= Exit + 0.06)
                {
                    leaving = true;
                    for (int i = 0; i < 10; i++)
                        Spawn(Kind.Mote, random.Range(-50, 30), random.Range(-14, 10), random.Range(220, 320), random.Range(-10, 10),
                            random.Range(0.06, 0.14), Chance(0.5) ? c[7] : c[6]);
                }
                Lights.Update(Step);
            }

            internal void Draw(PixelPainter p) => DrawParticles(p);
        }
    }
}

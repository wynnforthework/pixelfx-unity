using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/achievement.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class AchievementEffect : UiEffect
    {
        internal const int Width = 220, Height = 72, OriginX = 110, OriginY = 36;
        internal const double Period = 2.4;
        private const double Enter = 0.2, Pop = 0.26, Gloss = 0.95, Exit = 1.92;
        private const int MedalX = -48, MedalY = 2;
        private static readonly uint[] SubFill = { Hex(0x9a94b0), Hex(0xd8d4e6), White };
        private static readonly (uint Outline, uint Rim, uint Top, uint Body, uint Low) Plate =
            (Hex(0x0d0a14), Hex(0x5a4f74), Hex(0x2a2338), Hex(0x211b2d), Hex(0x15111c));
        private readonly UiWord title, subtitle;
        private readonly uint[] titleFill;
        private readonly (double X, double Y)[] star = new (double, double)[10], strap = new (double, double)[4];
        private readonly Sparkles sparkles;
        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new AchievementEffect(timeline).Render;

        private AchievementEffect(PixelFxTimeline timeline) : base(timeline)
        {
            title = new UiWord(timeline.Settings.title ?? "ACHIEVEMENT");
            subtitle = new UiWord(timeline.Settings.text ?? "UNLOCKED");
            titleFill = new[] { colors[4], colors[5], colors[6] };
            if (full) sparkles = new Sparkles(seed, colors);
        }

        private static double Position(double t)
        {
            if (t < Enter) return 30 * Pow(1 - t / Enter, 3);
            if (t < Exit) return -3 * Exp(-(t - Enter) * 12) * Sin((t - Enter) * 30);
            double u = Segment(t, Exit, Exit + 0.06), v = Segment(t, Exit + 0.06, Exit + 0.24);
            return u < 1 ? -3 * u : -3 + 33 * (v * v);
        }

        protected override void Draw(double seconds)
        {
            double t = 0;
            for (int i = 0; i < RoundPixel(seconds * 120); i++) t += 1.0 / 120;
            double x = Position(t);
            bool leaving = t > Exit + 0.06;
            double alpha = t < 0.05 ? 0.5 : leaving ? 1 - Segment(t, Exit + 0.12, Exit + 0.24) : 1;
            if (alpha <= 0) return;
            if (t < Enter * 0.8 || leaving)
            {
                int frame = (int)Floor(t * 30);
                for (int i = 0; i < 8; i++)
                {
                    double y = -14 + PixelFxRandom.At(frame, i, 1) * 28, length = 10 + PixelFxRandom.At(frame, i, 2) * 26;
                    double x0 = x + 67 + PixelFxRandom.At(i, 3) * 6;
                    painter.Line(x0, y, Min(106, x0 + length), y, (colors, alpha),
                        static (u, state) => (u < 0.3 ? White : state.colors[u < 0.6 ? 6 : 4], state.alpha * (1.1 - u)));
                }
            }

            double sh = Segment(t, Gloss, Gloss + 0.36);
            double? shine = sh > 0 && sh < 1 ? -77 + 160 * (-(Cos(PI * sh) - 1) / 2) : (double?)null;
            Panel(x - 65, -17, 130, 34, Plate, 4, alpha, shine + x);
            painter.Line(x - 61, -16, x + 60, -16, colors[4], alpha);
            painter.Dot(x - 62, -16, colors[2]);
            title.Place(x - 31, -12, 2, alpha);
            title.Draw(painter, titleFill, colors[7], colors[3], Plate.Outline, shine: shine + x, shineY: -17, glint: colors[7]);
            subtitle.Place(x - 31, 2, 2, alpha);
            subtitle.Draw(painter, SubFill, White, Hex(0x6e6886), Plate.Outline, shine: shine + x, shineY: -17);
            double age = t - Pop;
            if (age > 0)
            {
                double s = age < 0.035 ? 1.5 : 1 + 0.35 * Exp(-age * 16) * Cos(age * 28);
                Medal(MedalX + x, MedalY, s, age < 0.07, shine - MedalX + 4);
                painter.Glow(MedalX + x, MedalY, 20, colors[5], 0.3 * alpha + (age < 0.15 ? 0.5 * (1 - age / 0.15) : 0));
                double g = (t - 1.5) % 0.9 / 0.9;
                if (t > 1.5 && g < 0.25)
                    ExplosionDrawing.Sparkle(painter, MedalX + x - 4, MedalY - 4, 4 * Sin(g / 0.25 * PI), colors[7], colors[6], 0.5);
            }
            if (full)
            {
                sparkles.Advance(seconds);
                sparkles.Draw(painter);
            }
        }

        private static bool Inside((double X, double Y)[] points, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                var a = points[i];
                var b = points[j];
                if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
            }
            return inside;
        }

        private void Medal(double x, double y, double scale, bool flash, double? shine)
        {
            double r = 10 * scale;
            for (int side = -1; side <= 1; side += 2)
            {
                strap[0] = (x + side * 2 * scale, y - r + 2);
                strap[1] = (x + side * 7 * scale, y - r + 2);
                strap[2] = (x + side * 9 * scale, -16);
                strap[3] = (x + side * 4 * scale, -16);
                painter.Shade(x - 9 * scale, -16, x + 9 * scale, y - r + 2,
                    (strap, x, scale, colors), static (px, py, state) => Inside(state.strap, px, py)
                        ? (state.colors[Abs(px - state.x) < 4.5 * state.scale ? 10 : 11], 1.0) : default);
                painter.Line(strap[0].X, strap[0].Y, strap[3].X, strap[3].Y, colors[8]);
                painter.Line(strap[1].X, strap[1].Y, strap[2].X, strap[2].Y, colors[8]);
            }
            for (int i = 0; i < star.Length; i++)
            {
                double a = -PI / 2 + i * PI / 5, radius = ((i & 1) == 0 ? 6.5 : 2.8) * scale;
                star[i] = (x + Cos(a) * radius, y + 0.5 + Sin(a) * radius);
            }
            painter.Shade(x - r - 1, y - r - 1, x + r + 1, y + r + 1, (x, y, r, flash, shine, star, colors),
                static (px, py, state) =>
                {
                    double dx = px - state.x, dy = py - state.y, d = Sqrt(dx * dx + dy * dy);
                    if (d > state.r) return default;
                    var c = state.colors;
                    if (state.flash) return (state.r - d < 1 ? c[6] : White, 1);
                    if (state.r - d < 1) return (c[0], 1);
                    double light = -(dx * 0.6 + dy * 0.8) / state.r;
                    if (state.shine.HasValue && Abs(dx - dy * 0.6 - state.shine.Value) < 1.2) return (White, 1);
                    if (state.r - d < 2.5) return (c[light > 0.2 ? 6 : light > -0.3 ? 4 : 3], 1);
                    var pts = state.star;
                    if (!Inside(pts, px, py)) return (c[light > 0.4 ? 5 : light > -0.2 ? 4 : 3], 1);
                    bool edge = !Inside(pts, px + 1, py) || !Inside(pts, px - 1, py)
                        || !Inside(pts, px, py + 1) || !Inside(pts, px, py - 1);
                    return (c[edge ? 2 : dx + dy < 0 ? 7 : 6], 1);
                });
        }

        private sealed class Sparkles : ExplosionParticles
        {
            private readonly uint[] c;
            private readonly TransitionLights lights = new TransitionLights();
            private bool popped;

            internal Sparkles(int seed, uint[] c) : base(seed, default, 0, (c[7], c[6], c[5], c[3]), false) => this.c = c;

            protected override void ResetEmission()
            {
                popped = false;
                lights.Reset();
            }

            protected override void Emit()
            {
                if (!popped && time >= Pop + 0.06)
                {
                    popped = true;
                    lights.Add(MedalX, MedalY, 36, c[5], 0.7, 0.4);
                    for (int i = 0; i < 12; i++)
                    {
                        double a = i / 12.0 * Tau + random.Range(-0.2, 0.2), speed = random.Range(40, 90);
                        Spawn(Kind.Star, MedalX + Cos(a) * 9, MedalY + Sin(a) * 9, Cos(a) * speed, Sin(a) * speed * 0.6,
                            random.Range(0.25, 0.45), c[7 - (int)random.Range(0, 3)], i % 3 != 0 ? 0.6 : random.Range(1.2, 1.8));
                    }
                }
                if (time > 0.5 && time < Exit && Chance(0.05))
                    Spawn(Kind.Star, MedalX + random.Range(-11, 11), MedalY + random.Range(-11, 9), 0, -random.Range(4, 10),
                        Min(random.Range(0.3, 0.5), Period - 0.05 - time), c[6], Chance(0.3) ? 1.4 : 0.6);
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

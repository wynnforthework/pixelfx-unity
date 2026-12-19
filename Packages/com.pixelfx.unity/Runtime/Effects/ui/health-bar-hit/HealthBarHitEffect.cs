using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/health-bar-hit.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class HealthBarHitEffect : UiEffect
    {
        internal const int Width = 160, Height = 64, OriginX = 80, OriginY = 30;
        internal const double Period = 2;
        private const double Hit = 0.2, Drain = 0.62, Drained = 1.05, Fold = 1.62;
        private const int Left = -48, BarWidth = 104, BarHeight = 8;
        private static readonly string[] Heart =
        {
            "..kkk...kkk..",
            ".khhok.khook.",
            "khwhookoooomk",
            "khwoooooooomk",
            "khoooooooommk",
            "kooooooooomdk",
            ".kooooooomdk.",
            "..kooooomdk..",
            "...kooomdk...",
            "....komdk....",
            ".....kdk.....",
            "......k......",
        };
        private static readonly uint Ink = Hex(0x0d0a14);
        private readonly double before, after;
        private readonly uint pale;
        private readonly Damage damage;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new HealthBarHitEffect(timeline).Render;

        private HealthBarHitEffect(PixelFxTimeline timeline) : base(timeline)
        {
            before = Fraction(timeline.Settings.healthFrom);
            after = Min(before, Fraction(timeline.Settings.healthTo));
            pale = Mix(colors[6], Hex(0xffe9a8), 0.5);
            damage = new Damage(this);
        }

        // Recover the authored decimal percentages before computing the moving pixel boundary.
        private static double Fraction(float value) => value > 0 ? value >= 1 ? 1 : (double)(decimal)value : 0;

        private double Ghost(double t)
        {
            double u = Segment(t, Drain, Drained);
            return before - (before - after) * (u < 0.5 ? 2 * u * u : 1 - Pow(-2 * u + 2, 2) / 2);
        }

        protected override void Draw(double seconds)
        {
            damage.Advance(seconds);
            double t = damage.Time, dt = t - Hit;
            var (x, y) = Shake(t, 3, Hit, 0.28, seed);
            if (dt > 0) y += RoundPixel(3 * Exp(-dt * 10) * Cos(dt * 24));
            double a = Segment(t, 0, 0.14) - 1, b = Segment(t, Fold, Fold + 0.18);
            double open = (1 + 3 * Pow(a, 3) + 2 * Pow(a, 2)) * (1 - (3 * b * b * b - 2 * b * b));
            if (open > 0.04)
            {
                double h = 18 * open;
                bool red = t >= Hit && t < Hit + 0.07;
                Panel(Left - 22 + x, -9 + (18 - h) / 2 + y, BarWidth + 26, h,
                    (red ? colors[4] : Ink, red ? colors[6] : Hex(0x4a4060), Hex(0x2a2338), Hex(0x1e1929), Hex(0x141019)),
                    Min(5, h / 2));
                if (open > 0.75)
                {
                    Bar(t, Left + x, y - 4, red);
                    int hop = dt > 0 ? RoundPixel(-3 * Exp(-dt * 12) * Abs(Cos(dt * 22))) : 0;
                    DrawHeart(Left - 17 + x, y - 6 + hop, dt > 0 && dt < 0.07);
                    painter.Glow(Left - 11 + x, y, 10, colors[4], 0.25 + (dt > 0 && dt < 0.2 ? 0.4 : 0));
                    if (t < Hit && t * 2.5 % 1 < 0.3) ExplosionDrawing.Sparkle(painter, Left - 14 + x, y - 3, 2, colors[7], colors[6], 0.3);
                }
            }
            damage.Draw(painter);
        }

        private void Bar(double t, int x, int y, bool flash)
        {
            double value = t < Hit ? before : after, ghost = Ghost(t);
            Rect(x, y, BarWidth, BarHeight, Ink);
            // The original track shades both endpoint cells, including the last column and row.
            painter.Shade(x, y, x + BarWidth + 1, y + BarHeight + 1, (x, y, value, ghost, flash, colors, pale), static (px, py, s) =>
            {
                double u = (px - s.x) / BarWidth, v = py - s.y;
                if (u < s.value) return (s.colors[v < 1 ? 6 : v < 2 ? 5 : v < 5 ? 4 : v < 7 ? 3 : 2], 1);
                if (u < s.ghost) return (s.flash || v < 1 ? White : v < 6 ? s.pale : s.colors[5], 1);
                return (v < 1 ? Hex(0x2a2338) : Hex(0x191424), 1);
            });
            for (int i = 1; i < 10; i++) Rect(x + RoundPixel(BarWidth * i / 10.0), y, 1, BarHeight, Ink);
            if (t > Hit) Rect(x + RoundPixel(BarWidth * value) - 1, y, 1, BarHeight, colors[7]);
            if (t > Drain && t < Drained)
            {
                double edge = x + BarWidth * ghost;
                Rect(edge - 1, y - 1, 2, BarHeight + 2, White);
                painter.Glow(edge, y + 4, 10, colors[5], 0.6);
            }
            painter.Glow(x + BarWidth * value * 0.5, y + 4, BarWidth * 0.4, colors[3], 0.12);
        }

        private void DrawHeart(int x, int y, bool flash)
        {
            for (int j = 0; j < Heart.Length; j++)
            for (int i = 0; i < Heart[j].Length; i++)
            {
                char ch = Heart[j][i];
                if (ch == '.') continue;
                uint c = ch == 'k' ? colors[0] : flash ? (ch == 'd' ? colors[6] : White)
                    : ch == 'w' ? White : colors[ch == 'h' ? 5 : ch == 'o' ? 4 : ch == 'm' ? 3 : 2];
                painter.Dot(x + i, y + j, c);
            }
        }

        private sealed class Damage : ExplosionParticles
        {
            private readonly HealthBarHitEffect effect;
            private readonly TransitionLights lights = new TransitionLights();
            private readonly UiShards chips = new UiShards(12);
            private bool hit;
            internal double Time => time;

            internal Damage(HealthBarHitEffect effect)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false) =>
                this.effect = effect;

            protected override void ResetEmission()
            {
                hit = false;
                chips.Clear();
                lights.Reset();
            }

            protected override void Emit()
            {
                if (!hit && time >= Hit)
                {
                    hit = true;
                    double center = Left + BarWidth * (effect.after + effect.before) / 2;
                    lights.Add(center, 0, 50, effect.colors[5], 0.7, 0.3);
                    lights.Add(center, 0, 24, White, 0.6, 0.08);
                    if (effect.full) Break();
                }
                if (effect.full && time > Drain && time < Drained && Chance(0.5))
                    Spawn(Kind.Spark, Left + BarWidth * effect.Ghost(time), -4 + random.Range(1, 7),
                        random.Range(-20, 60), -random.Range(20, 70), random.Range(0.1, 0.22));
                chips.Update(Step);
                lights.Update(Step);
            }

            private void Break()
            {
                for (int i = 0; i < 12; i++)
                {
                    double x = Left + BarWidth * random.Range(effect.after, effect.before);
                    double a = -PI / 2 + random.Range(-1.2, 1.2), v = random.Range(50, 130);
                    chips.Add(x, -4 + random.Range(1, 7), Cos(a) * v, Sin(a) * v, 0.45, 1.2,
                        random.Range(0.35, 0.6), random.Range(0, Tau), random.Range(-20, 20), random.Range(1.5, 3),
                        effect.colors[7 - (int)random.Range(0, 4)]);
                }
                for (int i = 0; i < 10; i++)
                {
                    double a = random.Range(0, Tau), v = random.Range(60, 160);
                    Spawn(Kind.Spark, Left + BarWidth * random.Range(effect.after, effect.before), 0,
                        Cos(a) * v, Sin(a) * v * 0.6 - 30, random.Range(0.12, 0.26));
                }
            }

            internal void Draw(PixelPainter p)
            {
                chips.Draw(p);
                DrawParticles(p);
                lights.Draw(p);
            }
        }
    }
}

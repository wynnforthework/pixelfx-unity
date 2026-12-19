using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/heart-lost.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class HeartLostEffect : UiEffect
    {
        internal const int Width = 96, Height = 88, OriginX = 48, OriginY = 34;
        internal const double Period = 1.5;
        private const double Hit = 0.14, Crack = 0.24, Split = 0.5;
        private static readonly string[] Mask =
        {
            "....xxxx...xxxx....",
            "..xxxxxxx.xxxxxxx..",
            ".xxxxxxxxxxxxxxxxx.",
            "xxxxxxxxxxxxxxxxxxx",
            "xxxxxxxxxxxxxxxxxxx",
            "xxxxxxxxxxxxxxxxxxx",
            "xxxxxxxxxxxxxxxxxxx",
            ".xxxxxxxxxxxxxxxxx.",
            "..xxxxxxxxxxxxxxx..",
            "...xxxxxxxxxxxxx...",
            "....xxxxxxxxxxx....",
            ".....xxxxxxxxx.....",
            "......xxxxxxx......",
            ".......xxxxx.......",
            "........xxx........",
            ".........x.........",
        };
        private static readonly int[] Seam = { 9, 9, 10, 9, 8, 8, 9, 10, 10, 9, 8, 9, 9, 10, 9, 9 };
        private readonly Fracture fracture;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new HeartLostEffect(timeline).Render;

        private HeartLostEffect(PixelFxTimeline timeline) : base(timeline)
        {
            fracture = new Fracture(this);
        }

        protected override void Draw(double seconds)
        {
            fracture.Advance(seconds);
            double t = fracture.Time;
            double socket = Segment(t, Split - 0.05, Split + 0.1) * (1 - Segment(t, 1.15, 1.4));
            if (socket > 0)
                painter.Shade(-12, -10, 12, 10, socket, static (x, y, alpha) =>
                {
                    int i = (int)Floor(x + 9.5), j = (int)Floor(y + 8);
                    if (!Own(i, j, 0)) return default;
                    return (Edge(i, j, 0) ? Hex(0x3c3350) : j < 3 ? Hex(0x2a2338) : Hex(0x0d0a14), alpha);
                });
            if (t < Split)
            {
                var (x, y) = Shake(t, 3, Hit, 0.25, seed);
                int tremble = t > Crack ? RoundPixel(Sin(t * 90)) : 0;
                double beat = t < Hit ? 1 + 0.08 * Max(0, Sin(t * 22)) : 1;
                bool flash = t >= Hit && t < Hit + 0.07;
                Part(0, x + tremble, y, 0, flash, Segment(t, Crack, Split - 0.06), 1);
                painter.Glow(0, 0, 18 * beat, colors[4], 0.3 + (flash ? 0.5 : 0));
                if (t < Hit) ExplosionDrawing.Sparkle(painter, -6, -5, 2.5 * Max(0, Sin(t * 22)), colors[7], colors[6], 0.3);
            }
            else
            {
                double fade = 1 - Segment(t, 0.9, 1), k = (t - Split) / 0.3;
                if (fade > 0) foreach (var half in fracture.Halves)
                    Part(half.Side, half.X, half.Y, half.Angle, t < Split + 0.05, 0, fade);
                if (k < 1) Ring(0, 0, 8 + 16 * (1 - Pow(1 - k, 3)), Max(1, 2 * (1 - k)), k < 0.3 ? White : colors[5], 1.2 - k);
            }
            fracture.Draw(painter);
        }

        private static bool Own(int i, int j, int side) =>
            (uint)i < 19 && (uint)j < 16 && Mask[j][i] == 'x'
            && (side == 0 || (side < 0 ? i < Seam[j] : i >= Seam[j]));

        private static bool Edge(int i, int j, int side) =>
            !Own(i - 1, j, side) || !Own(i + 1, j, side) || !Own(i, j - 1, side) || !Own(i, j + 1, side);

        private void Part(int side, double x, double y, double angle, bool flash, double crack, double fade)
        {
            painter.Shade(x - 13, y - 13, x + 13, y + 13, (x, y, ca: Cos(angle), sa: Sin(angle), side, flash, crack, fade, colors),
                static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y;
                    int i = (int)Floor(dx * s.ca + dy * s.sa + s.side * 4.5 + 9.5), j = (int)Floor(-dx * s.sa + dy * s.ca + 8);
                    if (!Own(i, j, s.side)) return default;
                    bool edge = Edge(i, j, s.side);
                    var c = s.colors;
                    if (s.flash) return (edge ? c[6] : White, s.fade);
                    if (edge) return (c[0], s.fade);
                    if (s.side == 0 && j / 16.0 < s.crack)
                    {
                        if (i == Seam[j]) return (c[0], s.fade);
                        if (i == Seam[j] - 1) return (c[6], s.fade);
                    }
                    double u = (i - 9) / 9.5, v = (j - 7) / 8.0;
                    if ((i == 3 || i == 4) && (j == 2 || j == 3) && !(i == 4 && j == 3)) return (White, s.fade);
                    if (i >= 2 && i <= 5 && j >= 2 && j <= 5 && u + v < -0.75) return (c[5], s.fade);
                    double lit = -(u * 0.55 + v * 0.65);
                    return (c[lit > 0.25 ? 4 : lit > -0.3 ? 3 : lit > -0.6 ? 2 : 1], s.fade);
                });
        }

        private struct Half
        {
            internal int Side;
            internal double X, Y, Vx, Vy, Angle, Spin;
        }

        private sealed class Fracture : ExplosionParticles
        {
            private readonly HeartLostEffect effect;
            private readonly UiShards shards = new UiShards(12);
            private readonly TransitionLights lights = new TransitionLights();
            internal readonly Half[] Halves = new Half[2];
            internal double Time => time;
            private bool hit, split, gone;

            internal Fracture(HeartLostEffect effect)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false)
            {
                this.effect = effect;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                hit = split = gone = false;
                shards.Clear();
                lights.Reset();
                for (int i = 0; i < Halves.Length; i++)
                {
                    int side = 2 * i - 1;
                    Halves[i] = new Half
                    {
                        Side = side, X = side * 4.5, Vx = side * random.Range(55, 70),
                        Vy = -random.Range(60, 80), Spin = side * random.Range(2.2, 3.2),
                    };
                }
            }

            protected override void Emit()
            {
                var c = effect.colors;
                if (!hit && time >= Hit)
                {
                    hit = true;
                    lights.Add(0, 0, 40, c[5], 0.6, 0.3);
                    if (effect.full) for (int i = 0; i < 8; i++)
                    {
                        double a = random.Range(0, Tau), v = random.Range(80, 170);
                        Spawn(Kind.Spark, Cos(a) * 9, Sin(a) * 7, Cos(a) * v, Sin(a) * v - 30, random.Range(0.1, 0.22));
                    }
                }
                if (!split && time >= Split)
                {
                    split = true;
                    lights.Add(0, 0, 44, White, 0.6, 0.12);
                    lights.Add(0, 0, 50, c[5], 0.5, 0.4);
                    if (effect.full) Break(c);
                }
                if (effect.full && !gone && time >= 0.95)
                {
                    gone = true;
                    foreach (var h in Halves)
                    for (int i = 0; i < 5; i++)
                    {
                        double a = random.Range(0, Tau), v = random.Range(20, 50);
                        Spawn(Kind.Star, h.X + Cos(a) * 4, h.Y + Sin(a) * 4, Cos(a) * v, Sin(a) * v - 10,
                            Min(random.Range(0.2, 0.35), Period - 0.05 - time), c[7 - (int)random.Range(0, 3)], i == 0 ? 1.3 : 0.6);
                    }
                }
                if (split) for (int i = 0; i < Halves.Length; i++)
                {
                    ref var h = ref Halves[i];
                    h.Vy += 520 * Step;
                    h.Vx -= h.Vx * 0.6 * Step;
                    h.X += h.Vx * Step;
                    h.Y += h.Vy * Step;
                    h.Angle += h.Spin * Step;
                    if (effect.full && time < 0.92 && Chance(0.05))
                        Spawn(Kind.Ember, h.X, h.Y, random.Range(-10, 10), random.Range(-10, 5),
                            Min(random.Range(0.3, 0.5), Period - 0.05 - time), c[4]);
                }
                shards.Update(Step);
                lights.Update(Step);
            }

            private void Break(uint[] c)
            {
                for (int i = 0; i < 12; i++)
                {
                    int j = (int)random.Range(1, 15);
                    double a = -PI / 2 + random.Range(-1.4, 1.4), v = random.Range(40, 100);
                    shards.Add(Seam[j] - 9.5, j - 8, Cos(a) * v, Sin(a) * v, 0.5, 1,
                        random.Range(0.35, 0.55), random.Range(0, Tau), random.Range(-20, 20), random.Range(1.5, 3),
                        c[6 - (int)random.Range(0, 4)]);
                }
                for (int i = 0; i < 5; i++)
                    Spawn(Kind.Dust, random.Range(-2, 2), random.Range(-6, 6), random.Range(-25, 25), random.Range(-20, 5),
                        random.Range(0.35, 0.6), c[2], random.Range(2, 3.5));
                for (int i = 0; i < 6; i++)
                {
                    double a = random.Range(0, Tau), v = random.Range(30, 70);
                    Spawn(Kind.Star, Cos(a) * 4, Sin(a) * 4, Cos(a) * v, Sin(a) * v, random.Range(0.25, 0.45),
                        Chance(0.5) ? c[7] : c[6], i % 2 != 0 ? 0.6 : 1.4);
                }
            }

            internal void Draw(PixelPainter p)
            {
                shards.Draw(p);
                DrawParticles(p);
                lights.Draw(p);
            }
        }
    }
}

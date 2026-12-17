using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/icicle-fall.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IcicleFallEffect : ExplosionParticles
    {
        internal const int Width = 152, Height = 120, OriginX = 76, OriginY = 100;
        internal const float Duration = 2.6f;
        private const int Root = -80, Length = 36, HalfWidth = 6;
        private const double Drip = 0.16, Tremble = 0.3, Snap = 0.6, Free = Snap + 0.04;
        private static readonly double Impact = Free + Sqrt(2.0 * (-Root - Length) / Gravity);
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly (int Height, int Stub)[] rime = new (int, int)[37];
        private bool dripped, snapped, landed;
        private double Top => Root + 0.5 * Gravity * Pow(Max(0, time - Free), 2);

        private IcicleFallEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = palette;
            full = timeline.Quality == PixelFxQuality.Full;
            if (full) fragments = new List<Fragment>(160);
            for (int x = -18; x <= 18; x++)
            {
                double h = PixelFxRandom.At(x, timeline.Settings.seed, 2), d = Abs(x) / 18.0;
                rime[x + 18] = (1 + Round((0.6 + h * 1.8) * (1 - d * 0.7)),
                    h < 0.3 && Abs(x) > 7 ? 2 + Round(PixelFxRandom.At(x, 5) * 5 * (1 - d * 0.5)) : 0);
            }
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new IcicleFallEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private static double Smooth(double from, double to, double x)
        {
            double k = Clamp((x - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        private struct Fragment
        {
            internal double X, Y, Vx, Vy, GravityScale, Drag, Bounce, Life, Turn, Spin, Size;
            internal uint Ink;
            internal bool Chunk, Rest, Drop;
        }

        private struct FlashLight
        {
            internal double X, Y, Radius, Life, Duration, Power;
            internal uint Ink;
        }

        private readonly List<Fragment> fragments;
        private readonly List<FlashLight> lights = new List<FlashLight>(4);

        private void AddLight(double x, double y, double radius, uint ink, double power, double life) =>
            lights.Add(new FlashLight { X = x, Y = y, Radius = radius, Ink = ink, Power = power, Life = life, Duration = life });

        protected override void ResetEmission()
        {
            dripped = snapped = landed = false;
            panes.Clear();
            fragments?.Clear();
            lights.Clear();
        }

        // Simplified skips decorative sprites while preserving the seeded cuts at impact.
        private void SkipSamples(int count)
        {
            for (int i = 0; i < count; i++) random.Range(0, 1);
        }

        protected override void Emit()
        {
            if (full && !dripped && time >= Drip)
            {
                dripped = true;
                fragments.Add(new Fragment
                {
                    Drop = true, X = 0.5, Y = Root + Length + 1, Vy = 20, GravityScale = 0.9, Life = 1.2, Ink = colors[6]
                });
            }
            if (time > Tremble && time < Snap && Chance(0.25))
            {
                if (full)
                    Spawn(Kind.Flake, random.Range(-6, 6), Root + random.Range(0, 3), random.Range(-8, 8),
                        random.Range(5, 20), random.Range(0.6, 1.1), Chance(0.5) ? White : colors[6], random.Range(0.5, 1.1));
                else SkipSamples(8);
            }
            if (!snapped && time >= Snap)
            {
                snapped = true;
                AddLight(0, Root + 4, 24, White, 0.6, 0.1);
                AddLight(0, Root + 4, 32, colors[5], 0.4, 0.3);
                if (full) ShedFrost();
                else SkipSamples(7 * 8 + 3 * 6 + 5 * 7);
            }
            if (time > Free && time < Impact && Chance(0.5))
            {
                if (full)
                    Spawn(Kind.Mote, random.Range(-3, 3), Top + random.Range(0, Length * 0.6),
                        random.Range(-10, 10), random.Range(-40, -10), random.Range(0.2, 0.35), colors[Chance(0.5) ? 6 : 5], 0.6);
                else SkipSamples(7);
            }
            if (!landed && time >= Impact)
            {
                landed = true;
                AddLight(0, -16, 46, White, 0.85, 0.12);
                AddLight(0, -16, 58, colors[4], 0.5, 0.5);
                BreakIcicle();
                if (full) Scatter();
            }
            if (full && landed && time < Impact + 0.9 && Chance(0.08) && fragments.Count > 0)
            {
                var b = fragments[(int)random.Range(0, fragments.Count)];
                Spawn(Kind.Star, b.X, b.Y - 1, 0, -3, random.Range(0.2, 0.4), Chance(0.5) ? White : colors[6], random.Range(0.6, 1.4));
            }
        }

        private void ShedFrost()
        {
            for (int i = 0; i < 7; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(30, 110);
                AddFragment(random.Range(-4, 4), Root + 2, Cos(a) * speed, Sin(a) * speed - 20,
                    0.8, 0.3, random.Range(0.5, 0.9), 20, 1, 2, 5, drag: 0.8);
            }
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Vapour, random.Range(-5, 5), Root + 2, random.Range(-25, 25), random.Range(-5, 5),
                    random.Range(0.4, 0.7), colors[6], random.Range(1.6, 2.6));
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Flake, random.Range(-6, 6), Root + 2, random.Range(-30, 30), random.Range(-20, 20),
                    random.Range(0.6, 1.2), Chance(0.5) ? White : colors[6], random.Range(0.5, 1.3));
        }

        private void Scatter()
        {
            for (int i = 0; i < 52; i++)
            {
                double a = -PI / 2 + random.Range(-1.25, 1.25), speed = random.Range(60, 230);
                bool chunk = Chance(0.15);
                AddFragment(random.Range(-3, 3), -random.Range(1, 10), Cos(a) * speed, Sin(a) * speed,
                    0.85, 0.32, random.Range(0.6, 1.2), 22, 1.2, 3, 4, chunk);
            }
            for (int i = 0; i < 10; i++)
            {
                int side = Side();
                Spawn(Kind.Vapour, side * random.Range(0, 8), -random.Range(1, 6), side * random.Range(25, 90),
                    -random.Range(2, 14), random.Range(0.6, 1.1), colors[6], random.Range(2.2, 3.8));
            }
            for (int i = 0; i < 12; i++)
                Spawn(Kind.Flake, random.Range(-6, 6), -random.Range(2, 16), random.Range(-70, 70), -random.Range(30, 110),
                    random.Range(1, 1.5), Chance(0.6) ? White : colors[6], random.Range(0.5, 1.5));
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Star, random.Range(-24, 24), -random.Range(4, 34), random.Range(-10, 10), -random.Range(4, 14),
                    random.Range(0.4, 0.8), Chance(0.5) ? White : colors[6], random.Range(1, 2.2));
        }

        private void Splinter(double x, double vx, int count)
        {
            for (int i = 0; i < count; i++)
                AddFragment(x + random.Range(-2, 2), -1, vx * 0.5 + random.Range(-45, 45), -random.Range(30, 100),
                    0.8, 0.35, random.Range(0.4, 0.75), 18, 1.2, 2.4, 4);
        }

        private void Land(double x, double vx)
        {
            Spawn(Kind.Vapour, x, -1, random.Range(-15, 15), -random.Range(2, 8),
                random.Range(0.4, 0.6), colors[6], random.Range(1.4, 2.2));
            Splinter(x, vx, 2);
        }

        private void AddFragment(double x, double y, double vx, double vy, double gravity, double bounce,
            double life, double spin, double minSize, double maxSize, int minColor, bool chunk = false, double drag = 0.6)
        {
            fragments.Add(new Fragment
            {
                X = x, Y = y, Vx = vx, Vy = vy, GravityScale = gravity, Drag = drag, Bounce = bounce,
                Life = life, Turn = random.Range(0, Tau), Spin = random.Range(-spin, spin),
                Size = random.Range(minSize, maxSize), Ink = colors[(int)random.Range(minColor, 8)], Chunk = chunk
            });
        }

        protected override void AfterParticles()
        {
            // A landing emits fresh shards after the shard step. They start moving on the next tick.
            double remaining = Max(0.001, 2.6 - 0.05 - time);
            if (full) AdvanceFragments();
            AdvancePanes(remaining);
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                light.Life -= Step;
                if (light.Life <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
            if (!full) return;
            for (int i = 0; i < particles.Count; i++)
            {
                var q = particles[i];
                if (q.Life <= remaining) continue;
                q.Life = remaining;
                particles[i] = q;
            }
            for (int i = 0; i < fragments.Count; i++)
            {
                var b = fragments[i];
                if (b.Life <= remaining) continue;
                b.Life = remaining;
                fragments[i] = b;
            }
        }

        private void AdvanceFragments()
        {
            for (int i = fragments.Count - 1; i >= 0; i--)
            {
                var b = fragments[i];
                b.Life -= Step;
                if (b.Life <= 0) { fragments.RemoveAt(i); continue; }
                if (!b.Rest)
                {
                    b.Vy += Gravity * b.GravityScale * Step;
                    b.Vx -= b.Vx * b.Drag * Step;
                    b.Vy -= b.Vy * b.Drag * Step;
                    b.X += b.Vx * Step;
                    b.Y += b.Vy * Step;
                    b.Turn += b.Spin * Step;
                    if (b.Y >= 0 && b.Vy > 0)
                    {
                        b.Y = -0.01;
                        if (b.Drop) b.Life = 0;
                        else if (b.Vy > 70)
                        {
                            b.Vy *= -b.Bounce;
                            b.Vx *= 0.7;
                            b.Spin *= 0.6;
                        }
                        else b.Rest = true;
                    }
                }
                fragments[i] = b;
            }
        }
    }
}

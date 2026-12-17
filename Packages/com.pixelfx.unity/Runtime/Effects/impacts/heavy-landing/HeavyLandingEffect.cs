using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 impacts/heavy-landing.js and impacts/_lib.js.
    // Rocks, grit and dust adapted from Sprite Fusion explosion, MIT License,
    // Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class HeavyLandingEffect : ExplosionParticles
    {
        internal const int Width = 176, Height = 80, OriginX = 88, OriginY = 60;
        internal const float Duration = 1.6f;
        private const double Tilt = 0.2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly ImpactStone material;
        private readonly ImpactCracks cracks;
        private readonly uint[] colors;
        private readonly uint dust, lit;
        private readonly double phase;
        private readonly bool full;
        private readonly PixelFxRandom emissionSeed;
        private readonly double[][] outlines;

        private HeavyLandingEffect(PixelFxSettings settings, bool full)
            : base(settings.seed, default, full ? 12 : 0, default)
        {
            this.full = full;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            material = new ImpactStone(Hex(PixelFxLibrary.Pack(settings.stone)));
            cracks = new ImpactCracks(ref random, colors, material.Light, count: 6, minLength: 8, maxLength: 20,
                dive: 0.7, maxDepth: 12, forks: 0.4, maxOffset: 6, growthTime: 0.08);
            dust = Mix(material.Dust, colors[5], 0.4);
            lit = Mix(dust, White, 0.3);
            phase = random.Range(0, Tau);
            emissionSeed = random;
            outlines = new double[rocks.Length][];
            for (int i = 0; i < outlines.Length; i++) outlines[i] = new double[6];
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new HeavyLandingEffect(timeline.Settings, timeline.Quality == PixelFxQuality.Full);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            if (!full) return;
            random = emissionSeed;
            EmitRing(20, 140, 190, 2.2, 3.4, 0.01);
            EmitRing(18, 70, 110, 3.4, 5.4, 0.12);
            for (int i = 0; i < 12; i++)
            {
                int side = Side();
                Spawn(Kind.Dust, side * random.Range(2, 10), -random.Range(1, 4),
                    side * random.Range(10, 35) * (i < 6 ? 0.6 : 1), -(i < 6 ? random.Range(25, 60) : random.Range(4, 12)),
                    random.Range(0.55, 0.9), Chance(0.5) ? lit : dust, random.Range(3, 5),
                    random.Range(0.02, 0.1), i % 2 == 0 ? Flags.Back : Flags.None);
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                int side = Side();
                double speed = random.Range(50, 130);
                rocks[i] = new Rock
                {
                    X = side * random.Range(3, 8), Y = -1, Vx = side * speed, Vy = -random.Range(140, 230),
                    Life = random.Range(1, 1.45), Angle = random.Range(0, Tau),
                    Spin = side * random.Range(8, 16), Size = Chance(0.3) ? 2 : 1
                };
                for (int j = 0; j < outlines[i].Length; j++) outlines[i][j] = random.Range(0.7, 1.12);
            }
            for (int i = 0; i < 24; i++)
            {
                int side = Side();
                double a = -PI / 2 + side * random.Range(0.3, 1.2), speed = random.Range(60, 170);
                double x = side * random.Range(2, 7), life = random.Range(0.6, 1.1);
                int shade = (int)random.Range(0, 3);
                Spawn(Kind.Grit, x, -1, Cos(a) * speed, Sin(a) * speed, life,
                    shade == 0 ? material.Light : shade == 1 ? material.Body : material.Lip, Chance(0.3) ? 2 : 1);
            }
        }

        private void EmitRing(int count, double minSpeed, double maxSpeed, double minSize, double maxSize, double delay)
        {
            for (int i = 0; i < count; i++)
            {
                double a = i / (double)count * Tau + random.Range(-0.1, 0.1), speed = random.Range(minSpeed, maxSpeed);
                double x = Cos(a), y = Sin(a);
                Spawn(Kind.Dust, x * 4, y * 0.7 - 1, x * speed, y * speed * 0.16 - random.Range(2, 10),
                    random.Range(0.45, 0.8), Chance(0.45) ? lit : dust, random.Range(minSize, maxSize),
                    delay + random.Range(0, 0.03), y < 0 ? Flags.Back : Flags.None);
            }
        }

        protected override void AdvanceRocks()
        {
            // Each hard bounce raises dust in the foreground, in original rock order.
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var rock = ref rocks[i];
                double vy = rock.Vy;
                AdvanceRock(ref rock, 0.5, 0.55);
                if (rock.Life > 0 && vy > 80 && rock.Vy <= 0)
                    Spawn(Kind.Dust, rock.X, -0.5, Side() * random.Range(6, 20), -random.Range(2, 10),
                        random.Range(0.25, 0.45), dust, random.Range(1, 1.8));
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double t = Clamp((time - 1.1) / 0.4, 0, 1);
                double fade = 1 - t * t * (3 - 2 * t);
                DrawDent(fade);
                cracks.Draw(painter, time, 0, fade, false);
                DrawRings(true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawRings(false);
                for (int i = 0; i < rocks.Length; i++)
                {
                    var r = rocks[i];
                    if (r.Life > 0) ImpactShapes.DrawRock(painter, material, r.X, r.Y, r.Size, r.Life, r.Angle, outlines[i]);
                }
                DrawFlash();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawDent(double fade)
        {
            for (int x = -10; x < 10; x++)
            {
                double q = Abs(x + 0.5) / 10;
                if (q < 0.82)
                {
                    int depth = Round(1.8 * (1 - q * q));
                    for (int y = 0; y < depth; y++) painter.Dot(x, y, ImpactCracks.Soot, fade);
                    painter.Dot(x, depth, material.Lip, fade);
                }
                else painter.Dot(x, -1, q > 0.92 ? material.Light : material.Lip, fade);
            }
        }

        private void DrawRings(bool far)
        {
            DrawRing(far, 0.01, 0.45, 58, 4.5, 0.75, true);
            DrawRing(far, 0.12, 0.85, 42, 6, 0.8, false);
            if (!full) return;
            // Dust keeps the side of its emission, even when it rises past the floor.
            foreach (var p in particles)
            {
                if (p.Delay > 0 || ((p.Flags & Flags.Back) != 0) != far) continue;
                double life = p.Life / p.MaxLife;
                if (p.Kind == Kind.Dust)
                    painter.SoftDisc(p.X, p.Y, p.Size * (0.6 + (1 - life) * 0.9), p.Color, Pow(life, 1.3) * 0.7, 0);
                else if (life > 0.125)
                {
                    painter.Dot(p.X, p.Y, p.Color);
                    if (p.Size < 2) continue;
                    painter.Dot(p.X + 1, p.Y, p.Color);
                    painter.Dot(p.X, p.Y + 1, Scale(p.Color, 0.8));
                    painter.Dot(p.X + 1, p.Y + 1, Scale(p.Color, 0.7));
                }
            }
        }

        private void DrawRing(bool far, double start, double duration, double travel, double width, double alpha, bool edge)
        {
            double t = (time - start) / duration;
            if (t <= 0 || t >= 1) return;
            double radius = 6 + travel * (1 - Pow(1 - t, 3));
            double w = width * (1 + t), opacity = alpha * Pow(1 - t, 1.2) * Min(1, t / 0.06);
            if (opacity > 0.01)
            {
                double ph = phase + start * 10;
                uint light = Mix(dust, White, 0.35);
                int extent = (int)Ceiling(radius + 1.6 * w) + 1;
                int rows = (int)Ceiling(extent * Tilt) + 1;
                for (int y = far ? -rows : 0; y < (far ? 0 : rows); y++)
                for (int x = -extent; x < extent; x++)
                {
                    double dx = x + 0.5, dy = (y + 0.5) / Tilt, d = Sqrt(dx * dx + dy * dy);
                    if (Abs(d - radius) > 1.6 * w) continue;
                    double a = Atan2(dy, dx);
                    double thickness = w * (0.6 + 0.3 * Sin(5 * a + ph) + 0.18 * Sin(11 * a + ph * 2.1)
                        + 0.12 * Sin(17 * a + ph * 0.7));
                    double offset = Abs(d - radius - w * 0.25 * Sin(7 * a + ph));
                    if (offset >= thickness) continue;
                    double tear = Clamp((0.55 + 0.45 * Sin(6 * a + ph * 1.7) - t * 0.8) / 0.25, 0, 1);
                    double k = opacity * (1 - Pow(offset / thickness, 2)) * tear;
                    if (k > 0.01) painter.BlendPixel(x, y, far && d > radius - thickness * 0.3 ? light : dust, k);
                }
            }
            if (edge && t < 0.75) DrawLeadingEdge(far, radius + 2, Max(1, 2.5 * (1 - t)), 1.1 - t / 0.75);
        }

        private void DrawLeadingEdge(bool far, double radius, double width, double opacity)
        {
            int n = (int)Ceiling(radius * Tau * 1.2);
            for (int i = 0; i < n; i++)
            {
                double a = i / (double)n * Tau, sin = Sin(a);
                if ((sin < 0) != far) continue;
                double cos = Cos(a);
                for (double offset = width; offset >= 0; offset -= 0.5)
                {
                    double u = offset / width;
                    uint ink = u < 0.15 ? White : u < 0.4 ? lit : u < 0.7 ? material.Light : material.Body;
                    painter.Dot(cos * (radius - offset), 0.5 + sin * (radius - offset) * Tilt,
                        ink, opacity * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void DrawFlash()
        {
            if (time < 0.035)
                painter.Shade(-15, -2.5, 15, 2.5, colors[6], static (x, y, ink) =>
                {
                    double dx = x / 15, dy = y / 2.5, d = dx * dx + dy * dy;
                    return d > 1 ? default : (d < 0.55 * 0.55 ? White : ink, 1.0);
                });
            else if (time < 0.07)
                for (int x = -22; x <= 22; x++) painter.Dot(x, 0, Abs(x) < 10 ? White : colors[5], 1 - Abs(x) / 24.0);
            if (time < 0.12) painter.GlowLine(-20, 0, 20, 0, 8, colors[6], 0.45 * (1 - time / 0.12));
        }
    }
}

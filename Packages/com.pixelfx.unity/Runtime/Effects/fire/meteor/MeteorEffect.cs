using System;
using static System.Math;
using static PixelFx.PixelPainter;
using static PixelFx.FireDrawing;

namespace PixelFx
{
    // Patch PixelFX 5294518 fire/meteor.js. Fire and explosion recipes adapted from
    // Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class MeteorEffect
    {
        internal const int Width = 272, Height = 232, OriginX = 150, OriginY = 208, Duration = 5;
        internal const double HitTime = 0.62;
        private const double FromX = -112, FromY = -142, Step = ImpactParticles.Step;
        private static readonly double Distance = Sqrt(FromX * FromX + FromY * FromY);
        internal static readonly double DirectionX = -FromX / Distance, DirectionY = -FromY / Distance;
        internal static readonly SmallExplosionEffect.Stone Stone = new SmallExplosionEffect.Stone(Hex(0x4a3f69));
        private static readonly uint Outline = Hex(0x1a1422), Soot = Hex(0x0d0a12), SootEdge = Hex(0x17121d);
        private static readonly uint[] Rock = { Hex(0x120e16), Hex(0x2a2230), Hex(0x463a4a) };
        private static readonly (double Length, double Width, double Offset)[] Flames =
            { (36, 7, 0), (26, 7.5, -2.5), (26, 7.5, 2.5), (16, 8, 0) };

        private readonly PixelPainter painter;
        private readonly MeteorParticles particles;
        private readonly uint[] heat;
        private readonly uint glow;
        private readonly int seed;
        private int steps;
        private double time, warmLife, whiteLife;

        internal MeteorEffect(PixelPainter painter, PixelFxSettings settings, bool full)
        {
            this.painter = painter;
            heat = Array.ConvertAll(settings.palette, color => Hex(PixelFxLibrary.Pack(color)));
            Array.Reverse(heat);
            glow = Mix(Mix(heat[3], heat[4], 0.5), White, 0.25);
            seed = unchecked(settings.seed * 11);
            if (full)
                particles = new MeteorParticles(settings.seed, heat);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            var effect = new MeteorEffect(painter, timeline.Settings, timeline.Quality == PixelFxQuality.Full);
            return (pixels, _, sample, _, pass) =>
            {
                painter.Clear();
                effect.Draw(sample, pass);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false);
            };
        }

        internal void Draw(double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            double age = time - HitTime;
            if (pass != PixelFxRenderPass.Front)
            {
                if (age >= 0) DrawCrater(age);
                particles?.DrawBack(painter);
                DrawWave(age, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawWave(age, false);
                particles?.DrawDebris(painter);
                if (age < 0) DrawFlight();
                else DrawCore(age);
                particles?.DrawFront(painter);
                if (age >= 0) DrawImpact(age);
            }
        }

        private void Advance(double sample)
        {
            particles?.Advance(sample);
            int target = (int)Floor(sample * 120 + 1e-8);
            if (target < steps)
            {
                steps = 0;
                time = warmLife = whiteLife = 0;
            }
            while (steps < target)
            {
                steps++;
                double previous = time;
                time += Step;
                if (previous < HitTime && time >= HitTime)
                {
                    warmLife = 0.9;
                    whiteLife = 0.12;
                }
                warmLife -= Step;
                whiteLife -= Step;
            }
        }

        internal static (double X, double Y) Position(double t)
        {
            double u = Clamp(t / HitTime);
            double remaining = 1 - (u * u * 0.35 + u * 0.65);
            return (FromX * remaining, FromY * remaining);
        }

        private void DrawFlight()
        {
            var (x, y) = Position(time);
            double progress = time / HitTime;
            DrawFloorLight(30 + 40 * progress, 0.5 * (progress * progress));
            for (int i = 0; i < Flames.Length; i++)
            {
                var flame = Flames[i];
                int stream = unchecked((seed + i) * 13);
                double length = flame.Length * (0.85 + 0.25 * Noise(time * 5, stream));
                Blade(painter, x - DirectionY * flame.Offset, y + DirectionX * flame.Offset,
                    -DirectionX, -DirectionY, length, flame.Width, Noise(time * 3, stream + 3) * 3,
                    time, stream, heat, period: 0, wobble: 1.6);
            }
            DrawMeteor(x, y, 6.5, 0, 1);
            painter.Glow(x, y, 46, glow, 0.55);
            painter.Glow(x, y, 12, heat[1], 0.4);
        }

        private void DrawFloorLight(double radius, double strength)
        {
            if (strength <= 0.004) return;
            for (int y = -7; y <= 7; y++)
            for (int x = (int)Floor(-radius); x < radius; x++)
            {
                double dx = (x + 0.5) / radius, dy = y / 7.0, distance = dx * dx + dy * dy;
                if (distance >= 1) continue;
                double falloff = 1 - Sqrt(distance);
                painter.Light(x, y, glow, falloff * falloff * strength);
            }
        }

        private void DrawCore(double age)
        {
            double fade = 1 - Smooth(Duration - 1.1, Duration - 0.2, time);
            if (fade <= 0) return;
            double cool = Clamp(age / 2.8);
            DrawMeteor(0, 0, 5.5, cool, fade);
            painter.Glow(0, -2, 22, glow, 0.4 * (1 - cool) * fade);
        }

        private void DrawMeteor(double x, double y, double radius, double cool, double alpha)
        {
            double bounds = radius + 3;
            painter.Shade(x - bounds, y - bounds, x + bounds, y + bounds,
                (x, y, radius, cool, alpha, seed, heat), static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y, distance = Sqrt(dx * dx + dy * dy);
                    double angle = Atan2(dy, dx);
                    double edge = s.radius * (1 + 0.18 * Noise(angle * 2.2 + 3, s.seed) + 0.1 * Noise(angle * 5, s.seed + 1));
                    if (distance > edge + 1) return default;
                    if (distance > edge) return (Outline, s.alpha);
                    double face = (dx * DirectionX + dy * DirectionY) / Max(1, distance);
                    double temperature = (1 - s.cool) * (face * 0.6 + 0.5 - distance / edge * 0.25);
                    if (temperature > 0.62)
                        return (s.heat[temperature > 0.85 ? 0 : temperature > 0.74 ? 1 : 2], s.alpha);
                    if (temperature > 0.42) return (s.heat[4], s.alpha);
                    double crack = PixelFxRandom.At((int)Floor(dx), (int)Floor(dy), s.seed + 3);
                    if (crack < 0.22 * (1 - s.cool * 0.7)) return (s.heat[1 - s.cool > 0.5 ? 4 : 6], s.alpha);
                    return (Rock[dx * -0.6 + dy * -0.8 > 0 ? 2 : distance / edge > 0.6 ? 0 : 1], s.alpha);
                });
        }

        private void DrawCrater(double age)
        {
            double fade = 1 - Smooth(Duration - 1, Duration - 0.15, time);
            double radius = 36 * Min(1, age / 0.08);
            if (fade <= 0 || radius <= 0) return;
            double remaining = Pow(Clamp(1 - age / 2.6), 1.3);
            for (int y = -1; y <= 3; y++)
            for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
            {
                double dx = (x + 0.5) / radius, dy = (y + 0.5) / 6;
                double distance = Sqrt(dx * dx + dy * dy);
                if (distance > 1) continue;
                double noise = PixelFxRandom.At(x * 31 + y, seed + 5);
                double temperature = remaining * (1.25 - distance) - noise * 0.35;
                if (temperature > 0.06)
                {
                    uint ink = heat[(int)Floor((1 - Min(1, temperature)) * 8)];
                    painter.Dot(x, y, ink, fade);
                    if ((x & 3) == 0) painter.Glow(x + 0.5, y, 7, ink, 0.2 * temperature * fade);
                }
                else
                {
                    double opacity = distance < 0.95 - noise * 0.3 ? 1 : 1 - distance;
                    painter.Dot(x, y, distance < 0.55 ? Soot : SootEdge, opacity * fade);
                }
            }

            uint rim = Mix(Stone.Light, heat[4], 0.5 * Clamp(1 - age / 2));
            for (int x = -40; x <= 40; x++)
            {
                double edge = Abs(x) / 40.0;
                if (edge < 0.7) continue;
                double hump = 2.4 * Sin((edge - 0.7) / 0.3 * PI);
                int height = (int)Floor(hump * (0.6 + 0.4 * PixelFxRandom.At(x, seed + 7)) + 0.5);
                for (int y = 0; y < height; y++) painter.Dot(x, -1 - y, y == height - 1 ? rim : Stone.Shade, fade);
                if (height > 0) painter.Dot(x, 0, Outline, fade);
            }
        }

        private void DrawWave(double age, bool back)
        {
            double k = age / 0.5;
            if (k <= 0 || k >= 1) return;
            double radius = 110 * (1 - Pow(1 - k, 3)), thickness = Max(1, 5 * (1 - k));
            uint crest = !back && k < 0.12 ? White : heat[1];
            int samples = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int i = 0; i < samples; i++)
            {
                double angle = i / (double)samples * (2 * PI), dy = Sin(angle), dx = Cos(angle);
                if ((dy < 0) != back) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness, r = radius - offset;
                    uint ink = u < 0.15 ? crest : u < 0.4 ? heat[4] : u < 0.7 ? Stone.Light : Stone.Body;
                    painter.Dot(dx * r, 0.5 + dy * r * 0.16, ink, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void DrawImpact(double age)
        {
            double flash = age / 0.08;
            if (flash > 0 && flash < 1)
            {
                double scale = 1 - flash * 0.3;
                painter.Circle(0, -6, 11 * scale + 1.5, heat[3]);
                painter.Circle(0, -6, 11 * scale, heat[flash < 0.5 ? 1 : 2]);
                painter.Circle(0, -6, 7 * scale, flash < 0.5 ? White : heat[1]);
            }
            double rays = 1 - age / 0.24;
            if (rays > 0) DrawFlare(44 * Pow(rays, 1.4), rays);
            if (warmLife > 0)
            {
                double k = warmLife / 0.9;
                painter.Glow(0, -40, 100 * (0.55 + 0.45 * k), Hex(0xffb060), 0.95 * k * k);
            }
            if (whiteLife > 0)
            {
                double k = whiteLife / 0.12;
                painter.Glow(0, -20, 46 * (0.55 + 0.45 * k), White, 0.9 * k * k);
            }
        }

        private void DrawFlare(double length, double opacity)
        {
            if (length < 1) return;
            for (int i = 0; i < 8; i++)
            {
                double angle = i * PI / 4, dx = Cos(angle), dy = Sin(angle);
                double extent = length * (i % 4 == 0 ? 1 : i % 2 == 0 ? 0.6 : 0.3);
                for (double d = 0; d <= extent; d += 0.5)
                {
                    double u = d / extent;
                    painter.Dot(dx * d, -6 + dy * d, u < 0.35 ? White : u < 0.7 ? heat[2] : heat[4],
                        u < 0.6 ? 1 : opacity * 1.5 * (1 - u) + 0.2);
                }
            }
        }

        private static double Clamp(double value) => Max(0, Min(1, value));

        private static double Smooth(double start, double end, double value)
        {
            double u = Clamp((value - start) / (end - start));
            return u * u * (3 - 2 * u);
        }
    }
}

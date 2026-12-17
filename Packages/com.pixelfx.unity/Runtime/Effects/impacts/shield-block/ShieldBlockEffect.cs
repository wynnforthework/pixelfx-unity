using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 impacts/shield-block.js. Dome, ripple and sparks
    // adapted from Sprite Fusion shield, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ShieldBlockEffect : ExplosionParticles
    {
        internal const int Width = 148, Height = 104, OriginX = 40, OriginY = 88;
        internal const float Duration = 1.1f;
        private const int CenterX = 3, RadiusX = 28, RadiusY = 44;
        private const double Grid = 3.4, HitLon = 1.18, HitLat = 0.5, Gone = 0.5;
        private static readonly (double X, double Y) Hit = OnDome(HitLon, HitLat);
        private static readonly Cell[] Front = BuildDome(false), Back = BuildDome(true);

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, sparks;
        private readonly bool full;
        private readonly (double Angle, double Length, double Width)[] rays = new (double, double, double)[8];
        private readonly PixelFxRandom emissionSeed;

        internal static Color[] DefaultSparkPalette() => new Color[]
        {
            new Color32(0xff, 0xf3, 0xa6, 255), new Color32(0xff, 0xe2, 0x6b, 255),
            new Color32(0xff, 0x8a, 0x2a, 255), new Color32(0xf2, 0x56, 0x1d, 255)
        };

        private static (double X, double Y) OnDome(double lon, double lat) =>
            (CenterX + RadiusX * Cos(lat) * Sin(lon), -RadiusY * Sin(lat));

        // Geometry and the coordinate hash are constant across seeds and variants.
        // Only the front surface needs a distance to the hit and a moving sheen.
        private struct Cell
        {
            internal int X, Y;
            internal bool Line, Edge;
            internal double Disappear, Distance, Rim, Sheen;
        }

        private static Cell[] BuildDome(bool back)
        {
            var cells = new List<Cell>(RadiusX * RadiusY);
            for (int y = -RadiusY; y < 0; y++)
            for (int x = CenterX; x < CenterX + RadiusX; x++)
            {
                double u = (x + 0.5 - CenterX) / RadiusX, v = -(y + 0.5) / RadiusY;
                double q = u * u + v * v;
                if (q > 1) continue;
                double z = Sqrt(1 - q), lon = Atan2(u, back ? -z : z), lat = Asin(v);
                double a = (lon + lat) * Grid, b = (lon - lat) * Grid;
                int i = (int)Floor(a), j = (int)Floor(b);
                double fa = a - i, fb = b - j;
                bool line = Min(Min(fa, 1 - fa), Min(fb, 1 - fb)) < 0.13;
                if (back && !line) continue;
                double dot = Cos(lat) * Cos(HitLat) * Cos(lon - HitLon) + Sin(lat) * Sin(HitLat);
                cells.Add(new Cell
                {
                    X = x, Y = y, Line = line, Edge = q > 0.9, Rim = 1 - z,
                    Disappear = Gone + PixelFxRandom.At(i, j, 31) * 0.35,
                    Distance = Acos(Clamp(dot, -1, 1)), Sheen = lat * 0.8 - lon * 0.3
                });
            }
            return cells.ToArray();
        }

        private ShieldBlockEffect(PixelFxTimeline timeline, uint[] sparkColors)
            : base(timeline.Settings.seed, default, 0, (sparkColors[0], sparkColors[1], sparkColors[2], sparkColors[3]))
        {
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            sparks = sparkColors;
            full = timeline.Quality == PixelFxQuality.Full;
            for (int i = 0; i < rays.Length; i++)
            {
                double angle = 0.2 + i / (double)rays.Length * Tau + random.Range(-0.18, 0.18);
                double c = Cos(angle - 0.2);
                double length = random.Range(5, 8) * (1 + 1.2 * Pow(Max(0, c), 3) + 0.3 * Pow(Max(0, -c), 3));
                rays[i] = (angle, length, random.Range(1.4, 1.9));
            }
            emissionSeed = random;
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ShieldBlockEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            if (!full) return;
            random = emissionSeed;
            double normal = Atan2(-Sin(HitLat) / RadiusY, Cos(HitLat) * Sin(HitLon) / RadiusX);
            for (int i = 0; i < 14; i++)
            {
                double a = normal + random.Range(-1.2, 0.9), speed = random.Range(130, 300);
                Spawn(Kind.Spark, Hit.X + 1, Hit.Y, Cos(a) * speed, Sin(a) * speed - 30,
                    random.Range(0.15, 0.42), White, 1, i > 10 ? random.Range(0.01, 0.04) : 0);
            }
        }

        protected override void Emit()
        {
            if (!full || time <= Gone || time >= Gone + 0.38 || !Chance(0.5)) return;
            var p = OnDome(random.Range(0, PI / 2), random.Range(0.05, 1.4));
            Spawn(Kind.Star, p.X, p.Y, random.Range(-10, 10), -random.Range(10, 40),
                random.Range(0.2, 0.36), Chance(0.5) ? colors[6] : colors[5], random.Range(0.6, 1.4));
        }

        private double Fade(double from, double to)
        {
            double k = Clamp((time - from) / (to - from), 0, 1);
            return 1 - k * k * (3 - 2 * k);
        }

        private static double Ripple(double distance, double age, double strength)
        {
            if (age < 0 || age > 0.55) return 0;
            double delta = distance - age * 3.6;
            double power = Abs(delta) < 0.2 ? strength : delta < 0 ? 0.3 * strength : 0;
            return power * (1 - age / 0.55);
        }

        private void DrawDome(bool back)
        {
            double fade = Fade(Gone + 0.35, Gone + 0.55);
            if (fade <= 0) return;
            bool flash = time < 0.05;
            foreach (var p in back ? Back : Front)
            {
                if (time > p.Disappear) continue;
                if (back)
                {
                    painter.Dot(p.X, p.Y, colors[3], 0.5 * fade);
                    continue;
                }

                double hit = Max(Ripple(p.Distance, time, 1), Ripple(p.Distance, time - 0.12, 0.55));
                if (p.Edge) painter.Dot(p.X, p.Y, flash || hit > 0.5 ? White : colors[6], fade);
                else if (p.Line)
                {
                    bool sheen = Abs(((p.Sheen - time * 1.6) % 1 + 1) % 1 - 0.5) < 0.05;
                    uint ink = flash || time > p.Disappear - 0.06 || hit > 0.5 ? White
                        : hit > 0.2 || sheen ? colors[6] : p.Rim > 0.7 ? colors[5] : p.Rim > 0.35 ? colors[4] : colors[3];
                    painter.Dot(p.X, p.Y, ink, fade);
                }
                else
                {
                    double fill = flash ? 0.35 : 0.1 + 0.25 * p.Rim * p.Rim;
                    painter.BlendPixel(p.X, p.Y, flash || hit > 0.35 ? colors[6] : colors[3],
                        fade * Min(0.85, fill + hit * 0.65));
                }
                if (((p.X * 7 + p.Y * 3) & 15) == 0) painter.Light(p.X, p.Y, colors[4], 0.15 + 0.5 * hit);
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front) DrawDome(true);
            if (pass != PixelFxRenderPass.Back)
            {
                DrawDome(false);
                double fade = Fade(Gone + 0.3, Gone + 0.55);
                for (int x = 0; x <= RadiusX && fade > 0; x++)
                    painter.Dot(CenterX + x, 0, time < 0.05 ? White : colors[5], fade * (0.6 + 0.4 * (x / (double)RadiusX)));

                if (time < 0.03)
                    ImpactShapes.DrawStar(painter, rays, Hit.Y, 1, 1, sparks[3], sparks[0], sparks[1], White, 2, Hit.X);
                else if (time < 0.06)
                    ImpactShapes.DrawStar(painter, rays, Hit.Y, 1.25, 0.55, sparks[3], sparks[1], sparks[2], sparks[0], 2, Hit.X);
                if (full) DrawParticles(painter);
                painter.Glow(CenterX + RadiusX * 0.5, -RadiusY * 0.45, RadiusY * 0.9, colors[4],
                    0.2 * Fade(Gone, Gone + 0.55) + 0.35 * Exp(-time / 0.08));
                DrawLight(40, sparks[1], 0.2);
                DrawLight(12, White, 0.06);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawLight(double radius, uint color, double life)
        {
            if (time >= life) return;
            double k = (life - time) / life;
            painter.Glow(Hit.X, Hit.Y, radius * (0.55 + 0.45 * k), color, 0.7 * k * k);
        }
    }
}

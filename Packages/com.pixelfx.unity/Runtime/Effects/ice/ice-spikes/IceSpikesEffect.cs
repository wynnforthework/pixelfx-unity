using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-spikes.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceSpikesEffect : ExplosionParticles
    {
        internal const int Width = 264, Height = 112, OriginX = 24, OriginY = 96;
        internal const float Duration = 3;
        internal const float DefaultReach = 172, MinReach = 60, MaxReach = 180;
        internal const float DefaultHeight = 56, MinHeight = 16, MaxHeight = 66;
        private const double Start = 0.04, Run = 0.44, Shimmer = 0.74, Tremble = 1.2;
        private const double Flash = 1.36, Shatter = 1.42, Melt = 1.75;

        private struct Blade
        {
            internal double X, Height, Width, Lean, Delay, Jag;
            internal bool Back;
        }

        private struct Cluster
        {
            internal double X, Fraction, Arrival;
            internal int First, Count;
        }

        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly double reach, height;
        private readonly bool full;
        // At most nine clusters, spaced at least 20 pixels apart.
        private readonly Cluster[] clusters = new Cluster[9];
        private readonly Blade[] blades = new Blade[27];
        private int count, crest, nextCluster;
        private bool trembled, broke;

        private IceSpikesEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = palette;
            reach = timeline.Settings.reach;
            height = timeline.Settings.height;
            full = timeline.Quality == PixelFxQuality.Full;
            if (full) fragments = new List<Fragment>(512);
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new IceSpikesEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private static double Smooth(double from, double to, double x)
        {
            double k = Clamp((x - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        private double Front => reach * (1 - Pow(1 - Clamp((time - Start) / Run), 1.7));
        private static double Arrival(double q) => Start + Run * (1 - Pow(1 - q, 1 / 1.7));

        protected override void ResetEmission()
        {
            count = crest = nextCluster = 0;
            trembled = broke = false;
            fragments?.Clear();
            lights.Clear();
            panes.Clear();
            vertexCount = 0;
            int first = 0;
            double tallest = 0;
            for (double x = 10; x < reach - 2; x += random.Range(20, 26))
            {
                double q = x / reach;
                double h = height * (0.28 + 0.72 * Exp(-Pow((q - 0.64) / 0.3, 2))) * random.Range(0.88, 1.06);
                double w = Max(5, Min(14, h * 0.36)), lean = h * random.Range(0.2, 0.34);
                if (h > tallest) { crest = count; tallest = h; }
                blades[first] = new Blade
                {
                    X = x + w * random.Range(0.35, 0.6), Height = h * random.Range(0.5, 0.7),
                    Width = w * 0.7, Lean = h * random.Range(0.4, 0.6), Back = true,
                    Delay = random.Range(0.02, 0.05), Jag = Chance(0.5) ? random.Range(0.35, 0.6) : -1
                };
                blades[first + 1] = new Blade
                {
                    X = x, Height = h, Width = w, Lean = lean, Jag = Chance(0.7) ? random.Range(0.32, 0.58) : -1
                };
                if (h > 14)
                    blades[first + 2] = new Blade
                    {
                        X = x - w * random.Range(0.35, 0.55), Height = h * random.Range(0.24, 0.4),
                        Width = w * 0.55, Lean = -h * random.Range(0, 0.12), Delay = random.Range(0.03, 0.07), Jag = -1
                    };
                int size = h > 14 ? 3 : 2;
                clusters[count++] = new Cluster { X = x, Fraction = q, Arrival = Arrival(q) + 0.012, First = first, Count = size };
                first += size;
            }
        }

        private static double Growth(double age)
        {
            if (age <= 0) return 0;
            double t = Min(1, age / 0.09) - 1;
            return 1 + 3.2 * t * t * t + 2.2 * t * t;
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double front = Front;
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFrost(front);
                if (full) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (time < Shatter) DrawClusters();
                double k = (1 - Smooth(Melt, Melt + 0.9, time)) * Smooth(Start, Start + 0.3, time);
                for (int i = 0; i < 6; i++) painter.Glow(front * (i + 0.5) / 6, -3, 26, colors[4], 0.15 * k);
                if (time >= Flash && time < Shatter + 0.1)
                    for (int i = 0; i < count; i++)
                    {
                        var b = blades[clusters[i].First + 1];
                        ExplosionDrawing.Sparkle(painter, b.X + b.Lean, -b.Height, 6 * (1 - Clamp((time - Flash) / 0.16)),
                            colors[6], colors[4], 0.4);
                    }
                DrawPanes();
                if (full)
                {
                    DrawFragments();
                    DrawParticles(painter, false);
                }
                foreach (var light in lights)
                {
                    double f = light.Life / light.Duration;
                    painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * f), light.Ink, light.Power * f * f);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawClusters()
        {
            // Blade depth is internal to the foreground, independent of the actor's sorting order.
            for (int pass = 0; pass < 3; pass++)
            for (int i = 0; i < count; i++)
            {
                var c = clusters[i];
                if (time < c.Arrival) continue;
                if (pass < c.Count)
                {
                    var b = blades[c.First + pass];
                    double age = time - c.Arrival - b.Delay, growth = Growth(age);
                    if (growth > 0)
                    {
                        int shake = time >= Tremble && time < Flash ? ((int)Floor(time * 40) + Round(c.X)) % 2 : 0;
                        double glint = (time - Shimmer - c.Fraction * 0.34) / 0.2;
                        DrawBlade(b, shake, growth, age < 0.03 || time >= Flash, glint >= 0 && glint <= 1 ? glint : -1);
                    }
                }
                if (pass != 2) continue;
                var main = blades[c.First + 1];
                double pop = Clamp(1 - (time - c.Arrival) / 0.15);
                double light = (0.16 + 0.42 * pop + (time >= Flash ? 0.4 : 0)) * (0.85 + 0.15 * Sin(time * 3 + c.X));
                painter.Glow(c.X + main.Lean * 0.4, -main.Height * 0.45, main.Height * 0.9 + 10, colors[4], light);
                if (pop > 0) painter.Glow(c.X, -2, 14, White, 0.55 * pop);
            }
        }

        private void DrawFrost(double front)
        {
            for (int x = -3; x <= front; x++)
            {
                double q = Clamp(x / reach), age = time - Arrival(q), fade = Melt + q * 0.35;
                double alpha = 1 - Smooth(fade, fade + 0.6, time);
                if (alpha <= 0 || age < 0) continue;
                double noise = PixelFxRandom.At(x, 17), grow = Smooth(0, 0.3, age);
                bool head = front - x < 3 && front < reach;
                painter.Dot(x, 0, head || age < 0.06 || noise < 0.3 ? White : colors[6], alpha);
                int tuft = noise < 0.45 ? Round(grow * (1 + PixelFxRandom.At(x, 5) * 2.6)) : 0;
                for (int j = 1; j <= tuft; j++) painter.Dot(x, -j, j == tuft ? White : colors[5], alpha);
                if (tuft > 1 && PixelFxRandom.At(x, 9) < 0.5) painter.Dot(x + 1, 1 - tuft, colors[6], alpha);
                double depth = grow * (2 + PixelFxRandom.At(x, 11) * 4) * (1 - q * 0.3);
                for (int j = 1; j <= depth; j++)
                    painter.Dot(x, j, PixelFxRandom.At(x * 31 + j, 7) < 0.06 ? White : colors[j < 2 ? 5 : j < 4 ? 4 : 3],
                        alpha * (1.1 - j / (depth + 1)));
                if (head) painter.Dot(x, -1, White);
            }
            if (front >= reach || time <= Start) return;
            painter.Glow(front, -2, 16, colors[6], 0.6);
            painter.Glow(front, -1, 7, White, 0.6);
        }
    }
}

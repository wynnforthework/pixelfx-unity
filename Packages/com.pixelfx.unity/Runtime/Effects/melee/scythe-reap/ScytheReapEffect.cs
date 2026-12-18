using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/scythe-reap.js and melee/_lib.js. Crescent
    // and vapour adapted from Sprite Fusion slash, ice and poison, MIT,
    // (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ScytheReapEffect : ExplosionParticles
    {
        internal const int Width = 184, Height = 116, OriginX = 84, OriginY = 98;
        internal const float Duration = 2.1f;
        private const double Wind = 0.08, Sweep = 0.34, Hang = 0.14, Tear = 0.55;
        private const double End = Wind + Sweep, Release = End + Hang;
        private const double Radius = 52, Span = 3.5, First = -0.5, BladeWidth = 21, Lift = 0.1;
        private static readonly MeleeSlash Swing = new MeleeSlash(8, -33, Radius, 0.6, 0.08,
            First, 1, Span, BladeWidth, Wind, Sweep, Hang, Tear, lift: Lift);
        private static readonly BladePixel[] FarBlade = BuildBlade(true);
        private static readonly BladePixel[] NearBlade = BuildBlade(false);
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;

        private ScytheReapEffect(PixelFxTimeline timeline)
            : base(timeline.Settings.seed, default, 0, default)
        {
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            if (timeline.Quality == PixelFxQuality.Full)
            {
                wisps = new Wisp[MaxWisps];
                threads = new (double, double)[MaxWisps, TrailLength];
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ScytheReapEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Smooth(double start, double end, double value)
        {
            double t = Clamp((value - start) / (end - start), 0, 1);
            return t * t * (3 - 2 * t);
        }

        private double Head => (1 - Cos(PI * Clamp((time - Wind) / Sweep, 0, 1))) / 2;
        private double Torn => Smooth(Release, Release + Tear, time);
        private static bool Far(double u) => Sin(First + u) < 0;

        private readonly struct BladePixel
        {
            internal readonly int X, Y;
            internal readonly double U, Depth, Noise;

            internal BladePixel(int x, int y, double u, double radius)
            {
                X = x;
                Y = y;
                U = u;
                Depth = Radius - radius;
                Noise = PixelFxRandom.At((int)Floor(u * 40), (int)Floor(radius), 7);
            }
        }

        // The swing plane and tear thresholds are fixed across all seeds. Sample
        // each pixel centre once and share the two bands across preview and playback.
        private static BladePixel[] BuildBlade(bool back)
        {
            var pixels = new List<BladePixel>();
            for (int y = -OriginY; y < Height - OriginY; y++)
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                var (r, u) = Swing.Unproject(x + 0.5, y + 0.5);
                if (r < Radius - BladeWidth || r > Radius || u > Span || Far(u) != back) continue;
                pixels.Add(new BladePixel(x, y, u, r));
            }
            return pixels.ToArray();
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front) DrawPass(true);
            if (pass != PixelFxRenderPass.Back) DrawPass(false);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawPass(bool back)
        {
            DrawBlade(back);
            if (!back) DrawGlints();
            if (wisps == null) return;
            DrawParticles(painter, back, haze: colors[5]);
            DrawThreads(back);
        }

        private void DrawBlade(bool back)
        {
            double head = Span * Head, torn = Torn;
            if (head < 0.02 || torn >= 1) return;
            foreach (var pixel in back ? FarBlade : NearBlade)
            {
                if (pixel.U > head || pixel.U / Span < torn * 1.2 - pixel.Noise * 0.2) continue;
                double v = pixel.U / head;
                double width = BladeWidth * Pow(Sin(PI * Pow(v, 1.7)), 0.55);
                if (width < 0.5 || pixel.Depth > width) continue;
                double q = pixel.Depth / width;
                int shade = q < 0.08 ? 7 : q < 0.16 ? 6 : q < 0.25 ? 5 : q < 0.4 ? 4 : q < 0.62 ? 3 : 2;
                if (time > End && q < 0.2) shade--;
                if (back) shade--;
                painter.Dot(pixel.X, pixel.Y, colors[shade], Min(1, v / 0.25));
            }
            for (double u = Max(0, torn * 1.2 * Span - 0.3); u <= head; u += 0.25)
            {
                if (Far(u) != back) continue;
                double strength = 0.3 * (u / head);
                if (strength <= 0.004) continue;
                var p = Swing.Project(u, Radius - 2, Lift * 2);
                painter.Glow(p.X, p.Y, 14, colors[5], strength);
            }
        }

        private void DrawGlints()
        {
            if (time < Wind + 0.05)
            {
                var p = Swing.Project(0, Radius - 3, Lift * 3);
                double arm = 6 * Min(1, time / 0.04) * (1 - Smooth(Wind - 0.02, Wind + 0.05, time));
                ExplosionDrawing.Sparkle(painter, p.X, p.Y, arm, colors[6], colors[5], 0.45);
            }
            double g = time - End + 0.06;
            if (g <= 0 || g >= 0.3) return;
            var tip = Swing.Project(Span, Radius - 3, Lift * 3);
            double b = Min(1, g / 0.06) - 1;
            double size = 9 * (1 + 2.70158 * Pow(b, 3) + 1.70158 * Pow(b, 2)) * (1 - g / 0.3);
            ExplosionDrawing.Sparkle(painter, tip.X, tip.Y, size, colors[6], colors[5], 0.55);
        }
    }
}

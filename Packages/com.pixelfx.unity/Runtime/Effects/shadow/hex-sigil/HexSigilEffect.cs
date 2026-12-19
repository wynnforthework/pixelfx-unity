using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/hex-sigil.js. See NOTICE.txt.
    internal sealed partial class HexSigilEffect : ExplosionParticles
    {
        internal const int Width = 168, Height = 128, OriginX = 84, OriginY = 112;
        internal const float Duration = 4.2f;
        private const double CenterY = -50, Outer = 28, Inner = 22, Start = 0.12;
        private const double GlyphStart = 1.62, Flare = 2.6, Break = 2.74;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly bool full;
        private readonly Glyph[] glyphs;
        private readonly List<(double X, double Y, double Radius, double Power, double Life, double Max)> lights =
            new List<(double, double, double, double, double, double)>(9);
        private int pen, activeGlyphs;
        private bool flared, broken;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new HexSigilEffect(timeline, Array.ConvertAll(timeline.Settings.palette,
                c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private HexSigilEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (White, palette[7], palette[6], palette[5]))
        {
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            colors = palette;
            glyphs = BuildGlyphs(timeline.Settings.seed);
        }

        private static double Smooth(double a, double b, double t)
        {
            double u = Max(0, Min(1, (t - a) / (b - a)));
            return u * u * (3 - 2 * u);
        }

        protected override void ResetEmission()
        {
            pen = activeGlyphs = 0;
            flared = broken = false;
            lights.Clear();
            fragments.Clear();
            embers.Clear();
            puffs.Clear();
        }

        protected override void Emit()
        {
            while (pen + 1 < Path.Points.Length && Path.Points[pen + 1].Time <= time) pen++;
            if (full) EmitPenParticles();
            while (activeGlyphs < glyphs.Length && time >= glyphs[activeGlyphs].Time)
            {
                var glyph = glyphs[activeGlyphs++];
                lights.Add((glyph.X, glyph.Y, 14, 0.7, 0.2, 0.2));
                if (full)
                    for (int i = 0; i < 4; i++)
                        Spawn(Kind.Spark, glyph.X, glyph.Y, random.Range(-60, 60), random.Range(-70, 20),
                            random.Range(0.1, 0.25));
            }
            if (!flared && time >= Flare)
            {
                flared = true;
                lights.Add((0, CenterY, 96, 1.4, 0.45, 0.45));
                lights.Add((0, CenterY, 44, 1, 0.14, 0.14));
                if (full)
                    for (int i = 0; i < 24; i++)
                    {
                        double angle = random.Range(0, Tau), speed = random.Range(60, 130);
                        Spawn(Kind.Spark, Cos(angle) * 13, CenterY + Sin(angle) * 13, Cos(angle) * speed,
                            Sin(angle) * speed - 30, random.Range(0.2, 0.45));
                    }
            }
            if (!broken && time >= Break)
            {
                broken = true;
                if (full) BreakStrokes();
            }
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                if ((light.Life -= Step) <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                if (full && broken) DrawSoot();
                double k = time < Break ? Smooth(0.1, 0.6, time) : 1 - Smooth(Break, Break + 0.6, time);
                if (k > 0) painter.Glow(0, CenterY, 52, colors[4], 0.3 * k);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (!broken) DrawSigil();
                double burst = (time - Flare) / 0.22, ring = (time - Flare) / 0.35;
                if (burst > 0 && burst < 1)
                    ExplosionDrawing.Sparkle(painter, 0, CenterY, 18 * (1 - burst), colors[7], colors[5], 0.9 * (1 - burst));
                if (ring > 0 && ring < 1)
                    DrawRing(0, CenterY, Outer + 3 + 12 * (1 - Pow(1 - ring, 3)), Max(1, 3 * (1 - ring)),
                        ring < 0.4 ? White : colors[ring < 0.7 ? 6 : 4]);
                if (full) DrawDebris();
                foreach (var light in lights)
                {
                    double q = light.Life / light.Max;
                    painter.Glow(light.X, light.Y, light.Radius * (0.6 + 0.4 * q), colors[light.Power > 1 ? 5 : 6],
                        light.Power * q * q);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}

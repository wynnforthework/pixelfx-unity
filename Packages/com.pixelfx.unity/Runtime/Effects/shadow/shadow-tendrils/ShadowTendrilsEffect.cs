using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/shadow-tendrils.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class ShadowTendrilsEffect : ShadowPoolEffect
    {
        internal const int Width = 208, Height = 130, OriginX = 104, OriginY = 106;
        internal const float Duration = 3.2f;
        private const double PoolRadius = 40, Open = 0.34, Shut = 2.5;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ShadowTendrilsEffect(timeline, Array.ConvertAll(timeline.Settings.palette,
                c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private ShadowTendrilsEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline, palette, new PixelPainter(Width, Height, OriginX, OriginY))
        {
            ResetEmission();
        }

        protected override void ResetEmission()
        {
            base.ResetEmission();
            // The order of creation fixes the random stream for all seven poses and later splashes.
            tendrils[0] = CreateTendril(-22, -2.5, 3, 1);
            tendrils[1] = CreateTendril(-8, -3, 0, 5);
            tendrils[2] = CreateTendril(7, -3, 5, 0);
            tendrils[3] = CreateTendril(21, -2.5, 2, 6);
            tendrils[4] = CreateTendril(-28, 2.5, 4, 3);
            tendrils[5] = CreateTendril(-1, 3, 1, 2);
            tendrils[6] = CreateTendril(27, 2.5, 6, 4);
        }

        protected override void Emit()
        {
            for (int i = 0; i < tendrils.Length; i++)
            {
                ref var t = ref tendrils[i];
                if (!t.Up && time >= t.Start)
                {
                    t.Up = true;
                    Splash(t.X, t.Y, 12, 1, 230, 0.6);
                    if (full)
                        for (int j = 0; j < 4; j++)
                            Spawn(Kind.Spark, t.X, t.Y - 2, random.Range(-80, 80), -random.Range(120, 260),
                                random.Range(0.2, 0.45));
                }
                if (!t.Down && time >= t.Retract + Sink * 0.8)
                {
                    t.Down = true;
                    Splash(t.X, t.Y, 6, 0.6, 230, 0.6);
                }
                if (full && time > t.Start + 0.2 && time < t.Retract && Chance(Step * 1.6))
                {
                    int count = BuildSpine(t);
                    var q = spine[(int)(random.Range(0.3, 0.95) * count)];
                    if (q.Y < t.Y)
                        Spawn(Kind.Star, q.X + q.Nx * q.Width, q.Y + q.Ny * q.Width, 0, -4,
                            random.Range(0.25, 0.5), colors[6], random.Range(1, 2.2));
                }
            }
            double radius = PoolWidth(PoolRadius, Open, Shut);
            if (full && radius > 8 && time < Shut - 0.4) EmitMist(radius);
            AdvancePool(radius);
        }

        private uint MoteColor()
        {
            int index = (int)random.Range(0, 4);
            return colors[index == 0 ? 7 : index == 3 ? 5 : 6];
        }

        private void EmitMist(double radius)
        {
            for (accumulator += Step * 9; accumulator > 1; accumulator--)
                Puff(random.Range(-0.8, 0.8) * radius, -random.Range(1, 4), random.Range(-8, 8),
                    -random.Range(14, 30), random.Range(0.6, 0.85), random.Range(3, 6));
            if (Chance(Step * 16))
                Spawn(Kind.Mote, random.Range(-0.8, 0.8) * radius, -2, random.Range(-8, 8), -random.Range(30, 80),
                    random.Range(0.5, 1), MoteColor(), random.Range(0.6, 1.1));
            if (Chance(Step * 5))
                Spawn(Kind.Ember, random.Range(-0.8, 0.8) * radius, -3, random.Range(-10, 10), -random.Range(20, 45),
                    random.Range(0.6, 1), colors[6]);
            if (Chance(Step * 3)) ripples.Add((random.Range(-0.7, 0.7) * radius, time, 0.6, 0.5));
            if (Chance(Step * 7))
                Spawn(Kind.Vapour, random.Range(-0.7, 0.7) * radius, -random.Range(2, 8), random.Range(-6, 6),
                    -random.Range(10, 22), random.Range(0.6, 0.9), Chance(0.5) ? colors[3] : colors[4], random.Range(3, 6));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double radius = PoolWidth(PoolRadius, Open, Shut);
                DrawPool(radius, radius / PoolRadius, 86, 0.22, 0.32 * (0.9 + 0.1 * Sin(time * 5)), 0.18);
                DrawRow(true, dim);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawRow(false, colors);
                if (full)
                {
                    DrawInk(wideSplats: true);
                    DrawParticles(painter, false);
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}

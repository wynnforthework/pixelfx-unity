using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/grasping-hands.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class GraspingHandsEffect : ExplosionParticles
    {
        internal const int Width = 200, Height = 116, OriginX = 100, OriginY = 100;
        internal const float Duration = 3.1f;
        private const double PoolRadius = 42, Open = 0.32, Shut = 2.35;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, dim;
        private readonly bool full;
        private readonly List<(double X, double Y, double Radius, double Power, double Life, double Max)> lights =
            new List<(double, double, double, double, double, double)>(12);
        private double accumulator;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GraspingHandsEffect(timeline, Array.ConvertAll(timeline.Settings.palette,
                c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private GraspingHandsEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            colors = palette;
            dim = new[] { colors[0], colors[0], colors[1], colors[1], colors[3], colors[4], colors[5], colors[6] };
            ResetEmission();
        }

        private static double Clamp(double x) => Max(0, Min(1, x));
        private static double Square(double x) => x * x;
        private static double OutCubic(double x) => 1 - Pow(1 - x, 3);
        private double PoolWidth
        {
            get
            {
                double closing = Clamp((time - Shut) / 0.45);
                return PoolRadius * OutCubic(Clamp(time / Open)) * (1 - closing * closing * closing);
            }
        }

        protected override void ResetEmission()
        {
            accumulator = 0;
            lights.Clear();
            drops.Clear();
            splats.Clear();
            ripples.Clear();
            puffs.Clear();
            // Regenerate in source order on every rewind so later emitters resume the same random stream.
            arms[0] = CreateArm(-20, -2.5, 1, 1, 2);
            arms[1] = CreateArm(17, -2.5, -1, 3, 0);
            arms[2] = CreateArm(-30, 2.5, 1, 0, 3);
            arms[3] = CreateArm(28, 2.5, -1, 2, 1);
        }

        protected override void Emit()
        {
            for (int i = 0; i < arms.Length; i++)
            {
                ref var arm = ref arms[i];
                if (!arm.Up && time >= arm.Start)
                {
                    arm.Up = true;
                    Splash(arm, 12, 1);
                }
                if (!arm.Closed && time >= arm.Start + 0.36)
                {
                    arm.Closed = true;
                    int count = Pose(arm, out _);
                    if (count > 0) Clench(ref arm, spine[count - 1]);
                }
                if (!arm.Down && time >= arm.Retract + 0.28)
                {
                    arm.Down = true;
                    Splash(arm, 8, 0.7);
                }
            }

            double radius = PoolWidth;
            if (full && radius > 8 && time < Shut - 0.4) EmitMist(radius);
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                light.Life -= Step;
                if (light.Life <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
            if (full) AdvancePool(radius);
        }

        private void Clench(ref Arm arm, Section tip)
        {
            lights.Add((tip.X, tip.Y, 22, 0.7, 0.2, 0.2));
            arm.SnapX = tip.X + tip.Dx * 4;
            arm.SnapY = tip.Y + tip.Dy * 4;
            arm.SnapTime = time;
            if (!full) return;
            for (int i = 0; i < 6; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(60, 130);
                Spawn(Kind.Spark, arm.SnapX, arm.SnapY, Cos(angle) * speed, Sin(angle) * speed - 20,
                    random.Range(0.12, 0.3));
            }
            Puff(arm.SnapX, arm.SnapY, 0, -12, 0.6, 3.5);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawPool();
                DrawArms(true, dim);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawArms(false, colors);
                foreach (var arm in arms)
                {
                    double u = (time - arm.SnapTime) / 0.22;
                    if (!arm.Closed || u >= 1) continue;
                    double r = 2 + 5 * OutCubic(u);
                    painter.Shade(arm.SnapX - r, arm.SnapY - r, arm.SnapX + r, arm.SnapY + r,
                        (arm.SnapX, arm.SnapY, r, ink: colors[u < 0.4 ? 6 : u < 0.7 ? 5 : 3]),
                        static (x, y, s) =>
                        {
                            double d = Square(x - s.SnapX) + Square(y - s.SnapY);
                            return d < Square(s.r) && d >= Square(s.r - 1) ? (s.ink, 1.0) : default;
                        });
                }
                if (full)
                {
                    DrawInk();
                    DrawParticles(painter, false);
                }
                foreach (var light in lights)
                {
                    double q = light.Life / light.Max;
                    painter.Glow(light.X, light.Y, light.Radius * (0.6 + 0.4 * q), colors[5], light.Power * q * q);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}

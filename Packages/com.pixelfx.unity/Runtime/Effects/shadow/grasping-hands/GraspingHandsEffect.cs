using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/grasping-hands.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class GraspingHandsEffect : ShadowPoolEffect
    {
        internal const int Width = 200, Height = 116, OriginX = 100, OriginY = 100;
        internal const float Duration = 3.1f;
        private const double PoolRadius = 42, Open = 0.32, Shut = 2.35;
        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new GraspingHandsEffect(timeline, Array.ConvertAll(timeline.Settings.palette,
                c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private GraspingHandsEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline, palette, new PixelPainter(Width, Height, OriginX, OriginY))
        {
            ResetEmission();
        }

        protected override void ResetEmission()
        {
            base.ResetEmission();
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
                    Splash(arm.X, arm.Y, 12, 1, 220, 0.55);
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
                    Splash(arm.X, arm.Y, 8, 0.7, 220, 0.55);
                }
            }

            double radius = PoolWidth(PoolRadius, Open, Shut);
            if (full && radius > 8 && time < Shut - 0.4) EmitMist(radius);
            AdvancePool(radius);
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
                double radius = PoolWidth(PoolRadius, Open, Shut);
                DrawPool(radius, radius / PoolRadius, 80, 0.2, 0.3, 0.16);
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
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}

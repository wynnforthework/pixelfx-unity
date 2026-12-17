using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/smoke-bomb.js and core/sim.js.
    // Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SmokeBombEffect : ExplosionParticles
    {
        internal const int Width = 260, Height = 176, OriginX = 130, OriginY = 156;
        internal const float Duration = 5;
        private const double Pop = 0.95;
        private static readonly SmokeBombCanister Start = SmokeBombCanister.Launch();
        private static readonly uint[] Grit = { Hex(0x5a4f6b), Hex(0x3e3650), Hex(0x776c88) };
        private static readonly uint FuseYellow = Hex(0xffe26b), FuseOrange = Hex(0xff8a2a);
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private SmokeBombCanister can;
        private bool popped;
        private double lightX, violetLife, whiteLife;

        private SmokeBombEffect(PixelFxTimeline timeline)
            : base(timeline.Settings.seed, default, 0, (Hex(0xfff3a6), FuseYellow, FuseOrange, Hex(0xf2561d)))
        {
            full = timeline.Quality == PixelFxQuality.Full;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new SmokeBombEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            can = Start;
            popped = false;
            lightX = violetLife = whiteLife = 0;
            ResetCloud();
        }

        protected override void Emit()
        {
            if (can.Advance(Step)) Bounce();
            if (time < Pop) BurnFuse();
            else if (!popped) Release();
            AdvanceCloud();
            if (full && time > Pop + 0.5 && time < 4.1 && Chance(4 * Step))
                Spawn(Kind.Vapour, can.X, can.Y - 3, random.Range(-3, 3), -random.Range(8, 16),
                    random.Range(0.6, 0.9), colors[4], random.Range(1.5, 2.5));
            violetLife -= Step;
            whiteLife -= Step;
        }

        // Consume the same random samples up to the kick in both qualities. Simplified
        // omits decorative particles entirely, including their per-tick simulation.
        private void SkipSamples(int count)
        {
            for (int i = 0; i < count; i++) random.Range(0, 1);
        }

        private void Bounce()
        {
            if (!full)
            {
                SkipSamples(3 * 4 + 3 * 7);
                return;
            }
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Spark, can.X, -1, random.Range(-70, 70), -random.Range(40, 110), random.Range(0.06, 0.14));
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Dust, can.X + random.Range(-2, 2), -0.5, Side() * random.Range(10, 40),
                    -random.Range(4, 14), random.Range(0.3, 0.55), Grit[2], random.Range(1.4, 2.4));
        }

        private void BurnFuse()
        {
            var tip = can.Fuse;
            double hurry = Smooth(Pop - 0.4, Pop, time);
            if (Chance((26 + 50 * hurry) * Step))
            {
                if (full) Spawn(Kind.Spark, tip.X, tip.Y, random.Range(-50, 50), -random.Range(30, 100), random.Range(0.08, 0.18));
                else SkipSamples(4);
            }
            if (Chance(8 * Step))
            {
                if (full) Spawn(Kind.Vapour, tip.X, tip.Y - 1, random.Range(-4, 4), -random.Range(10, 18),
                    random.Range(0.5, 0.8), colors[5], random.Range(1, 1.8));
                else SkipSamples(5);
            }
        }

        private void Release()
        {
            popped = true;
            lightX = can.X;
            violetLife = 0.22;
            whiteLife = 0.06;
            if (full)
            {
                for (int i = 0; i < 30; i++)
                {
                    double angle = random.Range(-PI - 0.35, 0.35), speed = random.Range(120, 300);
                    Spawn(Kind.Spark, can.X, -5, Cos(angle) * speed, Sin(angle) * speed - 40, random.Range(0.15, 0.4));
                }
                for (int i = 0; i < 26; i++)
                {
                    double u = random.Range(-1, 1), angle = -PI / 2 + u * 0.9;
                    double speed = random.Range(80, 220) * (1 - 0.35 * Abs(u));
                    Spawn(Kind.Grit, can.X + u * 4, -1, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.9, 1.6),
                        Grit[(int)random.Range(0, Grit.Length)], Chance(0.35) ? 2 : 1);
                }
            }
            else SkipSamples(30 * 4 + 26 * 6);
            can.Kick(random.Range(-25, 25), Side());
        }

        protected override void AfterParticles()
        {
            if (full) CullAndFade(-OriginX + 3, -OriginY + 3, Width - OriginX - 3, Height - OriginY - 3, 20);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double top = CloudTop();
            if (pass != PixelFxRenderPass.Front)
            {
                if (full) DrawParticles(painter, true);
                DrawCloud(true, top);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                double fade = 1 - Smooth(4.3, 4.8, time);
                if (fade > 0) can.Draw(painter, !popped, fade);
                if (!popped)
                {
                    var tip = can.Fuse;
                    painter.Dot(tip.X, tip.Y, Sin(time * 50) > 0 ? White : FuseYellow);
                    painter.Glow(tip.X, tip.Y, 6, FuseOrange, 0.45 + 0.2 * Sin(time * 37));
                }
                DrawCloud(false, top);
                if (full) DrawParticles(painter, false);
                if (popped) DrawFlash(time - Pop);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFlash(double age)
        {
            if (age < 0.067)
            {
                painter.Circle(can.X, -5, 6.5, colors[5]);
                painter.Circle(can.X, -5, 4.5, White);
            }
            if (age < 0.16)
            {
                double k = 1 - age / 0.16;
                ExplosionDrawing.Flare(painter, can.X, -5, 22 * k, k, colors[5], colors[4]);
            }
            if (age < 0.35) ExplosionDrawing.FloorLight(painter, colors[6], 50, 8, 0.5 * (1 - age / 0.35), can.X);
            // The two short lights stay at the release point while the canister recoils.
            if (violetLife > 0)
            {
                double k = violetLife / 0.22;
                painter.Glow(lightX, -9, 64 * (0.55 + 0.45 * k), colors[6], 0.75 * k * k);
            }
            if (whiteLife > 0)
            {
                double k = whiteLife / 0.06;
                painter.Glow(lightX, -5, 22 * (0.55 + 0.45 * k), White, 0.7 * k * k);
            }
        }

        private static double Smooth(double start, double end, double value)
        {
            double u = Max(0, Min(1, (value - start) / (end - start)));
            return u * u * (3 - 2 * u);
        }
    }
}

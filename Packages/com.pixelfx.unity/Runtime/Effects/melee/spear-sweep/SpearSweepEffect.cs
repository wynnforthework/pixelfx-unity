using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/spear-sweep.js and melee/_lib.js. Blade and
    // dust adapted from Sprite Fusion slash and explosion, MIT, (c) 2026 Hugo Duprez.
    internal sealed class SpearSweepEffect : ExplosionParticles
    {
        internal const int Width = 216, Height = 84, OriginX = 104, OriginY = 70;
        internal const float Duration = 1.5f;
        private const double Radius = 50, Lift = 0.19, LightLife = 0.35;
        private static readonly MeleeSlash Swing = new MeleeSlash(2, -12, Radius, 0.2, -0.04,
            PI + 0.55, -1, PI + 0.35, 19, 0, 0.13, 0.05, 0.3, lift: Lift);
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly bool full;
        private double lastU, light;
        private bool finishedSweep;

        private SpearSweepEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, new SmallExplosionEffect.Stone(Hex(PixelFxLibrary.Pack(timeline.Settings.stone))),
                0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            full = timeline.Quality == PixelFxQuality.Full;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new SpearSweepEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            lastU = light = 0;
            finishedSweep = false;
        }

        protected override void Emit()
        {
            if (!finishedSweep)
            {
                if (full)
                {
                    double head = Swing.Head(time);
                    for (double u = lastU; u < head; u += 0.09) EmitWake(u);
                    lastU = head;
                }
                if (time >= Swing.Sweep)
                {
                    finishedSweep = true;
                    light = LightLife;
                    if (full) EmitTip();
                }
            }
            if (light > 0) light -= Step;
        }

        private void EmitWake(double u)
        {
            var p = Swing.Rim(u);
            var next = Swing.Rim(u + 0.01);
            double dx = next.X - p.X, dy = next.Y - p.Y;
            double length = Sqrt(dx * dx + dy * dy);
            dx /= length;
            dy /= length;
            bool back = Swing.IsBack(u);
            double floor = back ? -3 : -1, speed = random.Range(30, 90);
            Spawn(Kind.Smoke, p.X, floor - random.Range(0, 2), dx * speed, -random.Range(4, 16),
                random.Range(0.7, 1.15), stone.Dust, random.Range(3, 5.5), random.Range(0, 0.05));
            if (Chance(0.6))
            {
                double vx = dx * random.Range(40, 120) + random.Range(-20, 20), vy = -random.Range(40, 130);
                double life = random.Range(0.6, 1);
                int shade = (int)random.Range(0, 3);
                Spawn(Kind.Grit, p.X, floor, vx, vy, life,
                    shade == 0 ? stone.Light : shade == 1 ? stone.Body : stone.Shade, Chance(0.3) ? 2 : 1);
            }
            if (Chance(0.35))
                Spawn(Kind.Mote, p.X, p.Y, dx * random.Range(40, 100), dy * 40 - random.Range(5, 20),
                    random.Range(0.2, 0.4), Chance(0.5) ? colors[4] : colors[5], 0.6,
                    flags: back ? Flags.Back : Flags.None);
        }

        private void EmitTip()
        {
            var tip = Swing.Tip;
            for (int i = 0; i < 8; i++)
            {
                double angle = Swing.TipAngle + random.Range(-0.5, 0.3), speed = random.Range(120, 260);
                Spawn(Kind.Spark, tip.X, tip.Y, Cos(angle) * speed, Sin(angle) * speed - 40, random.Range(0.12, 0.3));
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Smoke, tip.X + random.Range(-6, 4), -random.Range(1, 4),
                    random.Range(30, 90), -random.Range(4, 14), random.Range(0.9, 1.25),
                    stone.Dust, random.Range(4.5, 7), random.Range(0, 0.08), Flags.Big);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                Swing.Draw(painter, colors, time, back: true);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                Swing.Draw(painter, colors, time, back: false);
                DrawTip();
                if (full) DrawParticles(painter, false);
                if (light > 0)
                {
                    double k = light / LightLife;
                    painter.Glow(Swing.Tip.X, Swing.Tip.Y - 4, 50 * (0.55 + 0.45 * k), colors[3], 0.5 * k * k);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawTip()
        {
            double age = time - Swing.Sweep * 0.6;
            if (age > 0 && age < 0.24)
            {
                double b = Min(1, age / 0.05) - 1;
                double arm = 9 * (1 + 2.70158 * Pow(b, 3) + 1.70158 * Pow(b, 2)) * (1 - age / 0.24);
                ExplosionDrawing.Sparkle(painter, Swing.Tip.X, Swing.Tip.Y, arm, colors[5], colors[3], 0.55);
            }
            double life = Swing.Sweep + 0.12;
            if (time >= life) return;
            var edge = Swing.Project(Swing.Head(time), Radius - 5, Lift * 5);
            painter.Glow(edge.X, edge.Y, 36, colors[3], 0.45 * (1 - time / life));
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/sword-slash.js. Crescent, echo, trail, glint
    // and sparks adapted from Sprite Fusion slash, MIT, (c) 2026 Hugo Duprez.
    internal sealed class SwordSlashEffect : ExplosionParticles
    {
        internal const int Width = 136, Height = 104, OriginX = 44, OriginY = 92;
        internal const float Duration = 0.75f, MinRadius = 24, MaxRadius = 52, DefaultRadius = 42;
        private const double First = -2.55, Span = 3.5, Sweep = 0.06;
        private readonly PixelPainter painter;
        private readonly MeleeSlash blade, echo;
        private readonly uint[] colors, echoColors;
        private readonly bool full;
        private bool landed;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var painter = new PixelPainter(Width, Height, OriginX, OriginY);
            var effect = new SwordSlashEffect(timeline, painter);
            return (pixels, _, sample, _) =>
            {
                painter.Clear();
                effect.Draw(sample);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false, roundRgb: true);
            };
        }

        internal SwordSlashEffect(PixelFxTimeline timeline, PixelPainter painter)
            : this(timeline, painter, Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)))) { }

        private SwordSlashEffect(PixelFxTimeline timeline, PixelPainter painter, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            this.painter = painter;
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            echoColors = new uint[6];
            Array.Copy(colors, echoColors, echoColors.Length);
            double radius = timeline.Settings.radius;
            blade = new MeleeSlash(6, -26, radius, 0.6, -0.38, First, 1, Span,
                12, 0, Sweep, 0.06, 0.24, tipStep: 0.05);
            echo = new MeleeSlash(6, -26, radius * (33.0 / 42), 0.6, -0.38, First + Span * 0.1, 1,
                Span * 0.9 - 0.15, radius * (4.5 / 42), 0.017, Sweep, 0.03, 0.2);
        }

        protected override void ResetEmission() => landed = false;

        protected override void Emit()
        {
            if (!full || landed || time < Sweep) return;
            landed = true;
            for (int i = 0; i < 10; i++)
            {
                double a = blade.TipAngle + random.Range(-0.5, 0.5), speed = random.Range(150, 400);
                Spawn(Kind.Spark, blade.Tip.X, blade.Tip.Y, Cos(a) * speed, Sin(a) * speed, random.Range(0.12, 0.35));
            }
            for (int i = 0; i < 16; i++)
            {
                var p = blade.Rim(Span * random.Range(0.3, 1));
                double dx = p.X - blade.X, dy = p.Y - blade.Y;
                double length = Sqrt(dx * dx + dy * dy), speed = random.Range(30, 100);
                Spawn(Kind.Mote, p.X, p.Y, dx / length * speed, dy / length * speed - 10,
                    random.Range(0.25, 0.55), Chance(0.5) ? colors[4] : colors[5], 0.6);
            }
        }

        internal void Draw(double sample)
        {
            Advance(sample);
            DrawArc(echo, echoColors);
            DrawArc(blade, colors);
            double age = time - Sweep * 0.6;
            if (age > 0 && age < 0.22)
            {
                double b = Min(1, age / 0.05) - 1;
                double arm = 9 * (1 + 2.70158 * Pow(b, 3) + 1.70158 * Pow(b, 2)) * (1 - age / 0.22);
                ExplosionDrawing.Sparkle(painter, blade.Tip.X, blade.Tip.Y, arm, colors[5], colors[3], 0.6);
            }
            if (time < 0.3)
            {
                var head = blade.Project(blade.Head(time), blade.Radius - 4, 0);
                painter.Glow(head.X, head.Y, 40, colors[3], 0.5 * (1 - time / 0.3));
            }
            if (full) DrawParticles(painter);
        }

        private void DrawArc(MeleeSlash arc, uint[] ramp)
        {
            var (tail, fade) = arc.DrawCrescent(painter, ramp, time, minSpan: 0.02);
            if (tail <= 0.02 || fade <= 0) return;
            // Sword Slash spaces dots by the full rim length and uses the second shade.
            double step = 0.6 / (arc.Span * arc.Radius);
            for (double k = 0; k <= tail; k += step)
            {
                var p = arc.Project(arc.Span * k, arc.Radius - 0.5, 0);
                painter.Dot(p.X, p.Y, ramp[1], fade * (0.4 + 0.6 * k));
            }
        }
    }
}

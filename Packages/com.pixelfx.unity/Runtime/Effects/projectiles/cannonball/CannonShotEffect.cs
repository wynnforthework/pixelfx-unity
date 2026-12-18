using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/cannonball.js. Muzzle flash, sparks and smoke
    // adapted from Sprite Fusion VFX, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CannonShotEffect : ExplosionParticles
    {
        internal const int Width = 208, Height = 116, OriginX = 48, OriginY = 102;
        internal const float Duration = 3.8f, DefaultHeight = 12, MinHeight = 8, MaxHeight = 24;
        private const double Angle = -0.32, Right = Width - OriginX - 3, Top = 3 - OriginY;
        private static readonly double Cosine = Cos(Angle), Sine = Sin(Angle), VelocityX = Cosine * 330;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly double muzzleY;
        private readonly uint[] fire, iron;
        private readonly double[] jitter = new double[16];
        private readonly GunSmoke smoke;
        private double x, y, vy, wisp, flashLife, lightLife;
        private bool exited;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var fire = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            return new CannonShotEffect(timeline, fire).Render;
        }

        private CannonShotEffect(PixelFxTimeline timeline, uint[] fire)
            : base(timeline.Settings.seed, default, 0, (fire[7], fire[6], fire[4], fire[3]))
        {
            this.fire = fire;
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            muzzleY = -settings.height;
            iron = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                smoke = new GunSmoke(fire, Array.ConvertAll(settings.cloudPalette, c => Hex(PixelFxLibrary.Pack(c))));
            ResetEmission();
        }

        protected override void ResetEmission()
        {
            x = 4;
            y = muzzleY;
            vy = Sine * 330;
            exited = false;
            wisp = 0;
            lightLife = 0.35;
            flashLife = 0.08;
            for (int i = 0; i < jitter.Length; i++) jitter[i] = random.Range(0, 1);
            if (smoke == null) return;

            for (int i = 0; i < 32; i++)
            {
                bool fast = i < 22;
                double spread = fast ? 0.45 : 0.3;
                double a = Angle + random.Range(-spread, spread);
                double speed = fast ? random.Range(140, 380) : random.Range(70, 170);
                Spawn(Kind.Spark, 6, muzzleY, Cos(a) * speed, Sin(a) * speed,
                    fast ? random.Range(0.1, 0.4) : random.Range(0.5, 0.9));
            }
            for (int i = 0; i < 8; i++)
            {
                double a = Angle + random.Range(-0.5, 0.3), speed = random.Range(40, 110);
                Spawn(Kind.Ember, 8, muzzleY, Cos(a) * speed, Sin(a) * speed, random.Range(0.7, 1.4), fire[5], 2);
            }
            smoke.Reset(ref random, muzzleY);
        }

        protected override void Emit()
        {
            lightLife -= Step;
            flashLife -= Step;
            if (!exited)
            {
                double previousX = x, previousY = y;
                vy += 260 * Step;
                x += VelocityX * Step;
                y += vy * Step;
                if (smoke != null)
                {
                    // Carry the unspent distance across ticks. Each two pixels of flight
                    // place one wisp at a seeded point along the segment.
                    double dx = x - previousX, dy = y - previousY;
                    wisp += Sqrt(dx * dx + dy * dy) / 2;
                    for (; wisp > 1; wisp--)
                    {
                        double f = random.Range(0, 1), at = previousX + dx * f;
                        if (at > 24 && at < Right - 8 && time < 0.6)
                            smoke.AddTrail(ref random, at - 3, previousY + dy * f, vy, time);
                    }
                }
                exited = x > Right || y < Top;
            }
            smoke?.Advance(time);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            Advance(sample);
            painter.Clear();
            double pop = Exp(-(time + 0.008) / 0.06);
            if (smoke != null)
            {
                smoke.Draw(painter, pop);
                DrawParticles(painter);
            }
            if (!exited)
            {
                painter.Circle(x, y, 3.2, iron[0]);
                painter.Circle(x, y, 2.6, iron[1]);
                painter.Circle(x - 0.7, y - 0.7, 1.8, iron[2]);
                painter.Dot(x - 1, y - 1.5, iron[3]);
                painter.Dot(x - 2, y - 1, iron[3]);
                painter.Dot(x + 1.5, y + 1, time < 0.3 ? fire[5] : iron[2]);
                painter.Glow(x, y, 6, fire[4], 0.45 * Max(0, 1 - time / 0.5));
            }
            if (time < 0.1) DrawFlash(time < 1.0 / 30 ? 1 : time < 2.0 / 30 ? 2 : 3);
            DrawLight(12, muzzleY - 2, 44, Hex(0xffb060), 1, lightLife / 0.35);
            DrawLight(6, muzzleY, 18, White, 0.9, flashLife / 0.08);
            painter.Glow(14, 0, 22, fire[4], 0.25 * pop);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawLight(double cx, double cy, double radius, uint color, double power, double k)
        {
            if (k > 0) painter.Glow(cx, cy, radius * (0.55 + 0.45 * k), color, power * k * k);
        }
    }
}

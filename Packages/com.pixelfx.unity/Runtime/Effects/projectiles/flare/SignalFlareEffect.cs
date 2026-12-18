using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/flare.js. Spark, star and light recipes
    // adapted from Sprite Fusion VFX, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SignalFlareEffect : ExplosionParticles
    {
        internal const int Width = 152, Height = 232, OriginX = 76, OriginY = 226;
        internal const float Duration = 5, DefaultHeight = 150, MinHeight = 80, MaxHeight = 180;
        private const double Rise = 0.85, Burn = 3.1;
        private static readonly double ApexX = Sin(Rise * 3) * 2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] fire;
        private readonly double height;
        private readonly FlareSmoke smoke;
        private double trail, drip, launchLife, burstLife, flashLife, burstX, burstY;
        private bool burst;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var fire = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            return new SignalFlareEffect(timeline, fire).Render;
        }

        private SignalFlareEffect(PixelFxTimeline timeline, uint[] fire)
            : base(timeline.Settings.seed, default, 0, (White, fire[6], fire[4], fire[2]))
        {
            this.fire = fire;
            var settings = timeline.Settings;
            height = settings.height;
            painter.LightStrength = settings.glow;
            if (timeline.Quality == PixelFxQuality.Full)
                smoke = new FlareSmoke(fire, Array.ConvertAll(settings.cloudPalette, c => Hex(PixelFxLibrary.Pack(c))));
            ResetEmission();
        }

        private (double X, double Y) Position(double t)
        {
            if (t < Rise)
            {
                double k = t / Rise;
                return (Sin(t * 3) * 2 * k, -height * (1 - Pow(1 - k, 3)));
            }
            double u = t - Rise;
            return (ApexX + Sin(u * 1.6) * 3, -height + u * 9 + Sin(u * 2.3) * 1.5);
        }

        private static double Fade(double k, double start)
        {
            double u = Clamp((k - start) / (1 - start), 0, 1);
            return 1 - u * u * (3 - 2 * u);
        }

        protected override void ResetEmission()
        {
            burst = false;
            launchLife = 0.25;
            trail = drip = burstLife = flashLife = 0;
            smoke?.Launch(ref random);
        }

        protected override void Emit()
        {
            if (time < Rise)
            {
                if (smoke != null)
                {
                    var (x, y) = Position(time);
                    var (px, py) = Position(Max(0, time - Step));
                    double dx = x - px, dy = y - py;
                    // Space the smoke along the path, even as the flare slows near its apex.
                    for (trail += Sqrt(dx * dx + dy * dy) / 1.5; trail > 1; trail--)
                        smoke.Trail(ref random, x, y);
                    if (Chance(0.5))
                        Spawn(Kind.Spark, x, y + 3, random.Range(-40, 40), random.Range(20, 90), random.Range(0.2, 0.45));
                }
            }
            else if (!burst)
            {
                burst = true;
                (burstX, burstY) = Position(time);
                burstLife = 0.5;
                flashLife = 0.12;
                if (smoke != null)
                {
                    for (int i = 0; i < 30; i++)
                    {
                        double angle = random.Range(0, Tau), speed = random.Range(70, 190);
                        Spawn(Kind.Spark, burstX, burstY, Cos(angle) * speed, Sin(angle) * speed - 30, random.Range(0.25, 0.7));
                    }
                    smoke.Burst(ref random, burstX, burstY);
                }
            }
            else if (time < Rise + Burn && smoke != null)
            {
                var (x, y) = Position(time);
                double k = (time - Rise) / Burn, power = Fade(k, 0.75);
                for (drip += Step * 26 * power; drip > 1; drip--)
                    Spawn(Kind.Spark, x + random.Range(-1.5, 1.5), y + 2,
                        random.Range(-30, 30), random.Range(10, 60), random.Range(0.35, 0.8));
                if (Chance(Step * 18 * power)) smoke.Plume(ref random, x, y, k);
            }
            smoke?.Advance(time);
            launchLife -= Step;
            burstLife -= Step;
            flashLife -= Step;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            Advance(sample);
            painter.Clear();
            var (x, y) = Position(time);
            double k = (time - Rise) / Burn;
            if (smoke != null)
            {
                smoke.Draw(painter, x, y, time > Rise ? Fade(k, 0.75) : 0);
                DrawParticles(painter);
            }
            if (time < Rise)
            {
                painter.Line(x, y + 1, x, y + 5, fire, static (u, colors) => (colors[u < 0.3 ? 6 : u < 0.7 ? 4 : 3], 1));
                painter.Dot(x, y, White);
                painter.Dot(x, y - 1, fire[6]);
                painter.Glow(x, y, 14, fire[4], 0.6);
                painter.Glow(x, y, 4, White, 0.4);
            }
            else if (time < Rise + Burn) DrawStar(x, y, k);

            Light(0, -3, 26, fire[4], 0.8, launchLife / 0.25);
            Light(burstX, burstY, 64, fire[4], 0.9, burstLife / 0.5);
            Light(burstX, burstY, 24, White, 0.8, flashLife / 0.12);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Light(double x, double y, double radius, uint ink, double power, double k)
        {
            if (k > 0) painter.Glow(x, y, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }

        private void DrawStar(double x, double y, double k)
        {
            double age = time - Rise;
            if (age < 0.25)
            {
                double e = age / 0.25;
                ExplosionDrawing.Flare(painter, x, y, 22 * (1 - e) + 3, 1 - e, fire[6], fire[5]);
                if (e < 0.25) painter.Circle(x, y, 5 * (1 - e * 3) + 1, White);
            }
            int frame = (int)Floor(time * 30);
            double flicker = 0.8 + 0.2 * PixelFxRandom.At(frame, 3) + 0.08 * Sin(age * 19);
            double die = Fade(k, 0.78), radius = (2 + 0.6 * flicker) * (0.4 + 0.6 * die);
            painter.Circle(x, y, radius + 1.2, fire[3]);
            painter.Circle(x, y, radius, die > 0.4 ? fire[5] : fire[4]);
            if (die > 0.25) painter.Circle(x - 0.3, y - 0.3, radius * 0.55, die > 0.6 ? White : fire[6]);
            if (die > 0.15 && PixelFxRandom.At(frame, 9) > 0.15)
                ExplosionDrawing.Sparkle(painter, x, y, (5 + 3 * flicker) * die, fire[6], fire[4], 0.5 * die);
            painter.Glow(x, y, 70 * (0.6 + 0.4 * die), fire[3], 0.55 * flicker * die);
            painter.Glow(x, y, 22, fire[4], 0.5 * flicker * die);
            painter.Glow(x, y, 6, White, 0.35 * die);
        }
    }
}

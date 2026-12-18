using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/homing-missile.js and _lib.js.
    // Blast adapted from Sprite Fusion explosion, MIT, (c) 2026 Hugo Duprez.
    internal sealed partial class HomingMissileEffect : ExplosionParticles
    {
        internal const int Width = 248, Height = 140, OriginX = 160, OriginY = 120;
        internal const float Duration = 3.8f;
        private const double Flight = 1.15;
        private static readonly string[] Body = { "ff..........", ".fhhhhhhhre.", "nmmmmmmmmrrw", ".fsssssssrd.", "ff.........." };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] fire, metal, flame;
        private readonly MissileSmoke smoke;
        private double trail, launchLife, burstLife, flashLife;
        private bool hit;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            var fire = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            return new HomingMissileEffect(settings, fire, timeline.Quality == PixelFxQuality.Full).Render;
        }

        private HomingMissileEffect(PixelFxSettings settings, uint[] fire, bool full)
            : base(settings.seed, new SmallExplosionEffect.Stone(Hex(PixelFxLibrary.Pack(settings.stone))),
                full ? 16 : 0, (fire[7], fire[6], fire[4], fire[3]))
        {
            this.fire = fire;
            painter.LightStrength = settings.glow;
            metal = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (full)
            {
                flame = (uint[])fire.Clone();
                Array.Reverse(flame);
                smoke = new MissileSmoke(fire, Array.ConvertAll(settings.cloudPalette, c => Hex(PixelFxLibrary.Pack(c))));
            }
            ResetEmission();
        }

        // The cubic ends at the target's feet. Its tangent orients the missile and jet.
        private static (double X, double Y, double Heading) Path(double t)
        {
            double u = Pow(Clamp(t / Flight, 0, 1), 1.45), v = 1 - u;
            double a = v * v * v, b = 3 * v * v * u, c = 3 * v * u * u;
            double dx = 3 * v * v * 16 + 6 * v * u * 84 + 3 * u * u * 30;
            double dy = -3 * v * v * 88 - 6 * v * u * 10 + 3 * u * u * 120;
            return (-130 * a - 114 * b - 30 * c, -22 * a - 110 * b - 120 * c, Atan2(dy, dx));
        }

        protected override void ResetEmission()
        {
            hit = false;
            trail = burstLife = flashLife = 0;
            launchLife = 0.25;
            smoke?.Launch(ref random);
        }

        protected override void Emit()
        {
            if (time < Flight)
            {
                if (smoke != null) EmitTrail();
            }
            else if (!hit)
            {
                hit = true;
                burstLife = 0.8;
                flashLife = 0.1;
                if (smoke != null) Blast();
            }
            smoke?.Advance(time);
            launchLife -= Step;
            burstLife -= Step;
            flashLife -= Step;
        }

        private void EmitTrail()
        {
            var (x, y, heading) = Path(time);
            var (px, py, _) = Path(time - Step);
            double dx = x - px, dy = y - py, cx = Cos(heading), cy = Sin(heading);
            double distance = Sqrt(dx * dx + dy * dy) / 1.5;
            // Interpolate births along fast steps so the smoke stays evenly spaced.
            for (trail += distance; trail > 1; trail--)
            {
                double fraction = (trail - 1) / Max(1e-6, distance);
                smoke.Trail(ref random, x - dx * fraction, y - dy * fraction, cx, cy);
            }
            if (!Chance(0.35)) return;
            double angle = heading + PI + random.Range(-0.5, 0.5), speed = random.Range(40, 140);
            Spawn(Kind.Spark, x - cx * 7, y - cy * 7, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.15, 0.35));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            // The rear surface only needs the impact clock, never a second particle simulation.
            if (pass != PixelFxRenderPass.Back) Advance(sample);
            double age = (pass == PixelFxRenderPass.Back ? sample : time) - Flight;
            if (pass != PixelFxRenderPass.Front && age > 0)
            {
                Scorch(age);
                Wave(age, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                smoke?.Draw(painter);
                if (hit) Wave(age, false);
                if (smoke != null)
                {
                    DrawRocks(painter);
                    DrawParticles(painter, inlineFire: flame);
                }
                if (!hit) Missile();
                else Flash(age);
                Light(-130, -22, 30, fire[4], 0.7, launchLife / 0.25);
                Light(0, -8, 52, Hex(0xffb060), 0.8, burstLife / 0.8);
                Light(0, -8, 30, White, 0.75, flashLife / 0.1);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Light(double x, double y, double radius, uint color, double power, double k)
        {
            if (k > 0) painter.Glow(x, y, radius * (0.55 + 0.45 * k), color, power * k * k);
        }

        private void Missile()
        {
            var (x, y, angle) = Path(time);
            double cx = Cos(angle), cy = Sin(angle);
            double length = 5 + 3 * PixelFxRandom.At((int)Floor(time * 30), 7);
            for (double d = 0; d <= length; d += 0.5)
            {
                double k = d / length, px = x - cx * (6.5 + d), py = y - cy * (6.5 + d);
                painter.Dot(px, py, k < 0.3 ? White : k < 0.6 ? fire[6] : fire[4]);
                if (k < 0.5) painter.Dot(px - cy * 0.8, py + cx * 0.8, fire[5]);
            }
            painter.Shade(x - 7.5, y - 7.5, x + 7.5, y + 7.5, (x, y, cx, cy, fire, metal),
                static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y;
                    int i = (int)Floor(dx * s.cx + dy * s.cy + 6);
                    int j = (int)Floor(-dx * s.cy + dy * s.cx + 2.5);
                    if ((uint)i >= 12 || (uint)j >= 5) return default;
                    uint ink = Body[j][i] switch
                    {
                        'n' => s.metal[0], 'f' or 's' => s.metal[1], 'm' => s.metal[3], 'h' => s.metal[4],
                        'r' => s.fire[2], 'e' => s.fire[3], 'd' => s.fire[1], 'w' => White, _ => 0u,
                    };
                    return (ink, 1);
                });
            painter.Glow(x - cx * 8, y - cy * 8, 18, fire[4], 0.5);
            painter.Glow(x - cx * 7, y - cy * 7, 6, fire[7], 0.5);
        }
    }
}

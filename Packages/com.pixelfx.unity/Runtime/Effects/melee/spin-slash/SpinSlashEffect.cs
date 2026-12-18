using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/spin-slash.js and melee/_lib.js. Blade, trace,
    // glints and sparks adapted from Sprite Fusion slash, MIT, (c) 2026 Hugo Duprez.
    internal sealed class SpinSlashEffect : ExplosionParticles
    {
        internal const int Width = 208, Height = 104, OriginX = 104, OriginY = 84;
        internal const float Duration = 0.8f, MinRadius = 24, MaxRadius = 64, DefaultRadius = 46;
        private const double Sweep = 0.17, Flare = 0.3, LightLife = 0.4;
        private const double CenterY = -17, Squash = 0.27, Rotation = -0.1, Lift = 0.15;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly MeleeSlash blade, echo;
        private readonly uint[] colors, dim;
        private readonly double radius;
        private readonly bool full;
        private double lastU, light;
        private bool closed;

        private SpinSlashEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            dim = new[] { colors[0], colors[0], colors[1], colors[2], colors[3], colors[4], colors[5] };
            radius = timeline.Settings.radius;
            blade = new MeleeSlash(0, CenterY, radius, Squash, Rotation, 0.5, -1, Tau, 16, 0, Sweep, 0, 0, Lift);
            echo = new MeleeSlash(0, CenterY, radius * 0.8, Squash, Rotation, 0.5, -1, Tau, 5, 0.025, Sweep, 0, 0, 0.1);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new SpinSlashEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        // Measured in radians. The inverse gives every point on the band its own cooling time.
        private static double Turn(double t) => Tau * (1 - Pow(1 - Clamp(t / Sweep, 0, 1), 1.6));
        private static double PassedAt(double u) => Sweep * (1 - Pow(1 - Clamp(u / Tau, 0, 1), 1 / 1.6));

        protected override void ResetEmission()
        {
            lastU = light = 0;
            closed = false;
        }

        protected override void Emit()
        {
            if (time < Sweep)
            {
                if (!full) return;
                double head = Turn(time);
                for (double u = lastU; u < head; u += 0.3)
                {
                    var p = Travel(u);
                    double y = p.Y - CenterY, distance = Sqrt(p.X * p.X + y * y), speed = random.Range(40, 120);
                    Spawn(Kind.Mote, p.X, p.Y, p.Dx * speed + p.X / distance * speed * 0.35,
                        p.Dy * speed * 0.6 - random.Range(5, 30), random.Range(0.22, 0.45),
                        Chance(0.5) ? colors[4] : colors[5], 0.55, flags: Layer(u));
                }
                lastU = head;
            }
            else if (!closed)
            {
                closed = true;
                light = LightLife;
                if (full) Burst();
            }
            if (light > 0) light -= Step;
        }

        private Flags Layer(double u) => blade.IsBack(u) ? Flags.Back : Flags.None;

        private (double X, double Y, double Dx, double Dy) Travel(double u)
        {
            var p = blade.Rim(u);
            var next = blade.Rim(u + 0.01);
            double dx = next.X - p.X, dy = next.Y - p.Y, length = Sqrt(dx * dx + dy * dy);
            return (p.X, p.Y, dx / length, dy / length);
        }

        private void Burst()
        {
            var tip = Travel(Tau);
            double tangent = Atan2(tip.Dy, tip.Dx);
            for (int i = 0; i < 9; i++)
            {
                double a = tangent + random.Range(-0.45, 0.35), speed = random.Range(160, 360);
                Spawn(Kind.Spark, tip.X, tip.Y, Cos(a) * speed, Sin(a) * speed - random.Range(20, 70),
                    random.Range(0.14, 0.36));
            }
            for (int i = 0; i < 16; i++)
            {
                double u = random.Range(0, Tau);
                var p = Travel(u);
                double speed = random.Range(110, 260);
                Spawn(Kind.Spark, p.X, p.Y, p.Dx * speed, p.Dy * speed - random.Range(20, 80),
                    random.Range(0.12, 0.32), flags: Layer(u));
            }
            for (int i = 0; i < 6; i++)
            {
                double u = random.Range(0, Tau), offset = random.Range(-1, 3);
                var p = blade.Project(u, radius + offset, -Lift * offset);
                Spawn(Kind.Star, p.X, p.Y, 0, -random.Range(2, 8), random.Range(0.25, 0.5),
                    Chance(0.5) ? colors[5] : White, random.Range(1.2, 2.6), random.Range(0.04, 0.16), Layer(u));
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawRing(true, dim);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawRing(false, colors);
                DrawTip();
                if (full) DrawParticles(painter, false);
                if (light > 0)
                {
                    double k = light / LightLife;
                    painter.Glow(0, CenterY + 4, 90 * (0.55 + 0.45 * k), colors[3], 0.4 * k * k);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawRing(bool back, uint[] ramp)
        {
            DrawBand(echo, radius * 0.8, 5, back, ramp);
            DrawBand(blade, radius, 16, back, ramp);
            if (time < Sweep + 0.04)
            {
                double head = Turn(time);
                for (double u = 0; u <= head; u += 0.35)
                {
                    if (blade.IsBack(u) != back) continue;
                    var p = blade.Project(u, radius - 5, Lift * 5);
                    painter.Glow(p.X, p.Y, 14, colors[3], (back ? 0.2 : 0.3) * Exp(-(time - PassedAt(u)) / 0.08));
                }
            }
            if (time < Sweep) return;
            double f = (time - Sweep) / Flare;
            if (f < 1) DrawFlare(f, back, ramp);
            double fade = 1 - Clamp((time - Sweep - 0.06) / 0.4, 0, 1);
            if (fade <= 0) return;
            for (double u = 0; u <= Tau; u += 0.6 / (radius - 0.5))
            {
                if (blade.IsBack(u) != back) continue;
                var p = blade.Project(u, radius - 0.5, Lift * 0.5);
                double noise = PixelFxRandom.At((int)Floor(u * 30), 5);
                painter.Dot(p.X, p.Y, ramp[4], Clamp(fade * 1.5 - noise * 0.8, 0, 1) * 0.95);
            }
        }

        private void DrawBand(MeleeSlash swing, double r, double width, bool back, uint[] ramp)
        {
            double elapsed = time - swing.Start, head = Turn(elapsed);
            if (head < 0.02 || elapsed > Sweep + 0.02) return;
            double extent = r * (Squash + Abs(Rotation)) + width * Lift + 1;
            painter.Shade(-r, CenterY - extent, r, CenterY + extent,
                (swing, r, width, back, ramp, elapsed, head, rim: swing == blade), static (x, y, s) =>
                {
                    var (distance, u) = s.swing.Unproject(x, y);
                    double depth = s.r - distance;
                    if (depth < 0 || depth > s.width || u > s.head || s.swing.IsBack(u) != s.back) return default;
                    double age = s.elapsed - PassedAt(u);
                    double w = s.width * Sqrt(Clamp((s.head - u) / 0.85, 0, 1)) *
                        (0.3 + 0.7 * Exp(-age / 0.075)) * Pow(Clamp(u / 1.3, 0, 1), 0.7);
                    if (w < 0.45 || depth > w) return default;
                    double q = depth / w;
                    int shade = s.rim && q < 0.26 && age < 0.06 ? 0 :
                        Round(q * 6 * 0.7 + age * 13 + (s.rim ? 0.4 : 1.4));
                    return (s.ramp[6 - Clamp(shade, 0, 6)], Min(1, u / 1.1 + 0.2));
                });
        }

        private void DrawFlare(double f, bool back, uint[] ramp)
        {
            double r = radius + 6 * (1 - Pow(1 - f, 3));
            bool flash = f < 0.13;
            double width = flash ? 9 : Max(1, 6 * Pow(1 - f, 1.5) + 0.5);
            int shade = f < 0.3 ? 5 : f < 0.55 ? 4 : 3;
            double extent = r * (Squash + Abs(Rotation)) + width * Lift + 1;
            painter.Shade(-r, CenterY - extent, r, CenterY + extent,
                (blade, r, width, back, ramp, f, flash, shade), static (x, y, s) =>
                {
                    var (distance, u) = s.blade.Unproject(x, y, s.r);
                    double q = (s.r - distance) / s.width;
                    if (q < 0 || q > 1 || s.blade.IsBack(u) != s.back) return default;
                    uint ink = s.flash ? (q < 0.6 ? White : s.ramp[5]) : s.ramp[q < 0.45 ? s.shade : s.shade - 1];
                    return (ink, s.f < 0.4 ? 1 : 1.3 - s.f);
                });
            for (double u = 0; u <= Tau; u += 0.35)
            {
                if (blade.IsBack(u) != back) continue;
                var p = blade.Project(u, r - 2, Lift * 2);
                painter.Glow(p.X, p.Y, 14, colors[4], 0.32 * (1 - f) * (1 - f));
            }
        }

        private void DrawTip()
        {
            if (time < 0.06)
            {
                var start = blade.Project(0, radius - 3, Lift * 3);
                ExplosionDrawing.Sparkle(painter, start.X, start.Y, 7 * (1 - time / 0.06), colors[5], colors[3], 0.5);
            }
            double age = time - Sweep * 0.85;
            if (age > 0 && age < 0.24)
            {
                var tip = blade.Project(Tau, radius - 3, Lift * 3);
                double b = Min(1, age / 0.05) - 1;
                double arm = 10 * (1 + 2.70158 * Pow(b, 3) + 1.70158 * Pow(b, 2)) * (1 - age / 0.24);
                ExplosionDrawing.Sparkle(painter, tip.X, tip.Y, arm, colors[5], colors[3], 0.6);
            }
            if (time >= Sweep + 0.05) return;
            double u = Turn(time), t = Clamp((time - (Sweep - 0.04)) / 0.09, 0, 1);
            var edge = blade.Project(u, radius - 5, Lift * 5);
            bool far = blade.IsBack(u);
            painter.Glow(edge.X, edge.Y, far ? 26 : 38, colors[3], (far ? 0.3 : 0.5) * (1 - t * t * (3 - 2 * t)));
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/magic-missile.js. Motes, stars and flare
    // adapted from Sprite Fusion energy, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class MagicMissileEffect : ExplosionParticles
    {
        internal const int Width = 208, Height = 112, OriginX = 24, OriginY = 104;
        internal const float Duration = 1.9f, DefaultHeight = 26, MinHeight = 18, MaxHeight = 52;
        internal const float DefaultReach = 112, MinReach = 32, MaxReach = 132;
        private const double Charge = 0.2, Flight = 0.62, Impact = Charge + Flight, TrailLife = 0.32;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly double y, reach;
        private readonly bool full;
        private readonly (double X, double Y, double Time)[] trail =
            new (double, double, double)[(int)(Flight / Step) + 1];
        private int count;
        private bool burst;
        private double lightLife, flashLife;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            return new MagicMissileEffect(timeline, colors).Render;
        }

        private MagicMissileEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (White, colors[6], colors[5], colors[4]))
        {
            this.colors = colors;
            y = -timeline.Settings.height;
            reach = timeline.Settings.reach;
            painter.LightStrength = timeline.Settings.glow;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        protected override void ResetEmission()
        {
            count = 0;
            burst = false;
            lightLife = flashLife = 0;
        }

        private (double X, double Y) Position(double u)
        {
            double wave = Sin(u * PI);
            return (reach * (1 - Cos(PI * u)) / 2 + wave * 6, y + Sin(u * Tau * 1.5) * 9 * wave);
        }

        private uint Pick(uint a, uint b, uint c)
        {
            int index = (int)random.Range(0, 3);
            return index == 0 ? a : index == 1 ? b : c;
        }

        protected override void Emit()
        {
            if (time < Charge)
            {
                if (full && Chance(0.8))
                {
                    double angle = random.Range(0, Tau), d = random.Range(12, 26), speed = d / 0.14;
                    double cx = Cos(angle), cy = Sin(angle);
                    Spawn(Kind.Mote, cx * d, y + cy * d, -cx * speed - cy * speed * 0.5,
                        -cy * speed + cx * speed * 0.5, 0.14, Pick(colors[5], colors[6], White), 0.8);
                }
            }
            else if (time < Impact)
            {
                var (x, py) = Position((time - Charge) / Flight);
                trail[count++] = (x, py, time);
                if (full && Chance(0.6))
                    Spawn(Kind.Mote, x, py, random.Range(-50, 50), random.Range(-50, 50),
                        random.Range(0.2, 0.4), Pick(colors[4], colors[5], colors[6]), 0.7);
                if (full && Chance(0.25))
                    Spawn(Kind.Star, x + random.Range(-3, 3), py + random.Range(-3, 3),
                        random.Range(-10, 10), random.Range(-10, 10), random.Range(0.25, 0.5), colors[6], random.Range(0.6, 1.6));
            }
            else if (!burst)
            {
                burst = true;
                lightLife = 0.55;
                flashLife = 0.12;
                if (full) EmitBurst();
            }
            lightLife -= Step;
            flashLife -= Step;
        }

        private void EmitBurst()
        {
            for (int i = 0; i < 26; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(60, 150) * (1 - 0.65 * Max(0, Sin(a)));
                Spawn(i % 3 == 0 ? Kind.Star : Kind.Mote, reach, y, Cos(a) * speed, Sin(a) * speed,
                    random.Range(0.25, 0.45), Pick(colors[5], colors[6], White), random.Range(0.8, 1.8));
            }
            for (int i = 0; i < 18; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(110, 240) * (1 - 0.5 * Max(0, Sin(a)));
                Spawn(Kind.Spark, reach, y, Cos(a) * speed, Sin(a) * speed - 30, random.Range(0.12, 0.3));
            }
            for (int i = 0; i < 14; i++)
            {
                double a = random.Range(0, Tau), d = random.Range(4, 22);
                Spawn(Kind.Star, reach + Cos(a) * d, y + Sin(a) * d * 0.8, 0, -random.Range(2, 8),
                    random.Range(0.5, 1.1), Pick(colors[6], White, colors[5]), random.Range(0.8, 2.6), random.Range(0.05, 0.45));
            }
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            Advance(sample);
            painter.Clear();
            DrawRibbon();
            if (full) DrawParticles(painter);
            if (time < Impact) DrawOrb();
            else DrawBurst(time - Charge - Flight);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawRibbon()
        {
            // Retain only the visible span when numbering the ribbon's light samples.
            int first = 0;
            while (first < count && time - trail[first].Time >= TrailLife) first++;
            for (int i = first + 1; i < count; i++)
            {
                var a = trail[i - 1];
                var b = trail[i];
                double dx = b.X - a.X, dy = b.Y - a.Y, length = Sqrt(dx * dx + dy * dy);
                if (length == 0) length = 1;
                double nx = -dy / length, ny = dx / length;
                for (double f = 0; f < 1; f += 0.5 / length)
                {
                    double t = a.Time + (b.Time - a.Time) * f, k = 1 - (time - t) / TrailLife;
                    double twist = Sin(t * 26), width = 3.2 * k * Abs(twist) + 0.4;
                    double x = a.X + dx * f, py = a.Y + dy * f;
                    uint rim = colors[twist > 0 ? 6 : 4];
                    uint body = colors[twist > 0 ? (k > 0.6 ? 5 : 4) : 2];
                    for (double s = -width; s <= width; s += 0.5)
                        painter.Dot(x + nx * s, py + ny * s, Abs(s) > width - 0.8 ? rim : body, Min(1, k / 0.35));
                }
                if ((i - first) % 3 == 0)
                    painter.Glow(b.X, b.Y, 6, colors[4], 0.25 * (1 - (time - b.Time) / TrailLife));
            }
        }

        private void DrawOrb()
        {
            double k = Min(1, time / Charge);
            var (x, py) = time < Charge ? (0.0, y) : Position((time - Charge) / Flight);
            double growth = k <= 0 ? 0 : 1 + 2.70158 * Pow(k - 1, 3) + 1.70158 * Pow(k - 1, 2);
            double radius = 1 + 3 * growth;
            painter.Circle(x, py, radius + 1.4, colors[3]);
            painter.Circle(x, py, radius + 0.4, colors[5]);
            painter.Circle(x - 0.4, py - 0.4, radius * 0.55, White);
            for (int i = 0; i < 3; i++)
            {
                double a = time * 14 + i * Tau / 3;
                painter.Dot(x + Cos(a) * (radius + 3), py + Sin(a) * (radius + 3) * 0.6, i == 0 ? White : colors[6]);
            }
            painter.Glow(x, py, 20, colors[4], 0.65 * k);
            painter.Glow(x, py, 7, colors[6], 0.5 * k);
        }

        private void DrawBurst(double age)
        {
            if (age < 0.5)
            {
                double e = age / 0.5;
                if (e < 0.5)
                    ExplosionDrawing.Flare(painter, reach, y, 26 * Pow(1 - e * 2, 1.2) + 2, 1 - e * 2, colors[6], colors[5]);
                if (e < 0.12) painter.Circle(reach, y, 6 * (1 - e / 0.12) + 1, White);
                double radius = 4 + 20 * (1 - Pow(1 - e, 3)), inner = radius - Max(1, 2.5 * (1 - e));
                painter.Shade(reach - radius, y - radius, reach + radius, y + radius,
                    (reach, y, low: inner * inner, high: radius * radius, ink: colors[e < 0.3 ? 6 : 5], alpha: Min(1, (1 - e) * 1.5)),
                    static (px, py, s) =>
                    {
                        double dx = px - s.reach, dy = py - s.y, d = dx * dx + dy * dy;
                        return d >= s.low && d <= s.high ? (s.ink, s.alpha) : default;
                    });
                if (e < 0.4)
                    ExplosionDrawing.Sparkle(painter, reach, y, 7 * (1 - e / 0.4), colors[6], colors[4], 0.6 * (1 - e / 0.4));
            }
            Light(52, colors[4], 0.95, lightLife / 0.55);
            Light(22, White, 0.8, flashLife / 0.12);
        }

        private void Light(double radius, uint color, double power, double k)
        {
            if (k > 0) painter.Glow(reach, y, radius * (0.55 + 0.45 * k), color, power * k * k);
        }
    }
}

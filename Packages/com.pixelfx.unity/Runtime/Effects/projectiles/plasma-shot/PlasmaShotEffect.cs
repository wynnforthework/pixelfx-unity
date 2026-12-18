using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/plasma-shot.js, _lib.js and core/particles.js.
    // Energy bolt, orb and spark recipes adapted from Sprite Fusion VFX (Hugo Duprez, MIT).
    internal sealed class PlasmaShotEffect
    {
        internal const int Width = 144, Height = 60, OriginX = 108, OriginY = 30;
        internal const float Period = 0.8f, MinSize = 3, MaxSize = 10, DefaultSize = 6;
        internal const float MinSpeed = 0, MaxSpeed = 400, DefaultSpeed = 200;
        private const double Cycle = 0.8, Tau = 2 * PI;
        private const int BodyCount = 10, DropCount = 11;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly double radius, speed;
        private readonly int seed;
        private readonly bool full;
        private readonly Ball[] balls = new Ball[BodyCount + DropCount];
        private int count;

        private struct Ball
        {
            internal double X, Y, Radius, Heat, Core, Age;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new PlasmaShotEffect(timeline).Render;

        private PlasmaShotEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = System.Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            radius = settings.plasmaSize;
            speed = settings.plasmaSpeed;
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            // The corona is keyed to the frame number. Wrap before seeding the arcs.
            int frame = (int)Round(time * 30) % 24;
            double t = frame / 30.0, phase = Tau * t / Cycle;
            painter.Clear();
            DrawStreak(phase);
            BuildField(t, phase);
            painter.Shade(-radius * 2.6 - 60, -radius * 2 - 8, radius * 1.6, radius * 2 + 8, this,
                static (x, y, shot) => (shot.Sample(x, y), 1.0));
            if (full)
            {
                DrawCorona(frame);
                DrawSparks(t);
            }

            double pulse = 0.85 + 0.15 * Sin(phase * 4);
            painter.Glow(-2, 0, 34, colors[3], 0.8 * pulse);
            painter.Glow(0, 0, 16, colors[4], 0.35 * pulse);
            painter.Glow(1, 0, 7, colors[6], 0.3 * pulse);
            painter.GlowLine(-radius, 0, -radius * 4.6, 0, 7, colors[3], 0.3);
            for (int i = BodyCount; i < count; i++)
            {
                ref readonly var drop = ref balls[i];
                if (drop.X < 6 - OriginX) continue;
                if (drop.Age < 0.6 && drop.X < -radius * 3.5)
                    painter.Dot(drop.X, drop.Y, colors[drop.Age < 0.3 ? 7 : 6]);
                painter.Glow(drop.X, drop.Y, 3 + drop.Radius * 2, colors[2], 0.6 * (1 - drop.Age));
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawStreak(double phase)
        {
            double start = -radius * 3.2;
            for (double x = start; x > start - 44; x--)
            {
                double u = (start - x) / 44;
                double y = Sin(x * 0.2 + phase * 2) * (0.3 + u * 1.8);
                painter.Dot(x, y, colors[u < 0.2 ? 6 : u < 0.45 ? 5 : 4], u < 0.55 ? 1 : (1 - u) / 0.45);
                if (u < 0.3) painter.Dot(x, y + 1, colors[u < 0.15 ? 5 : 4]);
            }
        }

        private void Add(double x, double y, double r, double heat, double core, double age = 0)
        {
            balls[count++] = new Ball { X = x, Y = y, Radius = r, Heat = heat,
                Core = core * core * r * r, Age = age };
        }

        private void BuildField(double t, double phase)
        {
            count = 0;
            Add(0, 0, radius, 1, 0.8);
            for (int i = 0; i < 3; i++)
            {
                double a = phase * (i == 0 ? 2 : i == 1 ? -3 : 5) + i * Tau / 3;
                double d = radius * (0.5 + 0.1 * Sin(phase * 3 + i * 2));
                Add(Cos(a) * d - 0.4, Sin(a) * d * 0.8, radius * 0.32, 1, 1);
            }
            for (int i = 1; i <= 6; i++)
            {
                double r = radius * (0.62 - i * 0.08);
                Add(-radius * (0.5 + i * 0.42), Sin(phase * 2 - i * 0.9) * (0.3 + i * 0.28),
                    r, 0.96 - i * 0.05, Sqrt((5.2 - i * 0.65) * 0.3) / r);
            }
            if (!full) return;

            // Each droplet lives less than one period. Sampling by age also handles backward seeks.
            for (int i = 0; i < DropCount; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                double born = clock.Range(0, Cycle), life = clock.Range(0.34, 0.5);
                double age = ((t - born) % Cycle + Cycle) % Cycle;
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double k = age / life, pull = rng.Range(450, 800);
                double x = -radius * 2.9 - 0.5 * pull * age * age - rng.Range(0, 16) * age;
                double y = Sin(phase * 2 - 5.4 + age * 12) * 2 + rng.Range(-30, 30) * age * (0.4 + age);
                double r = radius * rng.Range(0.3, 0.48) * (1 - k * 0.6);
                Add(x, y, r, 0.97 * (1 - k * 0.75), Sqrt(Max(0, 1 - k * 1.3) * 7 * 0.3) / r, k);
            }
        }

        private uint Sample(double x, double y)
        {
            // Compact support shapes the silhouette. The separate core term keeps the tail hot.
            double field = 0, heat = 0, hot = 0;
            for (int i = 0; i < count; i++)
            {
                ref readonly var b = ref balls[i];
                double dx = x - b.X, dy = y - b.Y, d2 = dx * dx + dy * dy;
                double q = d2 / (4 * b.Radius * b.Radius);
                if (q < 1)
                {
                    double c = (1 - q) * (1 - q) / 0.5625;
                    field += c;
                    heat += c * b.Heat;
                }
                hot += b.Core / (d2 + 0.3);
            }
            if (field < 1) return 0;
            int level = hot > 10 ? 7 : hot > 4.6 ? 6 : hot > 2.2 ? 5 : field > 1.4 ? 4 : 3;
            if (x > radius * 0.3 && level < 5) level++;
            int cap = (int)Floor(2 + heat / field * 5.4 + 0.5);
            return colors[Max(2, Min(level, cap))];
        }

        private void DrawCorona(int frame)
        {
            for (int j = 0; j < 3; j++)
            {
                var rng = new PixelFxRandom(frame, j, seed);
                double start = rng.Range(-2.3, 2.3), span = rng.Range(0.45, 0.9) * (rng.Range(0, 1) < 0.5 ? -1 : 1);
                double height = rng.Range(1.5, 3.5), px = 0, py = 0, mx = 0, my = 0;
                for (int i = 0; i <= 6; i++)
                {
                    double a = start + span * i / 6;
                    double r = radius + 0.6 + height * Sin(PI * i / 6) + (i % 6 == 0 ? 0 : rng.Range(-0.5, 0.5));
                    double x = Cos(a) * r - 0.4, y = Sin(a) * r * 0.92;
                    if (i > 0) painter.Line(px, py, x, y, colors[j == 0 ? 6 : 5]);
                    if (i == 3) { mx = x; my = y; }
                    px = x;
                    py = y;
                }
                painter.Dot(mx, my, White);
                painter.Glow(mx, my, 6, colors[5], 0.4);
            }
            for (int j = 0; j < 4; j++)
            {
                var rng = new PixelFxRandom(frame, j + 9, seed);
                double a = rng.Range(-2.2, 2.2), length = rng.Range(1.5, 4);
                double x = Cos(a) * (radius + 1) - 0.4, y = Sin(a) * (radius + 1) * 0.92;
                painter.Line(x, y, x + Cos(a) * length, y + Sin(a) * length, colors[j % 2 == 0 ? 5 : 4]);
            }
        }

        private void DrawSparks(double t)
        {
            int stream = unchecked(seed + 5);
            for (int i = 0; i < 14; i++)
            {
                double life = new PixelFxRandom(stream, i, 911).Range(0.12, 0.3);
                double age = ((t - i * Cycle / 14 + 1e-7) % Cycle + Cycle) % Cycle;
                if (age >= life) continue;
                var rng = new PixelFxRandom(stream, i);
                double a = rng.Range(-2.4, 2.4), velocity = rng.Range(60, 130);
                double decay = Exp(-4 * age), travel = (1 - decay) / 4;
                double vx = Cos(a) * velocity, vy = Sin(a) * velocity;
                double x = Cos(a) * (radius + 1) + vx * travel - speed * 0.7 * age;
                double y = Sin(a) * (radius + 1) + vy * travel;
                if (x <= 6 - OriginX || Abs(y) >= 26) continue;
                vx = vx * decay - speed * 0.7;
                vy *= decay;
                double v = Sqrt(vx * vx + vy * vy), k = 1 - age / life;
                if (v == 0) v = 1;
                double length = Min(6, 1 + v * 0.015);
                double dx = vx / v * length, dy = vy / v * length;
                uint head = k > 0.6 ? White : colors[k > 0.3 ? 6 : 5];
                painter.Line(x - dx, y - dy, x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : colors[3]);
                painter.Line(x - dx * 0.45, y - dy * 0.45, x, y, head);
                painter.Glow(x, y, 3, head, 0.4 * k);
            }
        }
    }
}

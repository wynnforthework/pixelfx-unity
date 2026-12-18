using static System.Math;
using static PixelFx.PixelPainter;
using static PixelFx.ProjectileMuzzle;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/muzzle-smg.js. Smoke, sparks, flashes and
    // brass adapted from Sprite Fusion muzzle-flash (Hugo Duprez, MIT).
    internal sealed class SmgBurstEffect
    {
        internal const int Width = 112, Height = 72, OriginX = 56, OriginY = 66;
        internal const float Period = 1, DefaultHeight = 26, MinHeight = 12, MaxHeight = 32;
        private const int Shots = 12;
        private const double Frame = 1.0 / 30, Tau = PI * 2;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly (Flash Hot, Flash Cool, double Tilt)[] flashes = new (Flash, Flash, double)[Shots];
        private readonly double[] ages = new double[Shots];
        private readonly uint[] fire, smoke, warmSmoke, brass;
        private readonly ProjectileSmokeCloud cloud;
        private readonly int seed;
        private readonly double muzzleY;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new SmgBurstEffect(timeline).Render;

        private SmgBurstEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            muzzleY = -settings.height;
            seed = settings.seed;
            fire = Pack(settings.palette);
            for (int i = 0; i < Shots; i++)
            {
                var rng = new PixelFxRandom(seed, i);
                double tilt = rng.Range(-0.06, 0.06), size = rng.Range(0.95, 1.2);
                flashes[i] = (new Flash(rng, true, muzzleY, size, smg: true),
                    new Flash(rng, false, muzzleY, size, smg: true), tilt);
            }
            if (timeline.Quality != PixelFxQuality.Full) return;

            cloud = new ProjectileSmokeCloud(Shots * 3 * 3);
            brass = Pack(settings.copperPalette);
            smoke = Pack(settings.cloudPalette);
            warmSmoke = new[] { smoke[0], Mix(fire[1], smoke[1], 0.5), Mix(fire[2], smoke[2], 0.4),
                fire[3], fire[4], fire[5], fire[7] };

            static uint[] Pack(UnityEngine.Color[] colors) =>
                System.Array.ConvertAll(colors, c => Hex(PixelFxLibrary.Pack(c)));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            painter.Clear();
            double t = time % Period, pop = 0;
            for (int i = 0; i < Shots; i++)
            {
                // Match the source epsilon at shot boundaries, including the loop seam.
                double age = ages[i] = ((t - i * (double)Period / Shots + 1e-7) % Period + Period) % Period;
                if (age < 0.2) pop = Max(pop, Exp(-(age + 0.008) / 0.035));
            }
            if (cloud != null)
            {
                DrawSmoke(pop);
                for (int i = 0; i < Shots; i++)
                {
                    var rng = new PixelFxRandom(seed, i, 7);
                    DrawCasing(painter, brass, muzzleY, ages[i], -rng.Range(18, 48), -rng.Range(85, 135),
                        (rng.Range(0, 1) < 0.5 ? -1 : 1) * rng.Range(20, 32), rng.Range(0, Tau),
                        Min(1, (Period - ages[i]) / 0.25));
                }
            }
            for (int i = 0; i < Shots; i++)
            {
                if (ages[i] >= 2 * Frame) continue;
                bool first = ages[i] < Frame;
                var shot = flashes[i];
                (first ? shot.Hot : shot.Cool).Draw(painter, shot.Tilt, fire, i * 7 + (first ? 1 : 2));
            }
            if (cloud != null)
                for (int i = 0; i < Shots; i++)
                    if (ages[i] < 0.3) DrawSparks(i, ages[i]);

            foreach (double age in ages)
            {
                if (age >= 0.15) continue;
                double k = Exp(-(age + 0.008) / 0.03);
                painter.Glow(4, muzzleY, 26, fire[4], 0.8 * k);
                painter.Glow(2, muzzleY, 7, White, 0.45 * k);
                painter.Glow(2, 0, 12, fire[4], 0.16 * k);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawSmoke(double pop)
        {
            const double top = 1 - OriginY;
            cloud.Clear();
            // Each round can still have wisps from the previous two cycles.
            for (int i = 0; i < Shots; i++)
            for (double age = ages[i]; age < 2.2; age += Period)
            for (int j = 0; j < 3; j++)
            {
                var rng = new PixelFxRandom(seed, i, j, 3);
                double life = rng.Range(1.5, 2.2), a = age - j * 0.03;
                if (a < 0 || a >= life) continue;
                bool port = j == 2;
                double k = a / life;
                double vx = port ? rng.Range(-12, 6) : rng.Range(45, 100) * (1 - j * 0.4);
                double vy = port ? -rng.Range(14, 26) : -rng.Range(4, 16);
                double x = (port ? -7 : 3) + vx * (1 - Exp(-3.2 * a)) / 3.2 - rng.Range(3, 7) * a * a
                    + Sin(a * 2.1 + rng.Range(0, Tau)) * a * 2.5;
                double y = (port ? muzzleY - 2 : muzzleY) + vy * (1 - Exp(-2.4 * a)) / 2.4
                    - 0.5 * rng.Range(9, 16) * a * a;
                double radius = (port ? 1 : 1.2) + rng.Range(2, 4.5) * (1 - Exp(-1.4 * a));
                if (y - radius < top + 1) continue;
                double edge = Min(1, (y - radius - top) / 12);
                double alpha = Min(1, a * 10) * Pow(1 - k, 1.6) * (port ? 0.24 : 0.34) * edge;
                double dy = y - muzzleY;
                cloud.Add(x, y, radius, alpha, 0.92 - k * 0.6, pop * Exp(-Sqrt(x * x + dy * dy) / 9));
            }
            cloud.Draw(painter, smoke, warmSmoke, 1.4, 0.7, 1.3);
        }

        private void DrawSparks(int shot, double age)
        {
            const double drag = 2.2, terminal = 420 / drag;
            double decay = Exp(-drag * age), travel = (1 - decay) / drag;
            for (int j = 0; j < 5; j++)
            {
                var rng = new PixelFxRandom(seed, shot, j, 11);
                bool grain = j > 2;
                double life = rng.Range(0.05, 0.16) * (grain ? 1.8 : 1);
                if (age >= life) continue;
                double angle = rng.Range(-0.3, 0.3), speed = rng.Range(170, 380) * (grain ? 0.5 : 1);
                double vx = Cos(angle) * speed, vy = Sin(angle) * speed;
                double x = 2 + vx * travel, y = muzzleY + terminal * age + (vy - terminal) * travel;
                if (grain)
                {
                    painter.Dot(x, y, fire[age / life < 0.5 ? 6 : 4]);
                    continue;
                }
                vx *= decay;
                vy = terminal + (vy - terminal) * decay;
                double length = Sqrt(vx * vx + vy * vy), k = 1 - age / life;
                double streak = Min(9, 1 + length * 0.011);
                double dx = vx / length * streak, dy = vy / length * streak;
                uint head = fire[k > 0.6 ? 7 : k > 0.3 ? 6 : 4];
                painter.Line(x - dx, y - dy, x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : fire[3]);
                painter.Line(x - dx * 0.45, y - dy * 0.45, x, y, head);
                painter.Glow(x, y, 3, head, 0.45 * k);
            }
        }
    }
}

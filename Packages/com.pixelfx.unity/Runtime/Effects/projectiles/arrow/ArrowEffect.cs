using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/arrow.js and _lib.js. Arrow Shot supplies its own moving tip.
    internal sealed class ArrowEffect
    {
        internal const int Width = 112, Height = 32, OriginX = 92, OriginY = 16;
        internal const double Period = 0.6;
        private static readonly string[] Head = { "..LL....", "..sLLL..", "bbsSSSSW", "..dDDD..", "..DD...." };
        private static readonly string[][] Feathers =
        {
            new[] { "AAa.........", ".aAAa.......", "..aaAAa.....", "nkkkkkkkkkkk", "..cCCc......", ".cCCc.......", "CCc........." },
            new[] { ".AAa........", "..aAAa......", "..aaAAAa....", "nkkkkkkkkkkk", "..cCCCc.....", "..cCCc......", ".CCc........" },
            new[] { "AAAa........", "aAAa........", ".aaAAa......", "nkkkkkkkkkkk", "..ccCc......", "cCCc........", "CCc........." },
        };

        private readonly PixelPainter painter;
        private readonly uint[] palette, wood, steel;
        private readonly uint wind;
        private readonly int seed;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            var arrow = new ArrowEffect(painter, timeline.Settings, timeline.Quality == PixelFxQuality.Full);
            return (pixels, _, time, _) => arrow.Render(pixels, 0, time);
        }

        internal ArrowEffect(PixelPainter painter, PixelFxSettings settings, bool full)
        {
            this.painter = painter;
            this.full = full;
            seed = settings.seed;
            palette = System.Array.ConvertAll(settings.palette, Ink);
            wood = System.Array.ConvertAll(settings.woodPalette, Ink);
            steel = System.Array.ConvertAll(settings.steelPalette, Ink);
            wind = Ink(settings.wind);
        }

        private static uint Ink(UnityEngine.Color color) => Hex(PixelFxLibrary.Pack(color));

        internal void Render(byte[] pixels, double tip, double age)
        {
            painter.Clear();
            Draw(tip, age);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Draw(double tip, double age)
        {
            double t = age % Period;
            int x = (int)Floor(tip + 0.5);
            if (full) Wind(x, t);
            painter.Line(x - 25, 0, x - 7, 0, wood[2]);
            for (int i = -22; i < -8; i += 6) painter.Dot(x + i, 0, wood[3]);
            int frame = (int)Floor(t * 30 + 1e-6);
            Stamp(Feathers[(int)(PixelFxRandom.At(frame, seed) * 3)], x - 36, -3);
            Stamp(Head, x - 7, -2);
            double phase = t / Period * 2 % 1;
            if (phase >= 0.25) return;
            double glint = -5 + phase * 16;
            int arm = 1 + (int)Floor(2 * Sin(phase * 4 * PI) + 0.5);
            // Solid cells snap to the tip, but the additive light keeps the fractional offset.
            ExplosionDrawing.Sparkle(painter, x + glint, -1, arm, White, steel[3], 0);
            painter.Glow(tip + glint, -1, 4 + arm * 2, White, 0.25);
        }

        private void Stamp(string[] rows, int x, int y)
        {
            for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
            {
                uint ink = rows[j][i] switch
                {
                    'c' => palette[0], 'C' => palette[1], 'a' => palette[2], 'A' => palette[3],
                    'n' or 'b' => wood[0], 'k' => wood[1],
                    'L' => steel[3], 's' or 'S' => steel[2],
                    'd' => steel[0], 'D' => steel[1], 'W' => White,
                    _ => 0u,
                };
                if (ink != 0) painter.Dot(x + i, y + j, ink);
            }
        }

        // Each emission repeats with its own lifetime stream, independent of the seek order.
        private static double Age(double t, int index, int count) =>
            (t - index * Period / count + 1e-7 + Period) % Period;

        private void Wind(int tip, double t)
        {
            for (int i = 0; i < 9; i++)
            {
                double age = Age(t, i, 9), life = new PixelFxRandom(seed, i, 911).Range(0.14, 0.26);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double k = age / life, side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double from = rng.Range(0, 1) < 0.6 ? -3 : -30;
                double x = from - age * rng.Range(160, 240), length = rng.Range(8, 16) * (0.5 + k);
                if (x - length < -90) continue;
                double y = 0.5 + side * (rng.Range(3, 5) + k * rng.Range(1, 2.5));
                uint ink = k < 0.4 ? wind : Mix(wind, Hex(0x2a2540), (k - 0.4) * 1.2);
                uint leading = k < 0.4 ? Mix(wind, White, 0.5) : ink;
                painter.Line(tip + x, y, tip + x - length, y, (ink, leading),
                    static (u, line) => (u < 0.25 ? line.leading : line.ink, u < 0.65 ? 1 : (1 - u) / 0.35));
            }
            for (int i = 0; i < 6; i++)
            {
                double age = Age(t, i, 6), life = new PixelFxRandom(seed + 3, i, 911).Range(0.15, 0.25);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed + 3, i);
                double k = age / life, x = -38 - age * rng.Range(100, 150);
                if (x < -86) continue;
                double y = 0.5 + (rng.Range(0, 1) < 0.5 ? -1 : 1) * rng.Range(2, 4);
                double angle = age * 30 + rng.Range(0, PI * 2), radius = 1.2 + k * 1.5;
                for (int j = 0; j < 4; j++, angle += 0.5)
                    painter.Dot(tip + x + Cos(angle) * radius, y + Sin(angle) * radius, wind, (1 - k) * (1 - j * 0.2));
            }
        }
    }
}

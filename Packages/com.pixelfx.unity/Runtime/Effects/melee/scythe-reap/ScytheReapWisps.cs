using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ScytheReapEffect
    {
        private const int TrailLength = 14;
        private const double TearExtent = 1.15, Spacing = 0.022;
        // Each tick emits at most one partial interval in addition to full intervals.
        private static readonly int MaxWisps = (int)(Ceiling(Tear / Step) + 1 + Ceiling(TearExtent / Spacing));
        private readonly Wisp[] wisps;
        private readonly (double X, double Y)[,] threads;
        private int count;
        private double lastTear;

        private struct Wisp
        {
            internal double X, Y, Vx, Vy, Life, Age, Phase;
            internal bool Back;
            internal int Next, Length;
        }

        protected override void ResetEmission()
        {
            count = 0;
            lastTear = 0;
        }

        protected override void Emit()
        {
            if (wisps == null) return;
            if (time < Wind && Chance(0.5))
            {
                var p = Swing.Project(0, Radius - 4, Lift * 4);
                Spawn(Kind.Vapour, p.X + random.Range(-14, 14), p.Y + random.Range(-8, 8),
                    random.Range(-10, 10), random.Range(-6, 6), random.Range(0.3, 0.5),
                    colors[5], random.Range(1.5, 2.5));
            }
            if (time > Wind && time < End && Chance(0.5))
            {
                double u = Span * Head * random.Range(0.75, 1);
                var p = Swing.Rim(u);
                var next = Swing.Rim(u + 0.01);
                double dx = next.X - p.X, dy = next.Y - p.Y;
                Spawn(Kind.Vapour, p.X, p.Y, dx / Sqrt(dx * dx + dy * dy) * 20, -random.Range(4, 14),
                    random.Range(0.5, 0.9), colors[6], random.Range(2, 3.5), flags: Far(u) ? Flags.Back : Flags.None);
            }

            double limit = Torn * TearExtent;
            for (double u = lastTear; u < limit; u += Spacing) ReleaseWisp(Min(1, u) * Span);
            lastTear = limit;
            for (int i = 0; i < count; i++)
            {
                ref var w = ref wisps[i];
                if (w.Age > w.Life || (w.Age += Step) > w.Life) continue;
                w.Vy -= 30 * Step;
                w.Vx += Sin(w.Age * 9 + w.Phase) * 120 * Step;
                w.Vx -= w.Vx * 2 * Step;
                w.Vy -= w.Vy * 1.2 * Step;
                w.X += w.Vx * Step;
                w.Y += w.Vy * Step;
                threads[i, w.Next] = (w.X, w.Y);
                w.Next = (w.Next + 1) % TrailLength;
                w.Length = Min(TrailLength, w.Length + 1);
            }
        }

        private void ReleaseWisp(double u)
        {
            // The torn strand starts on a smaller rim, without the blade's inner lift.
            var p = Swing.Project(u, Radius - random.Range(0, 8), 0);
            bool back = Far(u);
            wisps[count++] = new Wisp
            {
                X = p.X, Y = p.Y, Back = back, Vx = random.Range(-12, 12), Vy = -random.Range(8, 26),
                Life = random.Range(0.5, 0.9), Phase = random.Range(0, 100)
            };
            var flags = back ? Flags.Back : Flags.None;
            if (Chance(0.5))
                Spawn(Kind.Vapour, p.X, p.Y, random.Range(-10, 10), -random.Range(6, 18),
                    random.Range(0.55, 0.85), Chance(0.5) ? colors[5] : colors[4],
                    random.Range(2.5, 4.5), flags: flags);
            if (Chance(0.2))
                Spawn(Kind.Star, p.X + random.Range(-3, 3), p.Y + random.Range(-3, 3), 0, -6,
                    random.Range(0.25, 0.5), Chance(0.5) ? colors[6] : White, random.Range(0.6, 1.6), flags: flags);
        }

        private void DrawThreads(bool back)
        {
            for (int i = 0; i < count; i++)
            {
                ref var w = ref wisps[i];
                if (w.Back != back || w.Age > w.Life) continue;
                double life = 1 - w.Age / w.Life;
                int start = (w.Next + TrailLength - w.Length) % TrailLength;
                for (int j = 1; j < w.Length; j++)
                {
                    var a = threads[i, (start + j - 1) % TrailLength];
                    var b = threads[i, (start + j) % TrailLength];
                    double f = (double)j / w.Length;
                    painter.Line(a.X, a.Y, b.X, b.Y, colors[f > 0.75 ? 6 : f > 0.4 ? 5 : 3], life * (0.3 + 0.7 * f));
                }
                if (life > 0.5) painter.Glow(w.X, w.Y, 5, colors[5], 0.25 * life);
            }
        }
    }
}

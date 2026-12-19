using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class TractorBeamEffect
    {
        private struct Cycle
        {
            internal double Born, Life;
            internal PixelFxRandom Shape;

            internal bool TrySample(double t, out double k)
            {
                k = Since(t, Born) / Life;
                return k < 1;
            }
        }

        private Cycle[] streaks, dust, fragments, twinkles;

        private static Cycle[] Cycles(int seed, int count, double min, double max)
        {
            var cycles = new Cycle[count];
            for (int i = 0; i < count; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                cycles[i] = new Cycle
                {
                    Born = clock.Range(0, Period),
                    Life = clock.Range(min, max),
                    Shape = new PixelFxRandom(seed, i)
                };
            }
            return cycles;
        }

        private void BuildCycles(int seed)
        {
            unchecked
            {
                streaks = Cycles(seed + 1, 22, 0.6, 1);
                dust = Cycles(seed + 3, 9, 1.4, 2);
                fragments = Cycles(seed + 2, 46, 0.8, 1.3);
                twinkles = Cycles(seed + 4, 8, 0.5, 0.5);
            }
        }

        private void BuildDebris(ref PixelFxRandom rng)
        {
            // Continue the rock generator in birth order so dispersed grit keeps its original bounce seed.
            foreach (var r in rocks)
            {
                double x = Cos(r.Phase) * r.Orbit;
                for (int i = 0; i < 5; i++)
                    particles.Dust(r.Born + 0.02, x + rng.Range(-3, 3), -1, rng.Range(-34, 34),
                        -rng.Range(8, 26), rng.Range(0.5, 0.9), Mix(stone[3], colors[4], 0.3), rng.Range(2.2, 3.6));
                for (int i = 0; i < 6; i++)
                    particles.Grit(r.Born + 0.02, x + rng.Range(-2, 2), -2, rng.Range(-45, 45),
                        -rng.Range(60, 150), rng.Range(0.5, 0.9), stone[(int)rng.Range(2, 5)], rng.Range(0, 1) < 0.3 ? 2 : 1);
            }
            for (int i = 0; i < 16; i++)
            {
                double side = RandomSign(ref rng);
                particles.Dust(rng.Range(0, Period), side * rng.Range(14, 34), -rng.Range(0, 3),
                    -side * rng.Range(6, 22), -rng.Range(4, 14), rng.Range(0.9, 1.5),
                    Mix(stone[3], colors[5], 0.3), rng.Range(2.6, 4.4));
            }
        }

        private void DrawCycles(double t)
        {
            // Each sample starts with a copy of its original shape stream, even when seeking backwards.
            foreach (var cycle in streaks)
            {
                if (!cycle.TrySample(t, out double k)) continue;
                var rng = cycle.Shape;
                double y = -2 + (Lens + 7) * (k * k), x = rng.Range(-0.85, 0.85) * HalfWidth(y);
                painter.Line(x, y, x, y + (2 + 6 * k), (colors, alpha: Min(1, (1 - k) * 3)),
                    static (u, s) => (u < 0.3 ? White : s.colors[5], s.alpha));
            }
            foreach (var cycle in dust)
            {
                if (!cycle.TrySample(t, out double k)) continue;
                var rng = cycle.Shape;
                var pos = Haul(rng.Range(8, 26), rng.Range(0, Tau), RandomSign(ref rng), 0.8, k);
                painter.SoftDisc(pos.X, pos.Y, 4 - 2.5 * k, Mix(stone[3], colors[5], 0.25 + 0.5 * k),
                    0.4 * Min(1, k * 6) * (1 - k), 0);
            }
            foreach (var cycle in fragments)
            {
                if (!cycle.TrySample(t, out double k)) continue;
                var rng = cycle.Shape;
                double orbit = rng.Range(6, 30), phase = rng.Range(0, Tau), dir = RandomSign(ref rng), turns = rng.Range(1, 1.8);
                bool mote = rng.Range(0, 1) < 0.45;
                var pos = Haul(orbit, phase, dir, turns, k);
                var prev = Haul(orbit, phase, dir, turns, k - (mote ? 0.13 : 0.06));
                uint head = mote ? (rng.Range(0, 1) < 0.5 ? White : colors[6]) : stone[rng.Range(0, 3) < 1 ? 3 : 4];
                if (pos.Depth <= 0) head = Scale(head, 0.7);
                painter.Line(prev.X, prev.Y, pos.X, pos.Y, (head, tail: mote ? colors[4] : stone[2]),
                    static (u, s) => (u > 0.5 ? s.head : s.tail, 1));
                if (!mote) continue;
                painter.Dot(pos.X, pos.Y, White);
                painter.Glow(pos.X, pos.Y, 4, colors[5], 0.45);
            }
            foreach (var cycle in twinkles)
            {
                if (!cycle.TrySample(t, out double k)) continue;
                var rng = cycle.Shape;
                var pos = Haul(rng.Range(4, 24), rng.Range(0, Tau), RandomSign(ref rng), 0.6, rng.Range(0.1, 0.7) + k * 0.15);
                double arm = Floor(2 * Sin(PI * k) + 0.5);
                if (arm > 0) ExplosionDrawing.Sparkle(painter, pos.X, pos.Y, arm, colors[6], colors[5], 0.4);
            }
        }
    }
}

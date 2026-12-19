using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/_lib.js Gas and gasPuff. See NOTICE.txt.
    internal sealed class NatureGas
    {
        private struct Puff
        {
            internal double Start, End, X, Y, Vx, Vy, Small, Large, Rise, Phase;
        }

        private readonly Puff[] puffs;
        private int count, index;

        internal NatureGas(int capacity) => puffs = new Puff[capacity];

        internal void Reset() => count = index = 0;

        internal void Add(double t, double x, double y, double vx, double vy, double from, double to, double end, double rise)
        {
            puffs[count++] = new Puff { Start = t, End = end, X = x, Y = y, Vx = vx, Vy = vy, Small = from,
                Large = to, Rise = rise, Phase = index++ * 37.7 % 100 };
        }

        internal void Prune(double t)
        {
            int remaining = 0;
            for (int i = 0; i < count; i++)
                if (t <= puffs[i].End) puffs[remaining++] = puffs[i];
            count = remaining;
        }

        private static double Unit(double t) => Max(0, Min(1, t));

        internal (double x, double y, double weight) Draw(PixelPainter p, double time, uint belly, uint body,
            uint cap, uint highlight, double opacity, uint glow, bool detailed)
        {
            double cx = 0, cy = 0, weight = 0;
            for (int i = 0; i < count; i++)
            {
                ref var q = ref puffs[i];
                double age = time - q.Start, e = 1 - Exp(-age * 2.2), sw = Min(1, age);
                double x = q.X + q.Vx / 2.2 * e + Sin(time * 1.7 + q.Phase) * 2.5 * sw;
                double y = q.Y + q.Vy / 2.2 * e - q.Rise * age + Sin(time * 1.3 + q.Phase * 2) * 1.5 * sw;
                double u = Unit(age / Max(0.01, q.End - q.Start));
                double r = q.Small + (q.Large - q.Small) * (1 - Pow(1 - Min(1, age / 1.2), 3));
                double a = Unit(age / 0.15) * (1 - Unit((u - 0.4) / 0.6));
                cx += x * a;
                cy += y * a;
                weight += a;
                if (a <= 0.02) continue;
                if (a * opacity >= 0.02 && r >= 0.6)
                {
                    if (detailed) Paint(p, x, y, r, a * opacity, belly, body, cap, u < 0.5 ? highlight : 0);
                    else p.SoftDisc(x, y, r, body, a * opacity, 0);
                }
                if (glow != 0 && r > 4 && detailed) p.Glow(x, y, r * 1.6, glow, 0.07 * a * opacity);
            }
            return weight > 0 ? (cx / weight, cy / weight, weight) : default;
        }

        private static void Paint(PixelPainter p, double x, double y, double r, double a, uint belly, uint body, uint cap, uint hi)
        {
            p.SoftDisc(x + r * 0.06, y + r * 0.28, r * 0.9, belly, a * 0.55, 0);
            p.SoftDisc(x, y, r, body, a * 0.45, 0);
            p.SoftDisc(x + r * 0.03, y - r * 0.02, r * 0.76, body, a * 0.5, 0);
            p.SoftDisc(x - r * 0.2, y - r * 0.34, r * 0.52, cap, a * 0.45, 0);
            if (hi != 0) p.SoftDisc(x - r * 0.3, y - r * 0.55, r * 0.26, hi, a * 0.32, 0);
        }
    }
}

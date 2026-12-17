using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ZapHitEffect
    {
        private struct Spark
        {
            internal double X, Y, Vx, Vy, Age, Life, NextTurn;
            internal int Count;
        }

        private const int TrailLength = 4;
        private readonly Spark[] sparks;
        private readonly (double X, double Y)[,] trails;
        private readonly PixelFxRandom emissionSeed;
        private double lightAge;

        protected override void ResetEmission()
        {
            lightAge = 0;
            random = emissionSeed;
            if (sparks == null) return;
            for (int i = 0; i < sparks.Length; i++)
            {
                double angle = random.Range(-1.2, 1.2) + (Chance(0.7) ? 0 : PI);
                double speed = random.Range(130, 250);
                sparks[i] = new Spark
                {
                    Vx = Cos(angle) * speed, Vy = Sin(angle) * speed - 40,
                    Life = random.Range(0.2, 0.36), Age = -Snap, NextTurn = random.Range(0.02, 0.05)
                };
            }
        }

        protected override void Emit()
        {
            if (time >= Snap)
            {
                if (lightAge == 0 && sparks != null)
                {
                    for (int i = 0; i < 3; i++)
                        Spawn(Kind.Smoke, random.Range(-3, 5), random.Range(-4, 2), random.Range(-5, 8),
                            -random.Range(8, 16), random.Range(0.55, 0.75), Mix(Hex(0x6a6680), colors[4], 0.3),
                            random.Range(2.5, 3.8), random.Range(0.08, 0.16));
                }
                lightAge += Step;
            }
            if (sparks == null) return;
            for (int i = 0; i < sparks.Length; i++)
            {
                ref var s = ref sparks[i];
                s.Age += Step;
                if (s.Age < 0 || s.Age >= s.Life) continue;
                s.NextTurn -= Step;
                if (s.NextTurn <= 0)
                {
                    s.NextTurn = random.Range(0.025, 0.055);
                    double speed = Sqrt(s.Vx * s.Vx + s.Vy * s.Vy);
                    double angle = Atan2(s.Vy, s.Vx) + Side() * random.Range(0.6, 1.3);
                    s.Vx = Cos(angle) * speed;
                    s.Vy = Sin(angle) * speed;
                    if (s.Count == TrailLength)
                    {
                        for (int j = 1; j < TrailLength; j++) trails[i, j - 1] = trails[i, j];
                        s.Count--;
                    }
                    trails[i, s.Count++] = (s.X, s.Y);
                }
                s.Vx -= s.Vx * 3 * Step;
                s.Vy -= s.Vy * 3 * Step - 140 * Step;
                s.X += s.Vx * Step;
                s.Y += s.Vy * Step;
            }
        }

        private void DrawSparks()
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                ref var s = ref sparks[i];
                if (s.Age < 0 || s.Age >= s.Life) continue;
                double k = 1 - s.Age / s.Life;
                for (int j = 0; j < s.Count; j++)
                {
                    var start = trails[i, j];
                    bool last = j == s.Count - 1;
                    var end = last ? (s.X, s.Y) : trails[i, j + 1];
                    uint ink = last ? (k > 0.5 ? White : colors[6]) : colors[k > 0.5 ? 5 : 4];
                    painter.Line(start.X, start.Y, end.X, end.Y, ink, 0.6 + 0.4 * (j / (s.Count + 1.0)));
                }
                painter.Dot(s.X, s.Y, k > 0.4 ? White : colors[5]);
                painter.Glow(s.X, s.Y, 4, colors[5], 0.4 * k);
            }
        }
    }
}

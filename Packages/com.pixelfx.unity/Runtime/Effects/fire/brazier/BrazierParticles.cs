using static System.Math;
using static PixelFx.FireDrawing;

namespace PixelFx
{
    internal sealed partial class BrazierEffect
    {
        private struct SparkParticle
        {
            internal Particle Body;
            internal double Frequency, Wobble;
        }

        private SparkParticle[] sparks;

        private void InitSparks()
        {
            sparks = new SparkParticle[60];
            for (int i = 0; i < sparks.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 600), i);
                double born = r.Range(0, Duration), side = r.Range(-1, 1);
                var body = new Particle
                {
                    Born = born, X = side * 8, Y = Rim - r.Range(4, 18), Vx = side * r.Range(10, 40),
                    Vy = -r.Range(70, 150), Life = r.Range(0.7, 1.7), Phase = r.Range(0, 6.3),
                };
                double frequency = r.Range(1.8, 3.2), wobble = r.Range(3, 8);
                body.Size = r.Range(0, 1) < 0.12 ? 2 : 1;
                sparks[i] = new SparkParticle { Body = body, Frequency = frequency, Wobble = wobble };
            }
        }

        protected override void DrawSparks(double time)
        {
            foreach (var particle in sparks)
            {
                var q = particle.Body;
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, vx) = Drift(q.X, q.Vx, 0, 1.9, age);
                var (y, vy) = Drift(q.Y, q.Vy, -22, 1.9, age);
                double k = 1 - age / q.Life, sway = Min(1, age * 1.5);
                double angle = age * particle.Frequency + q.Phase;
                x += particle.Wobble * (Sin(angle) - Sin(q.Phase)) * sway;
                vx += particle.Wobble * particle.Frequency * Cos(angle) * sway;
                if (Sqrt(vx * vx + vy * vy) > 40) Spark(painter, x, y, vx, vy, k, heat);
                else DrawEmber(x, y, k, q.Size, age * 40 + q.Phase);
            }
        }
    }
}

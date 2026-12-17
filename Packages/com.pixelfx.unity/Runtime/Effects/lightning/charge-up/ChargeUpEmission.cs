using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Seeded 120 Hz charge pulses and release particles from lightning/charge-up.js.
    internal sealed partial class ChargeUpEffect
    {
        private readonly (double X, double Y, double Start)[] bolts = new (double, double, double)[8];
        private readonly List<(double X, double Y, double Start, int Seed)> arcs =
            new List<(double, double, double, int)>(10);
        private readonly List<double> beats = new List<double>(4);
        private double phase, blueLife, whiteLife;
        private bool released;

        protected override void ResetEmission()
        {
            arcs.Clear();
            beats.Clear();
            phase = blueLife = whiteLife = 0;
            released = false;
            for (int i = 0; i < bolts.Length; i++)
            {
                double a = i / (double)bolts.Length * Tau + random.Range(-0.25, 0.25);
                double length = random.Range(44, 72);
                bolts[i] = (X + Cos(a) * length, Min(0, Y + Sin(a) * length), release + random.Range(0, 0.05));
            }
        }

        protected override void Emit()
        {
            if (time < release)
                Charge(time / release);
            else if (!released)
            {
                released = true;
                blueLife = 0.5;
                whiteLife = 0.08;
                if (full) Burst();
            }

            for (int i = beats.Count - 1; i >= 0; i--)
                if (time - beats[i] >= 0.22) beats.RemoveAt(i);
            for (int i = arcs.Count - 1; i >= 0; i--)
                if (time - arcs[i].Start > 0.07) arcs.RemoveAt(i);
            if (blueLife > 0) blueLife -= Step;
            if (whiteLife > 0) whiteLife -= Step;
        }

        // Arc timing shares the particle RNG. Consume each skipped particle's five
        // draws in Simplified so the core and incoming arcs match Full.
        private void SkipParticle()
        {
            for (int i = 0; i < 5; i++) random.Range(0, 1);
        }

        private uint MoteColor() => colors[7 - (int)random.Range(0, 3)];

        private void Charge(double level)
        {
            double energy = level * level;
            for (double count = (60 + 360 * energy) * Step; count > 0; count--)
            {
                if (count < 1 && !Chance(count)) break;
                if (!full)
                {
                    SkipParticle();
                    continue;
                }
                double angle = random.Range(0, Tau), distance = random.Range(30, 72) * (1 - 0.35 * level);
                double life = random.Range(0.16, 0.26), speed = distance / life * 0.95;
                double dx = Cos(angle), dy = Sin(angle);
                Spawn(Kind.Mote, X + dx * distance, Min(-2, Y + dy * distance),
                    -dx * speed - dy * speed * 0.4, -dy * speed + dx * speed * 0.4, life, MoteColor());
            }

            if (level > 0.2 && Chance((2 + 16 * energy) * Step))
            {
                double angle = random.Range(0, Tau), distance = random.Range(20, 40);
                arcs.Add((X + Cos(angle) * distance, Min(-3, Y + Sin(angle) * distance),
                    time, (int)random.Range(0, 1000001)));
            }
            phase += (1.5 + 11 * energy) * Step;
            if (phase >= 1)
            {
                phase -= 1;
                beats.Add(time);
            }
            if (!Chance(4 * energy * Step)) return;
            if (full)
                Spawn(Kind.Star, X + random.Range(-14, 14), Y + random.Range(-14, 10), 0, -4,
                    random.Range(0.2, 0.35), colors[6], random.Range(1, 2));
            else SkipParticle();
        }

        private void Burst()
        {
            for (int i = 0; i < 70; i++)
            {
                double angle = random.Range(0, Tau), dy = Sin(angle);
                double speed = random.Range(140, 330) * (dy > 0.4 ? 0.55 : 1);
                Spawn(dy < -0.2 && Chance(0.35) ? Kind.Mote : Kind.Spark,
                    X, Y, Cos(angle) * speed, dy * speed, random.Range(0.25, 0.55), MoteColor(), random.Range(0.8, 1.4));
            }
            for (int i = 0; i < 10; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(60, 160);
                Spawn(Kind.Star, X, Y, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.4, 0.8),
                    Chance(0.5) ? colors[6] : colors[5], random.Range(1.2, 2.4));
            }
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Smoke, X + random.Range(-5, 5), Y + random.Range(-4, 4),
                    random.Range(-12, 12), -random.Range(8, 18), random.Range(0.6, 0.85),
                    Mix(Hex(0x5b5566), colors[4], 0.3), random.Range(3, 5), random.Range(0.05, 0.15));
        }
    }
}

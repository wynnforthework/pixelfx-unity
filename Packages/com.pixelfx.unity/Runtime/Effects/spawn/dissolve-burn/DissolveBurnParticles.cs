using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/dissolve-burn.js and core/sim.js.
    internal sealed partial class DissolveBurnEffect
    {
        private double Life(double min, double max) => Max(0.05, Min(random.Range(min, max), 3.5 - time));
        private uint AshColor() => ash[(int)random.Range(0, ash.Length)];

        protected override void Emit()
        {
            double front = Front;
            for (int i = 0; i < count && remaining > 0; i++)
            {
                ref var b = ref body[i];
                if (b.Gone || b.Key >= front) continue;
                b.Gone = true;
                remaining--;
                if (full) BurnPixel(b.X, b.Y);
            }

            if (time >= Ignite && time - Step < Ignite)
            {
                flash = 0.4;
                if (full)
                    for (int i = 0; i < 10; i++)
                        Spawn(Kind.Spark, random.Range(-8, 8), -1, random.Range(-80, 80), -random.Range(40, 150),
                            random.Range(0.2, 0.5));
            }
            if (!full || count == 0 || front <= 0 || front >= 1.02) return;
            double y = Row(front);
            if (Chance(0.34))
                Spawn(Kind.Smoke, random.Range(-7, 7), y - 5, random.Range(-6, 6), -random.Range(16, 30),
                    Life(1.4, 2.4), Mix(ash[1], colors[3], 0.35), random.Range(2.6, 4.2));
            if (Chance(0.5))
                Spawn(Kind.Fire, random.Range(-9, 9), y, random.Range(-6, 6), -random.Range(18, 34),
                    random.Range(0.18, 0.36), 0, random.Range(1.2, 2.4), 0, Chance(0.35) ? Flags.Smokes : Flags.None);
            if (Chance(0.15))
                Spawn(Kind.Ember, random.Range(-9, 9), y, random.Range(-15, 15), -random.Range(30, 70),
                    Life(0.8, 1.6), colors[5], 1.4);
        }

        private void BurnPixel(int x, int y)
        {
            double r = random.Range(0, 1);
            if (r < 0.2)
            {
                if (y > -7)
                    Spawn(Kind.Grit, x, y, random.Range(-12, 12), random.Range(-20, 0), Life(0.6, 1.2), AshColor());
                else
                    Spawn(Kind.Flake, x, y, random.Range(-10, 10), random.Range(-8, 4),
                        Life(0.5, Min(1.5, -y / 18.0)), AshColor(), Chance(0.2) ? 1.4 : 1);
            }
            else if (r < 0.32)
                Spawn(Kind.Ember, x, y, random.Range(-12, 12), -random.Range(15, 45),
                    Life(0.6, 1.4), colors[5], random.Range(1, 1.6));
            else if (r < 0.46)
                Spawn(Kind.Fire, x, y, random.Range(-6, 6), -random.Range(14, 30),
                    random.Range(0.2, 0.42), 0, random.Range(1.2, 2.2), 0, Chance(0.5) ? Flags.Smokes : Flags.None);
            else if (r < 0.5)
                Spawn(Kind.Smoke, x, y - 2, random.Range(-5, 5), -random.Range(14, 26),
                    Life(1.2, 2), Mix(ash[1], colors[1], 0.3), random.Range(2, 3.4));
        }

        protected override void AfterParticles() => flash -= Step;
    }
}

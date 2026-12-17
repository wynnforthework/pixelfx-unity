using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/implosion.js. See NOTICE.txt.
    internal sealed partial class ImplosionEffect
    {
        private struct Speck
        {
            internal double Start, Life, Angle, Distance, Spin;
            internal uint Color;
        }

        private readonly Speck[] grit;
        private bool released;
        private double violetLife, whiteLife;

        protected override void ResetEmission()
        {
            released = false;
            violetLife = whiteLife = 0;
            if (grit == null) return;
            // This setup consumes the same stream as all later particle spawns.
            for (int i = 0; i < grit.Length; i++)
            {
                double start = random.Range(0, 0.4);
                double angle = random.Range(0, Tau), distance = random.Range(40, 86);
                double life = random.Range(0.3, Collapse - 0.04 - start);
                double spin = Side() * random.Range(0.6, 1.6);
                int ink = (int)random.Range(0, 5);
                grit[i] = new Speck
                {
                    Start = start, Life = life, Angle = angle, Distance = distance, Spin = spin,
                    Color = ink < 3 ? colors[ink + 2] : ink == 3 ? Hex(0x4a4458) : Hex(0x6e6880)
                };
            }
        }

        protected override void Emit()
        {
            if (grit != null && time < Collapse - 0.26)
            {
                double k = time / Collapse;
                for (int i = 0; i < 1 + (int)Floor(k * 4); i++)
                {
                    if (!Chance(0.9)) continue;
                    double a = random.Range(0, Tau), distance = random.Range(34, 82) * (1 - 0.3 * k);
                    double life = random.Range(0.14, 0.24), speed = distance * 3 / (Exp(3 * life) - 1);
                    Spawn(Kind.Streak, Cos(a) * distance, Sin(a) * distance,
                        -Cos(a) * speed, -Sin(a) * speed, life, Chance(0.5) ? colors[5] : colors[4]);
                }
                if (Chance(14 * Step))
                {
                    double a = random.Range(0, Tau), distance = random.Range(50, 80);
                    Spawn(Kind.Vapour, Cos(a) * distance, Sin(a) * distance, -Cos(a) * 90, -Sin(a) * 90,
                        random.Range(0.4, 0.6), colors[3], random.Range(3, 5));
                }
            }
            if (!released && time >= Release)
            {
                released = true;
                violetLife = 0.4;
                whiteLife = 0.08;
                if (grit != null)
                {
                    for (int i = 0; i < 34; i++)
                    {
                        double a = random.Range(0, Tau), speed = random.Range(120, 330);
                        Spawn(Chance(0.6) ? Kind.Mote : Kind.Star, 0, 0, Cos(a) * speed, Sin(a) * speed,
                            random.Range(0.2, 0.45), colors[6 - (int)random.Range(0, 3)], random.Range(0.8, 1.8));
                    }
                }
            }
            violetLife -= Step;
            whiteLife -= Step;
        }

        protected override void AfterParticles()
        {
            if (grit != null) Cull(-OriginX + 3, -OriginY + 3, Width - OriginX - 3, Height - OriginY - 3);
        }

        private void DrawGrit()
        {
            foreach (var q in grit)
            {
                double u = (time - q.Start) / q.Life;
                if (u <= 0 || u >= 1) continue;
                double distance = q.Distance * (1 - u * u * u), angle = q.Angle + q.Spin * (u * u) * 2;
                double tailAngle = angle - q.Spin * 0.1, tailDistance = distance + 4 * u * u + 0.5;
                painter.Line(Cos(tailAngle) * tailDistance, Sin(tailAngle) * tailDistance,
                    Cos(angle) * distance, Sin(angle) * distance, q.Color,
                    static (v, ink) => (v < 0.5 ? Mix(ink, Void, 0.4) : ink, 1));
            }
        }
    }
}

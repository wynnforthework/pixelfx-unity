using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/nuke.js and explosions/_lib.js.
    // Sprite Fusion explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class NukeEffect
    {
        private bool lifted;
        private double lightLife;

        protected override void ResetEmission()
        {
            lifted = false;
            lightLife = 0;
            ResetCloud();
            if (full) ResetSkirt();
        }

        protected override void Emit()
        {
            if (!lifted && time >= Lift)
            {
                lifted = true;
                lightLife = 1.6;
                if (full) Detonate();
            }
            if (lifted) AdvancePlume();
            AdvanceColumn(time > 0.35 && time < 4.9);
            if (!full) return;

            if (time > 0.9 && time < 4.6 && Chance(9 * Step))
            {
                int side = Side();
                Spawn(Kind.Vapour, side * random.Range(50, 160), -random.Range(2, 6),
                    -side * random.Range(20, 45), -random.Range(0, 6), random.Range(1.2, 1.8), dust[1], random.Range(5, 8));
            }
            if (time > 0.3 && time < 3.4 && Chance(14 * HeatFraction * Step))
            {
                double a = random.Range(0, Tau);
                Spawn(Kind.Ember, Cos(a) * (Ring + Tube), capY + Sin(a) * Tube * 0.5,
                    Cos(a) * random.Range(30, 80), -random.Range(10, 50), random.Range(1.4, 2.6), palette[3]);
            }
            ApplyDraft();
        }

        private void Detonate()
        {
            for (int i = 0; i < 26; i++)
            {
                double a = random.Range(-PI, 0), d = random.Range(4, 22), speed = random.Range(40, 160);
                Spawn(Kind.Fire, Cos(a) * d, -26 + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.7 - 30,
                    random.Range(0.6, 1.1), size: random.Range(7, 12),
                    flags: Chance(0.5) ? Flags.Smokes | Flags.Big : Flags.None);
            }
            for (int i = 0; i < 90; i++)
            {
                double a = random.Range(-PI - 0.3, 0.3), speed = random.Range(200, 420);
                Spawn(Kind.Spark, Cos(a) * 18, -26 + Sin(a) * 18, Cos(a) * speed, Sin(a) * speed - 60,
                    random.Range(0.3, 0.8));
            }
            for (int i = 0; i < 50; i++)
            {
                double a = random.Range(-PI, 0), speed = random.Range(30, 140);
                Spawn(Kind.Ember, Cos(a) * 20, -26 + Sin(a) * 20, Cos(a) * speed, Sin(a) * speed - 60,
                    random.Range(1.6, 3.4), palette[3]);
            }
            // A fast dust surge at ground level and a slower ring behind it.
            for (int i = 0; i < 120; i++)
            {
                bool slow = i >= 92;
                double a = random.Range(0, Tau), x = Cos(a), y = Sin(a);
                double speed = slow ? random.Range(110, 200) : random.Range(240, 440);
                Spawn(Kind.Smoke, x * 14, y * 14 * 0.16 - random.Range(1, 3), x * speed,
                    y * speed * (y > 0 ? 0.06 : 0.14) - random.Range(0, slow ? 6 : 3), random.Range(1.8, 3),
                    dust[1], slow ? random.Range(8, 11) : random.Range(5, 9), random.Range(0.05, 0.2));
            }
            for (int i = 0; i < 40; i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.7;
                double speed = random.Range(150, 380) * (1 - 0.4 * Abs(u));
                Spawn(Kind.Grit, u * 12, -1, Cos(a) * speed, Sin(a) * speed, random.Range(1.2, 2),
                    dust[(int)random.Range(0, 3)], Chance(0.4) ? 2 : 1);
            }
        }

        private void ApplyDraft()
        {
            double k = 1 - Smooth(4.4, 5.4, time);
            if (k <= 0) return;
            for (int i = 0; i < particles.Count; i++)
            {
                var q = particles[i];
                if (q.Delay > 0 || q.Y < Top) continue;
                if (q.Kind != Kind.Smoke && q.Kind != Kind.Fire && q.Kind != Kind.Ember && q.Kind != Kind.Vapour) continue;
                double x = Abs(q.X), u = x / 9;
                if (u < 1)
                {
                    double f = (1 - u * u) * k;
                    q.Vy -= 160 * f * Step;
                    q.Vx -= q.X * 4 * f * Step;
                }
                if (q.Y > -14 && x > 3.6 && x < 170)
                    q.Vx -= Sign(q.X) * 120 * k * (1 - x / 170) * Step;
                particles[i] = q;
            }
        }

        protected override void AfterParticles()
        {
            if (full) CullAndFade(3 - OriginX, 3 - OriginY, Width - OriginX - 3, Height - OriginY - 3, 34);
            if (lightLife > 0) lightLife -= Step;
        }
    }
}

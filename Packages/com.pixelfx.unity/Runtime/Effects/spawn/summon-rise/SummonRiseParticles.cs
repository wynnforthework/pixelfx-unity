using static System.Math;
using static PixelFx.PixelPainter;
using Beast = PixelFx.SummonRiseBeast;

namespace PixelFx
{
    internal sealed partial class SummonRiseEffect
    {
        private static readonly uint[] FireRamp =
        {
            White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
            Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712)
        };

        private struct Flash
        {
            internal double X, Y, Radius, Power, Life, Duration;
            internal uint Ink;
        }

        private readonly Flash[] lights = new Flash[7];
        private readonly int[] edgeColumns = new int[Beast.Size];
        private int lightCount;
        private bool ignited, inscribed, broken, lifted, awake;

        protected override void ResetEmission()
        {
            random = emissionStart;
            lightCount = 0;
            ignited = inscribed = broken = lifted = awake = false;
        }

        private void AddLight(double x, double y, double radius, uint ink, double power, double life)
        {
            lights[lightCount++] = new Flash
            {
                X = x, Y = y, Radius = radius, Ink = ink, Power = power, Life = life, Duration = life
            };
        }

        protected override void AfterParticles()
        {
            for (int i = 0; i < lightCount; i++) lights[i].Life -= Step;
        }

        private void DrawLights()
        {
            for (int i = 0; i < lightCount; i++)
            {
                ref readonly var light = ref lights[i];
                if (light.Life <= 0) continue;
                double k = light.Life / light.Duration;
                painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * k), light.Ink, light.Power * k * k);
            }
        }

        private double Left(double a, double b) => Max(0.05, Min(random.Range(a, b), 4.5 - time));
        private uint GritColor() => colors[Stone + (int)random.Range(2, 5)];

        protected override void Emit()
        {
            if (full) Smoulder(Heat());
            if (!ignited && time >= Ignite)
            {
                ignited = true;
                AddLight(0, -4, 60, colors[4], 0.55, 0.5);
            }
            if (!inscribed && time >= Runes)
            {
                inscribed = true;
                AddLight(0, -4, 50, colors[5], 0.5, 0.35);
            }
            if (full && time > Runes && time < Break)
            {
                if (Chance(0.35))
                    Spawn(Kind.Grit, random.Range(-Inner, Inner), -0.5, random.Range(-20, 20), -random.Range(40, 120),
                        random.Range(0.5, 0.9), GritColor());
                if (Chance(0.1))
                    Spawn(Kind.Dust, random.Range(-Inner, Inner), -1, random.Range(-12, 12), -random.Range(4, 12),
                        random.Range(0.4, 0.7), dust, random.Range(1.5, 2.5));
            }
            if (!broken && time >= Break)
            {
                broken = true;
                AddLight(0, -18, 64, colors[4], 0.9, 0.6);
                AddLight(0, -8, 26, colors[6], 0.8, 0.14);
                if (full) BreakFloor();
            }
            if (full && time > Break && time < Break + 1.2) Heave();
            if (!lifted && time >= Break + 0.64)
            {
                lifted = true;
                AddLight(0, -10, 56, colors[4], 0.6, 0.4);
                for (int i = 18; i < rocks.Length; i++)
                    rocks[i] = new Rock
                    {
                        X = Side() * random.Range(10, 22), Y = -2, Vx = Side() * random.Range(25, 70),
                        Vy = -random.Range(90, 180), Life = random.Range(1.2, 1.8), Angle = random.Range(0, Tau),
                        Spin = random.Range(-12, 12), Size = random.Range(1.2, 2.4)
                    };
            }
            if (!awake && time >= Eyes)
            {
                awake = true;
                foreach (int x in Beast.Glints)
                {
                    AddLight(x, Beast.EyeY, 14, colors[6], 0.7, 0.3);
                    if (!full) continue;
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.Spark, x, Beast.EyeY, random.Range(-90, 90), random.Range(-90, 20), random.Range(0.15, 0.35));
                }
                if (full)
                    for (int i = 0; i < 10; i++)
                    {
                        int s = Side();
                        Spawn(Kind.Dust, s * random.Range(8, 20), -1, s * random.Range(30, 80), -random.Range(3, 10),
                            random.Range(0.4, 0.8), dust, random.Range(1.5, 3));
                    }
            }
            if (full && time > Fade + 0.05 && time < Fade + 0.75 && Chance(0.45))
            {
                int x = (int)random.Range(4, Beast.Size - 4), y = (int)random.Range(2, Beast.Size - 3);
                if (Beast.Cells[y * Beast.Size + x].Shade == 0) return;
                Spawn(Kind.Smoke, x - Beast.Half, y - Beast.Size, random.Range(-6, 6), -random.Range(10, 26),
                    Left(0.9, 1.5), Hex(0x2a1e2a), random.Range(2, 3.4));
                if (Chance(0.3)) Spawn(Kind.Ember, x - Beast.Half, y - Beast.Size, random.Range(-10, 10),
                    -random.Range(15, 40), Left(0.6, 1.2), colors[4]);
            }
        }

        private void Smoulder(double heat)
        {
            if (time < Ignite)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    double angle = PI / 2 + s * (time / Ignite * PI), y = Sin(angle) * Outer * Squash;
                    if (!Chance(0.5)) continue;
                    if (y < -0.5)
                        Spawn(Kind.Spark, Cos(angle) * Outer, y, random.Range(-40, 40), -random.Range(40, 130), random.Range(0.2, 0.45));
                    else
                        Spawn(Kind.Ember, Cos(angle) * Outer, y, random.Range(-20, 20), -random.Range(30, 70),
                            random.Range(0.3, 0.6), colors[6], 1.4);
                }
            }
            if (time > 0.2 && time < Fade + 0.6 && Chance(0.2 * heat))
            {
                double a = random.Range(0, Tau), r = (int)random.Range(0, 3) == 1 ? Inner : Outer;
                Spawn(Kind.Ember, Cos(a) * r, Sin(a) * r * Squash, random.Range(-10, 10), -random.Range(20, 50),
                    Left(0.8, 1.6), colors[5], random.Range(1, 1.8));
            }
            if (time > 0.15 && Chance(0.4 * Min(1, heat)))
            {
                double a = random.Range(0, Tau), r = Chance(0.7) ? Outer : Inner;
                if (time >= Ignite || ArcDistance(a) < time / Ignite * PI)
                    Spawn(Kind.Fire, Cos(a) * r, Sin(a) * r * Squash - 0.5, random.Range(-4, 4), -random.Range(6, 16),
                        random.Range(0.18, 0.4), 0, random.Range(0.8, 1.6) * Min(1, heat), 0, Chance(0.25) ? Flags.Smokes : Flags.None);
            }
            if (time > 0.3 && time < Fade + 0.4 && Chance(0.05 * heat))
            {
                double a = random.Range(0, Tau);
                Spawn(Kind.Smoke, Cos(a) * Outer * 0.9, Sin(a) * Outer * Squash - 1, random.Range(-4, 4),
                    -random.Range(12, 24), Left(1.4, 2.2), 0, random.Range(2.2, 3.4));
            }
        }
    }
}

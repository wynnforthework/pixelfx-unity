using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ThunderclapEffect
    {
        private static readonly uint[] Stone = { Hex(0x655b7a), Hex(0x4a4263), Hex(0x342d45) };
        private readonly LightningImpact.HotSparks hot;
        private readonly PixelFxRandom emissionSeed;
        private readonly bool[] landed = new bool[8];
        // Two lights at the clap and one at each of the four ground contacts.
        private readonly (double X, double Y, double Radius, uint Ink, double Power, double Life, double MaxLife)[] lights =
            new (double, double, double, uint, double, double, double)[6];
        private int lightCount;
        private bool clapped;

        protected override void ResetEmission()
        {
            random = emissionSeed;
            clapped = false;
            lightCount = 0;
            Array.Clear(landed, 0, landed.Length);
            hot?.Advance(0);
        }

        protected override void Emit()
        {
            if (hot != null && time < Clap && Chance(60 * Step))
            {
                double a = random.Range(0, Tau), d = random.Range(16, 30), life = random.Range(0.07, 0.1);
                double speed = d * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, Cos(a) * d, CenterY + Sin(a) * d * 0.8,
                    -Cos(a) * speed, -Sin(a) * speed * 0.8, life, Chance(0.5) ? colors[6] : colors[5]);
            }
            if (time >= Clap && !clapped)
            {
                clapped = true;
                AddLight(0, CenterY - 10, 100, colors[4], 0.65, 0.45);
                AddLight(0, CenterY, 26, White, 0.5, 0.07);
                if (hot != null) EmitBurst();
            }
            for (int i = 0; i < bolts.Length; i++)
            {
                var b = bolts[i];
                if (!b.Down || landed[i] || time < b.Start) continue;
                landed[i] = true;
                AddLight(b.X, -4, 46, colors[4], 0.7, 0.25);
                if (hot != null) EmitImpact(b.X);
            }
            for (int i = 0; i < lightCount; i++) lights[i].Life -= Step;
            if (hot == null) return;
            if (time > Clap && time < Clap + WaveDuration) EmitDebris(Radius((time - Clap) / WaveDuration));
            hot.Advance(time);
        }

        private void EmitBurst()
        {
            for (int i = 0; i < 64; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(170, 380) * (Sin(a) > 0.4 ? 0.5 : 1);
                Spawn(Kind.Spark, Cos(a) * 6, CenterY + Sin(a) * 6, Cos(a) * speed,
                    Sin(a) * speed - 40, random.Range(0.2, 0.55));
            }
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Smoke, random.Range(-8, 8), CenterY + random.Range(-6, 6),
                    random.Range(-25, 25), -random.Range(10, 30), random.Range(0.8, 1.3),
                    Mix(Hex(0x5b5566), colors[4], 0.3), random.Range(4, 7), random.Range(0.05, 0.2));
        }

        private void EmitImpact(double x)
        {
            for (int i = 0; i < 12; i++)
            {
                double angle = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(70, 240);
                Spawn(Kind.Spark, x, -1, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.2, 0.5));
            }
            for (int i = 0; i < 5; i++)
                hot.Add(ref random, x + random.Range(-2, 2), -1, random.Range(-80, 80),
                    -random.Range(60, 180), random.Range(0.4, 0.8));
        }

        private void EmitDebris(double radius)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (Chance(70 * Step))
                    Spawn(Kind.Smoke, side * radius + random.Range(-3, 3), -random.Range(1, 4),
                        side * random.Range(10, 40), -random.Range(5, 20), random.Range(0.6, 1.1),
                        Hex(0x6e6382), random.Range(3, 6) * (1 - 0.4 * (radius / reach)), flags: Flags.Big);
                if (Chance(50 * Step))
                    Spawn(Kind.Grit, side * radius, -1, side * random.Range(10, 60), -random.Range(60, 180),
                        random.Range(0.8, 1.3), Stone[(int)random.Range(0, Stone.Length)], Chance(0.3) ? 2 : 1);
            }
        }

        private void AddLight(double x, double y, double radius, uint ink, double power, double life) =>
            lights[lightCount++] = (x, y, radius, ink, power, life, life);

        private void DrawLights()
        {
            for (int i = 0; i < lightCount; i++)
            {
                var light = lights[i];
                if (light.Life <= 0) continue;
                double k = light.Life / light.MaxLife;
                painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * k), light.Ink, light.Power * k * k);
            }
        }
    }
}

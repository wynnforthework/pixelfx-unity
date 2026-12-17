using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ChainLightningEffect
    {
        // Both upstream particle lists consume the same random stream at spawn time.
        // The orange sparks are drawn last and bounce using the same 120 Hz physics.
        private sealed class HotSparks : ExplosionParticles
        {
            internal HotSparks() : base(1, default, 0,
                (Hex(0xfff3a6), Hex(0xffe26b), Hex(0xff8a2a), Hex(0xf2561d))) { }

            protected override void ResetEmission() { }

            internal void Add(ref PixelFxRandom stream, double x, double y, double vx, double vy, double life)
            {
                random = stream;
                Spawn(Kind.Spark, x, y, vx, vy, life);
                stream = random;
            }

            internal void Draw(PixelPainter painter) => DrawParticles(painter);
        }

        private readonly HotSparks hot;
        private readonly bool[] hit = new bool[Nodes.Length - 1], popped = new bool[Nodes.Length - 1];
        private readonly List<(double X, double Y, double Radius, uint Color, double Power, double Life, double MaxLife)>
            lights = new List<(double, double, double, uint, double, double, double)>(8);

        protected override void ResetEmission()
        {
            Array.Clear(hit, 0, hit.Length);
            Array.Clear(popped, 0, popped.Length);
            lights.Clear();
            hot?.Advance(0);
            for (int i = 0; i < ground.Length; i++) ground[i] = Nodes[i + 1].X + random.Range(-5, 5);
        }

        protected override void Emit()
        {
            var hand = Nodes[0];
            if (hot != null && time < Wind && Chance(70 * Step))
            {
                double a = random.Range(0, Tau), d = random.Range(10, 24), life = random.Range(0.06, 0.1);
                double speed = d * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, hand.X + Cos(a) * d, hand.Y + Sin(a) * d, -Cos(a) * speed, -Sin(a) * speed,
                    life, Chance(0.5) ? colors[6] : colors[5]);
            }
            for (int i = 0; i < ground.Length; i++)
            {
                var (x, y) = Nodes[i + 1];
                if (!hit[i] && time >= Arrival(i))
                {
                    hit[i] = true;
                    lights.Add((x, y, 56, colors[4], 0.85, 0.22, 0.22));
                    lights.Add((x, y, 16, White, 0.7, 0.08, 0.08));
                    if (i == 0) lights.Add((hand.X, hand.Y, 40, colors[4], 0.6, 0.15, 0.15));
                    if (hot != null) EmitHit(i, x, y);
                }
                if (hot != null && hit[i] && time < Release(i)) EmitLink(i, x, y);
                if (!popped[i] && time >= Release(i) + Break)
                {
                    popped[i] = true;
                    if (hot != null) EmitBreak(x, y);
                    lights.Add((x, y, 30, colors[4], 0.5, 0.12, 0.12));
                }
            }
            hot?.Advance(time);
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                light.Life -= Step;
                if (light.Life <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
        }

        private void EmitHit(int i, double x, double y)
        {
            double direction = Atan2(y - Nodes[i].Y, x - Nodes[i].X);
            for (int j = 0; j < 18; j++)
            {
                double a = Chance(0.6) ? direction + random.Range(-1.1, 1.1) : random.Range(0, Tau);
                double speed = random.Range(70, 230);
                Spawn(Kind.Spark, x, y, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.15, 0.4));
            }
            for (int j = 0; j < 5; j++)
                hot.Add(ref random, x + random.Range(-2, 2), y + 2, random.Range(-50, 50),
                    random.Range(-60, 20), random.Range(0.5, 0.9));
            Spawn(Kind.Star, x + random.Range(-4, 4), y - random.Range(3, 7), 0, -6,
                random.Range(0.25, 0.4), colors[6], random.Range(1.5, 2.5));
            for (int j = 0; j < 2; j++)
                Spawn(Kind.Smoke, x + random.Range(-4, 4), y + random.Range(-2, 3), random.Range(-6, 6),
                    -random.Range(8, 16), random.Range(0.7, 1), Mix(Hex(0x5b5566), colors[2], 0.35),
                    random.Range(2, 3.5), random.Range(0.1, 0.25));
        }

        private void EmitLink(int i, double x, double y)
        {
            if (Chance(9 * Step))
            {
                double u = random.Range(0, 1);
                var start = Nodes[i];
                Spawn(Kind.Spark, start.X + (x - start.X) * u, start.Y + (y - start.Y) * u - 2,
                    random.Range(-60, 60), random.Range(-90, 20), random.Range(0.1, 0.25));
            }
            if (Chance(7 * Step))
                Spawn(Kind.Spark, ground[i], -1, random.Range(-70, 70), -random.Range(40, 140), random.Range(0.12, 0.3));
            if (Chance(2 * Step))
                hot.Add(ref random, x + random.Range(-3, 3), y + 3, random.Range(-30, 30),
                    random.Range(-30, 10), random.Range(0.5, 0.8));
        }

        private void EmitBreak(double x, double y)
        {
            for (int j = 0; j < 7; j++)
            {
                double a = random.Range(0, Tau), speed = random.Range(40, 140);
                Spawn(Kind.Spark, x, y, Cos(a) * speed, Sin(a) * speed - 30, random.Range(0.12, 0.3));
            }
            Spawn(Kind.Smoke, x, y, random.Range(-4, 4), -random.Range(10, 16), random.Range(0.55, 0.7),
                Mix(Hex(0x5b5566), colors[2], 0.35), random.Range(2.5, 3.5));
        }

        private void DrawLights()
        {
            foreach (var light in lights)
            {
                double k = light.Life / light.MaxLife;
                painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * k), light.Color, light.Power * k * k);
            }
        }
    }
}

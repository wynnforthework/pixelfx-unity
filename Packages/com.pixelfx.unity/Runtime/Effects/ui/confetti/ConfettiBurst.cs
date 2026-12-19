using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Paper flutter adapted from Sprite Fusion falling leaves, MIT, copyright (c) 2026 Hugo Duprez.
    internal sealed partial class ConfettiEffect
    {
        private struct Paper
        {
            internal double X, Y, Vx, Vy, W, H, Angle, Spin, Flip, FlipRate, Phase, Sway, Rate, Center, Fall;
            internal uint Color;
            internal bool Drifting, Resting;
        }

        private struct Streamer
        {
            internal double Vx, Vy, Phase, Sway, Rate, Center, Curl, Fall;
            internal uint Color;
            internal bool Drifting;
        }

        private sealed class Burst : ExplosionParticles
        {
            private const int PaperCount = 46, RibbonCount = 4;
            internal const int Links = 11;
            private readonly ConfettiEffect effect;
            internal readonly Paper[] Bits = new Paper[PaperCount * 2];
            internal readonly Streamer[] Ribbons = new Streamer[RibbonCount * 2];
            internal readonly (double X, double Y)[] Points = new (double, double)[RibbonCount * 2 * Links];
            internal readonly TransitionLights Lights = new TransitionLights();
            internal double Time => time;
            internal int Papers => fired * PaperCount;
            internal int Strips => fired * RibbonCount;
            private int fired;

            internal Burst(ConfettiEffect effect) : base(effect.seed, default, 0,
                (White, Hex(0xfff3a6), Hex(0xffc23d), Hex(0xff8a2a))) => this.effect = effect;

            protected override void ResetEmission()
            {
                fired = 0;
                Lights.Reset();
            }

            private void Fire(double x, double a)
            {
                double ca = Cos(a), sa = Sin(a), mx = x + ca * 11, my = -1 + sa * 11;
                var c = effect.colors;
                Lights.Add(mx, my, 34, White, 0.6, 0.12);
                Lights.Add(mx, my, 50, c[2], 0.4, 0.4);
                // Keep the paper trajectory identical when auxiliary smoke and sparks are disabled.
                for (int i = 0; i < 6; i++)
                {
                    double vx = ca * random.Range(20, 60) + random.Range(-10, 10), vy = sa * random.Range(20, 60);
                    double life = random.Range(0.6, 1), radius = random.Range(2.5, 4);
                    if (effect.full) Spawn(Kind.Smoke, mx, my, vx, vy, life, Hex(0x5d5660), radius);
                    else random.Range(0, 1);
                }
                for (int i = 0; i < 12; i++)
                {
                    double an = a + random.Range(-0.5, 0.5), speed = random.Range(120, 260), life = random.Range(0.1, 0.25);
                    if (effect.full) Spawn(Kind.Spark, mx, my, Cos(an) * speed, Sin(an) * speed, life);
                    else random.Range(0, 1);
                }
                for (int i = 0; i < PaperCount; i++)
                {
                    double an = a + random.Range(-0.38, 0.38), speed = random.Range(200, 380);
                    Bits[Papers + i] = new Paper
                    {
                        X = mx, Y = my, Vx = Cos(an) * speed, Vy = Sin(an) * speed, Color = c[(int)random.Range(0, 7)],
                        W = random.Range(2, 3), H = random.Range(3, 4.6), Angle = random.Range(0, Tau), Spin = random.Range(-14, 14),
                        Flip = random.Range(0, Tau), FlipRate = random.Range(5, 13), Phase = random.Range(0, Tau),
                        Sway = random.Range(5, 12), Rate = random.Range(2, 3.4), Fall = random.Range(26, 40),
                    };
                }
                for (int i = 0; i < RibbonCount; i++)
                {
                    double an = a + random.Range(-0.25, 0.25), speed = random.Range(220, 330);
                    Ribbons[Strips + i] = new Streamer
                    {
                        Vx = Cos(an) * speed, Vy = Sin(an) * speed, Color = c[(int)random.Range(0, 7)], Phase = random.Range(0, Tau),
                        Sway = random.Range(6, 12), Rate = random.Range(1.5, 2.4), Curl = random.Range(0.7, 1.1), Fall = random.Range(22, 32),
                    };
                    for (int j = 0; j < Links; j++) Points[(Strips + i) * Links + j] = (mx, my);
                }
                fired++;
            }

            protected override void Emit()
            {
                while (fired < Cones.Length && time >= Cones[fired].Start)
                    Fire(Cones[fired].X, Cones[fired].Angle);
                for (int i = 0; i < Papers; i++) Flutter(ref Bits[i]);
                for (int i = 0; i < Strips; i++) Unroll(ref Ribbons[i], i * Links);
                Lights.Update(Step);
            }

            private void Flutter(ref Paper b)
            {
                if (b.Resting) return;
                b.Flip += b.FlipRate * Step;
                if (!b.Drifting)
                {
                    b.Vx -= b.Vx * 3.4 * Step;
                    b.Vy -= b.Vy * 3.4 * Step - 140 * Step;
                    b.X += b.Vx * Step;
                    b.Y += b.Vy * Step;
                    b.Angle += b.Spin * Step;
                    if (b.Vx * b.Vx + b.Vy * b.Vy < 40 * 40)
                    {
                        b.Drifting = true;
                        b.Center = b.X - Sin(b.Phase) * b.Sway;
                    }
                    return;
                }
                b.Phase += b.Rate * Step;
                b.Center += b.Vx * Step;
                b.Vx -= b.Vx * 2 * Step;
                b.X = b.Center + Sin(b.Phase) * b.Sway;
                b.Y += b.Fall * (0.4 + 0.9 * Abs(Cos(b.Phase))) * Step;
                b.Angle = Cos(b.Phase) * 0.9;
                if (b.Y < -1) return;
                b.Y = -0.5;
                b.Resting = true;
                b.Angle = random.Range(-0.3, 0.3);
                b.Flip = 0;
            }

            private void Unroll(ref Streamer r, int start)
            {
                ref var head = ref Points[start];
                if (!r.Drifting)
                {
                    r.Vx -= r.Vx * 3 * Step;
                    r.Vy -= r.Vy * 3 * Step - 120 * Step;
                    head.X += r.Vx * Step;
                    head.Y += r.Vy * Step;
                    if (r.Vx * r.Vx + r.Vy * r.Vy < 35 * 35)
                    {
                        r.Drifting = true;
                        r.Center = head.X - Sin(r.Phase) * r.Sway;
                    }
                }
                else if (head.Y < -1)
                {
                    r.Phase += r.Rate * Step;
                    r.Center += r.Vx * Step;
                    r.Vx -= r.Vx * 2 * Step;
                    head.X = r.Center + Sin(r.Phase) * r.Sway;
                    head.Y += r.Fall * (0.5 + 0.7 * Abs(Cos(r.Phase))) * Step;
                }
                for (int j = start + 1; j < start + Links; j++)
                {
                    var a = Points[j - 1];
                    ref var b = ref Points[j];
                    b.Y = Min(-0.5, b.Y + 20 * Step);
                    double dx = b.X - a.X, dy = b.Y - a.Y, d = Sqrt(dx * dx + dy * dy);
                    if (d > 2.6) b = (a.X + dx / d * 2.6, a.Y + dy / d * 2.6);
                }
            }

            internal void Draw(PixelPainter p, bool back) => DrawParticles(p, back);
        }
    }
}

using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/burn-away.js. Sprite Fusion fire, MIT. See NOTICE.txt.
    internal sealed partial class BurnAwayEffect
    {
        private sealed class Combustion : ExplosionParticles
        {
            private static readonly uint[] Fire =
            {
                White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
                Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712)
            };
            private readonly Fields data;
            private readonly uint warm, bright, smoke, lit;
            private readonly TransitionLights lights = new TransitionLights();
            private int pin, pout;
            private bool closed, popped;

            internal Combustion(int seed, Fields fields, uint[] c, uint warm)
                : base(seed, default, 0, (c[7], c[6], c[4], c[2]), false)
            {
                data = fields;
                this.warm = warm;
                bright = c[7];
                smoke = Mix(Hex(0x8a7276), c[2], 0.2);
                lit = Mix(Hex(0x8a7276), c[3], 0.25);
            }

            protected override void ResetEmission()
            {
                pin = pout = 0;
                closed = popped = false;
                lights.Reset();
            }

            private double R(double a, double b) => random.Range(a, b);

            private void Shed(int i, bool closing)
            {
                double x = i % Width + 0.5, y = i / Width + 0.5, end = closing ? Pop + 0.1 : Period - 0.05;
                double r = R(0, 1), heat = data.Heat[i];
                if ((r -= 0.006) < 0)
                {
                    double life = Min(R(0.18, 0.4), end - time);
                    if (life > 0.08) Spawn(Kind.Fire, x, y - 3, R(-8, 8), -R(25, 50), life, 0, R(0.8, 1.7));
                }
                else if ((r -= closing ? 0.0014 : 0.0005) < 0)
                {
                    double life = Min(closing ? R(0.6, 1.3) : R(0.5, 1), end - time);
                    if (life > 0.2) Spawn(Kind.Ember, x, y - 2, R(-30, 30), -R(40, 100), life, 0, Chance(0.25) ? 2 : 1);
                }
                else if ((r -= (closing ? 0.0006 : 0.0004) + (closing ? 0.0024 : 0.0012) * (heat * heat)) < 0)
                {
                    int count = (int)R(4, 7);
                    double vx = R(-6, 6);
                    bool up = (closing ? data.Closing : data.Opening).NormalY[i] < -0.25;
                    for (int j = 0; j < count; j++)
                    {
                        double life = Min(up ? R(0.8, 1.3) : R(0.35, 0.65), end - (time + j * 0.05));
                        if (life > 0.4) Spawn(Kind.Smoke, x + R(-3.5, 3.5), y - 4 - j * 1.2,
                            vx + R(-3, 3), -R(18, 34), life, smoke, R(2.8, 4.8), j * 0.05);
                    }
                }
                else if ((r -= closing ? 0.0012 : 0.0004) < 0)
                {
                    double life = Min(R(0.9, 1.6), end - time);
                    // Back marks ash inside this one surface. It uses the same RNG and physics as embers.
                    if (life > 0.3) Spawn(Kind.Ember, x, y - 2, R(-18, 18), -R(25, 60), life, flags: Flags.Back);
                }
                else if (r < 0.0004) lights.Add(x, y - 4, R(20, 32), warm, R(0.14, 0.26), R(0.18, 0.4));
            }

            protected override void Emit()
            {
                Field a = data.Closing, b = data.Opening;
                if (time < Cover)
                {
                    double threshold = Threshold(a, true, time);
                    while (pin < Area && a.Value[a.Order[pin]] <= threshold) Shed(a.Order[pin++], true);
                    if (!closed && time >= Close)
                    {
                        closed = true;
                        int i = a.Order[Area - 1], x = i % Width, y = i / Width;
                        lights.Add(x, y, 64, warm, 0.5, 0.4);
                        for (int j = 0; j < 12; j++)
                            Spawn(Kind.Ember, x + R(-6, 6), y + R(-3, 3), R(-50, 50), -R(40, 120), R(0.5, 0.75), 0, Chance(0.3) ? 2 : 1);
                        for (int j = 0; j < 5; j++)
                            Spawn(Kind.Smoke, x + R(-8, 8), y + R(-4, 2), R(-10, 10), -R(12, 28), R(1.1, 1.6), smoke, R(3.5, 5.5), R(0, 0.15));
                    }
                }
                if (time >= Smoulder && time < Pop && Chance(0.1))
                {
                    int i = b.Order[(int)R(0, 401)];
                    double x = i % Width + 0.5, y = i / Width + 0.5;
                    if (Chance(0.6))
                        Spawn(Kind.Smoke, x, y, R(-4, 4), -R(8, 16), Min(R(0.9, 1.4), Period - 0.05 - time), smoke, R(2, 3.5));
                    else Spawn(Kind.Ember, x, y, R(-12, 12), -R(15, 40), R(0.4, 0.8));
                }
                if (!popped && time >= Pop)
                {
                    popped = true;
                    lights.Add(data.X, data.Y, 90, warm, 0.6, 0.45);
                    lights.Add(data.X, data.Y, 34, bright, 0.7, 0.12);
                    for (int j = 0; j < 12; j++)
                    {
                        double angle = R(0, Tau), speed = R(50, 150);
                        Spawn(Kind.Ember, data.X + Cos(angle) * 3, data.Y + Sin(angle) * 2,
                            Cos(angle) * speed, Sin(angle) * speed * 0.7 - 40, R(0.4, 0.9), 0, Chance(0.3) ? 2 : 1);
                    }
                    for (int j = 0; j < 10; j++)
                    {
                        double angle = R(0, Tau), speed = R(120, 260);
                        Spawn(Kind.Spark, data.X, data.Y, Cos(angle) * speed, Sin(angle) * speed - 50, R(0.15, 0.35));
                    }
                }
                if (time >= Pop && time < Open + 0.2)
                {
                    double threshold = Threshold(b, false, time);
                    while (pout < Area && b.Value[b.Order[pout]] <= threshold) Shed(b.Order[pout++], false);
                }
                lights.Update(Step);
            }

            internal void Draw(PixelPainter p)
            {
                bool closing = time < Cover, opening = time >= Smoulder && time < Open + 0.25;
                Field f = closing ? data.Closing : data.Opening;
                double threshold = Threshold(f, closing, time);
                foreach (var q in particles)
                {
                    if (q.Kind != Kind.Smoke || q.Delay > 0) continue;
                    double k = q.Life / q.MaxLife, age = 1 - k;
                    double r = q.Size * (0.65 + Min(1, age * 2.5) * 0.45 + age * 0.4);
                    int i = Max(0, Min(Height - 1, (int)Floor(q.Y))) * Width + Max(0, Min(Width - 1, (int)Floor(q.X)));
                    double edge = closing || opening ? (closing ? threshold - f.Value[i] : f.Value[i] - threshold) : 99;
                    double light = Unit(1 - Abs(edge) / 30);
                    double a = Min(1, age * 12) * Min(1, k * 2.4) * 0.58
                        * (edge > 0 ? 0.05 + 0.95 * light : closing ? 1 : 0.2 + 0.8 * light);
                    if (a < 0.04) continue;
                    uint c = Mix(Mix(Hex(0x2b2630), lit, light), Hex(0x433d48), age * 0.5);
                    p.SoftDisc(q.X, q.Y, r, c, a * 0.45, 0);
                    p.SoftDisc(q.X + r * 0.05, q.Y + r * 0.06, r * 0.74, c, a * 0.62, 0);
                    if (age < 0.5) p.SoftDisc(q.X - r * 0.22, q.Y - r * 0.3, r * 0.5,
                        Mix(c, White, 0.15), a * 0.4 * (1 - age * 2), 0);
                }
                foreach (var q in particles)
                {
                    if (q.Kind != Kind.Ember || (q.Flags & Flags.Back) == 0) continue;
                    double k = q.Life / q.MaxLife;
                    if (k < 0.25 && Sin(time * 40 + q.Seed) < 0) continue;
                    uint c = Hex(k > 0.6 ? 0xa39cabu : k > 0.3 ? 0x7b7484u : 0x5c5664u);
                    p.Dot(q.X, q.Y, c);
                    p.Glow(q.X, q.Y, 4, c, 0.35 * k);
                }
                DrawParticles(p, false, Fire);
                lights.Draw(p);
            }
        }
    }
}

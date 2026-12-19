using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/dark-explosion.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class DarkExplosionEffect
    {
        private sealed partial class DarkExplosionParticles
        {
            private void EmitShards()
            {
                for (int i = 0; i < rocks.Length; i++)
                {
                    bool big = i < 20;
                    double a = random.Range(0, Tau), speed = big ? random.Range(80, 170) : random.Range(130, 220);
                    rocks[i] = new Rock
                    {
                        X = Cos(a) * (Radius * 0.7), Y = CenterY + Sin(a) * (Radius * 0.7),
                        Vx = Cos(a) * speed, Vy = Sin(a) * speed - random.Range(40, 110),
                        Life = random.Range(1.6, 2.6), Angle = random.Range(0, Tau), Spin = random.Range(-16, 16),
                        Size = big ? random.Range(6, 11) : random.Range(3, 4.5)
                    };
                }
            }

            protected override void AdvanceRocks()
            {
                if (!released) return;
                for (int i = 0; i < rocks.Length; i++)
                {
                    ref var b = ref rocks[i];
                    if (b.Life <= 0) continue;
                    bool resting = b.Rest;
                    // AdvanceRock applies full gravity. Obsidian uses three quarters.
                    if (!resting) b.Vy -= Gravity * 0.25 * Step;
                    AdvanceRock(ref b, i < 20 ? 1.3 : 1.7, 0.35);
                    if (b.Life <= 0) continue;
                    if (!resting && b.Rest)
                    {
                        b.Angle = Round(b.Angle / PI) * PI + random.Range(-0.2, 0.2);
                        b.Y = -1;
                    }
                    if (b.Life >= 0.45 || b.Dusted) continue;
                    b.Dusted = true;
                    Puff(Kind.Smoke, b.X, b.Y - 1, random.Range(-4, 4), -random.Range(8, 16),
                        random.Range(0.6, 0.9), random.Range(1.4, 2.4));
                }
            }

            private void DrawShards(PixelPainter p, double light)
            {
                uint rim = colors[light > 0.6 ? 6 : light > 0.3 ? 5 : light > 0.08 ? 4 : 3];
                uint baseRim = colors[Max(3, System.Array.IndexOf(colors, rim) - 1)];
                foreach (var b in rocks)
                {
                    if (b.Life <= 0) continue;
                    double fade = Min(1, b.Life / 0.4), ca = Cos(b.Angle), sa = Sin(b.Angle);
                    int side = sa * b.X + ca * (CenterY - b.Y) > 0 ? 1 : -1;
                    double length = b.Size, width = Max(2, length * 0.55), extent = length * 0.5 + 1.5;
                    p.Shade(b.X - extent, b.Y - extent, b.X + extent, b.Y + extent,
                        (b.X, b.Y, ca, sa, side, length, width, light, rim, baseRim, colors, fade),
                        static (x, y, s) =>
                        {
                            double dx = x - s.X, dy = y - s.Y;
                            double u = dx * s.ca + dy * s.sa, v = (-dx * s.sa + dy * s.ca) * s.side;
                            if (Abs(u) > s.length * 0.5 + 0.4) return default;
                            double half = s.width * 0.5 * (s.length * 0.5 - u) / s.length + 0.4;
                            if (Abs(v) > half) return default;
                            if (u > s.length * 0.5 - 1.3 && s.light > 0.3) return (White, s.fade);
                            if (v > half - 1) return (u > -s.length * 0.25 ? s.rim : s.baseRim, s.fade);
                            return (s.colors[v < -half + 1 ? 1 : 2], s.fade);
                        });
                    if (light > 0.04) p.Glow(b.X, b.Y, 3 + length * 0.6, colors[5], 0.2 * light * fade);
                }
            }
        }
    }
}

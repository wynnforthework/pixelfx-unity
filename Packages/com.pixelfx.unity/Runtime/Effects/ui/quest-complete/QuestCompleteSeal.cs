using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class QuestCompleteEffect
    {
        private void StampSeal(double t, int jx, int jy)
        {
            double drop = Segment(t, Stamp - 0.12, Stamp), pop = t - Pop;
            if (drop <= 0 || pop >= 0.08) return;
            double fall = 1 - drop * drop, squash = t >= Stamp ? Exp(-(t - Stamp) * 30) : 0;
            double scale = 1 + 0.8 * fall, sx = scale * (1 + 0.2 * squash), sy = scale * (1 - 0.2 * squash);
            if (pop > 0) sx = sy = 1 + 0.3 * (pop / 0.08);
            bool flash = (t >= Stamp && t < Stamp + 0.05) || pop > 0;
            if (drop < 1)
            {
                double rx = 10 * (1 - 0.3 * fall);
                painter.Shade(SealX - rx, SealY + 10, SealX + rx, SealY + 14, (rx, drop, ink: colors[8]),
                    static (px, py, s) =>
                    {
                        double dx = (px - SealX) / s.rx, dy = (py - SealY - 12) / 2;
                        return dx * dx + dy * dy <= 1 ? (s.ink, 0.5 * s.drop) : default;
                    });
            }
            double x = SealX + jx, y = SealY - 14 * fall + jy;
            const double margin = 11 * 1.25 + 2;
            painter.Shade(x - margin * sx, y - margin * sy, x + margin * sx, y + margin * sy,
                (x, y, sx, sy, flash, colors), static (px, py, s) =>
                {
                    double dx = (px - s.x) / s.sx, dy = (py - s.y) / s.sy, d = Sqrt(dx * dx + dy * dy);
                    double edge = 11 * (1 + 0.09 * Cos(Atan2(dy, dx) * 14));
                    if (d > edge) return default;
                    if (s.flash) return (edge - d < 1 ? s.colors[5] : White, 1);
                    if (edge - d < 1) return (s.colors[0], 1);
                    double light = -(dx * 0.6 + dy * 0.8) / 11;
                    if (edge - d < 3) return (s.colors[light > 0.3 ? 6 : light > -0.3 ? 5 : 3], 1);
                    if (Abs(d - 11 * 0.66) < 0.5) return (s.colors[light > 0 ? 3 : 2], 1);
                    return (s.colors[light > 0.45 ? 7 : light > 0.1 ? 6 : light > -0.35 ? 5 : 4], 1);
                });
            double k = Segment(t, Stamp + 0.08, Stamp + 0.24);
            if (!flash && k > 0) CheckMark(x, y, sx, sy, k);
            painter.Glow(SealX, SealY, 22, colors[5], 0.3 + (flash ? 0.4 : 0));
        }

        private void CheckMark(double x, double y, double sx, double sy, double k)
        {
            double x0 = x - 5 * sx, x1 = x - 1.5 * sx, y1 = y + 3.5 * sy, x2 = x + 5.5 * sx, y2 = y - 4.5 * sy;
            double a = Sqrt(Pow(x1 - x0, 2) + Pow(y1 - y, 2)), b = Sqrt(Pow(x2 - x1, 2) + Pow(y2 - y1, 2));
            double done = k * (a + b), u = Min(1, done / a), v = Unit((done - a) / b);
            for (int i = 0; i < 2; i++)
            {
                double r = i == 0 ? 2.1 : 1.2;
                uint c = i == 0 ? colors[0] : White;
                if (u > 0) Stroke(x0, y, x0 + (x1 - x0) * u, y + (y1 - y) * u, r, c);
                if (v > 0) Stroke(x1, y1, x1 + (x2 - x1) * v, y1 + (y2 - y1) * v, r, c);
            }
        }

        private void Stroke(double x, double y, double endX, double endY, double r, uint ink)
        {
            double dx = endX - x, dy = endY - y;
            painter.Shade(Min(x, endX) - r, Min(y, endY) - r, Max(x, endX) + r, Max(y, endY) + r,
                (x, y, dx, dy, r, ink, length: dx * dx + dy * dy), static (px, py, s) =>
                {
                    double u = Unit(((px - s.x) * s.dx + (py - s.y) * s.dy) / (s.length == 0 ? 1e-9 : s.length));
                    double a = s.x + s.dx * u - px, b = s.y + s.dy * u - py;
                    return a * a + b * b <= s.r * s.r ? (s.ink, 1) : default;
                });
        }

        private sealed class Stars : ExplosionParticles
        {
            private readonly QuestCompleteEffect effect;
            private readonly TransitionLights lights = new TransitionLights();
            private readonly PixelFxRandom initial;
            private bool stamped, popped;
            internal double Time => time;

            internal Stars(QuestCompleteEffect effect, PixelFxRandom rng)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false)
            {
                this.effect = effect;
                random = initial = rng;
            }

            protected override void ResetEmission()
            {
                stamped = popped = false;
                random = initial;
                lights.Reset();
            }

            protected override void Emit()
            {
                var c = effect.colors;
                if (!stamped && time >= Stamp)
                {
                    stamped = true;
                    lights.Add(SealX, SealY, 40, c[5], 0.7, 0.35);
                    lights.Add(SealX, SealY, 18, White, 0.7, 0.1);
                    if (effect.full) for (int i = 0; i < 12; i++)
                    {
                        double a = i / 12.0 * Tau + random.Range(-0.2, 0.2), v = random.Range(40, 80) * (Cos(a) > 0 ? 0.6 : 1);
                        Spawn(Kind.Star, SealX + Cos(a) * 11, SealY + Sin(a) * 11, Cos(a) * v, Sin(a) * v * 0.7,
                            random.Range(0.25, 0.45), c[7 - (int)random.Range(0, 3)], i % 3 != 0 ? 0.6 : random.Range(1.2, 1.8));
                    }
                }
                double remaining = Period - 0.05 - time;
                if (effect.full && time > Stamp && time < Pop && Chance(0.08))
                    Spawn(Kind.Star, random.Range(-66, 66), random.Range(-8, 8), random.Range(-5, 5), -random.Range(8, 20),
                        Min(random.Range(0.4, 0.8), remaining), c[Chance(0.5) ? 6 : 5], 0.6);
                if (!popped && time >= Pop + 0.05)
                {
                    popped = true;
                    lights.Add(SealX, SealY, 30, c[6], 0.6, 0.2);
                    if (effect.full) for (int i = 0; i < 8; i++)
                    {
                        double a = random.Range(0, Tau), v = random.Range(40, 90);
                        Spawn(Kind.Star, SealX + Cos(a) * 6, SealY + Sin(a) * 6, Cos(a) * v, Sin(a) * v,
                            Min(random.Range(0.25, 0.4), remaining), c[Chance(0.5) ? 7 : 6], i % 2 != 0 ? 0.6 : 1.5);
                    }
                }
                lights.Update(Step);
            }

            internal void Draw(PixelPainter p) => DrawParticles(p);
            internal void Light(PixelPainter p) => lights.Draw(p);
        }
    }
}

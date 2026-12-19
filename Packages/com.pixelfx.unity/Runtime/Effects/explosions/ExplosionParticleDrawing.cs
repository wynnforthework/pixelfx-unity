using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal abstract partial class ExplosionParticles
    {
        private static readonly uint[] Hot = { Hex(0xfff3a6), Hex(0xffe26b), Hex(0xff8a2a), Hex(0xf2561d) };
        private static readonly uint Outline = Hex(0x1a1422);

        protected void DrawBlazes(PixelPainter painter)
        {
            foreach (var b in blazes)
            {
                double k = b.Life / b.MaxLife;
                painter.Dot(b.X, -0.25, k > 0.4 ? (Sin(b.Life * 31 + b.X) > 0 ? Hot[1] : Hot[2]) : Hot[3]);
                painter.Glow(b.X, -0.25, 6 + 5 * k * b.Power, Hot[2], 0.3 * k * b.Power);
            }
        }

        protected void DrawRocks(PixelPainter painter)
        {
            foreach (var rock in rocks)
                if (rock.Life > 0) DrawRock(painter, rock);
        }

        protected void DrawRock(PixelPainter painter, Rock rock, double heat = 0, uint[] fire = null)
        {
            double radius = 0.6 + rock.Size * 0.75, fade = Min(1, rock.Life / 0.5);
            var light = (X: Cos(rock.Angle) * radius * 0.4, Y: Sin(rock.Angle) * radius * 0.4);
            painter.Shade(rock.X - radius - 1, rock.Y - radius - 1, rock.X + radius + 1, rock.Y + radius + 1,
                (rock, radius, light, stone, heat, fire, fade), static (x, y, s) =>
                {
                    double dx = (x - s.rock.X) * 1.15, dy = y - s.rock.Y;
                    double distance = Sqrt(dx * dx + dy * dy);
                    if (distance > s.radius + 0.9) return default;
                    if (distance > s.radius) return (Outline, s.fade);
                    double lit = (x - s.rock.X) * s.light.X + dy * s.light.Y;
                    if (s.heat > 0.08)
                    {
                        double g = s.heat * (1.1 - distance / (s.radius + 0.5)) + (lit > 0.3 ? s.heat * 0.45 : 0);
                        if (g > 0.32) return (s.fire[g > 1 ? 1 : g > 0.8 ? 2 : g > 0.62 ? 3 : g > 0.5 ? 4 : 5], s.fade);
                    }
                    return (lit < -0.4 ? s.stone.Light : lit > 0.6 ? s.stone.Shade : s.stone.Body, s.fade);
                });
            if (heat > 0.05) painter.Glow(rock.X, rock.Y, radius * 2 + 3, fire[3], 0.32 * heat * fade);
        }

        protected void DrawFire(PixelPainter painter, bool back, uint[] fire)
        {
            foreach (var q in particles)
            {
                if (q.Kind != Kind.Fire || q.Delay > 0 || ((q.Flags & Flags.Back) != 0) != back) continue;
                double k = q.Life / q.MaxLife, age = 1 - k;
                int index = Min(7, (int)Floor((Pow(age, 0.62) + q.Seed % 1 * 0.1) * 8));
                double r = q.Size * (0.55 + 0.45 * Min(1, age * 7)) * (1 - age * 0.55);
                uint c = fire[index];
                if (index == 7)
                {
                    painter.SoftDisc(q.X, q.Y, r, c, Min(1, k * 3) * 0.85, 0);
                    continue;
                }
                // Hot fireballs have a darker rim than ordinary fire puffs.
                painter.Circle(q.X, q.Y, r, fire[index + (index <= 2 ? 3 : 2)]);
                painter.Circle(q.X - r * 0.16, q.Y - r * 0.22, r * 0.78, c);
                if (r > 1.6) painter.Circle(q.X, q.Y - r * 0.9, r * 0.42, c);
                if (index <= 3 && r > 1.8)
                    painter.Circle(q.X - r * 0.28, q.Y - r * 0.34, r * 0.36, fire[Max(0, index - 1)]);
                if (index < 6) painter.Glow(q.X, q.Y, r * 2.4 + 2, c, 0.18 * k);
            }
        }

        protected static void DrawGrit(PixelPainter p, Particle q)
        {
            p.Dot(q.X, q.Y, q.Color);
            if (q.Size < 2) return;
            p.Dot(q.X + 1, q.Y, q.Color);
            p.Dot(q.X, q.Y + 1, Scale(q.Color, 0.8));
            p.Dot(q.X + 1, q.Y + 1, Scale(q.Color, 0.7));
        }

        // Without a layer filter the source draws all particles in spawn order, including vapour.
        protected virtual double DustOpacity(double life) => Pow(life, 1.3) * 0.7;

        protected void DrawParticles(PixelPainter p, bool? back = null, uint[] inlineFire = null, bool skipGrit = false, uint haze = 0)
        {
            foreach (var q in particles)
            {
                bool behind = q.Kind == Kind.Smoke || q.Kind == Kind.Dust || q.Kind == Kind.Vapour || (q.Flags & Flags.Back) != 0;
                if (q.Delay > 0 || (back.HasValue && behind != back.Value)) continue;
                double k = q.Life / q.MaxLife;
                switch (q.Kind)
                {
                    case Kind.Vapour:
                        double radius = q.Size * (0.6 + (1 - k) * 0.9);
                        p.SoftDisc(q.X, q.Y, radius, q.Color, Pow(k, 1.3) * 0.45, 0);
                        if (haze != 0) p.Glow(q.X, q.Y, radius * 1.8, haze, 0.16 * k);
                        break;
                    case Kind.Streak:
                        DrawStreak(p, q);
                        break;
                    case Kind.Star:
                        DrawStar(p, q, k);
                        break;
                    case Kind.Mote:
                        DrawMote(p, q, k);
                        break;
                    case Kind.Dust:
                        p.SoftDisc(q.X, q.Y, q.Size * (0.6 + (1 - k) * 0.9), q.Color, DustOpacity(k), 0);
                        break;
                    case Kind.Smoke:
                        FireDrawing.SmokePuff(p, q.X, q.Y, k, q.Size, q.Color, (q.Flags & Flags.Big) != 0, 1);
                        break;
                    case Kind.Fire:
                        if (inlineFire != null)
                            FireDrawing.Puff(p, q.X, q.Y, k, q.Size, q.Seed, inlineFire);
                        break;
                    case Kind.Spark:
                        DrawSpark(p, q, k);
                        break;
                    case Kind.Ember:
                        if (k < 0.25 && Sin(time * 40 + q.Seed) < 0) break;
                        uint ink = SparkColor(k);
                        p.Dot(q.X, q.Y, ink);
                        if (q.Size > 1.5) p.Dot(q.X, q.Y + 1, sparks.Tail);
                        p.Glow(q.X, q.Y, 3 + q.Size, ink, 0.35 * k);
                        break;
                    case Kind.Brand:
                        p.Circle(q.X, q.Y, 1.6, Hot[3]);
                        p.Dot(q.X, q.Y, Sin(time * 40 + q.Seed) > 0 ? Hot[0] : Hot[1]);
                        p.Dot(q.X + 1, q.Y, Hot[1]);
                        p.Glow(q.X, q.Y, 7, Hot[2], 0.45);
                        break;
                    case Kind.Flake:
                        double alpha = Min(1, k * 3);
                        p.Dot(q.X, q.Y, q.Color, alpha);
                        if (q.Size > 1.3)
                        {
                            uint edge = Scale(q.Color, 0.8);
                            p.Dot(q.X - 1, q.Y, edge, alpha * 0.8);
                            p.Dot(q.X + 1, q.Y, edge, alpha * 0.8);
                            p.Dot(q.X, q.Y - 1, edge, alpha * 0.8);
                            p.Dot(q.X, q.Y + 1, edge, alpha * 0.8);
                        }
                        break;
                    case Kind.Grit:
                        if (!skipGrit && k > 0.125) DrawGrit(p, q);
                        break;
                }
            }
        }

        private uint SparkColor(double life) => life > 0.6 ? sparks.Head : life > 0.3 ? sparks.Bright : sparks.Warm;

        private static void DrawStreak(PixelPainter p, Particle q)
        {
            double speed = Sqrt(q.Vx * q.Vx + q.Vy * q.Vy);
            if (speed == 0) speed = 1;
            double dx = q.Vx / speed, dy = q.Vy / speed, length = Max(1, Min(7, speed / 30));
            uint tail = Scale(q.Color, 0.6);
            for (double d = length; d >= 0; d -= 0.5)
                p.Dot(q.X - dx * d, q.Y - dy * d, d < 1 ? White : d < length * 0.5 ? q.Color : tail,
                    d < length * 0.5 ? 1 : 1.2 - d / length);
            p.Glow(q.X, q.Y, 4, q.Color, 0.4);
        }

        private void DrawStar(PixelPainter p, Particle q, double life)
        {
            double twinkle = 0.6 + 0.4 * Sin(time * (8 + q.Seed % 5) + q.Seed);
            if (q.Size < 1)
            {
                if (twinkle * life > 0.25) p.Dot(q.X, q.Y, twinkle > 0.8 ? White : q.Color);
                p.Glow(q.X, q.Y, 3, q.Color, 0.4 * life * twinkle);
                return;
            }
            ExplosionDrawing.Sparkle(p, q.X, q.Y, q.Size * twinkle * Min(1, life * 3),
                q.Color, Scale(q.Color, 0.75), 0.5 * life * twinkle);
        }

        private static void DrawMote(PixelPainter p, Particle q, double life)
        {
            double speed = Sqrt(q.Vx * q.Vx + q.Vy * q.Vy);
            if (speed == 0) speed = 1;
            double length = Min(16, 0.5 + speed * 0.026) * q.Size;
            double dx = q.Vx / speed * length, dy = q.Vy / speed * length, fade = Min(1, life / 0.35);
            p.Line(q.X - dx, q.Y - dy, q.X - dx * 0.35, q.Y - dy * 0.35, Scale(q.Color, 0.55), fade);
            p.Line(q.X - dx * 0.4, q.Y - dy * 0.4, q.X, q.Y, q.Color, fade);
            p.Glow(q.X, q.Y, 2.5 + q.Size, q.Color, 0.4 * life);
        }

        private void DrawSpark(PixelPainter p, Particle q, double life)
        {
            double speed = Sqrt(q.Vx * q.Vx + q.Vy * q.Vy);
            if (speed == 0) speed = 1;
            double length = Min(9, 1 + speed * 0.022);
            double dx = q.Vx / speed * length, dy = q.Vy / speed * length;
            uint ink = SparkColor(life);
            p.Line(q.X - dx, q.Y - dy, q.X - dx * 0.4, q.Y - dy * 0.4, life > 0.5 ? ink : sparks.Tail);
            p.Line(q.X - dx * 0.45, q.Y - dy * 0.45, q.X, q.Y, ink);
            p.Glow(q.X, q.Y, 3, ink, 0.45 * life);
        }
    }
}

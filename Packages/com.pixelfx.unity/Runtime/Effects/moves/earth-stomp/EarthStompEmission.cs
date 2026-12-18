using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class EarthStompEffect
    {
        // 39 chunks erupt. Each of three spikes then sheds at most 17 pairs of chunks.
        private const int MaxRocks = 39 + 3 * 17 * 2;
        private struct ChunkShape
        {
            internal (double X, double Y)[] Points;
            internal int Count;
            internal bool Falling;
        }
        private readonly ChunkShape[] shapes;
        private int rockCount;

        private struct Flash
        {
            internal double X, Y, Radius, Power, Life, Duration;
            internal uint Color;
        }
        private readonly Flash[] flashes = new Flash[9];
        private int flashCount;

        protected override void ResetEmission()
        {
            random = emissionStart;
            rockCount = flashCount = 0;
            foreach (var s in spikes)
            {
                s.Raised = s.Broken = false;
                s.Top = 1;
            }
        }

        private void AddFlash(double x, double y, double radius, uint color, double power, double life)
        {
            flashes[flashCount++] = new Flash { X = x, Y = y, Radius = radius, Color = color,
                Power = power, Life = life, Duration = life };
        }

        protected override void AfterParticles()
        {
            for (int i = 0; i < flashCount; i++) flashes[i].Life -= Step;
        }

        private void DrawLights()
        {
            for (int i = 0; i < flashCount; i++)
            {
                ref var f = ref flashes[i];
                if (f.Life <= 0) continue;
                double k = f.Life / f.Duration;
                painter.Glow(f.X, f.Y, f.Radius * (0.55 + 0.45 * k), f.Color, f.Power * k * k);
            }
        }

        private void AddRock(double x, double y, double vx, double vy, double life, double angle,
            double spin, double size, bool falling = false)
        {
            rocks[rockCount] = new Rock { X = x, Y = y, Vx = vx, Vy = vy, Life = life, Angle = angle, Spin = spin, Size = size };
            ref var shape = ref shapes[rockCount++];
            shape.Falling = falling;
            shape.Count = StoneShape(shape.Points);
        }

        protected override void AdvanceRocks()
        {
            for (int i = 0; i < rockCount; i++)
            {
                ref var r = ref rocks[i];
                if (shapes[i].Falling) AdvanceRock(ref r, 0.3);
                else AdvanceRock(ref r, 0.35, 0.32);
                if (r.Life <= 0 || !r.Rest || r.Dusted) continue;
                r.Dusted = true;
                for (int j = 0; j < 2; j++)
                    Spawn(Kind.Dust, r.X + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(8, 35),
                        -random.Range(2, 14), random.Range(0.3, 0.6), dust2, random.Range(1.3, 2.6));
            }
        }

        protected override void Emit()
        {
            if (full && time < Up) EmitFloor();
            foreach (var s in spikes)
            {
                if (!s.Raised && time >= s.At)
                {
                    s.Raised = true;
                    Erupt(s);
                }
                if (!s.Broken && time >= s.SplitAt)
                {
                    s.Broken = true;
                    AddFlash(s.X, -s.H * 0.5, 30, White, 0.3, 0.08);
                    if (full) Spawn(Kind.Star, s.X + s.Lean * 0.5, -s.H * 0.55, 0, -2, 0.3, colors[7], 2.5);
                }
                if (!full) continue;
                if (s.Broken)
                {
                    double top = TopAt(s);
                    while (s.Top - top > 0.045 || (top <= s.Cut + 1e-6 && s.Top > s.Cut + 1e-6))
                    {
                        double bottom = Max(top, s.Top - 0.11);
                        Crumble(s, bottom, s.Top);
                        s.Top = bottom;
                        if (bottom <= s.Cut + 1e-6) break;
                    }
                    if (time > s.SplitAt + Fall && time < s.SplitAt + Fall + Sink * 0.8 && Chance(0.15))
                        Spawn(Kind.Dust, s.X + random.Range(-s.W / 2, s.W / 2), -random.Range(0, 2),
                            Side() * random.Range(20, 60), -random.Range(0, 5), random.Range(0.4, 0.7), dust2, random.Range(1.5, 3));
                }
                else if (s.Raised) Trickle(s);
            }
        }

        private void EmitFloor()
        {
            double opening = Open;
            foreach (var path in cracks)
            {
                if (!Chance(0.35)) continue;
                var q = path[Min(path.Length - 1, (int)(random.Range(0, opening) * path.Length))];
                Spawn(Kind.Grit, q.X, -1, random.Range(-20, 20), -random.Range(30, 110),
                    random.Range(0.5, 1), Chance(0.5) ? colors[5] : colors[4]);
                if (Chance(0.25))
                    Spawn(Kind.Dust, q.X, -1, random.Range(-15, 15), -random.Range(4, 14),
                        random.Range(0.3, 0.6), dust2, random.Range(1.5, 3));
            }
            if (time > 0.12 && Chance(0.2))
                Spawn(Kind.Dust, Side() * random.Range(10, 16), -random.Range(1, 4), Side() * random.Range(10, 30),
                    -random.Range(4, 12), random.Range(0.4, 0.7), dust2, random.Range(2, 3.5));
        }

        private void Trickle(Spike s)
        {
            if (time > Crack && Chance(0.12))
            {
                double u = random.Range(0.1, 0.7);
                Spawn(Kind.Grit, s.X + s.Lean * u + random.Range(-2, 2), -u * s.H, random.Range(-15, 15),
                    -random.Range(0, 20), random.Range(0.6, 1.1), Chance(0.5) ? colors[5] : colors[4]);
                if (Chance(0.3))
                    Spawn(Kind.Dust, s.X + s.Lean * u, -u * s.H, random.Range(-10, 10), -random.Range(2, 8),
                        random.Range(0.4, 0.7), dust, random.Range(1.5, 2.5));
            }
            if (time > s.At + 0.2 && Chance(0.05))
            {
                double u = random.Range(0.2, 0.8);
                int side = Side();
                Spawn(Kind.Grit, s.X + s.Lean * u + side * (s.W / 2) * (1 - u), -u * s.H,
                    side * random.Range(10, 30), -random.Range(0, 15), random.Range(0.7, 1.2), Chance(0.5) ? colors[6] : colors[5]);
            }
            if (s.Main && time > s.At + 0.25 && Chance(0.03))
                Spawn(Kind.Star, s.X + random.Range(-4, 2), -random.Range(8, s.H * 0.85), 0, -2,
                    random.Range(0.25, 0.45), Chance(0.5) ? colors[7] : glow[3], random.Range(0.8, 2));
        }

        private void Erupt(Spike s)
        {
            double k = s.H / spikes[2].H, scale = 0.6 + 0.4 * k;
            AddFlash(s.X, -s.H * 0.4, 30 * k + 14, White, 0.5 * k + 0.1, 0.1);
            AddFlash(s.X, -10, 60 * k + 20, glow[2], 0.34 * k, 0.5);
            if (!full) return;
            for (int i = 0; i < Round(16 * k) + 3; i++)
            {
                double a = -PI / 2 + random.Range(-1.1, 1.1), speed = random.Range(140, 360) * scale;
                AddRock(s.X + random.Range(-s.W / 3, s.W / 3), -random.Range(1, 6), Cos(a) * speed, Sin(a) * speed,
                    random.Range(1.4, 2.4), random.Range(0, Tau), random.Range(-14, 14), random.Range(1.6, 3.8) * scale);
            }
            for (int i = 0; i < Round(55 * k) + 10; i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.9, speed = random.Range(90, 330) * (1 - 0.35 * Abs(u));
                Spawn(Kind.Grit, s.X + u * s.W * 0.4, -1, Cos(a) * speed, Sin(a) * speed, random.Range(1, 2),
                    colors[((int)random.Range(0, 5)) switch { 0 => 6, 1 => 5, 4 => 3, _ => 4 }], Chance(0.4) ? 2 : 1);
            }
            for (int i = 0; i < Round(9 * k) + 2; i++)
            {
                double a = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(160, 380);
                Spawn(Kind.Spark, s.X, -random.Range(2, 10), Cos(a) * speed, Sin(a) * speed, random.Range(0.15, 0.4));
            }
            for (int i = 0; i < Round(10 * k) + 3; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, s.X + side * random.Range(2, 10), -random.Range(1, 4), side * random.Range(50, 170) * (0.5 + 0.5 * k),
                    -random.Range(3, 16), random.Range(0.9, 1.6), Chance(0.5) ? dust : dust2,
                    random.Range(3, 5.5) * scale, random.Range(0, 0.05), Flags.Big);
            }
            for (int i = 0; i < Round(14 * k) + 4; i++)
            {
                int side = Side();
                Spawn(Kind.Dust, s.X + side * random.Range(0, 8), -random.Range(0, 3), side * random.Range(40, 160),
                    -random.Range(2, 20), random.Range(0.5, 1), Chance(0.5) ? dust : dust2, random.Range(1.5, 3.2));
            }
            for (int i = 0; i < Round(3 * k) + 1; i++)
                Spawn(Kind.Smoke, s.X + random.Range(-6, 6), -random.Range(2, 12), random.Range(-20, 20), -random.Range(15, 45),
                    random.Range(1, 1.6), dust, random.Range(4, 6) * k + 2, random.Range(0.02, 0.12), Flags.Big);
            if (!s.Main) return;
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Star, s.X + random.Range(-5, 5), -random.Range(10, s.H * 0.9), 0, -3,
                    random.Range(0.25, 0.5), colors[7], random.Range(1, 2.2), random.Range(0.1, 0.4));
            for (int i = 0; i < 14; i++)
                Spawn(Kind.Grit, random.Range(-60, 60), -random.Range(110, 125), random.Range(-15, 15), random.Range(10, 60),
                    random.Range(1.2, 1.8), colors[5 - (int)random.Range(0, 3)], Chance(0.35) ? 2 : 1, random.Range(0.25, 0.9));
        }

        private void Crumble(Spike s, double bottom, double top)
        {
            double u = (bottom + top) / 2, halfWidth = s.W / 2 * Pow(1 - u, 0.85);
            for (int half = -1; half <= 1; half += 2)
            {
                if (halfWidth < 0.8 && half > 0) continue;
                double x = s.X + s.Lean * u + half * (Gap(s) / 2 + halfWidth * 0.45 + Tip(s) * u), y = -u * s.H;
                AddRock(x, y, half * random.Range(8, 40) + s.Lean * 0.6, -random.Range(0, 50),
                    Min(random.Range(1.1, 1.6), 3.4 - 0.15 - time), random.Range(0, Tau), random.Range(-8, 8),
                    Min(4.8, Max(1.6, halfWidth * 0.62)), falling: true);
                for (int i = 0; i < 3; i++)
                    Spawn(Kind.Grit, x + random.Range(-2, 2), y + random.Range(-2, 2), half * random.Range(5, 45),
                        -random.Range(10, 70), random.Range(0.9, 1.6), colors[6 - (int)random.Range(0, 4)], Chance(0.35) ? 2 : 1);
            }
            if (Chance(0.5))
                Spawn(Kind.Dust, s.X + s.Lean * top + random.Range(-4, 4), -top * s.H, Side() * random.Range(15, 45),
                    random.Range(20, 60), random.Range(0.35, 0.6), dust, random.Range(2, 3.5));
        }
    }
}

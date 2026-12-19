using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Gather streaks adapted from Sprite Fusion power-up. See NOTICE.txt.
    internal sealed partial class LevelUpEffect
    {
        private struct Letter
        {
            internal int Index, Width;
            internal double Center, Born, Pop, Offset, Speed, Squash, Flash;
            internal bool Landed, Rest, Burst;
        }

        private struct Rush
        {
            internal double X, Y, Vx, Vy, Life, Length;
            internal uint Color;
            internal bool Back;
        }

        private sealed class Rise : ExplosionParticles
        {
            private readonly LevelUpEffect effect;
            private readonly Rush[] streaks = new Rush[120];
            internal readonly TransitionLights Lights = new TransitionLights();
            internal readonly double[] Halos = new double[4];
            internal readonly Letter[] Letters;
            internal readonly (double X, double Y, double Born, double Duration, double Length)[] Stars =
                new (double, double, double, double, double)[8];
            internal double Time => time;
            internal int HaloCount, LetterCount;
            private int streakCount;
            private double nextHalo, gather;
            private bool released;

            internal Rise(LevelUpEffect effect)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]))
            {
                this.effect = effect;
                Letters = new Letter[effect.word.Letters.Length];
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                released = false;
                HaloCount = LetterCount = streakCount = 0;
                nextHalo = Release + 0.03;
                gather = 0;
                Lights.Reset();
                var word = effect.word;
                for (int i = 0; i < word.Letters.Length; i++)
                {
                    var glyph = word.Letters[i];
                    if (glyph.Glyph == null) continue;
                    Letters[LetterCount] = new Letter
                    {
                        Index = i, Width = glyph.Width, Center = -word.Width + (glyph.Left + glyph.Width / 2.0) * 2,
                        Born = 0.5 + LetterCount * 0.05, Pop = Exit + LetterCount * 0.04, Offset = -18, Speed = 60,
                    };
                    LetterCount++;
                }
                for (int i = 0; i < Stars.Length; i++)
                {
                    double x = (i % 2 == 0 ? -1 : 1) * random.Range(20, 60);
                    double y = Baseline - 7 + (Abs(x) < 50 ? Side() * random.Range(11, 18) : random.Range(-14, 14));
                    Stars[i] = (x, y, Shine - 0.1 + i * 0.13 + random.Range(0, 0.05), random.Range(0.32, 0.5), random.Range(3, 6));
                }
            }

            protected override void Emit()
            {
                var c = effect.colors;
                if (effect.full)
                {
                    Gather(c);
                    if (time < Release && Chance(0.12))
                        EmitStar(random.Range(-30, 30), -random.Range(0, 3), 0, -random.Range(10, 30), random.Range(0.3, 0.5), c[6], 0.6);
                }
                if (!released && time >= Release)
                {
                    released = true;
                    Lights.Add(0, -24, 90, c[5], 0.6, 0.7);
                    Lights.Add(0, -8, 40, White, 0.6, 0.12);
                    if (effect.full) Burst(c);
                }
                if (time >= nextHalo && time < Retract - 0.1)
                {
                    Halos[HaloCount++] = time;
                    nextHalo += 0.16;
                }
                if (effect.full) Twinkles(c);
                for (int i = 0; i < LetterCount; i++)
                    if (time >= Letters[i].Born) Drop(ref Letters[i], c);
                Lights.Update(Step);
            }

            private void Gather(uint[] c)
            {
                if (time < Release) gather += Step * 420;
                for (; gather >= 1; gather--)
                {
                    double kind = random.Range(0, 1), v = random.Range(140, 250) * (1 + time * 2);
                    double x, y, tx, ty;
                    if (kind < 0.42)
                    {
                        double a = random.Range(0, Tau), d = random.Range(22, 70);
                        x = Cos(a) * d;
                        y = -1 - Abs(Sin(a)) * d * 0.1;
                        tx = Cos(a) * 3;
                        ty = -1;
                    }
                    else if (kind < 0.84)
                    {
                        double a = random.Range(0, Tau), d = random.Range(34, 64);
                        x = Cos(a) * d;
                        y = Min(-3, -20 + Sin(a) * d * 0.85);
                        tx = Cos(a) * 11;
                        ty = -20 + Sin(a) * 14;
                    }
                    else
                    {
                        if (time < Release * 0.4) continue;
                        x = random.Range(-9, 9);
                        y = -1;
                        tx = x * 0.7;
                        ty = -random.Range(26, 44);
                    }
                    double dx = tx - x, dy = ty - y, length = Sqrt(dx * dx + dy * dy);
                    if (length == 0) length = 1;
                    streaks[streakCount++] = new Rush
                    {
                        X = x, Y = y, Vx = dx / length * v, Vy = dy / length * v, Life = Min(length / v, Release + 0.06 - time),
                        Length = random.Range(5, 9), Color = c[Chance(0.45) ? 6 : 5], Back = kind > 0.84 && Chance(0.5),
                    };
                }
                int live = 0;
                for (int i = 0; i < streakCount; i++)
                {
                    var p = streaks[i];
                    if ((p.Life -= Step) <= 0) continue;
                    p.X += p.Vx * Step;
                    p.Y += p.Vy * Step;
                    streaks[live++] = p;
                }
                streakCount = live;
            }

            private void EmitStar(double x, double y, double vx, double vy, double life, uint c, double size, bool back = false) =>
                Spawn(Kind.Star, x, y, vx, vy, Min(life, Period - 0.05 - time), c, size, flags: back ? Flags.Back : Flags.None);

            private void Burst(uint[] c)
            {
                for (int i = 0; i < 22; i++)
                {
                    double a = i / 22.0 * Tau + random.Range(-0.12, 0.12), v = random.Range(260, 460);
                    double y = -18 + Sin(a) * 8, vx = Cos(a) * v, vy = Sin(a) * v * 0.8;
                    double life = Min(random.Range(0.1, 0.2), Min(vy > 0 ? -y / vy : vy < 0 ? (y + 104) / -vy : 1, 78 / Abs(vx)));
                    Spawn(Kind.Mote, Cos(a) * 6, y, vx, vy, life, c[Chance(0.4) ? 7 : 6], flags: a > 0.3 && a < PI - 0.3 ? Flags.Back : Flags.None);
                }
                for (int i = 0; i < 26; i++)
                {
                    double a = -PI / 2 + random.Range(-1.3, 1.3), v = random.Range(120, 290);
                    Spawn(Kind.Spark, random.Range(-5, 5), -2, Cos(a) * v, Sin(a) * v, random.Range(0.35, 0.8));
                }
                for (int i = 0; i < 16; i++)
                    EmitStar(random.Range(-10, 10), random.Range(-36, -4), random.Range(-30, 30), -random.Range(15, 60),
                        random.Range(0.6, 1.3), c[7 - (int)random.Range(0, 3)], Chance(0.35) ? random.Range(1.5, 2.6) : random.Range(0.4, 0.9), Chance(0.4));
            }

            private void Twinkles(uint[] c)
            {
                if (time > Release && time < Retract + 0.1 && Chance(0.5))
                {
                    int side = Side();
                    double y = random.Range(-4, -60), vy = -random.Range(140, 260);
                    Spawn(Kind.Mote, side * random.Range(0.75, 1.6) * HalfWidth(time), y, 0, vy,
                        Min(random.Range(0.16, 0.32), (y + 96) / -vy), c[Chance(0.5) ? 7 : 6], random.Range(0.6, 1),
                        flags: Chance(0.5) ? Flags.Back : Flags.None);
                }
                if (time > Release && time < 2.4 && Chance(0.14 * (1 - Segment(time, 1.6, 2.4))))
                    Spawn(Kind.Ember, random.Range(-20, 20), -random.Range(1, 30), random.Range(-15, 15), -random.Range(20, 55),
                        Min(random.Range(0.8, 1.6), Period - 0.05 - time), c[5], random.Range(1, 2), flags: Chance(0.4) ? Flags.Back : Flags.None);
                var shape = effect.shape;
                if (shape.HasBody && time > Release + 0.1 && time < 2.2 && Chance(0.09))
                {
                    for (int n = 0; n < 12; n++)
                    {
                        int i = (int)random.Range(0, shape.Width), j = (int)random.Range(0, shape.Height);
                        if (!shape.Covered(i, j)) continue;
                        EmitStar(shape.Left + i + 0.5, shape.Top + j + 0.5, random.Range(-8, 8), -random.Range(14, 34),
                            random.Range(0.6, 1.1), c[7 - (int)random.Range(0, 3)], Chance(0.2) ? 1.5 : 0.6, Chance(0.5));
                        break;
                    }
                }
                if (time > 1 && time < 2.5 && Chance(0.13))
                {
                    bool up = Chance(0.6);
                    double x = up ? random.Range(-58, 58) : random.Range(-20, 20);
                    double y = up ? Baseline - 7 + random.Range(-16, 16) : random.Range(-44, -6);
                    double vx = random.Range(-6, 6), vy = -random.Range(4, 14), life = random.Range(0.4, 0.8);
                    int pick = (int)random.Range(0, 4);
                    EmitStar(x, y, vx, vy, life, c[pick == 0 ? 7 : pick == 3 ? 5 : 6], Chance(0.3) ? random.Range(1.5, 2.4) : 0.6, Chance(0.3));
                }
            }

            private void Drop(ref Letter letter, uint[] c)
            {
                if (!letter.Rest)
                {
                    letter.Speed += 1700 * Step;
                    letter.Offset += letter.Speed * Step;
                    if (letter.Offset >= 0 && letter.Speed > 0)
                    {
                        letter.Offset = 0;
                        if (letter.Speed > 110)
                        {
                            letter.Squash = 1;
                            if (!letter.Landed)
                            {
                                letter.Landed = true;
                                letter.Flash = 1;
                                Lights.Add(letter.Center, Baseline - 7, 18, c[5], 0.55, 0.25);
                                if (effect.full) for (int side = -1; side <= 1; side += 2)
                                    EmitStar(letter.Center + side * letter.Width, Baseline - random.Range(0, 3),
                                        side * random.Range(15, 40), -random.Range(5, 25), random.Range(0.25, 0.45), c[6], random.Range(0.5, 1.2));
                            }
                            letter.Speed *= -0.3;
                        }
                        else
                        {
                            letter.Speed = 0;
                            letter.Rest = true;
                        }
                    }
                }
                letter.Squash = Max(0, letter.Squash - Step / 0.1);
                letter.Flash = Max(0, letter.Flash - Step / 0.12);
                if (!effect.full || letter.Burst || time < letter.Pop + 0.06) return;
                letter.Burst = true;
                for (int i = 0; i < 3; i++)
                {
                    double a = random.Range(0, Tau), v = random.Range(20, 55);
                    EmitStar(letter.Center + random.Range(-3, 3), Baseline - 7 + random.Range(-4, 4),
                        Cos(a) * v, Sin(a) * v - 15, random.Range(0.3, 0.6), Chance(0.5) ? c[7] : c[6], i == 0 ? random.Range(1.2, 2) : 0.6);
                }
            }

            internal void Draw(PixelPainter p, bool back)
            {
                DrawParticles(p, back);
                for (int i = 0; i < streakCount; i++)
                {
                    var m = streaks[i];
                    if (m.Back != back) continue;
                    double v = Sqrt(m.Vx * m.Vx + m.Vy * m.Vy), dx = m.Vx / v * m.Length, dy = m.Vy / v * m.Length;
                    p.Line(m.X - dx, m.Y - dy, m.X - dx * 0.4, m.Y - dy * 0.4, m.Color);
                    p.Line(m.X - dx * 0.35, m.Y - dy * 0.35, m.X, m.Y, White);
                    p.Glow(m.X, m.Y, 4, effect.colors[5], 0.25);
                }
            }
        }
    }
}

using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/disintegrate.js. Emit in row order so the seeded
    // colors and gusts stay reproducible when the editor seeks backwards.
    internal sealed partial class DisintegrateEffect
    {
        private sealed partial class Simulation
        {
            private struct Mote
            {
                internal double X, Y, Vx, Vy, Life, MaxLife, Lift, Phase;
                internal uint Ink;
                internal int Ramp;
                internal bool Short, Ash, Own, Rest;
            }

            private Mote[] motes = Array.Empty<Mote>();
            private int moteCount;
            private double flashLight, flashCore;

            protected override void Emit()
            {
                if (full && time < Flash - 0.05 && Chance(0.55))
                {
                    double a = random.Range(0, Tau), d = random.Range(22, 44), life = random.Range(0.16, 0.26);
                    double speed = d * 3 / (Exp(3 * life) - 1);
                    double x = Cos(a) * d, y = Min(Core + Sin(a) * d * 0.9, -3);
                    double length = Sqrt(x * x + (y - Core) * (y - Core));
                    Spawn(Kind.Streak, x, y, -x / length * speed, (Core - y) / length * speed, life,
                        Chance(0.5) ? colors[6] : colors[5]);
                }
                if (time >= Flash && time - Step < Flash)
                {
                    flashLight = 0.6;
                    flashCore = 0.14;
                    if (full) EmitStars();
                }

                if (time >= Start && remaining > 0)
                {
                    double f = Front(time);
                    for (int i = 0; i < count; i++)
                    {
                        ref var b = ref cells[body[i]];
                        if (b.Gone || b.Key >= f) continue;
                        b.Gone = true;
                        remaining--;
                        if (full) Release(b);
                    }
                }
                if (moteCount > 0) UpdateMotes();
            }

            private void EmitStars()
            {
                for (int i = 0; i < 14; i++)
                {
                    double angle = random.Range(0, Tau), speed = random.Range(50, 150);
                    double x = random.Range(-6, 6), y = Core + random.Range(-10, 10), life = random.Range(0.35, 0.8);
                    int pick = (int)random.Range(0, 3);
                    Spawn(Kind.Star, x, y, Cos(angle) * speed, Sin(angle) * speed * 0.7 - 25, life,
                        pick == 0 ? White : colors[7 - pick], random.Range(0.6, 1.8));
                }
            }

            protected override void AfterParticles()
            {
                flashLight -= Step;
                flashCore -= Step;
            }

            private void Release(in Cell b)
            {
                bool ash = b.Y > -9 && Chance(0.22);
                bool brief = !ash && Chance(0.42);
                if (!ash && !brief && Chance(0.07))
                {
                    Spawn(Kind.Star, b.X, b.Y, random.Range(-6, 14) * wind, random.Range(-26, -8),
                        random.Range(0.6, 1.1), Chance(0.5) ? colors[6] : White, random.Range(1, 2.2));
                    return;
                }
                double life = ash ? random.Range(0.7, 1.2) : brief ? random.Range(0.25, 0.5) : random.Range(0.9, 1.7);
                double outward = (b.X + 0.5) * random.Range(2, 6);
                motes[moteCount++] = new Mote
                {
                    X = b.X + 0.5, Y = b.Y + 0.5, Vx = (outward + random.Range(-6, 16)) * (ash ? 0.4 : 1),
                    Vy = ash ? random.Range(-30, -8) : random.Range(-46, -8),
                    Life = life, MaxLife = life, Ink = b.Ink, Ash = ash, Short = brief,
                    Lift = random.Range(0.4, 1.4), Ramp = Chance(0.3) ? 1 : Chance(0.3) ? 2 : 0,
                    Own = Chance(0.2), Phase = random.Range(0, 100)
                };
            }

            private void UpdateMotes()
            {
                double gust = (0.7 + 0.5 * (FireDrawing.Noise(time * 1.6, 11) * 0.5 + 0.5))
                    * (1 - 0.55 * Smooth(Start + Peel, Start + Peel + 1.2, time));
                int alive = 0;
                for (int i = 0; i < moteCount; i++)
                {
                    var m = motes[i];
                    if ((m.Life -= Step) <= 0) continue;
                    if (m.Ash)
                    {
                        if (!m.Rest) Settle(ref m, gust);
                    }
                    else
                    {
                        double k = Min(1, (m.MaxLife - m.Life) / 0.15);
                        double swirl = SciFiNoise.TileNoise(m.X * 0.07, m.Y * 0.07 - time * 0.8, 0, 0, 3);
                        double lift = SciFiNoise.TileNoise(m.X * 0.06 + 40, m.Y * 0.06 - time * 1.1, 0, 0, 5);
                        double drag = m.Short ? 3 : 1.5;
                        m.Vx += (wind * (100 * gust + 30 * swirl) * k - m.Vx * drag) * Step;
                        m.Vy += ((-30 * m.Lift + 42 * lift) * k - m.Vy * drag) * Step;
                        m.X += m.Vx * Step;
                        m.Y += m.Vy * Step;
                    }
                    motes[alive++] = m;
                }
                moteCount = alive;
            }

            private void Settle(ref Mote m, double gust)
            {
                m.Vx += (wind * 30 * gust - m.Vx * 1.2) * Step;
                m.Vy += 260 * Step - m.Vy * 1.2 * Step;
                m.X += m.Vx * Step;
                m.Y += m.Vy * Step;
                if (m.Vy <= 0 || m.Y < -0.5) return;
                if (m.Vy > 50)
                {
                    m.Vy *= -0.35;
                    m.Vx *= 0.6;
                    m.Y = -0.6;
                }
                else
                {
                    m.Rest = true;
                    m.Y = -0.5;
                }
            }

            private uint CoolingColor(in Mote m)
            {
                double age = m.MaxLife - m.Life;
                if (age < 0.034) return Mix(m.Ink, White, 0.55);
                if (age < 0.06) return White;
                var ramp = cooling[m.Ramp];
                if (age < 0.15 || (!m.Ash && !m.Short && Sin(time * 21 + m.Phase) > 0.8)) return ramp[0];
                double u = (age - 0.15) / Max(0.05, m.MaxLife - 0.15);
                uint ink = ramp[1 + Min(2, (int)Floor(u * 3))];
                return m.Own && u < 0.5 ? Mix(m.Ink, ink, 0.55) : ink;
            }

            internal void DrawDebris()
            {
                for (int i = 0; i < moteCount; i++)
                {
                    ref var m = ref motes[i];
                    double k = m.Life / m.MaxLife, alpha = Min(1, k / 0.35);
                    uint ink = CoolingColor(m);
                    if (m.Ash)
                    {
                        painter.Dot(m.X, m.Y, ink, alpha);
                        painter.Glow(m.X, m.Y, 3, colors[5], 0.3 * k);
                        continue;
                    }
                    if (!m.Short)
                    {
                        double speed = Sqrt(m.Vx * m.Vx + m.Vy * m.Vy);
                        if (speed > 30) painter.Dot(m.X - m.Vx / speed * 1.2, m.Y - m.Vy / speed * 1.2,
                            Scale(ink, 0.6), alpha * 0.85);
                        if (speed > 85) painter.Dot(m.X - m.Vx / speed * 2.4, m.Y - m.Vy / speed * 2.4,
                            Scale(ink, 0.4), alpha * 0.6);
                    }
                    painter.Dot(m.X, m.Y, ink, alpha);
                    if (k > 0.15) painter.Glow(m.X, m.Y, 2.5, ink, (m.Short ? 0.16 : 0.11) * k);
                }
                if (full) DrawParticles(painter, false);
                Light(64, colors[4], 0.85, flashLight / 0.6);
                Light(30, White, 0.8, flashCore / 0.14);
            }

            private void Light(double radius, uint ink, double power, double k)
            {
                if (k > 0) painter.Glow(0, Core, radius * (0.55 + 0.45 * k), ink, power * k * k);
            }
        }
    }
}

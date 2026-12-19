using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SpawnPortalEffect
    {
        private struct Swirl
        {
            internal double Angle, Radius, Speed, Inward;
            internal uint Ink;
        }

        private struct Ring
        {
            internal double Start, Life, From, To, Thickness;
            internal bool Hot;
        }

        private struct Flash
        {
            internal double X, Y, Radius, Power, Life, Duration;
            internal uint Ink;
        }

        private readonly List<Swirl> swirl = new List<Swirl>(96);
        private readonly Ring[] rings = new Ring[4];
        // Opening, two puffs, burst pair, five wisp impacts and the final pair.
        private readonly Flash[] lights = new Flash[12];
        private int ringCount, lightCount;
        private bool opened, firstPulse, secondPulse, erupted, collapsed;

        protected override void ResetEmission()
        {
            swirl.Clear();
            ringCount = lightCount = wispCount = 0;
            opened = firstPulse = secondPulse = erupted = collapsed = false;
        }

        private void AddLight(double x, double y, double radius, uint ink, double power, double life)
        {
            lights[lightCount++] = new Flash
            {
                X = x, Y = y, Radius = radius, Ink = ink, Power = power, Life = life, Duration = life
            };
        }

        private void DrawLights()
        {
            for (int i = 0; i < lightCount; i++)
            {
                ref readonly var light = ref lights[i];
                if (light.Life <= 0) continue;
                double k = light.Life / light.Duration;
                painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * k), light.Ink, light.Power * k * k);
            }
        }

        private void AddRing(double delay, double life, double from, double to, double thickness, bool hot)
        {
            rings[ringCount++] = new Ring
            {
                Start = time + delay, Life = life, From = from, To = to, Thickness = thickness, Hot = hot
            };
        }

        protected override void Emit()
        {
            bool closing = time > Shut && time < Pop;
            if (full) Pull(closing);
            if (!opened && time >= Open * 0.7)
            {
                opened = true;
                AddLight(0, -8, 50, colors[4], 0.75, 0.45);
                AddRing(0, 0.42, width * 0.8, width * 1.9, 2.5, true);
                if (full)
                    for (int i = 0; i < 8; i++)
                        Spawn(Kind.Dust, Side() * random.Range(0.7, 1.1) * width, -1, Side() * random.Range(10, 45),
                            -random.Range(4, 14), random.Range(0.4, 0.7), Dust, random.Range(1.5, 3));
            }
            if (!firstPulse && time >= 0.52)
            {
                firstPulse = true;
                if (full) { Puff(6, false, 34); Sparks(8, 210, 0.55); }
                AddLight(0, -6, 44, colors[4], 0.6, 0.3);
            }
            if (!secondPulse && time >= 0.76)
            {
                secondPulse = true;
                if (full) { Puff(8, false, 40); Sparks(12, 240, 0.6); }
                AddLight(0, -6, 48, colors[4], 0.65, 0.3);
            }
            if (!erupted && time >= Burst)
            {
                erupted = true;
                AddLight(0, -26, 74, colors[4], 1, 0.75);
                AddLight(0, -10, 40, White, 0.85, 0.14);
                AddRing(0, 0.55, width, width * 2.5, 3.5, true);
                AddRing(0.06, 0.45, width * 0.8, width * 1.8, 2, false);
                if (full) Erupt();
            }
            if (full && time > Open && time < Shut && Chance(0.16)) Puff(1, false, 22);
            if (full && time > Open && time < Shut + 0.1 && Chance(0.06)) Sparks(1, 160, 0.4);
            if (!collapsed && time >= Pop)
            {
                collapsed = true;
                AddLight(0, -4, 50, colors[4], 0.95, 0.5);
                AddLight(0, -2, 28, White, 0.9, 0.12);
                AddRing(0, 0.35, 2, width * 1.9, 2.5, true);
                if (full) Collapse();
            }
            if (!full) return;
            for (int i = swirl.Count - 1; i >= 0; i--)
            {
                var mote = swirl[i];
                double speed = closing ? 2.4 : 1;
                mote.Angle += mote.Speed * speed * Step * (1.4 / Max(0.3, mote.Radius));
                mote.Radius -= mote.Inward * speed * Step;
                if (mote.Radius < 0.25 || time > Pop) swirl.RemoveAt(i);
                else swirl[i] = mote;
            }
            AdvanceWisps();
        }

        protected override void AfterParticles()
        {
            for (int i = 0; i < lightCount; i++) lights[i].Life -= Step;
        }

        private void Pull(bool closing)
        {
            if ((time < Open + 0.15 || closing) && Chance(0.55))
            {
                int side = Side();
                double distance = random.Range(width * 1.3, width * 2.4), life = random.Range(0.18, 0.3);
                double speed = distance * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, side * distance, -random.Range(0, 3), -side * speed, random.Range(-2, 2),
                    life, Chance(0.5) ? colors[6] : colors[5]);
            }
            if (time > 0.1 && time < Pop - 0.1 && Chance(closing ? 0.85 : time < Burst ? 0.55 : 0.1))
            {
                double a = random.Range(PI * 1.03, PI * 1.97), d = random.Range(40, 86), life = random.Range(0.24, 0.42);
                double x = Cos(a) * d * 1.08, y = Sin(a) * d * 0.85, length = Sqrt(x * x + y * y);
                double speed = 0.6 * length / (1 - Exp(-0.6 * life));
                int pick = (int)random.Range(0, 5);
                Spawn(Kind.Mote, x, y, -x / length * speed, -y / length * speed, life,
                    pick == 0 ? White : colors[pick == 1 ? 6 : pick == 4 ? 4 : 5], random.Range(1, 1.7));
            }
            if (time < Pop && time > 0.12 && Chance(closing ? 0.5 : 0.25))
            {
                var mote = new Swirl
                {
                    Radius = random.Range(1.1, 1.5), Angle = random.Range(0, Tau),
                    Speed = random.Range(2.2, 4), Inward = random.Range(0.3, 0.7)
                };
                int pick = (int)random.Range(0, 4);
                mote.Ink = pick == 0 ? White : colors[pick == 3 ? 5 : 6];
                swirl.Add(mote);
            }
        }

        private void Puff(int count, bool big, double speed)
        {
            for (int i = 0; i < count; i++)
            {
                double a = random.Range(0, Tau), d = random.Range(0, 0.55) * width;
                Spawn(Kind.Smoke, Cos(a) * d, Sin(a) * d * Squash - 2, random.Range(-1, 1) * speed * 0.6,
                    -random.Range(0.4, 1) * speed, random.Range(1.2, 2.2) * (big ? 1.15 : 0.8),
                    smoke[(int)random.Range(0, 3)], random.Range(2.8, 4.6) * (big ? 1.15 : 0.9),
                    random.Range(0, big ? 0.3 : 0.1), big ? Flags.Big : Flags.None);
            }
        }

        private void Sparks(int count, double up, double spread)
        {
            for (int i = 0; i < count; i++)
            {
                double a = -PI / 2 + random.Range(-spread, spread), speed = random.Range(0.5, 1) * up;
                Spawn(Kind.Spark, random.Range(-0.5, 0.5) * width, -1, Cos(a) * speed, Sin(a) * speed, random.Range(0.35, 0.8));
            }
        }

        private void Collapse()
        {
            for (int i = 0; i < 18; i++)
            {
                double a = random.Range(-PI, 0), speed = random.Range(90, 270);
                Spawn(Kind.Spark, 0, -1, Cos(a) * speed, Sin(a) * speed * 0.8, random.Range(0.25, 0.6));
            }
            for (int i = 0; i < 9; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(30, 95);
                Spawn(Kind.Star, 0, -2, Cos(a) * speed, Sin(a) * speed * 0.5 - 20, random.Range(0.4, 0.9),
                    Chance(0.5) ? White : colors[6], random.Range(0.8, 1.8));
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Smoke, random.Range(-6, 6), -random.Range(1, 4), random.Range(-34, 34),
                    -random.Range(10, 30), random.Range(0.8, 1.3), smoke[2], random.Range(2.5, 4.5));
            for (int i = 0; i < 14; i++)
                Spawn(Kind.Star, random.Range(-1, 1) * width * 0.9, -random.Range(0.5, 2), random.Range(-4, 4),
                    -random.Range(0, 4), random.Range(0.6, 1.4), Chance(1.0 / 3) ? colors[6] : colors[5],
                    random.Range(0.4, 0.9), random.Range(0, 0.25));
        }
    }
}

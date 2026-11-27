using System.Collections.Generic;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class FlamethrowerEffect
    {
        private struct Curl
        {
            internal double Born, Angle, Radius, Spin, Rise, Offset, FlameLife, SmokeLife, Size, Variation;
        }

        private struct Drop
        {
            internal double Born, Distance, Vx, Vy, Life;
        }

        private struct CoughSpark
        {
            internal double Born, Cue, Angle, Speed, Life;
        }

        private struct CoughFlame
        {
            internal double Born, Cue, Speed, Vy, Life, Size;
        }

        private Curl[] curls;
        private Drop[] drops;
        private CoughSpark[] sparks;
        private CoughFlame[] blobs;
        private List<(double Progress, double X, double Y, double Flow, int Index)> fire;

        private void InitParticles()
        {
            curls = new Curl[80];
            fire = new List<(double, double, double, double, int)>(curls.Length);
            for (int i = 0; i < curls.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 100), i);
                curls[i] = new Curl
                {
                    Born = r.Range(0, Period), Angle = r.Range(-0.3, 0.5), Radius = r.Range(9, 15), Spin = r.Range(5, 7.5),
                    Rise = r.Range(4, 12), Offset = r.Range(-6, 2), FlameLife = r.Range(0.38, 0.62), SmokeLife = r.Range(0.6, 1.0),
                    Size = r.Range(2.4, 4.4), Variation = r.Range(0, 1),
                };
            }
            drops = new Drop[10];
            for (int i = 0; i < drops.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 200), i);
                drops[i] = new Drop
                {
                    Born = r.Range(0, Period), Distance = r.Range(20, 95), Vx = Speed * r.Range(0.3, 0.6),
                    Vy = r.Range(-25, 15), Life = r.Range(0.35, 0.6),
                };
            }
            sparks = new CoughSpark[12];
            for (int i = 0; i < sparks.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 300), i);
                sparks[i] = new CoughSpark
                {
                    Born = r.Range(0, Period), Cue = Cough + r.Range(0, 0.08), Angle = r.Range(-0.8, 0.8),
                    Speed = r.Range(120, 240), Life = r.Range(0.2, 0.45),
                };
            }
            blobs = new CoughFlame[5];
            for (int i = 0; i < blobs.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 350), i);
                blobs[i] = new CoughFlame
                {
                    Born = r.Range(0, Period), Cue = Cough + r.Range(0.01, 0.1), Speed = r.Range(90, 170),
                    Vy = r.Range(-30, 10), Life = r.Range(0.25, 0.4), Size = r.Range(1.6, 2.6),
                };
            }
        }

        private void DrawTipParticles(double time)
        {
            fire.Clear();
            double center = Center(Reach, time);
            for (int i = 0; i < curls.Length; i++)
            {
                var q = curls[i];
                double age = Wrap(time - q.Born);
                double flow = Flow(time - age - Reach / Speed);
                if (flow < 0.4) continue;
                double a = Min(age, q.FlameLife) * q.Spin + q.Angle;
                double x = Reach + q.Offset + q.Radius * Sin(a);
                double y = center - q.Radius * (1 - Cos(a)) - q.Rise * age;
                if (age < q.FlameLife)
                    fire.Add((age / q.FlameLife, x, y, flow, i));
                else
                {
                    double elapsed = age - q.FlameLife;
                    if (elapsed < q.SmokeLife)
                        SmokePuff(painter, x - elapsed * 6, y - elapsed * 16, 1 - elapsed / q.SmokeLife,
                            q.Size * 1.2, smokeInk, true, 0.85);
                }
            }

            fire.Sort(static (a, b) =>
            {
                int order = b.Progress.CompareTo(a.Progress);
                return order != 0 ? order : a.Index.CompareTo(b.Index);
            });
            foreach (var (u, x, y, flow, index) in fire)
            {
                var q = curls[index];
                Puff(painter, x, y, 1 - u, q.Size * (0.8 + 1.1 * u) * flow, q.Variation, heat, 0.1);
            }
        }

        private void DrawDrops(double time)
        {
            foreach (var q in drops)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life || Flow(time - age - q.Distance / Speed) < 0.5) continue;
                double center = Center(q.Distance, time);
                for (int j = 4; j >= 1; j--)
                {
                    double a = age - j * 0.035;
                    if (a < 0) continue;
                    var (trailX, _) = Drift(q.Distance, q.Vx, 0, 1.2, a);
                    var (trailY, _) = Drift(center, q.Vy, 260, 0.5, a);
                    Puff(painter, trailX, trailY, 1 - Min(0.99, j * 0.18 + age / q.Life * 0.4),
                        1.8 - j * 0.25, 0.3, heat, 0.06);
                }
                var (x, _) = Drift(q.Distance, q.Vx, 0, 1.2, age);
                var (y, _) = Drift(center, q.Vy, 260, 0.5, age);
                double k = 1 - age / q.Life;
                painter.Dot(x, y, heat[k > 0.5 ? 0 : 2]);
                painter.Dot(x + 1, y, heat[3]);
                painter.Glow(x, y, 6, heat[3], 0.45 * k);
            }
        }

        private void DrawCough(double time)
        {
            foreach (var q in sparks)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life || Abs(Wrap(time - age) - q.Cue) > 0.06) continue;
                var (x, vx) = Drift(4, Cos(q.Angle) * q.Speed, 0, 2.5, age);
                var (y, vy) = Drift(0, Sin(q.Angle) * q.Speed, 300, 2.5, age);
                Spark(painter, x, y, vx, vy, 1 - age / q.Life, heat);
            }

            foreach (var q in blobs)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life || Abs(Wrap(time - age) - q.Cue) > 0.05) continue;
                var (x, _) = Drift(4, q.Speed, 0, 2, age);
                var (y, _) = Drift(0, q.Vy, 200, 1, age);
                Puff(painter, x, y, 1 - age / q.Life, q.Size, 0.2, heat, 0.1, -0.86, -0.5);
            }
            double elapsed = Wrap(time) - Cough;
            if (elapsed > 0 && elapsed < 0.7)
                SmokePuff(painter, 8 + elapsed * 20, -elapsed * 18, 1 - elapsed / 0.7, 3, smokeInk, false, 0.8);
        }
    }
}

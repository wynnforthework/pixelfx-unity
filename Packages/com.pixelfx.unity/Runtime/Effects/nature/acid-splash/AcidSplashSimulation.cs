using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/acid-splash.js. See NOTICE.txt.
    internal sealed partial class AcidSplashEffect
    {
        private struct Spike
        {
            internal double Angle, Height, Radius;
            internal bool Shed;
        }

        private struct Steam
        {
            internal double X, Y, Start, Life, Rise, Length, Amplitude, Frequency, Phase, Drift;
        }

        private readonly Spike[] spikes = new Spike[13];
        private readonly double[] roughness = new double[80];
        private readonly List<Steam> steam = new List<Steam>(128);
        private readonly List<(double x, double start, double width)> stains =
            new List<(double, double, double)>(128);
        private readonly List<(double x, double y, double start)> pops =
            new List<(double, double, double)>(16);
        private readonly NatureDrops drops;
        private bool hit;

        protected override void ResetEmission()
        {
            hit = false;
            lights.Reset();
            steam.Clear();
            stains.Clear();
            pops.Clear();
            drops.Clear();
            for (int i = 0; i < spikes.Length; i++)
                spikes[i] = new Spike
                {
                    Angle = (double)i / spikes.Length * Tau + Range(-0.18, 0.18),
                    Height = Range(4, 10), Radius = Range(0.85, 1.12)
                };
        }

        private void Vapor(double x, double y, bool big)
        {
            steam.Add(new Steam
            {
                X = x, Y = y, Start = time,
                Life = Min(Range(0.5, 0.9) * (big ? 1.3 : 1), Period - 0.05 - time),
                Rise = Range(22, 32), Length = Range(5, 10) * (big ? 1.4 : 1),
                Amplitude = Range(1, 2.5), Frequency = Range(0.35, 0.6),
                Phase = Range(0, Tau), Drift = Range(-4, 4)
            });
        }

        private void OnLand(double x, double size)
        {
            if (Abs(x) > PitWidth) stains.Add((x, time, size * 0.8 + Range(0.3, 1.2)));
            if (time < Gone) Vapor(x, -1, false);
        }

        protected override void Emit()
        {
            if (!hit && time >= Hit)
            {
                hit = true;
                lights.Add(0, -4, 28, White, 0.6, 0.08);
                lights.Add(0, -10, 56, colors[5], 0.5, 0.6);
                if (full)
                {
                    for (int i = 0; i < 26; i++)
                    {
                        double a = -PI / 2 + Range(-1.35, 1.35), speed = Range(60, 250);
                        drops.Add(Range(-3, 3), -2, Cos(a) * speed, Sin(a) * speed, Chance(0.3) ? 2 : 1);
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        double a = -PI / 2 + Range(-1.2, 1.2), speed = Range(120, 260);
                        Spawn(Kind.Spark, 0, -2, Cos(a) * speed, Sin(a) * speed, Range(0.12, 0.3));
                    }
                    for (int i = 0; i < 5; i++) Vapor(Range(-10, 10), -Range(2, 6), true);
                }
            }
            if (time > Hit + 0.09 && !spikes[0].Shed)
            {
                for (int i = 0; i < spikes.Length; i++)
                {
                    ref var s = ref spikes[i];
                    s.Shed = true;
                    if (!full) continue;
                    var tip = Tip(s);
                    drops.Add(tip.tx, tip.ty - 1, Cos(s.Angle) * Range(30, 80), -Range(50, 130), Chance(0.4) ? 2 : 1);
                }
            }
            if (!full || !hit) return;
            drops.Update(Step);
            double level = Level, width = PoolWidth(level);
            if (time > Hit + 0.15 && time < Gone && width > 2)
            {
                if (Chance(0.3))
                {
                    double x = Range(-0.85, 0.85) * width, y = Min(level, Depth(x)) - 1;
                    pops.Add((x, y, time));
                    // The source draws a new random upper bound on every loop test.
                    for (int i = 0; i < Integer(1, 3); i++)
                        drops.Add(x, Min(y - 1, -1), Range(-40, 40), -Range(50, 110));
                }
                if (Chance(0.14)) Vapor(Range(-0.9, 0.9) * width, Min(level, 0) - 1, Chance(0.25));
            }
            if (time > Gone - 0.2 && time < Period - 0.5 && Chance(0.08))
                Vapor(Range(-0.7, 0.7) * PitWidth, 0, false);
            for (int i = pops.Count - 1; i >= 0; i--)
                if (time - pops[i].start > 0.1) pops.RemoveAt(i);
            for (int i = steam.Count - 1; i >= 0; i--)
                if (time - steam[i].Start > steam[i].Life) steam.RemoveAt(i);
        }
    }
}

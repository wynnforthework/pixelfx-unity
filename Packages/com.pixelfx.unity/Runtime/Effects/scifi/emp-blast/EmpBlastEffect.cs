using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/emp-blast.js. The discharge adapts Sprite Fusion
    // lightning impact, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class EmpBlastEffect : ExplosionParticles
    {
        internal const int Width = 152, Height = 116, OriginX = 76, OriginY = 84;
        internal const float Duration = 3.2f, MinRadius = 16, MaxRadius = 56;
        private const double Pop = 0.42, Grow = 0.32, Strobe = 1.25, Break = 1.58;
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly uint fringe;
        private readonly int effectSeed;
        private readonly double maxRadius;
        private readonly bool full;

        private struct Fragment
        {
            internal double X, Y, Vx, Vy, Life, Phase;
            internal int Size;
            internal uint Color;
        }

        private readonly SciFiArc chargeArc;
        private readonly SciFiArc[] star;
        private readonly (SciFiArc Path, double Start, double Life)[] arcs;
        private readonly Fragment[] fragments;
        private int starFrame, arcCount;
        private double nextArc, pulseLife, flashLife, breakLife;
        private bool popped, broken;

        private EmpBlastEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (White, palette[6], palette[5], palette[4]))
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = palette;
            fringe = Hex(PixelFxLibrary.Pack(settings.fringe));
            maxRadius = settings.empRadius;
            effectSeed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
            if (full)
            {
                chargeArc = new SciFiArc(2);
                star = new SciFiArc[7];
                for (int i = 0; i < star.Length; i++) star[i] = new SciFiArc();
                // At most six live arcs (0.1 s lifetime, 0.02 s spacing) plus six at breakup.
                arcs = new (SciFiArc, double, double)[12];
                for (int i = 0; i < arcs.Length; i++) arcs[i].Path = new SciFiArc();
                fragments = new Fragment[70];
            }
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new EmpBlastEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private int Frame => (int)Floor(time * 30);
        private double Radius
        {
            get
            {
                double age = time - Pop;
                double growth = age >= Grow ? 1 : 1 - Pow(2, -10 * (age / Grow));
                return maxRadius * (0.12 + 0.88 * growth) * (1 + 0.04 * Min(1, Max(0, (age - Grow) / 0.8)));
            }
        }

        protected override void ResetEmission()
        {
            starFrame = -1;
            arcCount = 0;
            nextArc = pulseLife = flashLife = breakLife = 0;
            popped = broken = false;
        }

        protected override void Emit()
        {
            if (full && time < Pop - 0.05 && Chance(0.6))
            {
                double angle = random.Range(-PI, 0), distance = random.Range(16, 40), life = random.Range(0.14, 0.22);
                double speed = distance * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, Cos(angle) * distance, -5 + Sin(angle) * distance * 0.7,
                    -Cos(angle) * speed, -Sin(angle) * speed * 0.7, life, Chance(0.5) ? colors[6] : colors[5]);
            }
            if (time < Pop) return;

            // The discharge shares the particle RNG. Build its first paths before the burst.
            if (full && time - Pop < 0.26 && starFrame != Frame) BuildStar();
            if (!popped)
            {
                popped = true;
                pulseLife = 0.5;
                flashLife = 0.12;
                if (full) Burst();
            }
            if (full && !broken && time >= nextArc) Crawl();
            if (!broken && time >= Break)
            {
                broken = true;
                breakLife = 0.3;
                if (full) Shatter();
            }
            if (full && broken && time < 2.4 && Chance(0.05))
                Spawn(Kind.Spark, random.Range(-3, 3), -3, random.Range(-60, 60), -random.Range(40, 120), random.Range(0.15, 0.3));
        }

        private void BuildStar()
        {
            starFrame = Frame;
            double age = time - Pop, u = age / 0.05 - 1;
            double length = age < 0.05 ? 1 + 3 * u * u * u + 2 * u * u : 1 - (age - 0.05) / 0.26;
            for (int i = 0; i < star.Length; i++)
            {
                double a = -PI + i / 6.0 * PI + PixelFxRandom.At(effectSeed, i, 3) * 0.3 - 0.15 + random.Range(-0.1, 0.1);
                double size = (20 + 16 * PixelFxRandom.At(effectSeed, i, 5)) * Max(0.15, length);
                star[i].Build(ref random, 0, -7, Cos(a) * size, Min(-1, -7 + Sin(a) * size), 0.28);
            }
        }

        private uint PickInk(int count)
        {
            int index = (int)random.Range(0, count);
            return index == 0 ? White : colors[7 - index];
        }

        private void Burst()
        {
            for (int i = 0; i < 16; i++)
            {
                double a = random.Range(-PI, 0), speed = random.Range(50, 150);
                Spawn(Kind.Mote, 0, -7, Cos(a) * speed, Sin(a) * speed, random.Range(0.3, 0.6), PickInk(3), 0.8);
            }
            for (int i = 0; i < 60; i++)
            {
                double a = random.Range(-PI, 0), speed = random.Range(90, 220);
                Spawn(Kind.Spark, 0, -7, Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.6));
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Smoke, random.Range(-3, 3), -4, random.Range(-12, 12), -random.Range(10, 24),
                    random.Range(1, 1.6), Hex(0x3c3a52), random.Range(2.5, 4), random.Range(0.05, 0.3));
        }

        private void Crawl()
        {
            nextArc = time + (time > Strobe ? random.Range(0.02, 0.05) : random.Range(0.05, 0.11));
            double from = random.Range(0.1, PI - 0.1), to = from + Side() * random.Range(0.25, 0.6);
            double r = Radius * random.Range(0.92, 1), x = Cos(to) * r, y = -Max(0.05, Sin(to)) * r;
            ref var arc = ref arcs[arcCount++];
            arc.Path.Build(ref random, Cos(from) * r, -Sin(from) * r, x, y, 0.3);
            arc.Start = time;
            arc.Life = random.Range(0.05, 0.1);
            if (Chance(0.35)) Spawn(Kind.Spark, x, y, random.Range(-80, 80), random.Range(-90, 10), random.Range(0.15, 0.3));
        }

        private void Shatter()
        {
            double r = Radius;
            for (int i = 0; i < fragments.Length; i++)
            {
                double a = random.Range(0.05, PI - 0.05), d = r * random.Range(0.6, 1);
                fragments[i] = new Fragment
                {
                    X = Cos(a) * d, Y = -Sin(a) * d, Vx = Cos(a) * random.Range(5, 25), Vy = -random.Range(0, 20),
                    Life = random.Range(0.4, 1), Size = Chance(0.3) ? 2 : 1, Color = PickInk(4), Phase = random.Range(0, 9)
                };
            }
            for (int i = 0; i < 6; i++)
            {
                double a = random.Range(0.1, PI - 0.1), b = a + random.Range(-0.5, 0.5);
                ref var arc = ref arcs[arcCount++];
                arc.Path.Build(ref random, Cos(a) * r, -Sin(a) * r, Cos(b) * r * 0.6, -Max(0.05, Sin(b)) * r * 0.6, 0.35);
                arc.Start = time;
                arc.Life = 0.1;
            }
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Smoke, random.Range(-3, 3), -4, random.Range(-6, 6), -random.Range(8, 18),
                    random.Range(0.8, 1.2), Hex(0x2f2c3c), random.Range(2, 3.4), random.Range(0, 0.35));
        }

        protected override void AfterParticles()
        {
            if (pulseLife > 0) pulseLife -= Step;
            if (flashLife > 0) flashLife -= Step;
            if (breakLife > 0) breakLife -= Step;
            if (!full) return;
            // Keep the draw order of overlapping strokes and recycle the expired buffers.
            for (int i = arcCount - 1; i >= 0; i--)
            {
                if (time - arcs[i].Start <= arcs[i].Life) continue;
                var expired = arcs[i];
                arcCount--;
                Array.Copy(arcs, i + 1, arcs, i, arcCount - i);
                arcs[arcCount] = expired;
            }
            if (!broken) return;
            for (int i = 0; i < fragments.Length; i++)
            {
                ref var d = ref fragments[i];
                if ((d.Life -= Step) <= 0) continue;
                d.Vy += 60 * Step;
                d.X += d.Vx * Step;
                d.Y = Min(-1, d.Y + d.Vy * Step);
            }
        }
    }
}

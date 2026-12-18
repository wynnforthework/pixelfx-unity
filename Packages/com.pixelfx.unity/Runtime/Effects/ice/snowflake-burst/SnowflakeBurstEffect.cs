using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/snowflake-burst.js. Pop adapted from Sprite Fusion's
    // sparkle, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SnowflakeBurstEffect : ExplosionParticles
    {
        internal const int Width = 140, Height = 120, OriginX = 70, OriginY = 106;
        internal const float Duration = 3.2f;
        internal const int DefaultCount = 9, MaxCount = 18;
        private const double Pop = 0.16, CenterY = -48;
        private static readonly int[] Sizes = { 2, 0, 1, 0, 2, 0, 1, 0, 1 };

        private struct Flake
        {
            internal double X, Y, Vx, Vy, Radius, Rotation, StartSpin, EndSpin;
            internal double Age, Life, Phase, Period, FirstTwinkle;
            internal (double Position, double Length) First, Second;
            internal bool Plate, Fork, Rest, Glinted;
        }

        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly Flake[] flakes;
        private bool popped;
        private double flashLife, blueLife;

        internal SnowflakeBurstEffect(PixelFxSettings settings, bool full, PixelPainter painter, int seed)
            : this(settings.flakeCount, full, painter, seed, Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)))) { }

        private SnowflakeBurstEffect(int count, bool full, PixelPainter painter, int seed, uint[] palette)
            : base(seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            this.painter = painter;
            colors = palette;
            this.full = full;
            flakes = new Flake[count];
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            var effect = new SnowflakeBurstEffect(timeline.Settings, timeline.Quality == PixelFxQuality.Full,
                painter, timeline.Settings.seed);
            return (pixels, _, sample, _) =>
            {
                painter.Clear();
                effect.Draw(sample);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false);
            };
        }

        protected override void ResetEmission()
        {
            popped = false;
            flashLife = blueLife = 0;
            for (int i = 0; i < flakes.Length; i++)
            {
                int size = Sizes[i % Sizes.Length];
                double r = size == 2 ? random.Range(9.5, 11.5) : size == 1 ? random.Range(6, 7.5) : random.Range(3, 4.5);
                double angle = i / (double)flakes.Length * Tau + random.Range(-0.3, 0.3) + 0.4;
                double speed = random.Range(80, 120) * (1.4 - r / 14);
                ref Flake f = ref flakes[i];
                f = new Flake
                {
                    Y = CenterY, Radius = r, Vx = Cos(angle) * speed, Vy = Sin(angle) * speed * 0.85 - 20,
                    Rotation = random.Range(0, Tau), StartSpin = Side() * random.Range(7, 12), EndSpin = Side() * random.Range(0.4, 1)
                };

                // flakeDesign samples up to three branches. Only the first two are drawn.
                int count = (int)random.Range(1, 4);
                for (int j = 0; j < count; j++)
                {
                    double position = 0.38 + 0.4 * (j + random.Range(0.2, 0.8)) / count;
                    double length = random.Range(0.24, 0.36) * (1 - j * 0.15);
                    if (j == 0) f.First = (position, length);
                    if (j == 1) f.Second = (position, length);
                }
                f.Plate = Chance(0.45);
                f.Fork = Chance(0.45);
                f.Life = random.Range(2.1, 2.8);
                f.Phase = random.Range(0, Tau);
                f.Period = random.Range(0.5, 0.85);
                f.FirstTwinkle = random.Range(0.15, 0.6);
            }
        }

        private static double Size(in Flake f)
        {
            double u = Min(1, f.Age / 0.18) - 1;
            double grow = Min(1, 1 + 3 * u * u * u + 2 * u * u);
            return f.Radius * grow * Min(1, (f.Life - f.Age) / 0.35);
        }

        protected override void Emit()
        {
            if (full && time < Pop - 0.03 && Chance(0.8))
            {
                double angle = random.Range(0, Tau), distance = random.Range(22, 44), life = random.Range(0.12, 0.16);
                double speed = distance * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, Cos(angle) * distance, CenterY + Sin(angle) * distance,
                    -Cos(angle) * speed, -Sin(angle) * speed, life, colors[Chance(0.5) ? 6 : 5]);
            }
            if (time < Pop) return;
            if (!popped)
            {
                popped = true;
                flashLife = 0.1;
                blueLife = 0.6;
                if (full) Scatter();
            }
            flashLife -= Step;
            blueLife -= Step;
            for (int i = 0; i < flakes.Length; i++)
            {
                ref Flake f = ref flakes[i];
                f.Age += Step;
                if (f.Age >= f.Life) continue;
                if (!f.Rest)
                {
                    f.Vx -= f.Vx * 2.8 * Step;
                    f.Vy -= f.Vy * 2.8 * Step - 26 * Step;
                    f.X += f.Vx * Step + Sin(time * 1.8 + f.Phase) * 5 * Step;
                    f.Y += f.Vy * Step;
                    f.Rotation += (f.EndSpin + (f.StartSpin - f.EndSpin) * Exp(-f.Age * 2.5)) * Step;
                    if (f.Y > -Size(f) * 0.3)
                    {
                        f.Rest = true;
                        f.Y = -1;
                        f.Life = Min(f.Life, f.Age + 0.6);
                    }
                }
                if (!full || f.Glinted || f.Life - f.Age >= 0.1) continue;
                f.Glinted = true;
                for (int j = 0; j < 2; j++)
                    Spawn(Kind.Star, f.X + random.Range(-2, 2), f.Y + random.Range(-2, 2), random.Range(-6, 6),
                        -random.Range(2, 8), random.Range(0.2, 0.4), Chance(0.5) ? White : colors[6], random.Range(0.8, 1.6));
            }
        }

        private void Scatter()
        {
            for (int i = 0; i < 22; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(80, 150);
                Spawn(Kind.Mote, 0, CenterY, Cos(a) * speed, Sin(a) * speed, random.Range(0.25, 0.5),
                    colors[Chance(0.5) ? 6 : 5], random.Range(0.6, 1));
            }
            for (int i = 0; i < 18; i++)
            {
                double a = random.Range(-PI, 0.2), speed = random.Range(30, 110);
                Spawn(Kind.Flake, 0, CenterY, Cos(a) * speed, Sin(a) * speed, random.Range(1, 1.6),
                    Chance(0.6) ? White : colors[6], random.Range(0.5, 1.5));
            }
            for (int i = 0; i < 12; i++)
            {
                double a = random.Range(0, Tau), distance = random.Range(10, 44);
                Spawn(Kind.Star, Cos(a) * distance, CenterY + Sin(a) * distance * 0.85, 0, random.Range(2, 6),
                    random.Range(0.3, 0.6), Chance(0.5) ? White : colors[6], random.Range(0.8, 2.2), random.Range(0.08, 1.6));
            }
        }

        protected override void AfterParticles()
        {
            // Upstream endBy trims even the last glints before the playback handle completes.
            double left = Max(0.001, 3.2 - 0.05 - time);
            for (int i = 0; i < particles.Count; i++)
            {
                var q = particles[i];
                if (q.Life <= left) continue;
                q.Life = left;
                particles[i] = q;
            }
        }
    }
}

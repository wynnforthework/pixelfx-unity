using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/earth-stomp.js and nature/earth-spike.js.
    // Eruption and debris adapted from Sprite Fusion, MIT, (c) 2026 Hugo Duprez.
    internal sealed partial class EarthStompEffect : ExplosionParticles
    {
        internal const int Width = 290, Height = 142, OriginX = 50, OriginY = 128, TargetX = 112;
        internal const float Duration = 3.46f, DefaultHeight = 62, MinHeight = 24, MaxHeight = 80;
        private const double Up = 0.34, Rise = 0.09, Crack = 1.18, Split = 1.5, Part = 0.1, Fall = 0.42, Sink = 0.55;
        private const int CueStep = 8; // chain.js creates the spike at age zero on the first tick >= 0.06 s.

        // The dense dust skirt repeatedly blends the same tint before the floor light is applied.
        // A one-bit difference in pow can cross a byte boundary at each blend.
        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        private sealed class Spike
        {
            internal double X, H, W, Lean, At, SplitAt, Cut, Top;
            internal bool Main, Back, Raised, Broken;
            internal Look Look;
        }

        private static readonly (double X, double Y)[] SlabShape =
            { (-1.2, -0.32), (1.1, -0.42), (1.2, 0.36), (-1.1, 0.4) };
        private readonly (double X, double Size, double Angle)[] slabs = new (double, double, double)[2];
        private readonly (double X, double Y)[][] cracks;
        private readonly Spike[] spikes;
        private readonly PixelPainter painter;
        private readonly uint[] colors, glow;
        private readonly uint dust, dust2;
        private readonly bool full;
        private readonly PixelFxRandom emissionStart;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            CreateSpikeRenderer(timeline, TargetX, CueStep);

        internal static PixelFxLayerRenderer CreateSpikeRenderer(PixelFxTimeline timeline, int offsetX, int delaySteps)
        {
            var effect = new EarthStompEffect(timeline, offsetX,
                Array.ConvertAll(timeline.Settings.glowPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass, delaySteps);
        }

        private EarthStompEffect(PixelFxTimeline timeline, int offsetX, uint[] glow)
            : base(timeline.Settings.seed, default, timeline.Quality == PixelFxQuality.Full ? MaxRocks : 0,
                (glow[4], glow[3], glow[2], glow[1]))
        {
            full = timeline.Quality == PixelFxQuality.Full;
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX + offsetX, canvas.OriginY)
                { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            this.glow = glow;
            dust = Mix(colors[6], Hex(0x8c8494), 0.45);
            dust2 = Mix(colors[5], Hex(0x6c6474), 0.4);
            double h = timeline.Settings.height;
            spikes = new[]
            {
                new Spike { X = -h * 0.17, H = h * 0.52, W = h * 0.22, Lean = -h * random.Range(0.13, 0.18),
                    At = Up + 0.045, SplitAt = Split - 0.1, Back = true },
                new Spike { X = h * 0.18, H = h * 0.4, W = h * 0.2, Lean = h * random.Range(0.11, 0.15),
                    At = Up + 0.085, SplitAt = Split + 0.08 },
                new Spike { H = h, W = h * 0.36, Lean = random.Range(-2, 2), At = Up, SplitAt = Split, Main = true },
            };
            foreach (var s in spikes)
            {
                s.Look = MakeLook();
                s.Cut = random.Range(0.24, 0.32);
            }
            cracks = new[]
            {
                FloorCrack(-1, random.Range(34, 44)), FloorCrack(1, random.Range(34, 44)),
                FloorCrack(-1, random.Range(14, 20)), FloorCrack(1, random.Range(14, 20)),
            };
            for (int i = 0; i < slabs.Length; i++)
            {
                int side = i * 2 - 1;
                slabs[i] = (side * random.Range(13, 16), random.Range(5.5, 7), side * random.Range(0.45, 0.65));
            }
            shapes = new ChunkShape[rocks.Length];
            for (int i = 0; i < shapes.Length; i++) shapes[i].Points = new (double, double)[7];
            emissionStart = random;
            ResetEmission();
        }

        private static double Clamp(double value) => Max(0, Min(1, value));
        private static double Smooth(double from, double to, double value)
        {
            double k = Clamp((value - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        private static double Grow(double age, double duration = Rise, double overshoot = 2.2)
        {
            double u = Clamp(age / duration) - 1;
            return 1 + (overshoot + 1) * Pow(u, 3) + overshoot * Pow(u, 2);
        }

        private double Open => 1 - Pow(1 - Clamp((time - 0.02) / 0.24), 3);
        private double Gap(Spike s) => Smooth(s.SplitAt, s.SplitAt + Part, time) * (s.Main ? 3 : 2);
        private double Tip(Spike s) => Smooth(s.SplitAt, s.SplitAt + Part + Fall, time) * 0.12 * s.H;
        private double TopAt(Spike s) => 1 + (s.Cut - 1) * Pow(Clamp((time - s.SplitAt - 0.04) / Fall), 2);

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass, int delaySteps)
        {
            int age = (int)Math.Round(sample * 120) - delaySteps;
            if (age < 0)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }
            Advance(age / 120.0);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor();
                if (full) DrawParticles(painter, true);
                foreach (var s in spikes) if (s.Back) DrawShard(s);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawBase();
                foreach (var s in spikes) if (!s.Back) DrawShard(s);
                var main = spikes[2];
                double leak = Smooth(Crack, Split, time) * (1 - Smooth(Split, Split + 0.5, time));
                if (leak > 0) painter.GlowLine(0, -4, main.Lean * 0.6, -main.H * 0.6, 20, glow[2], 0.22 * leak);
                if (full)
                {
                    for (int i = 0; i < rockCount; i++)
                    {
                        ref var r = ref rocks[i];
                        if (r.Life > 0) DrawRock(r.X, r.Y, r.Size, r.Angle, shapes[i].Points, shapes[i].Count, Min(1, r.Life / 0.4));
                    }
                    DrawParticles(painter, false);
                }
                double e = time - main.At;
                if (e > 0 && e < 0.2)
                {
                    double y = -main.H * Grow(e);
                    ExplosionDrawing.Sparkle(painter, main.Lean, y, 10 * (1 - e / 0.2), colors[7], glow[3], 0.5);
                    painter.GlowLine(0, 0, main.Lean, y, 10, glow[3], 0.3 * (1 - e / 0.2));
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawFloor()
        {
            double heat = time < Up ? Smooth(0, Up, time) : 1 - Smooth(Up, Up + 0.9, time);
            double fade = 1 - Smooth(2.3, 3.1, time);
            uint ink = heat > 0.65 ? glow[4] : heat > 0.35 ? glow[3] : heat > 0.12 ? glow[2] : heat > 0.03 ? glow[1] : colors[1];
            foreach (var crack in cracks)
            {
                int end = Max(2, (int)Ceiling(crack.Length * Open));
                for (int i = 1; i < end; i++)
                {
                    var a = crack[i - 1];
                    var b = crack[i];
                    painter.Line(a.X, a.Y + 1, b.X, b.Y + 1, colors[0], fade);
                    painter.Line(a.X, a.Y, b.X, b.Y, ink, fade);
                    if (i % 2 == 0) painter.Glow(b.X, b.Y, 6, glow[2], 0.3 * heat);
                }
            }
            if (heat > 0) painter.Glow(0, -3, 26, glow[2], 0.35 * heat);
        }

        private void DrawBase()
        {
            if (time < Up + 0.02)
            {
                double k = Smooth(0.06, Up, time), height = 8 * k, jitter = Sin(time * 95) * 0.8 * k;
                if (height > 0.6)
                    painter.Shade(-16, -height - 1, 16, 1, (height, jitter, colors), static (x, y, state) =>
                    {
                        double dx = (x - state.jitter) / 15, dy = y / state.height, d = dx * dx + dy * dy;
                        if (y > 0.5 || d > 1.18) return default;
                        return (state.colors[d > 1 ? 0 : dy < -0.72 ? 6 : dx < -0.3 ? 5 : dx > 0.35 ? 3 : 4], 1.0);
                    });
            }
            if (time < Up) return;
            double sink = Smooth(Split + Fall, Split + Fall + Sink, time);
            if (sink >= 1) return;
            double g = Grow(time - Up, 0.1, 2);
            foreach (var slab in slabs)
                DrawRock(slab.X, -1.5 + 7 * sink, slab.Size * Min(1, g), slab.Angle * g,
                    SlabShape, SlabShape.Length, 1 - sink, time - Up < 0.04);
        }

        private void DrawShard(Spike s)
        {
            if (time <= s.At) return;
            if (time < s.SplitAt)
            {
                double growth = Grow(time - s.At);
                double sweep = (time - s.At) * 0.9 - 0.15;
                double glint = sweep > 0 && sweep % 1.2 < 0.55 ? sweep % 1.2 / 0.55 : -1;
                DrawSpike(s.X, 0, s.H * growth, s.W, s.Lean * Min(1, growth), s.Look,
                    white: time - s.At < 0.04 || time > s.SplitAt - 0.045, glint: glint,
                    crack: Smooth(Crack + (s.Main ? 0 : 0.05), s.SplitAt - 0.03, time), heat: Smooth(Crack, s.SplitAt, time));
                return;
            }
            double sink = Smooth(s.SplitAt + Fall, s.SplitAt + Fall + Sink, time) * s.H * (s.Cut + 0.06);
            if (sink >= s.H * (s.Cut + 0.05)) return;
            for (int half = -1; half <= 1; half += 2)
                DrawSpike(s.X + half * Gap(s) / 2, sink, s.H, s.W, s.Lean + half * Tip(s), s.Look,
                    half: half, clip: TopAt(s), floor: 0, crack: 1, heat: 1 - Smooth(s.SplitAt, s.SplitAt + 0.45, time));
        }
    }
}

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/_lib.js. Sample each live particle at the requested time.
    internal sealed class CritterSwarm : ExplosionParticles
    {
        internal CritterSwarm((uint, uint, uint, uint) ramp = default) : base(1, default, 0, ramp) { }

        protected override void ResetEmission() => particles.Clear();

        internal void Begin(double t)
        {
            ResetEmission();
            time = t;
        }

        internal void Smoke(double x, double y, double age, double life, uint tint, double size) =>
            Add(Kind.Smoke, x, y, 0, 0, age, life, tint, size, Flags.Big, 0);

        internal void Ember(double x, double y, double age, double life, uint tint, double size, double phase) =>
            Add(Kind.Ember, x, y, 0, 0, age, life, tint, size, Flags.None, phase);

        internal void Spark(double x, double y, double vx, double vy, double age, double life, double phase) =>
            Add(Kind.Spark, x, y, vx, vy, age, life, 0, 1, Flags.None, phase);

        private void Add(Kind kind, double x, double y, double vx, double vy, double age, double life,
            uint tint, double size, Flags flags, double phase)
        {
            if (age < 0 || age >= life) return;
            particles.Add(new Particle
            {
                Kind = kind, X = x, Y = y, Vx = vx, Vy = vy, Life = life - age, MaxLife = life,
                Color = tint, Size = size, Flags = flags, Seed = phase
            });
        }

        internal void Draw(PixelPainter painter) => DrawParticles(painter);
    }
}

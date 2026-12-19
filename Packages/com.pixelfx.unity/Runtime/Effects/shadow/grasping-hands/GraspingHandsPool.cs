namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/grasping-hands.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class GraspingHandsEffect
    {
        private void EmitMist(double radius)
        {
            for (accumulator += Step * 8; accumulator > 1; accumulator--)
                Puff(random.Range(-0.8, 0.8) * radius, -random.Range(1, 4), random.Range(-8, 8),
                    -random.Range(14, 28), random.Range(0.6, 0.85), random.Range(3, 6));
            if (Chance(Step * 12))
                Spawn(Kind.Mote, random.Range(-0.8, 0.8) * radius, -2, random.Range(-8, 8), -random.Range(30, 70),
                    random.Range(0.5, 0.9), colors[7 - (int)random.Range(0, 3)], random.Range(0.6, 1));
            if (Chance(Step * 6))
                Spawn(Kind.Vapour, random.Range(-0.7, 0.7) * radius, -random.Range(2, 8), random.Range(-6, 6),
                    -random.Range(10, 22), random.Range(0.6, 0.9), Chance(0.5) ? colors[3] : colors[4], random.Range(3, 6));
            if (Chance(Step * 3)) ripples.Add((random.Range(-0.7, 0.7) * radius, time, 0.6, 0.5));
        }
    }
}

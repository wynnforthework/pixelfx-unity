using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class RespawnBeamEffect
    {
        private bool slammed, finished;
        private double floorLight, columnLight, flashLight, halo;

        protected override void ResetEmission()
        {
            slammed = finished = false;
            floorLight = columnLight = flashLight = halo = 0;
        }

        protected override void Emit()
        {
            if (full && time < Slam && Chance(0.5))
            {
                int side = Side();
                double distance = random.Range(18, 40), life = random.Range(0.15, 0.25);
                double speed = distance * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, side * distance, -random.Range(0, 3), -side * speed, 0, life,
                    Chance(0.5) ? colors[5] : colors[4]);
            }
            if (!slammed && time >= Slam)
            {
                slammed = true;
                floorLight = 0.5;
                columnLight = 0.4;
                flashLight = 0.12;
                if (full) EmitSlam();
            }
            if (full && time > Start && time < Done && Chance(0.45))
            {
                int side = Side();
                Spawn(Kind.Spark, side * random.Range(6, 11), ScanY(), side * random.Range(40, 140),
                    random.Range(-60, 10), random.Range(0.15, 0.35));
            }
            if (full && time > Slam && time < Lift + 0.2 && Chance(0.6))
            {
                double x = random.Range(-1.3, 1.3) * halfWidth, y = -random.Range(0, 90);
                double vx = random.Range(-6, 6), vy = -random.Range(30, 90), life = random.Range(0.4, 0.9);
                int pick = (int)random.Range(0, 4);
                Spawn(Kind.Star, x, y, vx, vy, life, pick == 0 ? White : colors[pick == 3 ? 4 : 5],
                    Chance(0.3) ? random.Range(1, 1.8) : 0.6);
            }
            if (!finished && time >= Done)
            {
                finished = true;
                halo = 0.3;
                if (full && rimCount > 0)
                    for (int i = 0; i < 14; i++)
                    {
                        var cell = rim[(int)random.Range(0, rimCount)];
                        Spawn(Kind.Star, cell.X, cell.Y, random.Range(-25, 25), -random.Range(10, 50),
                            random.Range(0.4, 0.9), Chance(0.5) ? White : colors[5], random.Range(0.8, 1.8));
                    }
            }
            floorLight -= Step;
            columnLight -= Step;
            flashLight -= Step;
            halo -= Step;
        }

        private void EmitSlam()
        {
            for (int i = 0; i < 40; i++)
            {
                int side = Side();
                double speed = random.Range(60, 135);
                Spawn(Kind.Spark, side * random.Range(0, 6), -1, side * speed, -random.Range(20, 140), random.Range(0.25, 0.7));
            }
            for (int i = 0; i < 12; i++)
                Spawn(Kind.Star, random.Range(-halfWidth, halfWidth), -random.Range(2, 40), random.Range(-20, 20),
                    -random.Range(20, 70), random.Range(0.5, 1), Chance(0.5) ? White : colors[5], random.Range(0.8, 1.8));
            for (int i = 0; i < 8; i++)
            {
                int side = Side();
                Spawn(Kind.Dust, side * random.Range(4, 10), -1, side * random.Range(30, 80), -random.Range(3, 10),
                    random.Range(0.4, 0.7), colors[2], random.Range(1.5, 3));
            }
        }

        private void DrawLights()
        {
            Light(-28, 64, colors[4], 1, floorLight / 0.5);
            Light(-52, 80, colors[5], 1.1, columnLight / 0.4);
            Light(-9, 24, White, 0.9, flashLight / 0.12);
            Light(bodyTop + bodyHeight / 2.0, 40, colors[5], 0.7, halo / 0.3);
        }

        private void Light(double y, double radius, uint color, double strength, double k)
        {
            if (k > 0) painter.Glow(0, y, radius * (0.55 + 0.45 * k), color, strength * k * k);
        }
    }
}

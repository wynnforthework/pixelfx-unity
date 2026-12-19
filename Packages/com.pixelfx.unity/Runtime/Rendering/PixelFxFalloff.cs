using static System.Math;

namespace PixelFx
{
    internal static class PixelFxFalloff
    {
        // The JS reference uses fdlibm for Math.pow. A one-bit difference in dust or mist
        // falloff can cross two successive integer blend boundaries. This reduced form
        // handles the normal, positive unit interval and the exponents 1.3 through 3.
        //
        // Derived from fdlibm e_pow.c. Rounding follows Node.js 22.22.0, V8 base/ieee754.cc.
        // Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
        // Developed at SunSoft, a Sun Microsystems, Inc. business.
        // Permission to use, copy, modify, and distribute this software is freely
        // granted, provided that this notice is preserved.
        // The original source code covered by the above license has been modified
        // significantly by Google Inc. Copyright 2016 the V8 project authors. All rights reserved.
        internal static double Power(double x, double y)
        {
            if (x <= 1e-12 || x >= 1) return Pow(x, y);
            long bits = System.BitConverter.DoubleToInt64Bits(x);
            int high = (int)(bits >> 32), n = (high >> 20) - 1023, mantissa = high & 0xfffff;
            int k = 0;
            high = mantissa | 0x3ff00000;
            if (mantissa >= 0xbb67a)
            {
                n++;
                high -= 0x100000;
            }
            else if (mantissa > 0x3988e) k = 1;

            // Reduce log2(x) around 1 or 1.5 and keep its high and low pieces separate.
            double a = System.BitConverter.Int64BitsToDouble(((long)high << 32) | (bits & 0xffffffffL));
            double b = k == 1 ? 1.5 : 1, dh = k * 0.584962487220764160156, dl = k * 1.35003920212974897128e-8;
            double u = a - b, v = 1 / (a + b), s = u * v, sh = HighPart(s);
            double th = System.BitConverter.Int64BitsToDouble((long)(((high >> 1) | 0x20000000) + 0x80000 + (k << 18)) << 32);
            double tl = a - (th - b), sl = v * ((u - sh * th) - sh * tl);
            double ss = s * s;
            double r = ss * ss * (0.599999999999994648725 + ss * (0.428571428578550184252 +
                ss * (0.333333329818377432918 + ss * (0.272728123808534006489 +
                ss * (0.230660745775561754067 + ss * 0.206975017800338417784)))));
            r += sl * (sh + s);
            ss = sh * sh;
            th = HighPart(3 + ss + r);
            tl = r - ((th - 3) - ss);
            u = sh * th;
            v = sl * th + tl * s;
            double ph = HighPart(u + v), pl = v - (ph - u);
            double zh = 0.961796700954437255859 * ph;
            double zl = -7.02846165095275826516e-9 * ph + pl * 0.961796693925975554329 + dl;
            double t1 = HighPart(((zh + zl) + dh) + n), t2 = zl - (((t1 - n) - dh) - zh);
            double y1 = HighPart(y);
            pl = (y - y1) * t1 + y * t2;
            ph = y1 * t1;

            // Exponentiate the reduced fraction, then restore the integral power of two.
            double z = pl + ph;
            n = (System.BitConverter.DoubleToInt64Bits(Abs(z)) >> 32) > 0x3fe00000 ? -(int)Floor(-z + 0.5) : 0;
            ph -= n;
            double t = HighPart(pl + ph);
            u = t * 0.693147182464599609375;
            v = (pl - (t - ph)) * 0.693147180559945286227 - t * 1.90465429995776804525e-9;
            z = u + v;
            double w = v - (z - u);
            t = z * z;
            t1 = z - t * (0.166666666666666019037 + t * (-0.00277777777770155933842 +
                t * (6.61375632143793436117e-5 + t * (-1.65339022054652515390e-6 + t * 4.13813679705723846039e-8))));
            r = z * t1 / ((t1 - 2) - (w + z * w));
            return (1 - (r - z)) * System.BitConverter.Int64BitsToDouble((long)(1023 + n) << 52);
        }

        // Curl opacity is blended repeatedly. Match the JS half sine before byte truncation.
        // Reduced to [0, pi] from fdlibm k_sin.c and k_cos.c, as used by V8.
        // Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
        // Developed at SunSoft, a Sun Microsystems, Inc. business.
        // Permission to use, copy, modify, and distribute this software is freely
        // granted, provided that this notice is preserved.
        internal static double HalfSine(double phase)
        {
            int quadrant = phase <= 0.25 ? 0 : phase < 0.75 ? 1 : 2;
            double r = PI * phase - quadrant * (PI / 2);
            double tail = -quadrant * 6.12323399573676603587e-17;
            double x = r + tail, y = (r - x) + tail, z = x * x;
            if (quadrant == 1)
            {
                double p = z * (4.16666666666666019037e-2 + z * (-1.38888888888741095749e-3 +
                    z * (2.48015872894767294178e-5 + z * (-2.75573143513906633035e-7 +
                    z * (2.08757232129817482790e-9 + z * -1.13596475577881948265e-11)))));
                if (Abs(x) < 0.3) return 1 - (0.5 * z - (z * p - x * y));
                double q = Abs(x) > 0.78125 ? 0.28125 : HighPart(Abs(x) * 0.25);
                return (1 - q) - ((0.5 * z - q) - (z * p - x * y));
            }
            const double first = -1.66666666666666324348e-1;
            double v = x * z;
            double g = 8.33333333332248946124e-3 + z * (-1.98412698298579493134e-4 +
                z * (2.75573137070700676789e-6 + z * (-2.50507602534068634195e-8 + z * 1.58969099521155010221e-10)));
            return quadrant == 0 ? x + v * (first + z * g) : -(x - ((z * (0.5 * y - v * g) - y) - v * first));
        }

        private static double HighPart(double value) =>
            System.BitConverter.Int64BitsToDouble(System.BitConverter.DoubleToInt64Bits(value) & ~0xffffffffL);
    }
}

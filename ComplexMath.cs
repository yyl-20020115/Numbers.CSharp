using System;

namespace TimoFriedl.Numbers;

/// <summary>
/// 常用复数函数的静态工具类，结果为近似值。
/// 对应 Java 的 com.timofriedl.numbers.complex.ComplexMath。
/// </summary>
public static class ComplexMath
{
    public static Complex Pow(Complex basis, Complex exponent) => exponent.Equals(Complex.ZERO)
            ? Complex.ONE
            : basis.Equals(Complex.ONE) ? Complex.ONE : basis.Equals(Complex.E) ? Exp(exponent) : Exp(exponent.Multiply(Log(basis)));

    public static Complex Sqrt(Complex z) => z.IsReal() ? z.Real > 0.0 ? new Complex(Math.Sqrt(z.Real)) : new Complex(0.0, Math.Sqrt(-z.Real)) : Root(2, z);

    public static Complex Cbrt(Complex z) => Root(3, z);

    public static Complex Root(int n, Complex z) => Pow(z, new Complex(1.0 / n));

    /// <summary>exp(z) = exp(a + bi) = exp(a)·(cos b + i·sin b)。</summary>
    public static Complex Exp(Complex exponent) => exponent.Equals(Complex.ZERO)
            ? Complex.ONE
            : exponent.Equals(Complex.ONE)
            ? Complex.E
            : exponent.IsImaginary()
            ? Euler(exponent.Imaginary)
            : new Complex(Math.Exp(exponent.Real))
            .Multiply(new Complex(Math.Cos(exponent.Imaginary), Math.Sin(exponent.Imaginary)));

    /// <summary>exp(i·x) = cos x + i·sin x。</summary>
    public static Complex Euler(double x) => x % (Math.PI * 2.0) == 0.0
            ? Complex.ONE
            : x % (Math.PI * 2.0) == 0.5 * Math.PI
            ? Complex.I
            : x % (Math.PI * 2.0) == Math.PI
            ? -Complex.ONE
            : x % (Math.PI * 2.0) == 1.5 * Math.PI ? -Complex.I : new Complex(Math.Cos(x), Math.Sin(x));

    /// <summary>log(z) = log|z| + i·Arg(z)。</summary>
    public static Complex Log(Complex z) => z.Equals(Complex.ZERO) ? throw new ArithmeticException("Log(0) is undefined.") : new Complex(Math.Log(Abs(z)), Arg(z));

    public static Complex Log(Complex basis, Complex z) => basis.Equals(Complex.ONE) ? throw new ArithmeticException("Log_1(z) is undefined.") : Log(z).Divide(Log(basis));

    public static double Abs(Complex z) => Math.Sqrt(z.Real * z.Real + z.Imaginary * z.Imaginary);

    /// <summary>Arg(0) 约定为 0。</summary>
    public static double Arg(Complex z) => z.Equals(Complex.ZERO) ? 0.0 : Math.Atan2(z.Imaginary, z.Real);

    public static Complex Sin(Complex z) => new Complex(
            Math.Sin(z.Real) * Math.Cosh(z.Imaginary),
            Math.Cos(z.Real) * Math.Sinh(z.Imaginary));

    public static Complex Cos(Complex z) => new Complex(
            Math.Cos(z.Real) * Math.Cosh(z.Imaginary),
            -Math.Sin(z.Real) * Math.Sinh(z.Imaginary));

    public static Complex Tan(Complex z)
    {
        var denom = Math.Cos(2 * z.Real) + Math.Cosh(2 * z.Imaginary);

        return denom == 0.0
            ? throw new ArithmeticException("tan(" + z + ") is undefined.")
            : new Complex(Math.Sin(2 * z.Real) / denom, Math.Sinh(2 * z.Imaginary) / denom);
    }

    /// <summary>asin(z) = -i·Log(iz + sqrt(1 - z²))。</summary>
    public static Complex Asin(Complex z) => -Complex.I * Log(z * Complex.I + Sqrt(Complex.ONE - z.Pow(2)));

    /// <summary>acos(z) = -i·Log(z + i·sqrt(1 - z²))。</summary>
    public static Complex Acos(Complex z) => -Complex.I * Log(z + Complex.I * Sqrt(Complex.ONE - z.Pow(2)));

    /// <summary>atan(z) = (i/2)·Log(1 - iz) - (i/2)·Log(1 + iz)。</summary>
    public static Complex Atan(Complex z) => HalfILog(Complex.ONE - Complex.I * z)
            .Subtract(HalfILog(Complex.ONE + Complex.I * z));

    public static Complex Sinh(Complex z) => Exp(z).Subtract(Exp(-z)).Multiply(Complex.ONE_HALF);

    public static Complex Cosh(Complex z) => Exp(z).Add(Exp(-z)).Multiply(Complex.ONE_HALF);

    public static Complex Tanh(Complex z)
    {
        var tanhReZ = Math.Tanh(z.Real);
        var tanImZ = Math.Tan(z.Imaginary);

        return new Complex(tanhReZ, tanImZ).Divide(new Complex(1.0, tanhReZ * tanImZ));
    }

    private static Complex HalfILog(Complex z) => new Complex(0.0, 0.5).Multiply(Log(z));
}

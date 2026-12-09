using System;
using System.Globalization;

namespace TimoFriedl.Numbers;

/// <summary>
/// 不可变的近似复数，以一对 double 存储实部和虚部。
/// 对应 Java 的 com.timofriedl.numbers.complex.Complex。
/// </summary>
public struct Complex(double real, double imaginary) : IEquatable<Complex>
{
    public static readonly Complex ZERO = new (0.0);
    public static readonly Complex ONE_HALF = new (0.5);
    public static readonly Complex ONE_TENTH = new (0.1);
    public static readonly Complex ONE = new (1.0);
    public static readonly Complex TWO = new (2.0);
    public static readonly Complex E = new (Math.E);
    public static readonly Complex PI = new (Math.PI);
    public static readonly Complex TEN = new (10.0);
    public static readonly Complex I = new (0.0, 1.0);

    // PascalCase 别名。
    public static Complex Zero => ZERO;
    public static Complex OneHalf => ONE_HALF;
    public static Complex OneTenth => ONE_TENTH;
    public static Complex One => ONE;
    public static Complex Two => TWO;
    public static Complex Ten => TEN;
    public static Complex IUnit => I;

    private readonly double _real = real;
    private readonly double _imaginary = imaginary;

    public Complex(double real) : this(real, 0.0) { }

    public double Real => _real;

    public double Imaginary => _imaginary;

    public Complex Add(Complex addend) => new (_real + addend._real, _imaginary + addend._imaginary);

    public Complex Subtract(Complex subtrahend) => new (_real - subtrahend._real, _imaginary - subtrahend._imaginary);

    public Complex Multiply(Complex factor) => new (
            _real * factor._real - _imaginary * factor._imaginary,
            _real * factor._imaginary + _imaginary * factor._real);

    public Complex Divide(Complex divisor)
    {
        var denom = divisor._real * divisor._real + divisor._imaginary * divisor._imaginary;

        return new Complex(
            (_real * divisor._real + _imaginary * divisor._imaginary) / denom,
            (_imaginary * divisor._real - _real * divisor._imaginary) / denom);
    }

    /// <summary>快速幂，时间复杂度 O(log |exponent|)。</summary>
    public Complex Pow(int exponent) => Pow((long)exponent);

    public Complex Pow(long exponent)
    {
        if (exponent == 0)
            return ONE;

        if (exponent < 0)
            return exponent == long.MinValue
                ? Invert().Pow(long.MaxValue).Multiply(Invert())
                : Invert().Pow(-exponent);

        if (Equals(ONE))
            return ONE;

        if (Equals(I))
        {
            return (exponent % 4) switch
            {
                0 => ONE,
                1 => I,
                2 => -ONE,
                _ => -I,
            };
        }

        if (Equals(-ONE))
            return exponent % 2 == 0 ? ONE : this;

        if (Equals(ZERO))
            return ZERO;

        var basis = this;
        var result = ONE;

        while (exponent > 0)
        {
            if (exponent % 2 == 1)
                result = result.Multiply(basis);

            exponent >>= 1;
            basis = basis.Multiply(basis);
        }

        return result;
    }

    public Complex Negate() => new Complex(-_real, -_imaginary);

    public Complex Invert()
    {
        var denom = _real * _real + _imaginary * _imaginary;
        return new Complex(_real / denom, -_imaginary / denom);
    }

    public Complex Conjugate() => new Complex(_real, -_imaginary);

    /// <summary>虚部是否精确为 0。</summary>
    public bool IsReal() => _imaginary == 0.0;

    /// <summary>实部是否精确为 0；0 同时是实数和纯虚数。</summary>
    public bool IsImaginary() => _real == 0.0;

    public bool Equals(Complex other) => _real == other._real && _imaginary == other._imaginary;

    public override bool Equals(object? obj) => Equals(obj is Complex c?c:default);

    public override int GetHashCode()
    {
        unchecked
        {
            return (_real.GetHashCode() * 397) ^ _imaginary.GetHashCode();
        }
    }

    public override string ToString()
    {
        var real = _real.ToString(CultureInfo.InvariantCulture);
        var imaginary = Math.Abs(_imaginary).ToString(CultureInfo.InvariantCulture);

        return IsReal()
            ? real
            : IsImaginary()
            ? _imaginary == 1.0 ? "i" : _imaginary == -1.0 ? "-i" : imaginary + "i"
            : _imaginary < 0
            ? real + " - " + (_imaginary == -1.0 ? string.Empty : imaginary) + "i"
            : real + " + " + (_imaginary == 1.0 ? string.Empty : imaginary) + "i";
    }

    public static implicit operator Complex(double value) => new(value);

    public static Complex operator +(Complex left, Complex right) => left.Add(right);

    public static Complex operator -(Complex left, Complex right) => left.Subtract(right);

    public static Complex operator *(Complex left, Complex right) => left.Multiply(right);

    public static Complex operator /(Complex left, Complex right) => left.Divide(right);

    public static Complex operator -(Complex value) => value.Negate();

    public static bool operator ==(Complex left, Complex right) => (left.Equals(right));

    public static bool operator !=(Complex left, Complex right) => !(left == right);
}

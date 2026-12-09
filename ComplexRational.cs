using System;
using System.Numerics;

namespace TimoFriedl.Numbers;

/// <summary>
/// 不可变的大精确复数，实部与虚部均为 BigRational。
/// 对应 Java 的 com.timofriedl.numbers.complexrational.ComplexRational。
/// </summary>
public readonly struct ComplexRational : IEquatable<ComplexRational>
{
    public static readonly ComplexRational ZERO = new (BigRational.ZERO);
    public static readonly ComplexRational ONE_HALF = new (BigRational.ONE_HALF);
    public static readonly ComplexRational ONE_TENTH = new (BigRational.ONE_TENTH);
    public static readonly ComplexRational ONE = ValueOf(1L);
    public static readonly ComplexRational TWO = ValueOf(2L);
    public static readonly ComplexRational TEN = ValueOf(10L);
    public static readonly ComplexRational I = ValueOf(0L, 1L);

    // PascalCase 别名。
    public static ComplexRational Zero => ZERO;
    public static ComplexRational OneHalf => ONE_HALF;
    public static ComplexRational OneTenth => ONE_TENTH;
    public static ComplexRational One => ONE;
    public static ComplexRational Two => TWO;
    public static ComplexRational Ten => TEN;
    public static ComplexRational IUnit => I;

    private readonly BigRational _real;
    private readonly BigRational _imaginary;

    public ComplexRational(BigRational real, BigRational imaginary)
    {
        _real = real;
        _imaginary = imaginary;
    }

    public ComplexRational(BigRational real)
    {
        _real = real;
        _imaginary = BigRational.ZERO;
    }

    public ComplexRational(BigInteger integer) : this(new BigRational(integer)) { }

    public ComplexRational(long integer) : this(new BigRational(integer)) { }

    public BigRational Real => _real;

    public BigRational Imaginary => _imaginary;

    public static ComplexRational ValueOf(long real)
    {
        return new ComplexRational(BigRational.ValueOf(real));
    }

    public static ComplexRational ValueOf(long real, long imaginary)
    {
        return new ComplexRational(BigRational.ValueOf(real), BigRational.ValueOf(imaginary));
    }

    public static ComplexRational ValueOf(double real, double imaginary)
    {
        return new ComplexRational(BigRational.ValueOf(real), BigRational.ValueOf(imaginary));
    }

    public static ComplexRational ValueOf(double real)
    {
        return new ComplexRational(BigRational.ValueOf(real));
    }

    public ComplexRational Add(ComplexRational addend)
    {
        return new ComplexRational(_real.Add(addend._real), _imaginary.Add(addend._imaginary));
    }

    public ComplexRational Subtract(ComplexRational subtrahend)
    {
        return new ComplexRational(_real.Subtract(subtrahend._real), _imaginary.Subtract(subtrahend._imaginary));
    }

    public ComplexRational Multiply(ComplexRational factor)
    {
        return new ComplexRational(
            _real.Multiply(factor._real).Subtract(_imaginary.Multiply(factor._imaginary)),
            _real.Multiply(factor._imaginary).Add(_imaginary.Multiply(factor._real)));
    }

    public ComplexRational Divide(ComplexRational divisor)
    {
        BigRational denom = divisor._real.Multiply(divisor._real)
            .Add(divisor._imaginary.Multiply(divisor._imaginary));

        return new ComplexRational(
            _real.Multiply(divisor._real).Add(_imaginary.Multiply(divisor._imaginary)).Divide(denom),
            _imaginary.Multiply(divisor._real).Subtract(_real.Multiply(divisor._imaginary)).Divide(denom));
    }

    /// <summary>快速幂，时间复杂度 O(log |exponent|)。</summary>
    public ComplexRational Pow(BigInteger exponent)
    {
        if (exponent.IsZero)
            return ONE;

        if (exponent.Sign < 0)
            return Invert().Pow(-exponent);

        if (Equals(ONE))
            return ONE;

        if (Equals(I))
        {
            switch ((int)(exponent % 4))
            {
                case 0: return ONE;
                case 1: return I;
                case 2: return -ONE;
                default: return -I;
            }
        }

        if (Equals(-ONE))
            return exponent.IsEven ? ONE : this;

        if (Equals(ZERO))
            return ZERO;

        ComplexRational basis = this;
        ComplexRational result = ONE;

        while (exponent.Sign > 0)
        {
            if (!exponent.IsEven)
                result = result.Multiply(basis);

            exponent >>= 1;
            basis = basis.Multiply(basis);
        }

        return result;
    }

    public ComplexRational Pow(long exponent)
    {
        return Pow(new BigInteger(exponent));
    }

    public ComplexRational Negate()
    {
        return new ComplexRational(_real.Negate(), _imaginary.Negate());
    }

    public ComplexRational Invert()
    {
        BigRational denom = _real.Multiply(_real).Add(_imaginary.Multiply(_imaginary));
        return new ComplexRational(_real.Divide(denom), _imaginary.Divide(denom).Negate());
    }

    public ComplexRational Conjugate()
    {
        return new ComplexRational(_real, _imaginary.Negate());
    }

    public ComplexRational Reduce()
    {
        return new ComplexRational(_real.Reduce(), _imaginary.Reduce());
    }

    /// <summary>虚部是否为零；零同时是实数和纯虚数。</summary>
    public bool IsReal()
    {
        return _imaginary.Sign == 0;
    }

    /// <summary>实部是否为零；零同时是实数和纯虚数。</summary>
    public bool IsImaginary() => _real.Sign == 0;

    public bool Equals(ComplexRational other) => _real.Equals(other._real) && _imaginary.Equals(other._imaginary);

    public override bool Equals(object? obj) => Equals(obj is ComplexRational c?c:default);

    public override int GetHashCode()
    {
        unchecked
        {
            return (_real.GetHashCode() * 397) ^ _imaginary.GetHashCode();
        }
    }

    public override string ToString() => IsReal()
            ? _real.ToString()
            : IsImaginary()
            ? _imaginary.Equals(BigRational.ONE) ? "i" : _imaginary.Equals(-BigRational.ONE) ? "-i" : _imaginary + "i"
            : _imaginary.Sign < 0
            ? _real + " - " + (_imaginary.Equals(-BigRational.ONE) ? string.Empty : -_imaginary) + "i"
            : _real + " + " + (_imaginary.Equals(BigRational.ONE) ? string.Empty : _imaginary) + "i";

    public static implicit operator ComplexRational(long value) => ValueOf(value);

    public static implicit operator ComplexRational(BigRational value) => new ComplexRational(value);

    public static ComplexRational operator +(ComplexRational left, ComplexRational right) => left.Add(right);

    public static ComplexRational operator -(ComplexRational left, ComplexRational right) => left.Subtract(right);

    public static ComplexRational operator *(ComplexRational left, ComplexRational right) => left.Multiply(right);

    public static ComplexRational operator /(ComplexRational left, ComplexRational right) => left.Divide(right);

    public static ComplexRational operator -(ComplexRational value) => value.Negate();

    public static bool operator ==(ComplexRational left, ComplexRational right) => left.Equals(right);

    public static bool operator !=(ComplexRational left, ComplexRational right) => !(left == right);
}

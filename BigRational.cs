using System;
using System.Globalization;
using System.Numerics;
using TimoFriedl.Numbers.Numerics;

namespace TimoFriedl.Numbers;

/// <summary>
/// 不可变的精确大有理数，以两个 BigInteger 构成的分数表示。
/// 对应 Java 的 com.timofriedl.numbers.bigrational.BigRational。
/// </summary>
public struct BigRational : IComparable<BigRational>, IEquatable<BigRational>
{
    public static readonly BigRational ZERO = new (BigInteger.Zero);
    public static readonly BigRational ONE_TENTH = ValueOf(1L, 10L);
    public static readonly BigRational ONE_HALF = ValueOf(1L, 2L);
    public static readonly BigRational ONE = ValueOf(1L);
    public static readonly BigRational TWO = ValueOf(2L);
    public static readonly BigRational TEN = ValueOf(10L);

    // PascalCase 别名，便于 C# 代码使用。
    public static BigRational Zero => ZERO;
    public static BigRational OneTenth => ONE_TENTH;
    public static BigRational OneHalf => ONE_HALF;
    public static BigRational One => ONE;
    public static BigRational Two => TWO;
    public static BigRational Ten => TEN;

    private readonly BigInteger _numerator;
    private readonly BigInteger _denominator;

    public BigRational(BigInteger numerator, BigInteger denominator)
    {
        _numerator = numerator;

        if (denominator.IsZero)
            throw new ArgumentException("Rational numbers must not have a denominator of zero.", nameof(denominator));

        _denominator = denominator;
    }

    public BigRational(string numerator, string denominator)
        : this(BigInteger.Parse(numerator, CultureInfo.InvariantCulture),
               BigInteger.Parse(denominator, CultureInfo.InvariantCulture))
    {
    }

    public BigRational(BigInteger integer) : this(integer, BigInteger.One) { }

    public BigRational(long integer) : this(new BigInteger(integer)) { }

    public readonly BigInteger Numerator => _numerator;

    public readonly BigInteger Denominator => _denominator;

    public static BigRational ValueOf(long numerator, long denominator) => new BigRational(new BigInteger(numerator), new BigInteger(denominator));

    public static BigRational ValueOf(long value) => ValueOf(value, 1L);

    /// <summary>
    /// 从 double 的十进制表示构造精确分数，例如 0.33 → 33/100。
    /// 支持科学计数法，不受 long 溢出限制。
    /// </summary>
    public static BigRational ValueOf(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ArgumentException("NaN and infinity cannot be represented as a rational number.", nameof(value));

        var text = value.ToString("R", CultureInfo.InvariantCulture);
        var exponent = 0;
        var eIndex = text.IndexOfAny(['E', 'e']);

        if (eIndex >= 0)
        {
            exponent = int.Parse(text.Substring(eIndex + 1), NumberStyles.Integer, CultureInfo.InvariantCulture);
            text = text[..eIndex];
        }

        var dot = text.IndexOf('.');
        var decimalDigits = dot < 0 ? 0 : text.Length - dot - 1;
        var unscaled = BigInteger.Parse(text.Replace(".", string.Empty), CultureInfo.InvariantCulture);

        var scale = decimalDigits - exponent;
        return scale >= 0
            ? new (unscaled, BigInteger.Pow(10, scale))
            : new (unscaled * BigInteger.Pow(10, -scale), BigInteger.One);
    }

    /// <summary>约分并把符号移到分子。</summary>
    public BigRational Reduce()
    {
        var gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(_numerator), _denominator);

        return new (
            BigInteger.Abs(_numerator) / gcd * Sign,
            BigInteger.Abs(_denominator) / gcd);
    }

    public BigRational Add(BigRational addend) => new(
            _numerator * addend._denominator + addend._numerator * _denominator,
            _denominator * addend._denominator);

    public BigRational Subtract(BigRational subtrahend) => new(
            _numerator * subtrahend._denominator - subtrahend._numerator * _denominator,
            _denominator * subtrahend._denominator);

    public BigRational Multiply(BigRational factor) => new (_numerator * factor._numerator, _denominator * factor._denominator);

    public BigRational Divide(BigRational divisor) => divisor.Equals(ZERO)
            ? throw new ArithmeticException("Tried to divide a rational number by zero.")
            : new BigRational(_numerator * divisor._denominator, _denominator * divisor._numerator);

    /// <summary>快速幂，时间复杂度 O(log |exponent|)。</summary>
    public BigRational Pow(BigInteger exponent)
    {
        if (exponent.IsZero)
            return ONE;

        if (exponent.Sign < 0)
            return Invert().Pow(-exponent);

        if (Equals(ONE))
            return ONE;

        if (Equals(-ONE))
            // (-1)^n：奇数次幂为 -1，偶数次幂为 1。
            // 原 Java 版本此处分支写反，C# 移植中已修正。
            return exponent.IsEven ? ONE : this;

        if (Equals(ZERO))
            return ZERO;

        var basis = this;
        var result = ONE;

        while (exponent.Sign > 0)
        {
            if (!exponent.IsEven)
                result = result.Multiply(basis);

            exponent >>= 1;
            basis = basis.Multiply(basis);
        }

        return result;
    }

    public BigRational Pow(long exponent) => Pow(new BigInteger(exponent));

    public BigRational Abs() => Sign < 0 ? Negate() : this;

    public BigRational Negate() => new (-_numerator, _denominator);

    public BigRational Invert() => _numerator.IsZero ? throw new ArithmeticException("Tried to invert zero.") : new BigRational(_denominator, _numerator);

    /// <summary>返回 -1、0 或 1。</summary>
    public int Sign => _numerator.Sign * _denominator.Sign;

    public BigRational Min(BigRational number) => CompareTo(number) < 0 ? this : number;

    public BigRational Max(BigRational number) => CompareTo(number) > 0 ? this : number;

    /// <summary>仅当该分数表示整数时返回对应 BigInteger。</summary>
    public BigInteger ToBigInteger()
    {
        if (!_denominator.IsOne)
        {
            BigInteger.DivRem(_numerator, _denominator, out BigInteger remainder);
            if (!remainder.IsZero)
                throw new ArithmeticException(this + " cannot be represented as an integer.");
        }

        return RoundToBigInteger();
    }

    /// <summary>向零取整，与 Java 的 BigInteger.divide 一致。</summary>
    public BigInteger RoundToBigInteger() => BigInteger.Divide(_numerator, _denominator);

    /// <summary>精确转换为十进制；循环小数会抛出 ArithmeticException。</summary>
    public BigDecimal ToBigDecimal()
    {
        try
        {
            return new BigDecimal(_numerator).Divide(new BigDecimal(_denominator));
        }
        catch (ArithmeticException)
        {
            throw new ArithmeticException(this + " cannot be represented in decimal.");
        }
    }

    /// <summary>按给定精度舍入为十进制。</summary>
    public BigDecimal RoundToBigDecimal(MathContext precision) => new BigDecimal(_numerator).Divide(new BigDecimal(_denominator), precision);

    public int IntValue() => unchecked((int)LongValue());

    public long LongValue() => unchecked((long)(_numerator / _denominator));

    public float FloatValue() => (float)DoubleValue();

    public double DoubleValue() => RoundToBigDecimal(MathContext.Decimal64).ToDouble();

    public int CompareTo(BigRational other) => Subtract(other).Sign;

    public bool Equals(BigRational other) => CompareTo(other) == 0;

    public override bool Equals(object? obj) => Equals(obj is BigRational r?r:default);

    public override int GetHashCode()
    {
        var reduced = Reduce();
        return unchecked((reduced._numerator.GetHashCode() * 397) ^ reduced._denominator.GetHashCode());
    }

    public override string ToString() => _denominator.IsOne
            ? _numerator.ToString(CultureInfo.InvariantCulture)
            : _numerator.IsZero
            ? "0"
            : _numerator.ToString(CultureInfo.InvariantCulture) + "/" + _denominator.ToString(CultureInfo.InvariantCulture);

    public static implicit operator BigRational(long value) => ValueOf(value);

    public static implicit operator BigRational(BigInteger value) => new BigRational(value);

    public static BigRational operator +(BigRational left, BigRational right) => left.Add(right);

    public static BigRational operator -(BigRational left, BigRational right) => left.Subtract(right);

    public static BigRational operator *(BigRational left, BigRational right) => left.Multiply(right);

    public static BigRational operator /(BigRational left, BigRational right) => left.Divide(right);

    public static BigRational operator -(BigRational value) => value.Negate();

    public static bool operator ==(BigRational left, BigRational right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(BigRational left, BigRational right) => !(left == right);

    public static bool operator <(BigRational left, BigRational right) => left.CompareTo(right) < 0;

    public static bool operator >(BigRational left, BigRational right) => left.CompareTo(right) > 0;

    public static bool operator <=(BigRational left, BigRational right) => left.CompareTo(right) <= 0;

    public static bool operator >=(BigRational left, BigRational right) => left.CompareTo(right) >= 0;
}

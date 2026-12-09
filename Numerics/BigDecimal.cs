using System;
using System.Globalization;
using System.Numerics;

namespace TimoFriedl.Numbers.Numerics;

/// <summary>
/// 任意精度十进制数的精简实现，等价于 BigRational 用到的 java.math.BigDecimal 子集：
/// 以 (unscaledValue, scale) 表示数值 unscaledValue × 10^(-scale)，
/// 支持精确除法、按 MathContext 舍入（HALF_EVEN）以及转换。
/// </summary>
/// <remarks>用未缩放值和小数位数构造十进制数。</remarks>
public readonly struct BigDecimal(BigInteger unscaled, int scale) : IEquatable<BigDecimal>, IComparable<BigDecimal>
{
    /// <summary>常量 0。</summary>
    public static readonly BigDecimal Zero = new (BigInteger.Zero, 0);

    /// <summary>常量 1。</summary>
    public static readonly BigDecimal One = new (BigInteger.One, 0);

    /// <summary>常量 10。</summary>
    public static readonly BigDecimal Ten = new (new BigInteger(10), 0);

    private readonly BigInteger _unscaled = unscaled;
    private readonly int _scale = scale;

    public BigDecimal(BigInteger value) : this(value, 0) { }

    public BigDecimal(long value) : this(new BigInteger(value), 0) { }

    /// <summary>未缩放值（有效数字）。</summary>
    public BigInteger UnscaledValue => _unscaled;

    /// <summary>小数点右侧的位数，可为负数。</summary>
    public int Scale => _scale;

    /// <summary>从 decimal 无损构造。</summary>
    public static BigDecimal FromDecimal(decimal value)
    {
        var bits = decimal.GetBits(value);
        var scale = (bits[3] >> 16) & 0x7F;
        var unscaled = new BigInteger((uint)bits[0])
            | (new BigInteger((uint)bits[1]) << 32)
            | (new BigInteger((uint)bits[2]) << 64);

        if ((bits[3] & int.MinValue) != 0)
            unscaled = -unscaled;

        return new (unscaled, scale);
    }

    /// <summary>
    /// 精确除法。若结果是无限循环小数则抛出 ArithmeticException，
    /// 与 Java BigDecimal.divide(BigDecimal) 行为一致。
    /// </summary>
    public BigDecimal Divide(BigDecimal divisor)
    {
        if (divisor._unscaled.IsZero)
            throw new ArithmeticException("Division by zero.");

        if (_unscaled.IsZero)
            return Zero;

        var numerator = _unscaled;
        var denominator = divisor._unscaled;

        var gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        numerator /= gcd;
        denominator /= gcd;

        // 约分后分母只含 2 和 5 因子时，十进制才能精确表示。
        var remaining = BigInteger.Abs(denominator);
        var twos = 0;
        while (!remaining.IsZero && remaining.IsEven)
        {
            remaining >>= 1;
            twos++;
        }

        var fives = 0;
        while (!remaining.IsZero && remaining % 5 == 0)
        {
            remaining /= 5;
            fives++;
        }

        if (!remaining.IsOne)
            throw new ArithmeticException("Non-terminating decimal expansion; no exact representable decimal result.");

        var extraScale = Math.Max(twos, fives);
        var resultUnscaled = numerator * BigInteger.Pow(10, extraScale) / denominator;
        var resultScale = _scale - divisor._scale + extraScale;

        return new (resultUnscaled, resultScale);
    }

    /// <summary>
    /// 按给定精度做除法；精度为 0 时等价于 <see cref="Divide(BigDecimal)"/>。
    /// </summary>
    public BigDecimal Divide(BigDecimal divisor, MathContext context)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));
        if (divisor._unscaled.IsZero)
            throw new ArithmeticException("Division by zero.");
        if (context.Precision == 0)
            return Divide(divisor);
        if (_unscaled.IsZero)
            return Zero;

        if (TryDivideExactly(divisor, out BigDecimal exact))
            return exact.Round(context);

        var numeratorDigits = DigitCount(BigInteger.Abs(_unscaled));
        var denominatorDigits = DigitCount(BigInteger.Abs(divisor._unscaled));
        var targetScale = Math.Max(0, context.Precision + denominatorDigits - numeratorDigits + 2);

        var k = targetScale - _scale + divisor._scale;
        var numerator = _unscaled;
        var denominator = divisor._unscaled;

        if (k >= 0)
            numerator *= BigInteger.Pow(10, k);
        else
            denominator *= BigInteger.Pow(10, -k);

        var quotient = DivideRoundHalfEven(numerator, denominator);
        return new BigDecimal(quotient, targetScale).Round(context);
    }

    /// <summary>按 MathContext 的有效数字位数舍入（HALF_EVEN）。</summary>
    public BigDecimal Round(MathContext context)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        var precision = context.Precision;
        if (precision == 0 || _unscaled.IsZero)
            return this;

        var digits = DigitCount(BigInteger.Abs(_unscaled));
        var drop = digits - precision;
        if (drop <= 0)
            return this;

        var factor = BigInteger.Pow(10, drop);
        var rounded = DivideRoundHalfEven(_unscaled, factor);
        var newScale = _scale - drop;

        if (newScale < 0)
        {
            rounded *= BigInteger.Pow(10, -newScale);
            newScale = 0;
        }

        return new (rounded, newScale);
    }

    public double ToDouble() => double.Parse(ToString(CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);

    public decimal ToDecimal() => decimal.Parse(ToString(CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);

    public bool Equals(BigDecimal other) => (_unscaled.IsZero && other._unscaled.IsZero) || (_unscaled == other._unscaled && _scale == other._scale);

    public override bool Equals(object? obj) => obj is BigDecimal other && Equals(other);

    public int CompareTo(BigDecimal other)
    {
        if (_unscaled.IsZero && other._unscaled.IsZero)
            return 0;

        if (_scale == other._scale)
            return _unscaled.CompareTo(other._unscaled);

        var scale = Math.Max(_scale, other._scale);
        var left = _unscaled * BigInteger.Pow(10, scale - _scale);
        var right = other._unscaled * BigInteger.Pow(10, scale - other._scale);
        return left.CompareTo(right);
    }

    public override int GetHashCode()
    {
        if (_unscaled.IsZero)
            return 0;

        var unscaled = _unscaled;
        var scale = _scale;

        while (unscaled % 10 == 0)
        {
            unscaled /= 10;
            scale--;
        }

        return unchecked((unscaled.GetHashCode() * 397) ^ scale);
    }

    public override string ToString() => ToString(CultureInfo.InvariantCulture);

    public string ToString(IFormatProvider provider)
    {
        var negative = _unscaled.Sign < 0;
        var digits = BigInteger.Abs(_unscaled).ToString(provider);

        if (_scale == 0)
            return (negative ? "-" : string.Empty) + digits;

        if (_scale > 0)
        {
            if (digits.Length <= _scale)
                digits = new string('0', _scale - digits.Length + 1) + digits;

            var dot = digits.Length - _scale;
            var number = digits.Substring(0, dot) + "." + digits.Substring(dot);
            return (negative ? "-" : string.Empty) + number;
        }

        return (negative ? "-" : string.Empty) + digits + "E+" + (-_scale).ToString(provider);
    }

    private bool TryDivideExactly(BigDecimal divisor, out BigDecimal result)
    {
        try
        {
            result = Divide(divisor);
            return true;
        }
        catch (ArithmeticException)
        {
            result = default;
            return false;
        }
    }

    private static int DigitCount(BigInteger value) => value.IsZero ? 1 : value.ToString(CultureInfo.InvariantCulture).Length;

    /// <summary>两数相除并舍入到最近整数，中点使用 HALF_EVEN。</summary>
    private static BigInteger DivideRoundHalfEven(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
            throw new ArithmeticException("Division by zero.");

        var sign = numerator.Sign * denominator.Sign;
        if (sign == 0)
            return BigInteger.Zero;

        var quotient = BigInteger.DivRem(BigInteger.Abs(numerator), BigInteger.Abs(denominator), out BigInteger remainder);
        var comparison = (remainder << 1).CompareTo(BigInteger.Abs(denominator));

        if (comparison > 0 || (comparison == 0 && !quotient.IsEven))
            quotient += BigInteger.One;

        return sign < 0 ? -quotient : quotient;
    }
}

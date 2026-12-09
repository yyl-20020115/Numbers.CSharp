namespace TimoFriedl.Numbers.Numerics;

/// <summary>
/// Java MathContext 兼容类型：描述十进制运算的精度（有效数字位数）。
/// Precision 为 0 表示精度不受限制（精确运算）。
/// </summary>
public sealed class MathContext
{
    /// <summary>无精度限制，用于精确除法。</summary>
    public static readonly MathContext Unlimited = new (0);

    /// <summary>7 位有效数字（对应 Java MathContext.DECIMAL32）。</summary>
    public static readonly MathContext Decimal32 = new (7);

    /// <summary>16 位有效数字（对应 Java MathContext.DECIMAL64）。</summary>
    public static readonly MathContext Decimal64 = new (16);

    /// <summary>34 位有效数字（对应 Java MathContext.DECIMAL128）。</summary>
    public static readonly MathContext Decimal128 = new (34);

    /// <summary>有效数字位数；0 表示不限制精度。</summary>
    public int Precision { get; }

    private MathContext(int precision)
    {
        if (precision < 0)
            throw new System.ArgumentOutOfRangeException(nameof(precision));

        Precision = precision;
    }

    public override string ToString() => Precision == 0 ? "precision=unlimited" : "precision=" + Precision;
}

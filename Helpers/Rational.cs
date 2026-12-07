using System.Numerics;

namespace AoC.Helpers;

readonly public record struct Rational
{
    public Rational(BigInteger numerator)
        : this(numerator, 1) {}
    public Rational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
            throw new DivideByZeroException();

        if (denominator.Sign < 0)
            (numerator, denominator) = (-numerator, -denominator);

        var gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        numerator /= gcd;
        denominator /= gcd;

        Numerator = numerator;
        Denominator = denominator;
    }

    public BigInteger Numerator { get; }
    public BigInteger Denominator { get; }

    public bool IsZero => Numerator.IsZero;
    public int ConvertToInt() => (int)(Numerator / Denominator);

    public static implicit operator Rational(int value) => new(value);

    public static explicit operator int(Rational r)
    {
        if (r.Denominator != 1)
            throw new InvalidOperationException("Rational value is not an integer.");
        return (int)r.Numerator;
    }

    public static Rational operator -(Rational a) => new(-a.Numerator, a.Denominator);
    public static Rational operator +(Rational a, Rational b) => new(a.Numerator * b.Denominator + b.Numerator * a.Denominator, a.Denominator * b.Denominator);
    public static Rational operator -(Rational a, Rational b) => a + -b;
    public static Rational operator *(Rational a, Rational b) => new(a.Numerator * b.Numerator, a.Denominator * b.Denominator);
    public static Rational operator /(Rational a, Rational b) => new(a.Numerator * b.Denominator, a.Denominator * b.Numerator);
}

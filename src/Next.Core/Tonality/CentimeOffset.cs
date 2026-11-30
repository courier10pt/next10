using System.Globalization;
using Next.Modulo;

namespace Next.Tonality;

/// <summary>Signed offset in cents, normalized to (-50..50].</summary>
public readonly struct CentimeOffset
{
    public const double Cent = 100;
    public const double DemiCent = 50;

    public CentimeOffset(double value)
    {
        double valueModuloCent = value.Modulo(Cent);
        Value = valueModuloCent > DemiCent ? valueModuloCent - Cent : valueModuloCent;
    }

    public double Value { get; }

    public static implicit operator double(CentimeOffset c) => c.Value;

    public static PitchedNote operator +(PitchedNote a, CentimeOffset b) => new(a.Value + b.Value / Cent);

    public static PitchedNote operator -(PitchedNote a, CentimeOffset b) => new(a.Value - b.Value / Cent);

    public override string ToString() => Value.ToString("0.0", CultureInfo.InvariantCulture);
}

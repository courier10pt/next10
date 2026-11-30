using System.Globalization;
using Next.Modulo;

namespace Next.Tonality;

/// <summary>Position within a semitone, expressed in cents (0..100).</summary>
public readonly struct Centime
{
    public const double Cent = 100;

    public Centime(double value) => Value = value.Modulo(Cent);

    public Centime(PitchedNote note) => Value = (note.Value * 100).Modulo(Cent);

    public double Value { get; }

    public CentimeOffset GetOffsetTo(Centime that) => new(that.Value - Value);

    public static implicit operator double(Centime centime) => centime.Value;

    public override string ToString() => Value.ToString("0", CultureInfo.InvariantCulture);
}

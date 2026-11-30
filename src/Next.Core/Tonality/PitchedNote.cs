using System.Globalization;
using Next.Modulo;

namespace Next.Tonality;

/// <summary>A (possibly fractional) note number in the range [0, 12).</summary>
public readonly struct PitchedNote : IEquatable<PitchedNote>
{
    public const double Dodeca = 12.0;

    public PitchedNote(double note) => Value = note.Modulo(Dodeca);

    public double Value { get; }

    public static implicit operator double(PitchedNote pitchedNote) => pitchedNote.Value;

    public static PitchedNote operator +(PitchedNote a, double b) => new(a.Value + b);

    public static PitchedNote operator -(PitchedNote a, double b) => new(a.Value - b);

    public bool Equals(PitchedNote other) => Value == other.Value;

    public override bool Equals(object? obj) => obj is PitchedNote other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(PitchedNote a, PitchedNote b) => a.Equals(b);

    public static bool operator !=(PitchedNote a, PitchedNote b) => !a.Equals(b);

    public override string ToString() => Value.ToString("0.00", CultureInfo.InvariantCulture);
}

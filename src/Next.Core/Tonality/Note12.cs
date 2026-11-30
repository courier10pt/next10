using Next.Modulo;

namespace Next.Tonality;

public enum Note12Values { C, Db, D, Eb, E, F, Gb, G, Ab, A, Bb, B }

public readonly struct Note12 : IEquatable<Note12>
{
    public static readonly IReadOnlyDictionary<string, Note12Values> CommonNotationMapping =
        new Dictionary<string, Note12Values>
        {
            { "c", Note12Values.C },
            { "c#", Note12Values.Db }, { "db", Note12Values.Db },
            { "d", Note12Values.D },
            { "d#", Note12Values.Eb }, { "eb", Note12Values.Eb },
            { "e", Note12Values.E },
            { "f", Note12Values.F },
            { "f#", Note12Values.Gb }, { "gb", Note12Values.Gb },
            { "g", Note12Values.G },
            { "g#", Note12Values.Ab }, { "ab", Note12Values.Ab },
            { "a", Note12Values.A },
            { "a#", Note12Values.Bb }, { "bb", Note12Values.Bb },
            { "b", Note12Values.B }
        };

    public Note12(string repr)
    {
        if (!CommonNotationMapping.TryGetValue(repr.Trim().ToLowerInvariant(), out var value))
            throw new ArgumentException("invalid note representation", nameof(repr));
        Value = value;
    }

    public Note12(int value) => Value = (Note12Values)value.Modulo(12);

    public Note12Values Value { get; }

    public static Note12 operator +(Note12 a, int b) => new((int)a.Value + b);

    public static Note12 operator -(Note12 a, int b) => new((int)a.Value - b);

    public static implicit operator int(Note12 note12) => (int)note12.Value;

    public bool Equals(Note12 other) => Value == other.Value;

    public override bool Equals(object? obj) => obj is Note12 other && Equals(other);

    public override int GetHashCode() => (int)Value;

    public override string ToString() => Value.ToString();
}

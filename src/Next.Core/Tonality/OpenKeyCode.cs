using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Next.Modulo;

namespace Next.Tonality;

/// <summary>Open Key Notation code, e.g. "1d" or "10m".</summary>
public sealed partial class OpenKeyCode : IEquatable<OpenKeyCode>
{
    [GeneratedRegex("^(0?[1-9]|10|11|12)([dm])$", RegexOptions.IgnoreCase)]
    private static partial Regex PatternRegex();

    public static Regex Pattern => PatternRegex();

    public OpenKeyCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Empty key code", nameof(code));
        var match = PatternRegex().Match(code.Trim());
        if (!match.Success) throw new ArgumentException($"Invalid key code `{code}`", nameof(code));

        Number = int.Parse(match.Groups[1].Value);
        Tonality = DMTonality.PerName(match.Groups[2].Value);
        Code = $"{Number}{Tonality.Name}";
    }

    /// <summary>Canonical code without leading zero, e.g. "1d".</summary>
    public string Code { get; }
    public int Number { get; }
    public DMTonality Tonality { get; }

    public static bool TryParse(string? code, [NotNullWhen(true)] out OpenKeyCode? openKeyCode)
    {
        openKeyCode = null;
        if (string.IsNullOrWhiteSpace(code) || !PatternRegex().IsMatch(code.Trim()))
            return false;
        openKeyCode = new OpenKeyCode(code);
        return true;
    }

    public bool Equals(OpenKeyCode? other) => other is not null && other.Code == Code;

    public override bool Equals(object? obj) => Equals(obj as OpenKeyCode);

    public override int GetHashCode() => Code.GetHashCode();

    /// <summary>Zero-padded representation, e.g. "01d", which sorts nicely.</summary>
    public override string ToString() => $"{Number:D2}{Tonality.Name}";

    public static implicit operator string(OpenKeyCode? openKeyCode) => openKeyCode?.Code ?? "";

    /*
     *  (OpenKeyNumber, DurRootNote, MollRootNote, durNumber, mollNumber)
     *      1,  "C",  "A"   0   9
     *      2,  "G",  "E"   7   4
     *      3,  "D",  "B"   2   11
     *      4,  "A",  "F#"  9   6
     *      5,  "E",  "C#"  4   1
     *      6,  "B",  "G#"  11  8
     *      7,  "F#", "D#"  6   3
     *      8,  "Db", "Bb"  1   10
     *      9,  "Ab", "F"   8   5
     *      10, "Eb", "C"   3   0
     *      11, "Bb", "G"   10  7
     *      12, "F",  "D"   5   2
     */
    public DMKey ToDMKey()
    {
        int note = ((Number - 1) * 7 - (Tonality.IsMajor ? 0 : 3)).Modulo(12);
        return new DMKey(new Note12(note), Tonality);
    }

    public static OpenKeyCode FromDMKey(DMKey dmKey)
    {
        int number = (dmKey.Note * 7 - (dmKey.Tonality.IsMajor ? 0 : 3)).Modulo(12) + 1;
        return new OpenKeyCode($"{number}{dmKey.Tonality.Name}");
    }

    public static explicit operator DMKey(OpenKeyCode openKeyCode) => openKeyCode.ToDMKey();

    public static explicit operator OpenKeyCode(DMKey dmKey) => FromDMKey(dmKey);
}

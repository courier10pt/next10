using Next.Tonality;
using Next.Traktor.Nml;

namespace Next.Tests.Core;

public class TonalityTests
{
    public static TheoryData<string> AllKeyCodes()
    {
        var data = new TheoryData<string>();
        foreach (var n in Enumerable.Range(1, 12))
        {
            data.Add($"{n}d");
            data.Add($"{n}m");
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(AllKeyCodes))]
    public void OpenKeyCodeRoundTripsThroughDMKey(string code)
    {
        var openKeyCode = new OpenKeyCode(code);
        Assert.Equal(openKeyCode, OpenKeyCode.FromDMKey(openKeyCode.ToDMKey()));
    }

    [Theory]
    [InlineData("1d", Note12Values.C, true)]
    [InlineData("1m", Note12Values.A, false)]
    [InlineData("8d", Note12Values.Db, true)]
    [InlineData("10m", Note12Values.C, false)]
    [InlineData("12m", Note12Values.D, false)]
    public void OpenKeyCodeMapsToRootNote(string code, Note12Values note, bool major)
    {
        var key = new OpenKeyCode(code).ToDMKey();
        Assert.Equal(note, key.Note.Value);
        Assert.Equal(major, key.Tonality.IsMajor);
    }

    [Theory]
    [InlineData("01d", "1d")]
    [InlineData("10M", "10m")]
    public void OpenKeyCodeIsNormalized(string input, string expected)
    {
        Assert.Equal(expected, new OpenKeyCode(input).Code);
        Assert.Equal(new OpenKeyCode(expected), new OpenKeyCode(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("13d")]
    [InlineData("Am")]
    [InlineData("1x")]
    public void InvalidOpenKeyCodesAreRejected(string input) =>
        Assert.False(OpenKeyCode.TryParse(input, out _));

    [Theory]
    [InlineData(22, "8m")]
    [InlineData(18, "4m")]
    [InlineData(15, "7m")]
    [InlineData(0, "1d")]
    [InlineData(12, "10m")]
    public void TraktorMusicalKeyMatchesOpenKeyCode(int musicalKey, string openKeyCode) =>
        Assert.Equal(new OpenKeyCode(openKeyCode).ToDMKey(), MusicalKey.ToDMKey(musicalKey));

    [Fact]
    public void Note12SubtractionWrapsAround() =>
        Assert.Equal(Note12Values.A, (new Note12(Note12Values.C.GetHashCode()) - 3).Value);

    [Fact]
    public void TonalRelativeOfCMajorIsAMinor()
    {
        var cMajor = new OpenKeyCode("1d").ToDMKey();
        Assert.Equal(new OpenKeyCode("1m").ToDMKey(), cMajor.GetTonalRelative());
    }
}

using System.Globalization;
using Next.Tonality;
using Next.Tracks;

namespace Next.App.ViewModels;

internal static class Format
{
    public static string Bpm(double bpm) => bpm > 0 ? bpm.ToString("0.00", CultureInfo.InvariantCulture) : "";

    public static string Stars(Ranking ranking) =>
        ranking.Value is int stars ? new string('★', stars) + new string('☆', 5 - stars) : "";

    public static string Date(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    public static string DateTime(DateTime? date) => date?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "";

    public static string Key(DMKey? key) =>
        key is null ? "" : $"{OpenKeyCode.FromDMKey(key).Code} · {key.Note} {(key.Tonality.IsMajor ? "major" : "minor")}";

    public static string N100Key(DMFloatKey? key) =>
        key is null
            ? ""
            : $"{key.RootNote.Value.ToString("0.00", CultureInfo.InvariantCulture)} {(key.IsMajor ? "major" : "minor")} " +
              $"(nearest {new Note12((int)Math.Round(key.RootNote.Value))}, phase {key.KeyPhasePercent} ct)";
}

using Next.Store.Database;

namespace Next.Tests.Store;

public class DatabaseBootstrapTests
{
    [Fact]
    public void CopiesLegacyDatabaseOnceAndLeavesItUntouched()
    {
        using var temp = new TempDirectory();
        var legacy = temp.WriteFile("legacy.sqlite", "legacy");
        var dataFolder = Path.Combine(temp.Path, "data");

        var (path, copied) = DatabaseBootstrap.Prepare(dataFolder, legacy);
        Assert.True(copied);
        Assert.Equal("legacy", File.ReadAllText(path));

        File.WriteAllText(path, "changed");
        (path, copied) = DatabaseBootstrap.Prepare(dataFolder, legacy);
        Assert.False(copied);
        Assert.Equal("changed", File.ReadAllText(path));
        Assert.Equal("legacy", File.ReadAllText(legacy));
    }

    [Fact]
    public void WithoutLegacyDatabaseNothingIsCopied()
    {
        using var temp = new TempDirectory();
        var (path, copied) = DatabaseBootstrap.Prepare(temp.Path, Path.Combine(temp.Path, "missing.sqlite"));
        Assert.False(copied);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void RefusesToUseTheLegacyDatabaseAsDataFolder()
    {
        using var temp = new TempDirectory();
        var legacy = temp.WriteFile(Db.DefaultFileName, "legacy");

        Assert.Throws<InvalidOperationException>(() => DatabaseBootstrap.Prepare(temp.Path, legacy));
        Assert.Equal("legacy", File.ReadAllText(legacy));
    }
}

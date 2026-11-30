namespace Next.Paths;

public interface IPathResolver
{
    /// <summary>Translates an original track path to a path on the local file system.</summary>
    string Resolve(string trackPath);

    bool Exists(string trackPath) => File.Exists(Resolve(trackPath));
}

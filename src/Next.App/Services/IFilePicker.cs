using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Next.App.Services;

public interface IFilePicker
{
    Task<string?> PickFileAsync(string title, string? currentPath, params string[] patterns);
    Task<string?> PickFolderAsync(string title, string? currentPath);
}

public sealed class StorageFilePicker(Func<TopLevel?> getTopLevel) : IFilePicker
{
    public async Task<string?> PickFileAsync(string title, string? currentPath, params string[] patterns)
    {
        if (getTopLevel()?.StorageProvider is not { } storage)
            return null;

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = await TryGetFolder(storage, Path.GetDirectoryName(currentPath)),
            FileTypeFilter = patterns.Length == 0
                ? null
                : [new FilePickerFileType(string.Join(", ", patterns)) { Patterns = patterns }, FilePickerFileTypes.All],
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    public async Task<string?> PickFolderAsync(string title, string? currentPath)
    {
        if (getTopLevel()?.StorageProvider is not { } storage)
            return null;

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = await TryGetFolder(storage, currentPath),
        });
        return folders.FirstOrDefault()?.TryGetLocalPath();
    }

    private static async Task<IStorageFolder?> TryGetFolder(IStorageProvider storage, string? path) =>
        string.IsNullOrWhiteSpace(path) || !Directory.Exists(path) ? null : await storage.TryGetFolderFromPathAsync(path);
}

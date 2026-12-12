namespace LuluPet.Core.FileTransit;

/// <summary>Publish a completed copy without overwriting another drop or a same-named folder.</summary>
public static class FileTransitWriter
{
    private const string Prefix = ".lulupet-";
    private static readonly object PublishGate = new();

    public static bool IsTemporary(string path)
    {
        var name = Path.GetFileName(path);
        return name.Length == Prefix.Length + 32 + 4
            && name.StartsWith(Prefix, StringComparison.Ordinal)
            && name.EndsWith(".tmp", StringComparison.Ordinal)
            && Guid.TryParseExact(name.AsSpan(Prefix.Length, 32), "N", out _);
    }

    public static string Write(string folder, string fileName, Action<Stream> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        return Publish(folder, fileName, temporary =>
        {
            using var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            write(stream);
        });
    }

    public static string Copy(string folder, string sourcePath) =>
        Publish(folder, Path.GetFileName(sourcePath), temporary => File.Copy(sourcePath, temporary));

    private static string Publish(string folder, string fileName, Action<string> create)
    {
        Directory.CreateDirectory(folder);
        var temporary = Path.Combine(folder, $"{Prefix}{Guid.NewGuid():N}.tmp");
        try
        {
            create(temporary);

            // Keep copies parallel. Only the final name selection and rename must be serialized.
            lock (PublishGate)
            {
                while (true)
                {
                    var path = FileTransitPathResolver.GetAvailableDestinationPath(folder, fileName, Path.Exists);
                    try
                    {
                        File.Move(temporary, path, overwrite: false);
                        return path;
                    }
                    catch (IOException) when (Path.Exists(path) && File.Exists(temporary))
                    {
                        // A different process took our name. Reuse the completed bytes.
                    }
                }
            }
        }
        catch
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }
}

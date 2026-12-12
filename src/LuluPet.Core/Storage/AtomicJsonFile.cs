using System.Text.Json;

namespace LuluPet.Core.Storage;

internal static class AtomicJsonFile
{
    public static void Write<T>(string path, T value, JsonSerializerOptions options) =>
        Write(path, stream => JsonSerializer.Serialize(stream, value, options));

    public static void Write(string path, Action<Stream> serialize)
    {
        var destinationPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(destinationPath)!;
        Directory.CreateDirectory(directory);
        // Keep the temporary file on the same volume so replacement never exposes partial JSON.
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                serialize(stream);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, destinationPath, overwrite: true);
        }
        finally
        {
            // Cleanup must not replace the original serialization or I/O exception.
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}

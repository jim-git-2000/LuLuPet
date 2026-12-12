using System.Text.Json;
using LuluPet.Core.Storage;

namespace LuluPet.Core.Clipboard;

public sealed class ClipboardHistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
    };

    private readonly string _historyPath;

    public ClipboardHistoryStore(string historyPath)
    {
        if (string.IsNullOrWhiteSpace(historyPath))
        {
            throw new ArgumentException("History path is required.", nameof(historyPath));
        }

        _historyPath = historyPath;
    }

    public IReadOnlyList<ClipboardHistoryItem> Load()
    {
        if (!File.Exists(_historyPath))
        {
            return Array.Empty<ClipboardHistoryItem>();
        }

        try
        {
            using var stream = File.OpenRead(_historyPath);
            var items = JsonSerializer.Deserialize<ClipboardHistoryItem?[]>(stream, JsonOptions);
            var history = new ClipboardHistory();
            history.ReplaceWith(items ?? Array.Empty<ClipboardHistoryItem?>());
            return history.Snapshot();
        }
        catch (Exception exception) when (exception is JsonException
            or IOException
            or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            return Array.Empty<ClipboardHistoryItem>();
        }
    }

    public void Save(IEnumerable<ClipboardHistoryItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var history = new ClipboardHistory();
        history.ReplaceWith(items);
        AtomicJsonFile.Write(_historyPath, history.Snapshot(), JsonOptions);
    }
}

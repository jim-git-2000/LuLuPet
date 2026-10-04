using LuluPet.Core.Clipboard;
using LuluPet.Core.Config;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class JsonPersistenceRegressionTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"lulupet-tests-{Guid.NewGuid():N}");

    public JsonPersistenceRegressionTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void LoadHistory_SkipsInvalidEntriesAndKeepsValidRecords()
    {
        var path = Path.Combine(_directory, "history.json");
        File.WriteAllText(path, """
            [null, {}, {"text":null}, {"text":" "},
             {"text":"  code\n","capturedAt":"2026-10-04T00:00:00Z"},
             {"text":"  code\n","capturedAt":"2026-10-04T00:00:01Z"}]
            """);

        var item = Assert.Single(new ClipboardHistoryStore(path).Load());

        Assert.Equal("  code\n", item.Text);
        Assert.Equal(DateTimeOffset.Parse("2026-10-04T00:00:00Z"), item.CapturedAt);
    }

    [Fact]
    public void SaveHistory_ReplacesExistingFileAndPreservesExactText()
    {
        var path = Path.Combine(_directory, "history.json");
        var store = new ClipboardHistoryStore(path);
        var now = DateTimeOffset.UtcNow;
        store.Save([new ClipboardHistoryItem("old", now)]);

        store.Save([new ClipboardHistoryItem("  new\r\n", now)]);

        Assert.Equal("  new\r\n", Assert.Single(store.Load()).Text);
        Assert.Equal(new[] { path }, Directory.GetFiles(_directory));
    }

    [Fact]
    public void LoadHistory_LimitsManuallyEditedHistoryToCapacity()
    {
        var path = Path.Combine(_directory, "history.json");
        File.WriteAllText(path, "[" + string.Join(",", Enumerable.Range(0, 120)
            .Select(index => $"{{\"text\":\"item {index}\"}}")) + "]");

        var items = new ClipboardHistoryStore(path).Load();

        Assert.Equal(100, items.Count);
        Assert.Equal("item 99", items[^1].Text);
    }

    [Fact]
    public void SaveSettings_ReplacesExistingFileAndLeavesNoTemporaryFile()
    {
        var path = Path.Combine(_directory, "settings.json");
        var store = new JsonSettingsStore(path);
        store.Save(AppSettings.CreateDefault());
        var settings = store.Load();
        settings.Window.Left = -321;

        store.Save(settings);

        Assert.Equal(-321, store.Load().Window.Left);
        Assert.Equal(new[] { path }, Directory.GetFiles(_directory));
    }

    [Fact]
    public void SaveSettings_FailedReplacementCleansUpTemporaryFile()
    {
        var path = Path.Combine(_directory, "settings.json");
        Directory.CreateDirectory(path);
        var original = Path.Combine(path, "keep.txt");
        File.WriteAllText(original, "keep");

        var exception = Record.Exception(() => new JsonSettingsStore(path).Save(AppSettings.CreateDefault()));

        Assert.True(exception is IOException or UnauthorizedAccessException);
        Assert.Equal("keep", File.ReadAllText(original));
        Assert.Empty(Directory.GetFiles(_directory));
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }
}

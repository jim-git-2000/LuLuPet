using LuluPet.Core.Clipboard;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class ClipboardHistoryRegressionTests
{
    [Fact]
    public void AddText_PreservesIndentationAndTrailingNewlines()
    {
        const string text = "  first\r\n\tsecond\r\n";
        var history = new ClipboardHistory();

        Assert.True(history.AddText(text, DateTimeOffset.UtcNow));

        Assert.Equal(text, Assert.Single(history.Snapshot()).Text);
    }

    [Fact]
    public void AddText_UnchangedPollingDoesNotRefreshTimestamp()
    {
        var history = new ClipboardHistory();
        var first = DateTimeOffset.Parse("2026-10-04T00:00:00Z");
        history.AddText("text", first);

        Assert.False(history.AddText("text", first.AddSeconds(1)));
        Assert.Equal(first, Assert.Single(history.Snapshot()).CapturedAt);
    }

    [Fact]
    public void AddText_DistinguishesTextWithDifferentWhitespace()
    {
        var history = new ClipboardHistory();
        var now = DateTimeOffset.UtcNow;

        history.AddText("text", now);
        history.AddText(" text ", now);

        Assert.Equal(2, history.Count);
        Assert.Equal(" text ", history.Snapshot()[0].Text);
    }

    [Fact]
    public void ReplaceWith_SkipsNullAndBlankEntriesWithoutLosingValidText()
    {
        var history = new ClipboardHistory(capacity: 2);
        var now = DateTimeOffset.UtcNow;

        history.ReplaceWith([
            null,
            new ClipboardHistoryItem(null!, now),
            new ClipboardHistoryItem("  ", now),
            new ClipboardHistoryItem(" alpha\n", now),
            new ClipboardHistoryItem(" alpha\n", now),
            new ClipboardHistoryItem("beta", now),
            new ClipboardHistoryItem("gamma", now)
        ]);

        Assert.Equal(new[] { " alpha\n", "beta" }, history.Snapshot().Select(item => item.Text));
    }
}

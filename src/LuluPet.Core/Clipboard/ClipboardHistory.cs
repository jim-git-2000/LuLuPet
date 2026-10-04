namespace LuluPet.Core.Clipboard;

public sealed class ClipboardHistory
{
    private readonly List<ClipboardHistoryItem> _items = [];

    public ClipboardHistory(int capacity = 100)
    {
        Capacity = NormalizeCapacity(capacity);
    }

    public int Capacity { get; }

    public int Count => _items.Count;

    public bool AddText(string? text, DateTimeOffset capturedAt)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var existingIndex = _items.FindIndex(item => item.Text == text);
        // The monitor also polls unchanged clipboard content. Avoid rewriting history each second.
        if (existingIndex == 0)
        {
            return false;
        }

        if (existingIndex >= 0)
        {
            _items.RemoveAt(existingIndex);
        }

        _items.Insert(0, new ClipboardHistoryItem(text, capturedAt));

        if (_items.Count > Capacity)
        {
            _items.RemoveRange(Capacity, _items.Count - Capacity);
        }

        return true;
    }

    public IReadOnlyList<ClipboardHistoryItem> Snapshot()
    {
        return _items.ToArray();
    }

    public void ReplaceWith(IEnumerable<ClipboardHistoryItem?> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _items.Clear();
        foreach (var item in items)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Text))
            {
                continue;
            }

            if (_items.Any(existing => existing.Text == item.Text))
            {
                continue;
            }

            _items.Add(item);
            if (_items.Count >= Capacity)
            {
                break;
            }
        }
    }

    public void Clear()
    {
        _items.Clear();
    }

    private static int NormalizeCapacity(int capacity)
    {
        if (capacity <= 0)
        {
            return 100;
        }

        return Math.Min(capacity, 100);
    }
}

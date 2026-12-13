using System.Text.Json;
using LuluPet.Core.Behavior;
using LuluPet.Core.Animation;

namespace LuluPet.Core.Dialogues;

public sealed class DialogueLineProvider
{
    private static readonly string[] BuiltInFallbackLines =
    {
        "Hi, I am Lulu.",
        "Click again?",
        "I am right here.",
        "Time for a tiny break."
    };

    private readonly Dictionary<(PetCharacter, string), IReadOnlyList<string>> _groups = new();
    private readonly Queue<string> _recent = new();
    private readonly IPetRandom _random;
    private readonly IReadOnlyList<string> _lines;

    public DialogueLineProvider(
        string linesPath,
        IPetRandom? random = null,
        IReadOnlyList<string>? fallbackLines = null)
    {
        if (string.IsNullOrWhiteSpace(linesPath))
        {
            throw new ArgumentException("Dialogue lines path is required.", nameof(linesPath));
        }

        _random = random ?? new SystemPetRandom();
        _lines = LoadLines(linesPath, fallbackLines ?? BuiltInFallbackLines);
    }

    public IReadOnlyList<string> Lines => _lines;

    public string GetRandomLine()
    {
        if (_lines.Count == 0)
        {
            return string.Empty;
        }

        return _lines[_random.NextInt(0, _lines.Count)];
    }

    public string GetLine(PetCharacter character, PetAction action, int hour)
    {
        var key = action.ToString().ToLowerInvariant();
        if (action == PetAction.Idle)
        {
            var roll = _random.NextDouble();
            if (roll < 0.08) key = "friend";
            else if (roll < 0.55) key = hour switch
            {
                >= 6 and < 11 => "morning",
                >= 11 and < 14 => "noon",
                >= 14 and < 18 => "afternoon",
                >= 18 and < 23 => "evening",
                _ => "late"
            };
        }

        var pool = _groups.GetValueOrDefault((character, key)) ?? _lines;
        if (pool.Count == 0) return string.Empty;
        // Relax the oldest exclusion first for small gesture-specific groups.
        var choices = pool.Where(line => !_recent.Contains(line)).ToArray();
        var history = _recent.ToArray();
        var selected = choices.Length > 0
            ? choices[_random.NextInt(0, choices.Length)]
            : pool.MinBy(line => Array.LastIndexOf(history, line))!;
        if (_recent.Count == 5) _recent.Dequeue();
        _recent.Enqueue(selected);
        return selected;
    }

    private IReadOnlyList<string> LoadLines(string linesPath, IReadOnlyList<string> fallbackLines)
    {
        try
        {
            if (!File.Exists(linesPath))
            {
                return NormalizeLines(fallbackLines);
            }

            using var stream = File.OpenRead(linesPath);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            foreach (var character in Enum.GetValues<PetCharacter>())
            {
                if (root.ValueKind != JsonValueKind.Object ||
                    !root.TryGetProperty(character.ToString().ToLowerInvariant(), out var groups) ||
                    groups.ValueKind != JsonValueKind.Object) continue;
                foreach (var group in groups.EnumerateObject())
                {
                    if (group.Value.ValueKind != JsonValueKind.Array) continue;
                    var pool = NormalizeLines(ReadStringArray(group.Value));
                    if (pool.Count > 0) _groups[(character, group.Name)] = pool;
                }
            }
            var lines = ReadLines(root);
            var normalizedLines = NormalizeLines(lines);
            return normalizedLines.Count > 0 ? normalizedLines : NormalizeLines(fallbackLines);
        }
        catch (JsonException)
        {
            return NormalizeLines(fallbackLines);
        }
        catch (IOException)
        {
            return NormalizeLines(fallbackLines);
        }
        catch (UnauthorizedAccessException)
        {
            return NormalizeLines(fallbackLines);
        }
    }

    private static IReadOnlyList<string> ReadLines(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return ReadStringArray(root);
        }

        if (root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("lines", out var linesElement)
            && linesElement.ValueKind == JsonValueKind.Array)
        {
            return ReadStringArray(linesElement);
        }

        return Array.Empty<string>();
    }

    private static IReadOnlyList<string> ReadStringArray(JsonElement arrayElement)
    {
        var lines = new List<string>();

        foreach (var item in arrayElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                lines.Add(item.GetString() ?? string.Empty);
            }
        }

        return lines;
    }

    private static IReadOnlyList<string> NormalizeLines(IReadOnlyList<string> lines)
    {
        return lines
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}

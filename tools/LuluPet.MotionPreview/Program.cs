using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using LuluPet.Core.Animation;

// The page consumes the same floating-point tracks as the DLL.
var root = new DirectoryInfo(Environment.CurrentDirectory);
while (root is not null && !File.Exists(Path.Combine(root.FullName, "LuluPet.sln")))
    root = root.Parent;
if (root is null) throw new DirectoryNotFoundException("Run from the LuluPet checkout.");
var folder = Path.Combine(root.FullName, "docs", "animation-preview");
var assets = Path.Combine(root.FullName, "assets", "pet");
var clips = Enum.GetValues<PetCharacter>().SelectMany(character => Enum.GetValues<PetAction>().Select(action =>
{
    var motion = PetMotion.For(action, character);
    return new
    {
        character = character.ToString().ToLowerInvariant(),
        name = action.ToString().ToLowerInvariant(),
        seconds = motion.Duration.TotalSeconds,
        count = motion.SampleCount,
        layers = motion.Layers.Select(layer => new
        {
            texture = layer.Texture,
            mask = layer.Mask,
            rect = new[] { layer.X, layer.Y, layer.Width, layer.Height },
            track = Convert.ToBase64String(MemoryMarshal.AsBytes(motion.CreateTrack(layer).AsSpan()))
        })
    };
})).ToArray();
const string prefix = "const clips = ";
var json = JsonSerializer.Serialize(clips);
var dialogue = JsonNode.Parse(File.ReadAllText(Path.Combine(root.FullName, "assets", "dialogues", "lines.json")));
var speech = "const dialogue = " + dialogue!.ToJsonString() + ";";
var js = speech + "\n" + prefix + json + ";\n";
var dataPath = Path.Combine(folder, "motions.js");
if (args.Contains("--check"))
{
    var lines = File.ReadAllLines(dataPath);
    if (lines.Length != 2 || lines[0] != speech) throw new InvalidDataException("Regenerate the dialogue preview.");
    var saved = lines[1];
    if (!saved.StartsWith(prefix, StringComparison.Ordinal) || !saved.EndsWith(';')
        || !SameTracks(saved[prefix.Length..^1], json))
        throw new InvalidDataException("Regenerate the preview tracks with tools/LuluPet.MotionPreview.");
    Console.WriteLine("Preview matches the current motion tracks.");
    return;
}

File.WriteAllText(dataPath, js);
var images = clips.SelectMany(clip => clip.layers).Select(layer => layer.texture)
    .OfType<string>().Distinct().Order()
    .ToDictionary(name => name, name => "data:image/png;base64," +
        Convert.ToBase64String(File.ReadAllBytes(Path.Combine(assets, name))));
var page = File.ReadAllText(Path.Combine(folder, "index.html"))
    .Replace("<script src=\"motions.js\"></script>", "<script>" + js + "const embedded = " + JsonSerializer.Serialize(images) + ";</script>");
var output = Directory.CreateDirectory(Path.Combine(root.FullName, "publish"));
File.WriteAllText(Path.Combine(output.FullName, "LuluPet-preview.html"), page);

static bool SameTracks(string saved, string generated)
{
    // MathF can differ in the last bits across Windows and Linux. Compare geometry and timing
    // exactly and allow sub-pixel rounding only in the floating-point samples themselves.
    static (JsonArray Clips, List<byte[]> Tracks) Read(string json)
    {
        var clips = JsonNode.Parse(json)!.AsArray();
        var tracks = new List<byte[]>();
        foreach (var clip in clips)
        foreach (var layer in clip!["layers"]!.AsArray())
        {
            tracks.Add(Convert.FromBase64String(layer!["track"]!.GetValue<string>()));
            layer.AsObject().Remove("track");
        }
        return (clips, tracks);
    }

    var a = Read(saved);
    var b = Read(generated);
    if (!JsonNode.DeepEquals(a.Clips, b.Clips)) return false;
    for (var i = 0; i < a.Tracks.Count; i++)
    {
        if (a.Tracks[i].Length != b.Tracks[i].Length) return false;
        var left = MemoryMarshal.Cast<byte, float>(a.Tracks[i].AsSpan());
        var right = MemoryMarshal.Cast<byte, float>(b.Tracks[i].AsSpan());
        for (var j = 0; j < left.Length; j++)
            if (!float.IsFinite(left[j]) || MathF.Abs(left[j] - right[j]) > 0.0001f) return false;
    }
    return true;
}

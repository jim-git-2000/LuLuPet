using System.Buffers.Binary;
using System.Text.Json;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class PetAnimationAssetTests
{
    [Fact]
    public void RuntimeFrames_MatchManifestAndHaveRgbaCanvases()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LuluPet.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var root = Path.Combine(directory.FullName, "assets", "pet");
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "animations.json")));
        Assert.Equal(24, manifest.RootElement.GetProperty("fps").GetInt32());
        var counts = manifest.RootElement.GetProperty("counts");
        Assert.Equal(8, counts.EnumerateObject().Count());

        foreach (var action in counts.EnumerateObject())
        {
            var paths = Directory.GetFiles(Path.Combine(root, action.Name), "*.png")
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
            Assert.Equal(action.Value.GetInt32(), paths.Length);
            Assert.True(paths.Length >= 24, $"{action.Name} needs a complete cycle.");
            for (var i = 0; i < paths.Length; i++)
            {
                Assert.Equal($"lulu_{action.Name}_{i + 1:0000}.png", Path.GetFileName(paths[i]));
                using var stream = File.OpenRead(paths[i]);
                var header = new byte[33];
                stream.ReadExactly(header);
                Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, header[..8]);
                Assert.Equal("IHDR"u8.ToArray(), header[12..16]);
                Assert.Equal(512, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16, 4)));
                Assert.Equal(512, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20, 4)));
                Assert.Equal(8, header[24]);
                Assert.Equal(6, header[25]); // PNG truecolor with alpha.
            }
        }
    }
}

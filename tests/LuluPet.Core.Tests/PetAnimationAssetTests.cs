using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using LuluPet.Core.Animation;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class PetAnimationAssetTests
{
    private static string GetAssets()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LuluPet.sln")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return Path.Combine(directory.FullName, "assets");
    }

    [Fact]
    public void EveryLayerHasTheExpectedRgbaSource()
    {
        var root = Path.Combine(GetAssets(), "pet");
        var expected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var character in Enum.GetValues<PetCharacter>())
        foreach (var action in Enum.GetValues<PetAction>())
        {
            var motion = PetMotion.For(action, character);
            foreach (var layer in motion.Layers)
            {
                if (layer.Texture is null)
                {
                    Assert.Equal(PetPart.Bubble, layer.Part);
                    continue;
                }

                Assert.Equal(character == PetCharacter.Lumei, layer.Texture.StartsWith("lumei/", StringComparison.Ordinal));
                expected.Add(layer.Texture);
                using var file = File.OpenRead(Path.Combine(root, layer.Texture));
                var header = new byte[33];
                file.ReadExactly(header);
                Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, header[..8]);
                Assert.Equal("IHDR"u8.ToArray(), header[12..16]);
                var width = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16, 4));
                var height = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20, 4));
                Assert.Equal(layer.SourceSize, (width, height));
                Assert.InRange(layer.X + layer.Width, 1, width);
                Assert.InRange(layer.Y + layer.Height, 1, height);
                Assert.Equal(8, header[24]);
                Assert.Equal(6, header[25]);
            }
        }

        Assert.Equal(20, expected.Count);
        Assert.Equal(expected.OrderBy(s => s), Directory.GetFiles(root, "*.png", SearchOption.AllDirectories)
            .Where(path => path != Path.Combine(root, "lumei", "1797155675961_d.png"))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/')).OrderBy(s => s));
    }

    [Fact]
    public void RuntimeAssetsStayBelowOneTenthOfOriginalBudget()
    {
        const long originalAssetsBytes = 50_105_131;
        var bytes = Directory.EnumerateFiles(GetAssets(), "*", SearchOption.AllDirectories)
            .Where(path => Path.GetFileName(path) != "1797155675961_d.png")
            .Sum(path => new FileInfo(path).Length);
        Assert.InRange(bytes, 1, originalAssetsBytes / 10);
    }

    [Fact]
    public void TracksHaveContinuousLoopEndpointsAndMatchTheFallbackClock()
    {
        Assert.Equal(28, Marshal.SizeOf<LayerPose>());
        Assert.Equal(18, Enum.GetValues<PetAction>().Length);
        foreach (var character in Enum.GetValues<PetCharacter>())
        foreach (var action in Enum.GetValues<PetAction>())
        {
            var motion = PetMotion.For(action, character);
            Assert.Equal(60 * motion.Duration.TotalSeconds, motion.SampleCount);
            foreach (var layer in motion.Layers)
            {
                var track = motion.CreateTrack(layer);
                Assert.Equal(motion.SampleCount, track.Length);
                Assert.Equal(track[0], motion.Sample(layer, motion.Duration));
                Assert.Equal(track[0], motion.Sample(layer, motion.Duration * 1000));
                for (var i = 0; i < track.Length; i++)
                {
                    var actual = motion.Sample(layer, TimeSpan.FromSeconds(i / 60d));
                    Assert.InRange(Math.Abs(track[i].Opacity - actual.Opacity), 0, 0.001f);
                    Assert.InRange(track[i].Opacity, 0, 1);
                    var eyelid = layer.Mask is not null;
                    Assert.InRange(track[i].Transform.GetDeterminant(), 0.1f, eyelid ? 2f : 1.2f);
                    var next = track[(i + 1) % track.Length];
                    foreach (var corner in new[] { Vector2.Zero, new Vector2(layer.Width, 0),
                        new Vector2(0, layer.Height), new Vector2(layer.Width, layer.Height) })
                    {
                        var position = Vector2.Transform(corner, track[i].Transform);
                        Assert.InRange(Vector2.Distance(position, Vector2.Transform(corner, actual.Transform)), 0, 0.001f);
                        // The upper lid traverses the eye in roughly six samples at 60 Hz.
                        Assert.InRange(Vector2.Distance(position, Vector2.Transform(corner, next.Transform)), 0, eyelid ? 9f : 2f);
                    }
                }
            }
        }
    }

    [Fact]
    public void LidsMoveBeforeTheClosedEyeLineAppears()
    {
        var idle = PetMotion.For(PetAction.Idle);
        var upper = idle.Layers.Single(l => l.Part == PetPart.UpperLid);
        var lower = idle.Layers.Single(l => l.Part == PetPart.LowerLid);
        var line = idle.Layers.Single(l => l.Part == PetPart.Blink);
        var halfway = idle.Duration * (0.29 - 0.037 * 0.625);
        var closed = idle.Duration * 0.29;
        Assert.Equal(1, idle.Sample(upper, halfway).Opacity);
        Assert.Equal(1, idle.Sample(lower, halfway).Opacity);
        Assert.Equal(0, idle.Sample(line, halfway).Opacity);
        Assert.Equal(1, idle.Sample(line, closed).Opacity);

        float Gap(TimeSpan phase) =>
            Vector2.Transform(Vector2.Zero, idle.Sample(lower, phase).Transform).Y -
            Vector2.Transform(new Vector2(0, upper.Height), idle.Sample(upper, phase).Transform).Y;
        Assert.InRange(Gap(halfway), 15, 19);
        Assert.True(Gap(closed) < 0);
    }

    [Fact]
    public void TwoLargestCachedActionsUseLessThanOneTenthOfOriginalPixelBytes()
    {
        const int original = 432 * 300 * 300 * 4;
        var bytes = Enum.GetValues<PetAction>().Select(action =>
        {
            var layers = PetMotion.For(action).Layers;
            var originals = layers.DistinctBy(layer => layer.Texture)
                .Sum(layer => layer.SourceSize.Width * layer.SourceSize.Height);
            var masks = layers.Where(layer => layer.Mask.HasValue).Sum(layer => layer.Width * layer.Height);
            return (originals + masks) * 4;
        }).OrderDescending().Take(2).Sum();
        Assert.InRange(bytes, 1, original / 10);
    }

    [Fact]
    public void WalkingAlternatesFeetAndAlwaysKeepsOneOnTheGround()
    {
        foreach (var character in Enum.GetValues<PetCharacter>())
            VerifyWalk(PetMotion.For(PetAction.Walk, character));
    }

    private static void VerifyWalk(PetMotion walk)
    {
        var legs = walk.Layers.Where(p => p.Part is PetPart.LeftLeg or PetPart.RightLeg).ToArray();
        Assert.Equal(2, legs.Length);
        var lifted = new HashSet<PetPart>();
        for (var i = 0; i < 120; i++)
        {
            var ground = 0f;
            foreach (var leg in legs)
            {
                var matrix = walk.Sample(leg, TimeSpan.FromSeconds(i / 120d)).Transform;
                var sole = Vector2.Transform(new Vector2(50, PetMotion.Ground - leg.Y), matrix);
                if (sole.Y < 456) lifted.Add(leg.Part);
                ground = MathF.Max(ground, sole.Y);
            }
            Assert.InRange(ground, 463.999f, 464.001f);
        }
        Assert.Equal(2, lifted.Count);
    }

    [Fact]
    public void BlinkChewAndBubbleUseLocalLayers()
    {
        var idle = PetMotion.For(PetAction.Idle);
        var blink = idle.Layers.Single(l => l.Part == PetPart.Blink);
        Assert.Equal(0, idle.Sample(blink, TimeSpan.Zero).Opacity);
        Assert.Equal(1, idle.Sample(blink, idle.Duration * 0.29).Opacity);

        var eat = PetMotion.For(PetAction.Eat);
        var chew = eat.Layers.Single(l => l.Part == PetPart.Chew);
        Assert.Equal(TimeSpan.FromSeconds(2.5), eat.Duration);
        Assert.Equal(1, eat.Sample(chew, TimeSpan.FromSeconds(2.25)).Opacity);

        var sleep = PetMotion.For(PetAction.Sleep);
        var bubble = sleep.Layers.Single(l => l.Part == PetPart.Bubble);
        Assert.Equal(1, sleep.Sample(bubble, sleep.Duration / 4).Transform.M11);
        Assert.InRange(sleep.Sample(bubble, sleep.Duration * 0.75).Transform.M11, 0.41f, 0.43f);
    }
}

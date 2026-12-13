using LuluPet.Core.Animation;
using LuluPet.Core.Behavior;
using LuluPet.Core.Config;
using LuluPet.Core.Dialogues;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class PetInteractionTests
{
    [Fact]
    public void HitZonesFollowScaleAndFacing()
    {
        foreach (var scale in new[] { .3, 1, 1.5 })
        foreach (var mirrored in new[] { false, true })
        {
            PetAction? Hit(double x, double y) =>
                PetInteractions.Hit(x * scale, y * scale, 300 * scale, 300 * scale, mirrored);
            Assert.Equal(PetAction.HeadPat, Hit(90, 85));
            Assert.Equal(PetAction.BellyPoke, Hit(165, 205));
            Assert.True(Hit(150, 150) is null);
            Assert.True(Hit(150, 260) is null);
        }
        Assert.True(PetInteractions.Hit(1, 1, 0, 0, false) is null);
        Assert.Equal(TimeSpan.FromMilliseconds(800), PetInteractions.Hold);
    }

    [Fact]
    public void RandomTricksCoverSixActionsWithoutAdjacentRepeats()
    {
        var random = new SystemPetRandom(new Random(12));
        var seen = new HashSet<PetAction>();
        PetAction? last = null;
        for (var i = 0; i < 100; i++)
        {
            var next = PetInteractions.NextTrick(last, random);
            Assert.True(next != last);
            seen.Add(next);
            last = next;
        }
        Assert.Equal(6, seen.Count);
    }

    [Fact]
    public void CharacterSurvivesSaveAndLegacySettingsKeepTheirScale()
    {
        var path = Path.GetTempFileName();
        try
        {
            var store = new JsonSettingsStore(path);
            foreach (var input in new[] { "", ",\"character\":\"unknown\"" })
            {
                File.WriteAllText(path, "{\"appearance\":{\"scale\":1.2" + input + "}}");
                var settings = store.Load();
                Assert.Equal("lulu", settings.Appearance.Character);
                settings.Appearance.Character = "lumei";
                store.Save(settings);
                Assert.Equal("lumei", store.Load().Appearance.Character);
                Assert.Equal(1.2, store.Load().Appearance.Scale);
            }
        }
        finally { File.Delete(path); }
    }

    private sealed class FirstChoice(double roll) : IPetRandom
    {
        public double NextDouble() => roll;
        public int NextInt(int minValue, int maxValue) => minValue;
    }

    [Fact]
    public void CharacterLinesCoverTimeActionsAndFriendWithRecentHistory()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "LuluPet.sln"))) root = root.Parent;
        Assert.NotNull(root);
        var path = Path.Combine(root.FullName, "assets", "dialogues", "lines.json");
        foreach (var character in Enum.GetValues<PetCharacter>())
        {
            var friend = new DialogueLineProvider(path, new FirstChoice(0));
            var other = character == PetCharacter.Lulu ? "噜妹" : "噜噜";
            Assert.True(friend.GetLine(character, PetAction.Idle, 9).Contains(other));
            var time = new DialogueLineProvider(path, new FirstChoice(.2));
            var unique = new HashSet<string>();
            foreach (var hour in new[] { 7, 12, 15, 20, 0 })
                for (var i = 0; i < 5; i++)
                    Assert.True(unique.Add(time.GetLine(character, PetAction.Idle, hour)));

            var lines = new DialogueLineProvider(path, new FirstChoice(.9));
            foreach (var action in Enum.GetValues<PetAction>().Where(a => a != PetAction.Sleep))
            {
                var recent = new HashSet<string>();
                for (var i = 0; i < 6; i++)
                {
                    var line = lines.GetLine(character, action, 12);
                    Assert.False(lines.Lines.Contains(line));
                    if (i < 4 || action == PetAction.HeadPat) Assert.True(recent.Add(line));
                    unique.Add(line);
                }
            }
            Assert.True(unique.Count >= 100);
        }
    }
}

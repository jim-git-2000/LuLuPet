using LuluPet.Core.Animation;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class FrameAnimationPlayerRegressionTests
{
    [Fact]
    public void Tick_AfterLongStallEmitsOnlyTheCurrentFrame()
    {
        var player = CreatePlayer();
        var notifications = 0;
        player.FrameChanged += (_, _) => notifications++;

        player.Tick(TimeSpan.FromHours(12) + TimeSpan.FromMilliseconds(750));

        Assert.Equal(1, player.CurrentFrameIndex);
        Assert.Equal(1, notifications);
        Assert.True(player.IsPlaying);
        player.Tick(TimeSpan.FromMilliseconds(250));
        Assert.Equal(2, player.CurrentFrameIndex);
    }

    [Fact]
    public void Tick_FullLoopDoesNotRedrawUnchangedFrame()
    {
        var player = CreatePlayer();
        var notifications = 0;
        player.FrameChanged += (_, _) => notifications++;

        player.Tick(TimeSpan.FromSeconds(2));

        Assert.Equal(0, player.CurrentFrameIndex);
        Assert.Equal(0, notifications);
    }

    [Fact]
    public void Tick_NonLoopingActionShowsLastFrameBeforeStopping()
    {
        var player = CreatePlayer(loop: false);
        player.Tick(TimeSpan.FromMilliseconds(1500));

        Assert.Equal(3, player.CurrentFrameIndex);
        Assert.True(player.IsPlaying);

        player.Tick(TimeSpan.FromMilliseconds(500));
        Assert.Equal(3, player.CurrentFrameIndex);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void Tick_NonLoopingActionSkipsToLastFrameAfterStall()
    {
        var player = CreatePlayer(loop: false);
        var notifications = 0;
        player.FrameChanged += (_, _) => notifications++;

        player.Tick(TimeSpan.FromHours(12));

        Assert.Equal(3, player.CurrentFrameIndex);
        Assert.False(player.IsPlaying);
        Assert.Equal(1, notifications);
    }

    [Fact]
    public void Tick_MaximumElapsedDoesNotOverflowAccumulator()
    {
        var player = CreatePlayer();
        player.Tick(TimeSpan.FromTicks(1));

        player.Tick(TimeSpan.MaxValue);

        var expectedFrame = (int)((TimeSpan.MaxValue.Ticks / 5_000_000) % 4);
        Assert.Equal(expectedFrame, player.CurrentFrameIndex);
        Assert.True(player.IsPlaying);
    }

    private static FrameAnimationPlayer CreatePlayer(bool loop = true)
    {
        var player = new FrameAnimationPlayer();
        player.LoadAction("Idle", ["0.png", "1.png", "2.png", "3.png"], fps: 2, loop: loop);
        player.Play("Idle");
        return player;
    }
}

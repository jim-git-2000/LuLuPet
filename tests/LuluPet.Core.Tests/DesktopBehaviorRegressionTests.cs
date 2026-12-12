using LuluPet.Core.Behavior;
using LuluPet.Core.Companion;
using LuluPet.Core.Desktop;
using LuluPet.Core.Reminders;
using Xunit;

namespace LuluPet.Core.Tests;

public sealed class DesktopBehaviorRegressionTests
{
    [Fact]
    public void BehaviorWaitsUntilAnActionIsPossibleAndRecomputesAfterToggles()
    {
        var state = new PetStateMachine(new PetStateMachineOptions
        {
            WalkProbability = 1,
            SleepProbability = 1,
            MinWalkDuration = TimeSpan.FromSeconds(6),
            MaxWalkDuration = TimeSpan.FromSeconds(6),
            MinSleepDuration = TimeSpan.FromSeconds(20),
            MaxSleepDuration = TimeSpan.FromSeconds(20)
        }) { AllowAutomaticWalk = false };
        Assert.Equal(TimeSpan.FromSeconds(45), state.NextUpdateIn);
        state.Tick(TimeSpan.FromSeconds(12));
        state.AllowAutomaticWalk = true;
        Assert.Equal(TimeSpan.FromSeconds(1), state.NextUpdateIn);
        state.Tick(TimeSpan.FromSeconds(1));
        Assert.Equal(PetState.Walk, state.CurrentState);
        Assert.Equal(TimeSpan.FromSeconds(6), state.NextUpdateIn);
        state.Tick(TimeSpan.FromSeconds(6));
        state.AllowAutomaticWalk = false;
        Assert.Equal(TimeSpan.FromSeconds(26), state.NextUpdateIn);
        state.Tick(TimeSpan.FromSeconds(26));
        Assert.Equal(PetState.Sleep, state.CurrentState);
        Assert.Equal(TimeSpan.FromSeconds(20), state.NextUpdateIn);
        state.Tick(TimeSpan.FromSeconds(20));
        Assert.Equal(TimeSpan.FromSeconds(45), state.NextUpdateIn);
    }

    [Fact]
    public void NoAutomaticActionsNeedNoTimerButManualActionsStillEnd()
    {
        var state = new PetStateMachine(new PetStateMachineOptions
        {
            WalkProbability = 0,
            SleepProbability = 0
        });
        Assert.True(state.NextUpdateIn is null);
        state.ForceState(PetState.Sleep);
        var delay = state.NextUpdateIn;
        Assert.NotNull(delay);
        state.Tick(delay.Value);
        Assert.Equal(PetState.Idle, state.CurrentState);
        Assert.True(state.NextUpdateIn is null);
    }

    [Fact]
    public void DisabledWalkModeSkipsRandomWalkingButKeepsManualWalkAndSleep()
    {
        var state = new PetStateMachine(new PetStateMachineOptions
        {
            MinIdleBeforeWalk = TimeSpan.Zero,
            IdleDecisionInterval = TimeSpan.FromSeconds(1),
            WalkProbability = 1,
            SleepProbability = 1,
            LongIdleBeforeSleep = TimeSpan.FromMinutes(1)
        }) { AllowAutomaticWalk = false };
        var changes = 0;
        state.StateChanged += (_, _) => changes++;
        state.Tick(TimeSpan.FromSeconds(50));
        Assert.Equal(0, changes);
        state.Tick(TimeSpan.FromSeconds(10));
        Assert.Equal(PetState.Sleep, state.CurrentState);
        state.ForceState(PetState.Walk);
        Assert.Equal(PetState.Walk, state.CurrentState);
    }

    [Fact]
    public void LapSpendsTheWholeStepAcrossCornersAndSkipsCoincidentTargets()
    {
        var route = ScreenLap.Create(new MovementBounds(-300, -100, -100, 0), -290, -80);
        Assert.NotNull(route);
        route.Advance(45);
        Assert.Equal((-285d, -100d), route.Position);
        route.Advance(565);
        Assert.True(route.IsComplete);
        Assert.Equal((-300d, -80d), route.Position);
        route.Advance(1);
        Assert.Equal((-300d, -80d), route.Position);

        var corner = ScreenLap.Create(new MovementBounds(0, 0, 100, 80), 0, 0);
        Assert.NotNull(corner);
        corner.Advance(1);
        Assert.Equal((1d, 0d), corner.Position);
        corner.Advance(359);
        Assert.True(corner.IsComplete);
        Assert.True(ScreenLap.Create(new MovementBounds(10, 5, 10, 50), 10, 30) is null);
    }

    [Fact]
    public void LapClosesPreciselyOnEveryEdgeAtDifferentRefreshRates()
    {
        var bounds = new MovementBounds(0, 0, 640, 360);
        foreach (var point in new[] { (0d, 122d), (640d, 238d), (312d, 0d), (111d, 360d) })
        {
            foreach (var rate in new[] { 24, 60, 144 })
            {
                var route = ScreenLap.Create(bounds, point.Item1, point.Item2);
                Assert.NotNull(route);
                var ticks = 0;
                while (!route.IsComplete && ticks < 20 * rate)
                {
                    route.Advance(120d / rate);
                    Assert.True(bounds.Contains(route.Position.X, route.Position.Y));
                    ticks++;
                }
                Assert.True(route.IsComplete);
                Assert.Equal(point, route.Position);
                Assert.InRange(ticks * 120d / rate, 2000d - 1e-7, 2000d + 120d / rate);
            }
        }
    }

    [Fact]
    public void ScreenSelectionKeepsTheFirstTieAndHandlesEmptyEnumerables()
    {
        var screens = new[] { new DesktopBounds(0, 0, 640, 480), new DesktopBounds(0, 0, 800, 600) };
        var expected = new MovementBounds(0, 0, 540, 380);
        Assert.Equal(expected, DesktopBounds.GetNearestMovementBounds(screens, 10, 10, 100, 100));
        Assert.Equal(expected, DesktopBounds.GetNearestMovementBounds(screens.Where(x => !x.IsEmpty), 10, 10, 100, 100));
        Assert.Equal(default(MovementBounds), DesktopBounds.GetNearestMovementBounds([], -1, 0, 100, 100));
    }

    [Fact]
    public void SchedulerSleepsUntilNearestDeadlineAndCarriesPeriodicOverrun()
    {
        var scheduler = new ReminderScheduler(new ReminderSettings
        {
            WaterReminderEnabled = true, WaterReminderMinutes = 1,
            StandReminderEnabled = true, StandReminderMinutes = 3
        });
        Assert.Equal(TimeSpan.FromMinutes(1), scheduler.NextDueIn);
        Assert.Empty(scheduler.Tick(TimeSpan.FromSeconds(59.5)));
        Assert.Equal(TimeSpan.FromMilliseconds(500), scheduler.NextDueIn);
        Assert.Equal(ReminderKind.Water, Assert.Single(scheduler.Tick(TimeSpan.FromSeconds(1))).Kind);
        Assert.Equal(TimeSpan.FromSeconds(59.5), scheduler.NextDueIn);
        scheduler.SetWaterReminderEnabled(false);
        Assert.Equal(TimeSpan.FromSeconds(119.5), scheduler.NextDueIn);
        scheduler.SetStandReminderEnabled(false);
        Assert.True(scheduler.NextDueIn is null);
        Assert.Empty(scheduler.Tick(TimeSpan.FromDays(1)));
    }

    [Fact]
    public void CompanionTimeIsAssignedToTheCorrectLocalDateAcrossMidnight()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("UTC+8", TimeSpan.FromHours(8), "UTC+8", "UTC+8");
        var start = new DateTimeOffset(2026, 12, 12, 15, 59, 37, TimeSpan.Zero);
        var slices = CompanionTimeTracker.SplitDays(start, start.AddSeconds(60), zone).ToArray();
        Assert.Equal(2, slices.Length);
        Assert.Equal((new DateOnly(2026, 12, 12), TimeSpan.FromSeconds(23)), slices[0]);
        Assert.Equal((new DateOnly(2026, 12, 13), TimeSpan.FromSeconds(37)), slices[1]);
        Assert.Empty(CompanionTimeTracker.SplitDays(start, start.AddSeconds(-5), zone));
    }
}

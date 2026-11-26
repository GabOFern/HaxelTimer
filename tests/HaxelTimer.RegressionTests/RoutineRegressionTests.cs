using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Routines;
using HaxelTimer.Core.Time;
using HaxelTimer.RegressionTests.TestDoubles;

namespace HaxelTimer.RegressionTests;

public sealed class RoutineRegressionTests
{
    [Fact]
    public void Routine_StepEnds_WaitsForAdvance()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var runner = new RoutineRunner(clock);
        runner.Load(new RoutineDefinition(
            "Circuit",
            [
                new RoutineStep("Work", TimeSpan.FromSeconds(3)),
                new RoutineStep("Rest", TimeSpan.FromSeconds(2))
            ]));

        runner.Start();
        clock.Advance(TimeSpan.FromSeconds(3));
        runner.Tick();

        runner.State.Should().Be(RoutineRunState.AwaitingAdvance);
        runner.CurrentStepIndex.Should().Be(0);

        clock.Advance(TimeSpan.FromSeconds(10));
        runner.Tick();

        runner.State.Should().Be(RoutineRunState.AwaitingAdvance);
        runner.CurrentStepIndex.Should().Be(0);
    }

    [Fact]
    public void Routine_NearEnd_PlaysThreeBipsLastLower()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var runner = new RoutineRunner(clock, player);
        runner.Load(new RoutineDefinition(
            "NearEnd",
            [new RoutineStep("Hold", TimeSpan.FromSeconds(5))]));

        runner.Start();
        player.Played.Where(c => c.Kind == SoundCueKind.StartSequenceBeep).Should().HaveCount(3);

        clock.Advance(TimeSpan.FromSeconds(2));
        runner.Tick();
        clock.Advance(TimeSpan.FromSeconds(1));
        runner.Tick();
        clock.Advance(TimeSpan.FromSeconds(1));
        runner.Tick();

        var nearEnd = player.Played.Where(c => c.Kind == SoundCueKind.NearEndTick).ToList();
        nearEnd.Should().HaveCount(3);
        nearEnd[0].Pitch.Should().Be(nearEnd[1].Pitch);
        nearEnd[2].Pitch.Should().BeLessThan(nearEnd[0].Pitch);
        nearEnd[0].Should().Be(RoutineSoundCues.NearEnd(3));
        nearEnd[1].Should().Be(RoutineSoundCues.NearEnd(2));
        nearEnd[2].Should().Be(RoutineSoundCues.NearEnd(1));
    }

    [Fact]
    public void Routine_Advance_PlaysStartSequenceThenNextStep()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var runner = new RoutineRunner(clock, player);
        runner.Load(new RoutineDefinition(
            "Sequence",
            [
                new RoutineStep("One", TimeSpan.FromSeconds(2)),
                new RoutineStep("Two", TimeSpan.FromSeconds(5))
            ]));

        runner.Start();
        clock.Advance(TimeSpan.FromSeconds(2));
        runner.Tick();
        player.Clear();

        runner.Advance();

        var startCues = player.Played.Where(c => c.Kind == SoundCueKind.StartSequenceBeep).ToList();
        startCues.Should().HaveCount(3);
        startCues.Should().OnlyContain(c => c.Kind == SoundCueKind.StartSequenceBeep);
        startCues[2].Pitch.Should().BeGreaterThan(startCues[0].Pitch);
        startCues[2].DurationMilliseconds.Should().BeGreaterThan(startCues[0].DurationMilliseconds);

        runner.State.Should().Be(RoutineRunState.RunningStep);
        runner.CurrentStepIndex.Should().Be(1);
        runner.RemainingInCurrentStep.Should().Be(TimeSpan.FromSeconds(5));
    }

    /// <summary>
    /// SPEC-V2 §4 / V2-M5: expand repeat before Load so runner sees a flat step list.
    /// </summary>
    [Fact]
    public void Routine_RepeatCount_ExpandsBeforeRun()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var runner = new RoutineRunner(clock);

        var expanded = RoutineExpansion.Expand(
        [
            ("Work", TimeSpan.FromSeconds(2), 3),
            ("Rest", TimeSpan.FromSeconds(1), 1)
        ]);

        expanded.Should().HaveCount(4);
        runner.Load(new RoutineDefinition("Circuit×3", expanded));
        runner.Start();

        runner.CurrentStepIndex.Should().Be(0);
        runner.CurrentStep!.Name.Should().Be("Work");

        for (var i = 0; i < 2; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(2));
            runner.Tick();
            runner.State.Should().Be(RoutineRunState.AwaitingAdvance);
            runner.Advance();
            runner.CurrentStepIndex.Should().Be(i + 1);
            runner.CurrentStep!.Name.Should().Be("Work");
        }

        clock.Advance(TimeSpan.FromSeconds(2));
        runner.Tick();
        runner.Advance();
        runner.CurrentStepIndex.Should().Be(3);
        runner.CurrentStep!.Name.Should().Be("Rest");
    }

    /// <summary>
    /// Hotkey F8 / Prosseguir UI contract: Advance() is only valid in AwaitingAdvance
    /// (Win32 RegisterHotKey / PreviewKeyDown map to the same Advance() path).
    /// </summary>
    [Fact]
    public void Routine_Advance_OnlyValidInAwaitingAdvance_HotkeyContract()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var runner = new RoutineRunner(clock);
        runner.Load(new RoutineDefinition(
            "Hotkey",
            [
                new RoutineStep("A", TimeSpan.FromSeconds(2)),
                new RoutineStep("B", TimeSpan.FromSeconds(2))
            ]));

        runner.Start();
        runner.State.Should().Be(RoutineRunState.RunningStep);
        var actWhileRunning = () => runner.Advance();
        actWhileRunning.Should().Throw<InvalidOperationException>();

        clock.Advance(TimeSpan.FromSeconds(2));
        runner.Tick();
        runner.State.Should().Be(RoutineRunState.AwaitingAdvance);

        runner.Advance();
        runner.State.Should().Be(RoutineRunState.RunningStep);
        runner.CurrentStepIndex.Should().Be(1);
    }
}

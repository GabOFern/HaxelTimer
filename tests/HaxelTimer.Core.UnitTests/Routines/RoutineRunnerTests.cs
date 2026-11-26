using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Routines;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.UnitTests.TestDoubles;

namespace HaxelTimer.Core.UnitTests.Routines;

public sealed class RoutineRunnerTests
{
    private static FakeClock CreateClock() =>
        new(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static RoutineDefinition TwoSteps() =>
        new(
            "Drill",
            [
                new RoutineStep("A", TimeSpan.FromSeconds(5)),
                new RoutineStep("B", TimeSpan.FromSeconds(4))
            ]);

    [Fact]
    public void Start_begins_first_step()
    {
        var clock = CreateClock();
        var runner = new RoutineRunner(clock);
        runner.Load(TwoSteps());

        runner.Start();

        runner.State.Should().Be(RoutineRunState.RunningStep);
        runner.CurrentStepIndex.Should().Be(0);
        runner.RemainingInCurrentStep.Should().Be(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Start_with_empty_steps_throws()
    {
        var clock = CreateClock();
        var runner = new RoutineRunner(clock);
        runner.Load(new RoutineDefinition("Empty", []));

        var act = () => runner.Start();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Step_end_enters_AwaitingAdvance_without_starting_next()
    {
        var clock = CreateClock();
        var runner = new RoutineRunner(clock);
        runner.Load(TwoSteps());

        runner.Start();
        clock.Advance(TimeSpan.FromSeconds(5));
        runner.Tick();

        runner.State.Should().Be(RoutineRunState.AwaitingAdvance);
        runner.CurrentStepIndex.Should().Be(0);
        runner.RemainingInCurrentStep.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Advance_outside_AwaitingAdvance_throws()
    {
        var clock = CreateClock();
        var runner = new RoutineRunner(clock);
        runner.Load(TwoSteps());
        runner.Start();

        var act = () => runner.Advance();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Advance_plays_start_sequence_then_starts_next_step()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var runner = new RoutineRunner(clock, player);
        runner.Load(TwoSteps());

        runner.Start();
        clock.Advance(TimeSpan.FromSeconds(5));
        runner.Tick();
        player.PlayCalls.Clear();

        runner.Advance();

        player.PlayCalls.Should().HaveCount(3);
        player.PlayCalls.Should().OnlyContain(c => c.Kind == SoundCueKind.StartSequenceBeep);
        player.PlayCalls[2].Pitch.Should().BeGreaterThan(player.PlayCalls[0].Pitch);
        player.PlayCalls[2].DurationMilliseconds.Should()
            .BeGreaterThan(player.PlayCalls[0].DurationMilliseconds);

        runner.State.Should().Be(RoutineRunState.RunningStep);
        runner.CurrentStepIndex.Should().Be(1);
        runner.RemainingInCurrentStep.Should().Be(TimeSpan.FromSeconds(4));
    }

    [Fact]
    public void Advance_after_last_step_completes_routine()
    {
        var clock = CreateClock();
        var runner = new RoutineRunner(clock);
        runner.Load(new RoutineDefinition(
            "Solo",
            [new RoutineStep("Only", TimeSpan.FromSeconds(2))]));

        runner.Start();
        clock.Advance(TimeSpan.FromSeconds(2));
        runner.Tick();
        runner.Advance();

        runner.State.Should().Be(RoutineRunState.Completed);
    }

    [Fact]
    public void NearEnd_plays_once_per_last_three_seconds_last_lower()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var runner = new RoutineRunner(clock, player);
        runner.Load(new RoutineDefinition(
            "Near",
            [new RoutineStep("S", TimeSpan.FromSeconds(5))]));

        runner.Start();

        clock.Advance(TimeSpan.FromSeconds(2));
        runner.Tick();
        clock.Advance(TimeSpan.FromSeconds(1));
        runner.Tick();
        clock.Advance(TimeSpan.FromSeconds(1));
        runner.Tick();

        var nearEnd = player.PlayCalls.Where(c => c.Kind == SoundCueKind.NearEndTick).ToList();
        nearEnd.Should().HaveCount(3);
        nearEnd[0].Should().Be(RoutineSoundCues.NearEnd(3));
        nearEnd[1].Should().Be(RoutineSoundCues.NearEnd(2));
        nearEnd[2].Should().Be(RoutineSoundCues.NearEnd(1));
        nearEnd[2].Pitch.Should().BeLessThan(nearEnd[0].Pitch);

        runner.Tick();
        player.PlayCalls.Count(c => c.Kind == SoundCueKind.NearEndTick).Should().Be(3);
    }

    [Fact]
    public void Short_step_emits_only_existing_near_end_seconds()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var runner = new RoutineRunner(clock, player);
        runner.Load(new RoutineDefinition(
            "Short",
            [new RoutineStep("S", TimeSpan.FromSeconds(2))]));

        runner.Start();
        player.PlayCalls.Where(c => c.Kind == SoundCueKind.StartSequenceBeep).Should().HaveCount(3);
        player.PlayCalls.Where(c => c.Kind == SoundCueKind.NearEndTick).Should().ContainSingle()
            .Which.Should().Be(RoutineSoundCues.NearEnd(2));

        clock.Advance(TimeSpan.FromSeconds(1));
        runner.Tick();
        player.PlayCalls.Where(c => c.Kind == SoundCueKind.NearEndTick).Should().HaveCount(2);
        player.PlayCalls.Last(c => c.Kind == SoundCueKind.NearEndTick).Should().Be(RoutineSoundCues.NearEnd(1));
    }

    [Fact]
    public void Start_plays_start_sequence_before_first_step()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var runner = new RoutineRunner(clock, player);
        runner.Load(TwoSteps());

        runner.Start();

        var startCues = player.PlayCalls.Where(c => c.Kind == SoundCueKind.StartSequenceBeep).ToList();
        startCues.Should().HaveCount(3);
        startCues[2].Pitch.Should().BeGreaterThan(startCues[0].Pitch);
        runner.State.Should().Be(RoutineRunState.RunningStep);
        runner.CurrentStepIndex.Should().Be(0);
    }

    [Fact]
    public void Stop_sets_Stopped()
    {
        var clock = CreateClock();
        var runner = new RoutineRunner(clock);
        runner.Load(TwoSteps());
        runner.Start();

        runner.Stop();

        runner.State.Should().Be(RoutineRunState.Stopped);
    }
}

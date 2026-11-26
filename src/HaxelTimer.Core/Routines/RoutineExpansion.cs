namespace HaxelTimer.Core.Routines;

/// <summary>
/// Expands routine step definitions with repeat counts into a flat list for <see cref="RoutineRunner"/> (SPEC-V2 §4 / V2-M5).
/// </summary>
public static class RoutineExpansion
{
    /// <summary>
    /// Expands each (name, duration, repeat) into <paramref name="repeat"/> sequential <see cref="RoutineStep"/> copies.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">When any repeat is less than 1.</exception>
    public static IReadOnlyList<RoutineStep> Expand(
        IEnumerable<(string Name, TimeSpan Duration, int Repeat)> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        var result = new List<RoutineStep>();
        foreach (var (name, duration, repeat) in steps)
        {
            if (repeat < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(steps),
                    repeat,
                    "Repeat must be greater than or equal to 1.");
            }

            for (var i = 0; i < repeat; i++)
                result.Add(new RoutineStep(name, duration));
        }

        return result;
    }

    /// <summary>Effective repeat for OptionsJson: missing or null → 1; values &lt; 1 are invalid for Expand.</summary>
    public static int EffectiveRepeat(int? repeat) => repeat ?? 1;
}

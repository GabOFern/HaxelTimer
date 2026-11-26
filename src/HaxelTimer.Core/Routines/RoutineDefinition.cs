namespace HaxelTimer.Core.Routines;

public sealed class RoutineDefinition
{
    public RoutineDefinition(string name, IEnumerable<RoutineStep> steps, Guid? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(steps);

        var list = steps.ToList();
        Id = id ?? Guid.NewGuid();
        Name = name;
        Steps = list;
    }

    public Guid Id { get; }

    public string Name { get; }

    public IReadOnlyList<RoutineStep> Steps { get; }
}

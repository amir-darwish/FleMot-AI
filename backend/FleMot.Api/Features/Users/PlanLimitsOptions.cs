namespace FleMot.Api.Features.Users;

public sealed class PlanLimitsOptions
{
    public const string SectionName = "PlanLimits";

    public PlanLimit Standard { get; init; } = new();
    public PlanLimit Premium { get; init; } = new();

    public PlanLimit For(Plan plan) => plan switch
    {
        Plan.Standard => Standard,
        Plan.Premium => Premium,
        _ => throw new ArgumentOutOfRangeException(nameof(plan), plan, "Unknown plan.")
    };
}

// A null limit means "no limit", which is also what the API returns (docs/api-v1.md).
public sealed class PlanLimit
{
    public int? MaxSavedWords { get; init; }
    public int ExamplesPerWord { get; init; }
    // Not nullable: a missing or misspelled key gives 0, which the startup check rejects, instead of no limit.
    public int SearchesPerDay { get; init; }
}

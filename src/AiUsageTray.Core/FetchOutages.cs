namespace AiUsageTray.Core;

/// <summary>
/// One account's run of failed fetches. <paramref name="Since"/> is null once a fetch succeeds again;
/// <paramref name="NotifiedAt"/> is kept for a while so that a flapping login does not notify repeatedly.
/// </summary>
public sealed record FetchOutage(string Slot, DateTimeOffset? Since, DateTimeOffset LastAttempt,
    FailureKind Kind, string Code, DateTimeOffset? NotifiedAt = null)
{
    public bool Notified => Since is { } since && NotifiedAt >= since;
}

public static class FetchOutages
{
    /// <summary>A sign-in or setup problem does not fix itself; other failures often do.</summary>
    public static readonly TimeSpan UserActionAfter = TimeSpan.FromHours(1);
    public static readonly TimeSpan TransientAfter = TimeSpan.FromHours(24);
    public static readonly TimeSpan RenotifyAfter = TimeSpan.FromHours(24);
    /// <summary>A longer silence means nothing was polled (PC off), so an unannounced run is timed again.</summary>
    public static readonly TimeSpan MaximumSilence = TimeSpan.FromHours(3);

    public static bool NeedsUserAction(FailureKind kind) => kind is FailureKind.Unauthorized
        or FailureKind.MissingCredential or FailureKind.AccountMismatch or FailureKind.Cli;

    /// <summary>Whether an outage is worth showing: at once when the user must act, otherwise after an hour.</summary>
    public static bool IsVisible(FetchOutage outage, DateTimeOffset now) =>
        outage.Since is { } since && (NeedsUserAction(outage.Kind) || now - since >= UserActionAfter);

    /// <summary>Records one fetch of an account and returns the outage to announce now, at most once per run.</summary>
    public static FetchOutage? Record(UsageState state, string slot, FetchResult result, DateTimeOffset now)
    {
        var current = state.Outages.FirstOrDefault(o => o.Slot == slot);
        if (current is not null) state.Outages.Remove(current);
        if (result.Succeeded || result.Failures.Count == 0)
        {
            if (current?.NotifiedAt is { } notified && now - notified < RenotifyAfter)
                state.Outages.Add(current with { Since = null, LastAttempt = now });
            return null;
        }
        var failure = result.Failures[^1];
        var since = current?.Since is { } start && (current.Notified || now - current.LastAttempt <= MaximumSilence)
            ? start : now;
        var outage = new FetchOutage(slot, since, now, failure.Kind, failure.Code, current?.NotifiedAt);
        bool due = !outage.Notified &&
            now - since >= (NeedsUserAction(failure.Kind) ? UserActionAfter : TransientAfter) &&
            (outage.NotifiedAt is not { } last || now - last >= RenotifyAfter);
        if (due) outage = outage with { NotifiedAt = now };
        state.Outages.Add(outage);
        return due ? outage : null;
    }
}

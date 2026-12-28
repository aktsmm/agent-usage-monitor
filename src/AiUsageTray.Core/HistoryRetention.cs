namespace AiUsageTray.Core;

public static class HistoryRetention
{
    public const int Days = 90;

    /// <summary>Guidance reads at most the current week, so older deltas in the state are only a second copy of history.</summary>
    public const int RecentDays = 8;

    /// <summary>Old deltas the state may give up once the history store is verified to hold them.</summary>
    public static List<UsageDelta> ReleaseCandidates(UsageState state, DateTimeOffset now)
    {
        // An account that stopped reporting still shows the week of its last observation.
        var seen = state.Latest.GroupBy(s => s.Key).ToDictionary(g => g.Key, g => g.Max(s => s.ObservedAt));
        return state.Deltas.Where(d =>
            d.To < (seen.TryGetValue(d.Key, out var last) && last < now ? last : now).AddDays(-RecentDays)).ToList();
    }

    public static void Release(UsageState state, IEnumerable<UsageDelta> stored, DateTimeOffset now)
    {
        // By instance: only the very deltas that were verified leave, not others that merely compare equal.
        var released = new HashSet<UsageDelta>(stored, ReferenceEqualityComparer.Instance);
        state.Deltas.RemoveAll(released.Contains);
        Prune(state, now);
    }

    public static void Prune(UsageState state, DateTimeOffset now,
        IReadOnlySet<string>? verifiedArchivedRecords = null)
    {
        var cutoff = now.AddDays(-Days);
        // Never discard the only raw copy, including during Load before export/migration.
        if (verifiedArchivedRecords is not null)
        {
            var exported = DailyHistory.Import(state).ToDictionary(r => r.Delta, r => r.Id);
            state.Deltas.RemoveAll(d => d.To < cutoff && verifiedArchivedRecords.Contains(exported[d]));
        }
        state.Failures.RemoveAll(f => f.AttemptedAt < cutoff);
        state.Outages.RemoveAll(o => o.LastAttempt < cutoff);
        var active = state.Latest.Select(s => (s.Key, s.PeriodId)).ToHashSet();
        state.Recoveries.RemoveAll(r => !active.Contains((r.Key, r.PeriodId)));
        state.Notifications.RemoveAll(n => n.CreatedAt < cutoff && !active.Contains((n.Key, n.PeriodId)));
        var referenced = active.Concat(state.Deltas.Select(d => (d.Key, d.PeriodId))).ToHashSet();
        state.Baselines = state.Baselines.Where(b => referenced.Contains((b.Key, b.PeriodId)))
            .GroupBy(b => (b.Key, b.PeriodId)).Select(g => g.MinBy(b => b.ObservedAt)!).ToList();
    }
}

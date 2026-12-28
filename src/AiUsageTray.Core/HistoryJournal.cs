using System.Runtime.ExceptionServices;
using System.Text;

namespace AiUsageTray.Core;

public sealed record HistoryReceiptMonth(int Version, string WriterId, string Month, List<string> Ids);

public sealed class HistoryJournal
{
    private readonly string folder;
    private readonly string writerId;

    public HistoryJournal(string localProfile, string writerId)
    {
        this.writerId = Guid.TryParseExact(writerId, "N", out _) ? writerId
            : throw new UsageException(FailureKind.Storage, "history_writer_id_invalid");
        folder = Path.Combine(Path.GetFullPath(localProfile), "history-journal", writerId);
    }

    private string ReceiptPath(string month) => Path.Combine(folder, "receipts", month + ".json");
    private string ReceiptLogPath(string month) => Path.Combine(folder, "receipts", month + ".log");
    private string PendingFolder => Path.Combine(folder, "pending");

    // Ids already stored: the older whole-month JSON, plus the log that is only ever appended to.
    private async Task<HashSet<string>> ReceiptsAsync(string month, CancellationToken cancellationToken)
    {
        var ids = new HashSet<string>();
        var path = ReceiptPath(month);
        if (File.Exists(path))
        {
            var receipts = await HistoryFiles.ReadAsync<HistoryReceiptMonth>(path, cancellationToken);
            if (receipts.Version != 1 || receipts.WriterId != writerId || receipts.Month != month ||
                receipts.Ids is null || receipts.Ids.Any(id => id is null || !IsId(id)) ||
                receipts.Ids.Distinct().Count() != receipts.Ids.Count)
                throw new UsageException(FailureKind.Storage, "history_receipts_invalid");
            ids.UnionWith(receipts.Ids);
        }
        var log = ReceiptLogPath(month);
        // A line cut short by a crash is skipped; its record is queued again and the store ignores the duplicate.
        if (File.Exists(log))
            ids.UnionWith((await File.ReadAllLinesAsync(log, cancellationToken)).Where(IsId));
        return ids;
    }

    private static bool IsId(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);

    private async Task AcknowledgeAsync(IReadOnlyList<(string Path, HistoryRecord Record)> stored,
        CancellationToken cancellationToken)
    {
        foreach (var month in stored.GroupBy(e => DailyHistory.Month(JapaneseCalendar.Date(e.Record.Delta.To))))
        {
            var log = ReceiptLogPath(month.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(log)!);
            HistoryFiles.RejectLinks(log);
            // The leading newline ends a line an earlier crash may have cut short.
            var bytes = Encoding.ASCII.GetBytes("\n" + string.Join("\n", month.Select(e => e.Record.Id)) + "\n");
            await using var file = new FileStream(log, FileMode.Append, FileAccess.Write, FileShare.Read, 4096,
                FileOptions.WriteThrough);
            await file.WriteAsync(bytes, cancellationToken);
            file.Flush(true);
        }
        // Only acknowledged queue entries are removed; history and archive sources are kept.
        foreach (var entry in stored) File.Delete(entry.Path);
    }

    public async Task EnqueueAsync(IEnumerable<HistoryRecord> source, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(PendingFolder);
        foreach (var group in source.GroupBy(r => DailyHistory.Month(JapaneseCalendar.Date(r.Delta.To))))
        {
            var saved = await ReceiptsAsync(group.Key, cancellationToken);
            foreach (var record in group)
            {
                record.Validate();
                if (saved.Contains(record.Id)) continue;
                var path = Path.Combine(PendingFolder, record.Id + ".json");
                if (File.Exists(path))
                {
                    var previous = await HistoryFiles.ReadAsync<HistoryRecord>(path, cancellationToken);
                    previous.Validate();
                    if (previous.Id != record.Id)
                        throw new UsageException(FailureKind.Storage, "history_pending_id_mismatch");
                    continue;
                }
                await HistoryFiles.WriteAsync(path, record, cancellationToken);
            }
        }
    }

    public int PendingCount => Directory.Exists(PendingFolder)
        ? Directory.EnumerateFiles(PendingFolder, "*.json").Count() : 0;

    public async Task<HistoryStorageStatus> FlushAsync(
        HistoryStore store, TimeSpan maximumGap, CancellationToken cancellationToken)
    {
        if (store.WriterId != writerId)
            throw new UsageException(FailureKind.Storage, "history_journal_writer_mismatch");
        Directory.CreateDirectory(PendingFolder);
        try
        {
            // Fixed-size batches keep resident memory bounded even after a long outage.
            var batch = new List<(string Path, HistoryRecord Record)>();
            ExceptionDispatchInfo? unreadable = null;
            foreach (var path in Directory.EnumerateFiles(PendingFolder, "*.json").Take(512))
            {
                try
                {
                    var record = await HistoryFiles.ReadAsync<HistoryRecord>(path, cancellationToken);
                    record.Validate();
                    if (Path.GetFileNameWithoutExtension(path) != record.Id)
                        throw new UsageException(FailureKind.Storage, "history_pending_id_mismatch");
                    batch.Add((path, record));
                }
                catch (Exception ex) when (ex is UsageException or IOException or UnauthorizedAccessException)
                {
                    unreadable = ExceptionDispatchInfo.Capture(ex);
                    break;
                }
            }
            try
            {
                await store.AppendAsync(batch.Select(e => e.Record).ToArray(), maximumGap, cancellationToken);
                await AcknowledgeAsync(batch, cancellationToken);
            }
            catch (UsageException) when (batch.Count > 1)
            {
                // A record the store rejects must not hold back the others before it.
                foreach (var entry in batch)
                {
                    await store.AppendAsync(entry.Record, maximumGap, cancellationToken);
                    await AcknowledgeAsync([entry], cancellationToken);
                }
            }
            unreadable?.Throw();
            return new(PendingCount, null);
        }
        catch (UsageException ex) when (ex.Kind == FailureKind.Storage)
        {
            return new(PendingCount, ex.SafeCode);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(PendingCount, "history_storage_unavailable:" + ex.GetType().Name);
        }
    }
}

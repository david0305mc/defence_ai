using System;
using System.Threading.Tasks;
using DefenceAI.Domain;

namespace DefenceAI.Application
{
    public interface IClock
    {
        long UnixTimeMs { get; }
        long ElapsedMs { get; }
    }

    public interface ISaveStore
    {
        Task<SaveLoadResult> LoadAsync(string accountId);
        Task<long> SaveAsync(SaveDocument document, long expectedRevision);
    }

    public sealed class SaveLoadResult
    {
        public SaveDocument Document { get; }
        public bool RecoveredFromBackup { get; }

        public SaveLoadResult(SaveDocument document, bool recoveredFromBackup)
        {
            Document = document; RecoveredFromBackup = recoveredFromBackup;
        }
    }

    public sealed class SaveConflictException : Exception
    {
        public SaveConflictException() : base("Save revision changed. Reload the account before writing again.") { }
    }

    public sealed class SaveCompatibilityException : Exception
    {
        public SaveCompatibilityException(string message) : base(message) { }
    }

    public sealed class SaveTiming
    {
        public long QuietPeriodMs { get; }
        public long MaxDelayMs { get; }
        public long RetryDelayMs { get; }

        public SaveTiming(long quietPeriodMs, long maxDelayMs, long retryDelayMs)
        {
            if (quietPeriodMs < 0 || maxDelayMs <= 0 || quietPeriodMs > maxDelayMs || retryDelayMs <= 0)
                throw new ArgumentOutOfRangeException(nameof(quietPeriodMs));
            QuietPeriodMs = quietPeriodMs; MaxDelayMs = maxDelayMs; RetryDelayMs = retryDelayMs;
        }
    }
}

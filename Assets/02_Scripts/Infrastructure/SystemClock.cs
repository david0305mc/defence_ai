using System;
using System.Diagnostics;
using DefenceAI.Application;

namespace DefenceAI.Infrastructure
{
    // Local timestamps only. Never use this clock to award server-time offline progress.
    public sealed class SystemClock : IClock
    {
        private readonly Stopwatch _elapsed = Stopwatch.StartNew();
        public long UnixTimeMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        public long ElapsedMs => _elapsed.ElapsedMilliseconds;
    }
}

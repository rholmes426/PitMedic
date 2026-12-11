namespace PitMedic.Services;

internal sealed class CompanionRecoveryExitTracker
{
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(2);
    private readonly object _gate = new();
    private readonly Dictionary<(int ProcessId, DateTimeOffset Started), DateTimeOffset> _expected = new();

    public void Expect(int processId, DateTimeOffset started, DateTimeOffset now)
    {
        lock (_gate)
        {
            foreach (var key in _expected.Where(item => item.Value < now).Select(item => item.Key).ToArray())
                _expected.Remove(key);
            _expected[(processId, started)] = now + Retention;
        }
    }

    public void Forget(int processId, DateTimeOffset started)
    {
        lock (_gate) _expected.Remove((processId, started));
    }

    public bool Consume(int processId, DateTimeOffset started, DateTimeOffset ended)
    {
        lock (_gate)
            return _expected.Remove((processId, started), out var deadline) && ended <= deadline;
    }
}

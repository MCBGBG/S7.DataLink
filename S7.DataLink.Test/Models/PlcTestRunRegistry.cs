using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace S7.DataLink.Test.Models;

public enum PlcTestRunState
{
    Running,
    Passed,
    Failed,
    Stopped
}

public sealed record PlcTestRunSnapshot(
    string Scenario,
    PlcTestRunState State,
    string SchedulerName,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string? Error,
    int? TriggerCount,
    float? LastReadValue,
    float? TargetValue,
    IReadOnlyDictionary<string, int> Counters,
    IReadOnlyDictionary<string, DateTimeOffset> Events);

public sealed class PlcTestRunRegistry
{
    private readonly ConcurrentDictionary<string, PlcTestRun> _runs = new();

    public bool TryStart(string scenario, string schedulerName, out PlcTestRun run)
    {
        if (_runs.TryGetValue(scenario, out var existing) && existing.IsRunning)
        {
            run = existing;
            return false;
        }

        run = new PlcTestRun(scenario, schedulerName);
        _runs[scenario] = run;
        return true;
    }

    public bool TryGet(string scenario, [NotNullWhen(true)] out PlcTestRun? run) =>
        _runs.TryGetValue(scenario, out run);

    public PlcTestRunSnapshot? GetSnapshot(string scenario) =>
        _runs.TryGetValue(scenario, out var run) ? run.CreateSnapshot() : null;

    public IEnumerable<PlcTestRun> GetRunningRuns() => _runs.Values.Where(run => run.IsRunning).ToArray();
}

public sealed class PlcTestRun
{
    private readonly object _syncRoot = new();
    private readonly Dictionary<string, int> _counters = new();
    private readonly Dictionary<string, DateTimeOffset> _events = new();
    private readonly Dictionary<string, TaskCompletionSource<DateTimeOffset>> _eventSignals = new();
    private readonly TaskCompletionSource<PlcTestRunState> _terminalSource =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _stopSource = new();

    private PlcTestRunState _state = PlcTestRunState.Running;
    private DateTimeOffset? _completedAt;
    private string? _error;
    private int? _triggerCount;
    private float? _lastReadValue;
    private float? _targetValue;

    internal PlcTestRun(string scenario, string schedulerName)
    {
        Scenario = scenario;
        SchedulerName = schedulerName;
        StartedAt = DateTimeOffset.UtcNow;
    }

    public string Scenario { get; }
    public string SchedulerName { get; }
    public DateTimeOffset StartedAt { get; }
    public bool IsRunning
    {
        get
        {
            lock (_syncRoot) return _state == PlcTestRunState.Running;
        }
    }

    public CancellationToken StopToken => _stopSource.Token;
    public Task<PlcTestRunState> TerminalTask => _terminalSource.Task;

    public void SetTriggerCount(int triggerCount)
    {
        lock (_syncRoot)
        {
            _triggerCount = triggerCount;
            if (Scenario == PlcTestConstants.SharedTrigger && triggerCount != 1)
            {
                CompleteUnsafe(PlcTestRunState.Failed, $"期望合并为 1 个触发器，实际为 {triggerCount} 个。");
                return;
            }

            TryCompleteSharedTriggerUnsafe();
        }
    }

    public void RecordRead(string role, float value)
    {
        lock (_syncRoot)
        {
            if (_state != PlcTestRunState.Running) return;

            _lastReadValue = value;
            IncrementUnsafe($"{role}_read_count");
            RecordEventUnsafe($"{role}_first_read");

            switch (Scenario)
            {
                case PlcTestConstants.NormalRead:
                    CompleteUnsafe(PlcTestRunState.Passed, null);
                    break;
                case PlcTestConstants.SharedTrigger:
                    TryCompleteSharedTriggerUnsafe();
                    break;
                case PlcTestConstants.LongRunningTimeout when _events.ContainsKey("long_task_cancelled"):
                    RecordEventUnsafe("long_probe_recovered_after_cancellation");
                    CompleteUnsafe(PlcTestRunState.Passed, null);
                    break;
                case PlcTestConstants.SocketReconnect when _events.ContainsKey("socket_exception_injected"):
                    RecordEventUnsafe("recovery_probe_succeeded_after_socket_exception");
                    CompleteUnsafe(PlcTestRunState.Passed, null);
                    break;
                case PlcTestConstants.DelayedWrite when _events.ContainsKey("write_queued") &&
                                                        _targetValue.HasValue &&
                                                        Math.Abs(value - _targetValue.Value) <= PlcTestConstants.FloatTolerance:
                    RecordEventUnsafe("written_value_observed");
                    CompleteUnsafe(PlcTestRunState.Passed, null);
                    break;
            }
        }
    }

    public void RecordLongTaskStarted()
    {
        lock (_syncRoot)
        {
            if (_state == PlcTestRunState.Running) RecordEventUnsafe("long_task_started");
        }
    }

    public void RecordLongTaskCancelled()
    {
        lock (_syncRoot)
        {
            if (_state == PlcTestRunState.Running) RecordEventUnsafe("long_task_cancelled");
        }
    }

    public void RecordSocketException()
    {
        lock (_syncRoot)
        {
            if (_state != PlcTestRunState.Running) return;
            IncrementUnsafe("socket_exception_injected_count");
            RecordEventUnsafe("socket_exception_injected");
        }
    }

    public void RecordDelayedReadStarted()
    {
        lock (_syncRoot)
        {
            if (_state == PlcTestRunState.Running) RecordEventUnsafe("delayed_read_started");
        }
    }

    public void RecordWriteQueued(float value)
    {
        lock (_syncRoot)
        {
            if (_state != PlcTestRunState.Running) return;
            _targetValue = value;
            RecordEventUnsafe("write_queued");
        }
    }

    public Task<DateTimeOffset> WaitForEventAsync(string eventName, CancellationToken cancellationToken)
    {
        lock (_syncRoot)
        {
            if (_events.TryGetValue(eventName, out var occurredAt)) return Task.FromResult(occurredAt);

            if (!_eventSignals.TryGetValue(eventName, out var signal))
            {
                signal = new TaskCompletionSource<DateTimeOffset>(TaskCreationOptions.RunContinuationsAsynchronously);
                _eventSignals[eventName] = signal;
            }

            return signal.Task.WaitAsync(cancellationToken);
        }
    }

    public void MarkFailed(string error)
    {
        lock (_syncRoot) CompleteUnsafe(PlcTestRunState.Failed, error);
    }

    public void Stop()
    {
        lock (_syncRoot) CompleteUnsafe(PlcTestRunState.Stopped, null);
    }

    public PlcTestRunSnapshot CreateSnapshot()
    {
        lock (_syncRoot)
        {
            return new PlcTestRunSnapshot(
                Scenario,
                _state,
                SchedulerName,
                StartedAt,
                _completedAt,
                _error,
                _triggerCount,
                _lastReadValue,
                _targetValue,
                new Dictionary<string, int>(_counters),
                new Dictionary<string, DateTimeOffset>(_events));
        }
    }

    private void TryCompleteSharedTriggerUnsafe()
    {
        if (Scenario != PlcTestConstants.SharedTrigger || _state != PlcTestRunState.Running) return;

        var firstExecuted = _counters.GetValueOrDefault("shared-first_read_count") > 0;
        var secondExecuted = _counters.GetValueOrDefault("shared-second_read_count") > 0;
        if (firstExecuted && secondExecuted && _triggerCount == 1)
            CompleteUnsafe(PlcTestRunState.Passed, null);
    }

    private void IncrementUnsafe(string counterName)
    {
        _counters[counterName] = _counters.GetValueOrDefault(counterName) + 1;
    }

    private void RecordEventUnsafe(string eventName)
    {
        if (!_events.TryAdd(eventName, DateTimeOffset.UtcNow)) return;

        if (_eventSignals.TryGetValue(eventName, out var signal)) signal.TrySetResult(_events[eventName]);
    }

    private void CompleteUnsafe(PlcTestRunState state, string? error)
    {
        if (_state != PlcTestRunState.Running) return;

        _state = state;
        _error = error;
        _completedAt = DateTimeOffset.UtcNow;
        _stopSource.Cancel();
        _terminalSource.TrySetResult(state);
    }
}

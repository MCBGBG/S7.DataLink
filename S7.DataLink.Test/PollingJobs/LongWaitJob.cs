using S7.DataLink.Core.Interfaces;
using S7.DataLink.Test.Models;
using S7.Net;

namespace S7.DataLink.Test.PollingJobs;

public class LongWaitJob : IPollingJob
{
    private readonly PlcTestRunRegistry _runs;
    private bool _hasBeenCancelled;

    public LongWaitJob(PlcTestRunRegistry runs) => _runs = runs;

    public async Task ExecuteAsync(Plc plc, IPollingJobContext context, CancellationToken token)
    {
        if (_hasBeenCancelled) return;

        if (!_runs.TryGet(PlcTestConstants.LongRunningTimeout, out var run)) return;

        run.RecordLongTaskStarted();
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(20), token);
            run.MarkFailed("长任务在预期超时前完成。");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            _hasBeenCancelled = true;
            run.RecordLongTaskCancelled();
            throw;
        }
    }
}

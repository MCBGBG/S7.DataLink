using Microsoft.AspNetCore.Mvc;
using S7.DataLink.Core;
using S7.DataLink.Core.Client;
using S7.DataLink.Core.Interfaces;
using S7.DataLink.Core.Models;
using S7.DataLink.Test.Models;
using S7.DataLink.Test.PollingJobs;
using S7.Net;

namespace S7.DataLink.Test.Controllers;

/// <summary>
/// PLC 读取、超时、重连与写入测试场景。
/// </summary>
[ApiController]
[Route("plc-tests")]
public class PlcTestController : ControllerBase
{
    private readonly IDataSchedulerManager _schedulerManager;
    private readonly PlcTestRunRegistry _runs;

    public PlcTestController(IDataSchedulerManager schedulerManager, PlcTestRunRegistry runs)
    {
        _schedulerManager = schedulerManager;
        _runs = runs;
    }

    /// <summary>
    /// 启动正常连接并读取 DB1.0 REAL 的场景。
    /// </summary>
    [HttpPost("normal-read/start")]
    public Task<ActionResult<PlcTestRunSnapshot>> StartNormalRead() =>
        StartScenarioAsync(PlcTestConstants.NormalRead, scheduler =>
            ScheduleReadJob(scheduler, "normal-read-job", TimeSpan.FromMilliseconds(200),
                PlcTestConstants.NormalRead, "normal", PlcTestConstants.NormalReadStartByte));

    /// <summary>
    /// 启动两个相同周期任务共用一个触发器的场景。
    /// </summary>
    [HttpPost("shared-trigger/start")]
    public Task<ActionResult<PlcTestRunSnapshot>> StartSharedTrigger() =>
        StartScenarioAsync(PlcTestConstants.SharedTrigger, scheduler =>
        {
            ScheduleReadJob(scheduler, "shared-first-job", TimeSpan.FromMilliseconds(200),
                PlcTestConstants.SharedTrigger, "shared-first", PlcTestConstants.NormalReadStartByte);
            ScheduleReadJob(scheduler, "shared-second-job", TimeSpan.FromMilliseconds(200),
                PlcTestConstants.SharedTrigger, "shared-second", PlcTestConstants.NormalReadStartByte);
        }, scheduler =>
        {
            if (scheduler is not DataSchedulerClient client)
                throw new InvalidOperationException("无法获取测试调度器触发器诊断信息。");

            return client.TriggerCount;
        });

    /// <summary>
    /// 启动 20 分钟等待任务，验证默认 30 秒超时、取消与恢复。
    /// </summary>
    [HttpPost("long-running-timeout/start")]
    public Task<ActionResult<PlcTestRunSnapshot>> StartLongRunningTimeout() =>
        StartScenarioAsync(PlcTestConstants.LongRunningTimeout, scheduler =>
        {
            ScheduleReadJob(scheduler, "long-timeout-probe-job", TimeSpan.FromSeconds(1),
                PlcTestConstants.LongRunningTimeout, "long-probe", PlcTestConstants.NormalReadStartByte);
            scheduler.ScheduleJob(DataJobBuilder.Create<LongWaitJob>("long-wait-job")
                .WithInterval(TimeSpan.FromSeconds(2))
                .Build());
        });

    /// <summary>
    /// 启动一次 SocketException 故障注入，验证断开并重连后可继续读取。
    /// </summary>
    [HttpPost("socket-reconnect/start")]
    public Task<ActionResult<PlcTestRunSnapshot>> StartSocketReconnect() =>
        StartScenarioAsync(PlcTestConstants.SocketReconnect, scheduler =>
        {
            scheduler.ScheduleJob(DataJobBuilder.Create<SocketExceptionOnceJob>("socket-fault-job")
                .WithInterval(TimeSpan.FromMilliseconds(200))
                .Build());
            ScheduleReadJob(scheduler, "socket-recovery-probe-job", TimeSpan.FromMilliseconds(200),
                PlcTestConstants.SocketReconnect, "socket-recovery", PlcTestConstants.NormalReadStartByte);
        });

    /// <summary>
    /// 启动读取 DB1.4 REAL 的任务，并在首次读取十秒后写入 123.456。
    /// </summary>
    [HttpPost("delayed-write/start")]
    public async Task<ActionResult<PlcTestRunSnapshot>> StartDelayedWrite()
    {
        var result = await StartScenarioAsync(PlcTestConstants.DelayedWrite, scheduler =>
            ScheduleReadJob(scheduler, "delayed-write-observer-job", TimeSpan.FromMilliseconds(200),
                PlcTestConstants.DelayedWrite, "delayed-write-observer", PlcTestConstants.DelayedWriteStartByte));

        if (result.Result is AcceptedAtActionResult && _runs.TryGet(PlcTestConstants.DelayedWrite, out var run))
            _ = QueueDelayedWriteAsync(run);

        return result;
    }

    /// <summary>
    /// 获取指定测试场景的运行状态。
    /// </summary>
    [HttpGet("{scenario}/status")]
    public ActionResult<PlcTestRunSnapshot> GetStatus(string scenario)
    {
        var snapshot = _runs.GetSnapshot(scenario);
        return snapshot == null ? NotFound() : Ok(snapshot);
    }

    /// <summary>
    /// 停止并释放指定场景的调度器。
    /// </summary>
    [HttpPost("{scenario}/stop")]
    public async Task<ActionResult<PlcTestRunSnapshot>> Stop(string scenario)
    {
        if (!_runs.TryGet(scenario, out var run)) return NotFound();

        run.Stop();
        await _schedulerManager.RemoveSchedulerAsync(run.SchedulerName);
        return Ok(run.CreateSnapshot());
    }

    /// <summary>
    /// 停止并释放所有正在运行的 PLC 测试场景。
    /// </summary>
    [HttpPost("stop-all")]
    public async Task<ActionResult<IReadOnlyList<PlcTestRunSnapshot>>> StopAll()
    {
        var runs = _runs.GetRunningRuns().ToArray();
        foreach (var run in runs) run.Stop();
        await Task.WhenAll(runs.Select(run => _schedulerManager.RemoveSchedulerAsync(run.SchedulerName)));

        return Ok(runs.Select(run => run.CreateSnapshot()).ToArray());
    }

    private async Task<ActionResult<PlcTestRunSnapshot>> StartScenarioAsync(string scenario,
        Action<IDataScheduler> scheduleJobs, Func<IDataScheduler, int>? getTriggerCount = null)
    {
        var schedulerName = $"plc-test-{scenario}-{Guid.NewGuid():N}";
        if (!_runs.TryStart(scenario, schedulerName, out var run))
            return Conflict(run.CreateSnapshot());

        try
        {
            var scheduler = _schedulerManager.AddScheduler(CreateConfig(schedulerName));
            scheduleJobs(scheduler);
            if (getTriggerCount != null) run.SetTriggerCount(getTriggerCount(scheduler));

            _ = CleanupAfterCompletionAsync(run);
            return AcceptedAtAction(nameof(GetStatus), new { scenario }, run.CreateSnapshot());
        }
        catch (Exception ex)
        {
            run.MarkFailed(ex.Message);
            await _schedulerManager.RemoveSchedulerAsync(schedulerName);
            return StatusCode(StatusCodes.Status500InternalServerError, run.CreateSnapshot());
        }
    }

    private async Task QueueDelayedWriteAsync(PlcTestRun run)
    {
        try
        {
            await run.WaitForEventAsync("delayed_read_started", run.StopToken);
            await Task.Delay(TimeSpan.FromSeconds(10), run.StopToken);

            if (!_schedulerManager.TryGetScheduler(run.SchedulerName, out var scheduler))
            {
                run.MarkFailed("延迟写入前未找到调度器。");
                return;
            }

            scheduler.AddWritePoint(new DataPointModel(DataType.DataBlock, 1,
                PlcTestConstants.DelayedWriteStartByte, PlcTestConstants.DelayedWriteValue));
            run.RecordWriteQueued(PlcTestConstants.DelayedWriteValue);
        }
        catch (OperationCanceledException) when (run.StopToken.IsCancellationRequested)
        {
            // 场景完成或由接口停止时，不再排队写入。
        }
        catch (Exception ex)
        {
            run.MarkFailed($"延迟写入任务异常：{ex.Message}");
        }
    }

    private async Task CleanupAfterCompletionAsync(PlcTestRun run)
    {
        await run.TerminalTask;
        await _schedulerManager.RemoveSchedulerAsync(run.SchedulerName);
    }

    private static DataSchedulerConfig CreateConfig(string schedulerName)
    {
        return new DataSchedulerConfig(schedulerName, PlcTestConstants.Host, 100)
        {
            Type = CpuType.S71200,
            Port = PlcTestConstants.Port,
            Rack = PlcTestConstants.Rack,
            Slot = PlcTestConstants.Slot,
            JobTimeout = TimeSpan.FromSeconds(30),
            ReconnectDelay = TimeSpan.FromSeconds(1)
        };
    }

    private static void ScheduleReadJob(IDataScheduler scheduler, string name, TimeSpan interval, string scenario,
        string role, int startByte)
    {
        scheduler.ScheduleJob(DataJobBuilder.Create<ReadValueJob>(name)
            .WithInterval(interval)
            .UseData("scenario", scenario)
            .UseData("role", role)
            .UseData("startByte", startByte)
            .Build());
    }
}

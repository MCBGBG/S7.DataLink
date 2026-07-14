using Microsoft.AspNetCore.Mvc;
using S7.DataLink.Core;
using S7.DataLink.Core.Models;
using S7.DataLink.Test.PollingJobs;

namespace S7.DataLink.Test.Controllers;

/// <summary>
/// 保留的基础 PLC 调度器联调接口。
/// </summary>
[ApiController]
[Route("[controller]")]
public class GatherController : ControllerBase
{
    private readonly IDataSchedulerManager _schedulerManager;

    public GatherController(IDataSchedulerManager schedulerManager)
    {
        _schedulerManager = schedulerManager;
    }

    /// <summary>
    /// 创建 <c>Scheduler1</c> 并添加一个每 200 毫秒读取 DB1.0 REAL 的任务。
    /// </summary>
    /// <returns>调度器和默认读取任务创建结果。</returns>
    [HttpGet("start-test")]
    public IActionResult StartTest()
    {
        // 从调度器工厂添加调度器
        var scheduler = _schedulerManager.AddScheduler(new DataSchedulerConfig("Scheduler1", "127.0.0.1"));

        // 创建任务
        var job = DataJobBuilder.Create<DefaultJob>("Job1")
            .WithInterval(200)
            .UseData("field1", 1)
            .Build();

        // 添加任务到调度器
        scheduler.ScheduleJob(job);

        return Ok();
    }

    /// <summary>
    /// 向 <c>Scheduler1</c> 添加一个名称随机、每 500 毫秒执行的读取任务。
    /// </summary>
    /// <returns>任务添加结果；调度器不存在时返回成功空响应。</returns>
    [HttpGet("add-job")]
    public IActionResult AddJob()
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        var name = Guid.NewGuid().ToString("N");

        // 创建新任务
        var job = DataJobBuilder.Create<DefaultJob>(name)
            .WithInterval(500)
            .UseData("field1", 2)
            .Build();

        scheduler.ScheduleJob(job);

        return Ok();
    }

    /// <summary>
    /// 从 <c>Scheduler1</c> 移除指定任务。
    /// </summary>
    /// <param name="jobName">要移除的任务名称。</param>
    /// <returns>任务移除结果。</returns>
    [HttpGet("remove-job")]
    public IActionResult RemoveJob(string jobName)
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        scheduler.RemoveJob(jobName);

        return Ok();
    }

    /// <summary>
    /// 向 <c>Scheduler1</c> 排队写入一个随机浮点值到 DB1.0。
    /// </summary>
    /// <returns>写入请求入队结果。</returns>
    [HttpGet("write-point")]
    public IActionResult WritePoint()
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        var value = Random.Shared.NextSingle();

        scheduler.AddWritePoint(new DataPointModel("DB1.0", value));

        return Ok();
    }

    /// <summary>
    /// 查询 <c>Scheduler1</c> 中是否存在指定任务。
    /// </summary>
    /// <param name="jobName">要查询的任务名称。</param>
    /// <returns>任务是否存在。</returns>
    [HttpGet("has-job")]
    public IActionResult HasJob(string jobName)
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        return Ok(scheduler.HasScheduleJob(jobName));
    }

    /// <summary>
    /// 为指定任务添加或更新名为 <c>field2</c> 的参数值。
    /// </summary>
    /// <param name="jobName">要更新的任务名称。</param>
    /// <returns>任务参数更新结果。</returns>
    [HttpGet("add-job-data")]
    public IActionResult AddJobData(string jobName)
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler) ||
            !scheduler.TryGetScheduleJob(jobName, out var job)) return Ok();

        job.AddData("field2", "2");

        return Ok();
    }

    /// <summary>
    /// 停止并释放 <c>Scheduler1</c>。
    /// </summary>
    /// <returns>调度器停止结果。</returns>
    [HttpGet("stop")]
    public async Task<IActionResult> Stop()
    {
        await _schedulerManager.RemoveSchedulerAsync("Scheduler1");

        return Ok();
    }
}

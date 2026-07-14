using Microsoft.AspNetCore.Mvc;
using S7.DataLink.Core;
using S7.DataLink.Core.Models;
using S7.DataLink.Test.PollingJobs;

namespace S7.DataLink.Test.Controllers;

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
    /// 开始测试
    /// </summary>
    /// <returns></returns>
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
    /// 添加新调度任务
    /// </summary>
    /// <returns></returns>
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
    /// 移除Job
    /// </summary>
    /// <returns></returns>
    [HttpGet("remove-job")]
    public IActionResult RemoveJob(string jobName)
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        scheduler.RemoveJob(jobName);

        return Ok();
    }

    /// <summary>
    /// 写点
    /// </summary>
    [HttpGet("write-point")]
    public IActionResult WritePoint()
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        var value = Random.Shared.NextSingle();

        scheduler.AddWritePoint(new DataPointModel("DB1.0", value));

        return Ok();
    }

    /// <summary>
    /// Job是否存在
    /// </summary>
    [HttpGet("has-job")]
    public IActionResult HasJob(string jobName)
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler)) return Ok();

        return Ok(scheduler.HasScheduleJob(jobName));
    }

    [HttpGet("add-job-data")]
    public IActionResult AddJobData(string jobName)
    {
        if (!_schedulerManager.TryGetScheduler("Scheduler1", out var scheduler) ||
            !scheduler.TryGetScheduleJob(jobName, out var job)) return Ok();

        job.AddData("field2", "2");

        return Ok();
    }

    [HttpGet("stop")]
    public async Task<IActionResult> Stop()
    {
        await _schedulerManager.RemoveSchedulerAsync("Scheduler1");

        return Ok();
    }
}
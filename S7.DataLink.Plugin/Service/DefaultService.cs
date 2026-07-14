using S7.DataLink.Core;
using S7.DataLink.Core.Models;
using S7.DataLink.Plugin.CollectTask;
using S7.DataLink.Test.Models;

namespace S7.DataLink.Plugin.Service;

/// <summary>
/// 默认服务
/// </summary>
/// <inheritdoc cref="IPluginService"/>
public class DefaultService : IPluginService
{
    private readonly IDataSchedulerManager _schedulerManager;

    public DefaultService(IDataSchedulerManager schedulerManager)
    {
        _schedulerManager = schedulerManager;
    }

    /// <inheritdoc />
    public void StartTask(string schedulerName, string jobName)
    {
        // 从调度器工厂添加调度器
        if (!_schedulerManager.TryGetScheduler(schedulerName, out var scheduler))
        {
            scheduler = _schedulerManager.AddScheduler(new DataSchedulerConfig(schedulerName, "127.0.0.1"));
        }

        // 创建任务
        var job = DataJobBuilder.Create<TemplateTask>(jobName)
            .WithInterval(200)
            .UseData("field1", 1)
            .Build();

        // 添加任务到调度器
        scheduler.ScheduleJob(job);
    }

    /// <inheritdoc />
    public void RemoveTask(string schedulerName, string jobName)
    {
        if (_schedulerManager.TryGetScheduler(schedulerName, out var scheduler))
        {
            scheduler.RemoveJob(jobName);
        }
    }

    /// <inheritdoc />
    public void WritePoint(string schedulerName, DataPointModel point)
    {
        if (_schedulerManager.TryGetScheduler(schedulerName, out var scheduler))
        {
            scheduler.AddWritePoint(point);
        }
    }

    /// <inheritdoc />
    public bool HasJob(string schedulerName, string jobName)
    {
        return _schedulerManager.TryGetScheduler(schedulerName, out var scheduler) && scheduler.HasScheduleJob(jobName);
    }

    /// <inheritdoc />
    public void AddJobData(string schedulerName, string jobName, string fieldName, object fieldValue)
    {
        if (_schedulerManager.TryGetScheduler(schedulerName, out var scheduler) &&
            scheduler.TryGetScheduleJob(jobName, out var job))
        {
            job.AddData(fieldName, fieldValue);
        }
    }
}
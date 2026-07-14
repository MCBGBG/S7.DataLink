using S7.DataLink.Core.Interfaces;
using S7.DataLink.Core.Interfaces.Internal;
using S7.Net;

namespace S7.DataLink.Core.Client;

/// <summary>
/// 调度任务
/// </summary>
/// <inheritdoc cref="IDataJobClient"/>
internal class DataJobClient : IDataJobClient
{
    private readonly IPollingJobContext _context;

    private readonly IPollingJob _job;

    /// <summary>
    /// 调度任务类型
    /// </summary>
    public Type JobType { get; }

    /// <summary>
    /// 调度名称
    /// </summary>
    public string Name => _context.Name;

    /// <inheritdoc />
    public bool IsSignal { get; }

    /// <inheritdoc />
    public TimeSpan Interval { get; }

    /// <inheritdoc />
    public void AddData(string fieldName, object fieldValue)
    {
        _context.AddOrUpdateField(fieldName, fieldValue);
    }

    public DataJobClient(IPollingJobContext context, Type jobType)
    {
        // 设置配置
        _context = context;
        IsSignal = context.IsSignal;
        Interval = context.Interval;

        // 设置Job类型
        JobType = jobType;

        // 设置Job
        _job = ServiceCollectionExtensions.GetPolingJobService(jobType);
    }

    /// <inheritdoc />
    public void SetSchedulerName(string schedulerName)
    {
        _context.SchedulerName = schedulerName;
    }

    /// <inheritdoc />
    public Task ExecuteAsync(Plc plc, CancellationToken cancellationToken)
    {
        // 执行Job
        return _job.ExecuteAsync(plc, _context, cancellationToken);
    }
}

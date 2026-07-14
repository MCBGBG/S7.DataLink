using System.Diagnostics.CodeAnalysis;
using S7.DataLink.Core.Models;

namespace S7.DataLink.Core.Interfaces;

/// <summary>
/// 公开数据调度器接口
/// </summary>
public interface IDataScheduler : IDisposable
{
    /// <summary>
    /// 调度器名称
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 添加调度任务
    /// </summary>
    /// <param name="job">调度任务</param>
    /// <returns></returns>
    void ScheduleJob(IDataJob job);

    /// <summary>
    /// 移除调度任务
    /// </summary>
    /// <param name="jobName">调度名称</param>
    void RemoveJob(string jobName);

    /// <summary>
    /// 添加写入点
    /// </summary>
    /// <param name="point">点</param>
    /// <returns></returns>
    void AddWritePoint(DataPointModel point);

    /// <summary>
    /// 是否存在调度任务
    /// </summary>
    /// <param name="jobName">调度名称</param>
    /// <returns></returns>
    bool HasScheduleJob(string jobName);

    /// <summary>
    /// 获取Job
    /// </summary>
    /// <param name="jobName">调度名称</param>
    /// <param name="job">调度任务</param>
    /// <returns></returns>
    bool TryGetScheduleJob(string jobName, [NotNullWhen(true)] out IDataJob? job);
}
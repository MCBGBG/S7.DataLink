using System.Diagnostics.CodeAnalysis;
using S7.DataLink.Core.Interfaces;

namespace S7.DataLink.Core;

public interface IDataSchedulerManager
{
    /// <summary>
    /// 获取数据调度器
    /// </summary>
    /// <param name="name">调度器名称</param>
    /// <returns></returns>
    IDataScheduler GetScheduler(string name);

    /// <summary>
    /// 尝试获取数据调度器
    /// </summary>
    /// <param name="name">调度器名称</param>
    /// <param name="scheduler">调度器</param>
    /// <returns></returns>
    bool TryGetScheduler(string name, [NotNullWhen(true)] out IDataScheduler? scheduler);

    /// <summary>
    /// 是否存在数据调度器
    /// </summary>
    /// <param name="name">调度器名称</param>
    /// <returns></returns>
    bool HasScheduler(string name);

    /// <summary>
    /// 添加数据调度器
    /// </summary>
    /// <param name="config">调度器配置</param>
    IDataScheduler AddScheduler(DataSchedulerConfig config);

    /// <summary>
    /// 移除数据调度器
    /// </summary>
    /// <param name="name">调度器名称</param>
    /// <returns></returns>
    Task<bool> RemoveSchedulerAsync(string name);
}
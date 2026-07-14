using S7.Net;

namespace S7.DataLink.Core.Interfaces.Internal;

/// <summary>
/// 调度任务接口
/// </summary>
public interface IDataJobClient : IDataJob
{
    /// <summary>
    /// 调度任务类型
    /// </summary>
    Type JobType { get; }

    /// <summary>
    /// 执行调度任务
    /// </summary>
    /// <param name="plc">设备上下文</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns></returns>
    Task ExecuteAsync(Plc plc, CancellationToken cancellationToken);

    /// <summary>
    /// 设置调度器名称
    /// </summary>
    /// <param name="schedulerName">调度器名称</param>
    void SetSchedulerName(string schedulerName);
}

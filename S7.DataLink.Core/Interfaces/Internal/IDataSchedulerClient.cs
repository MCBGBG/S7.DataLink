namespace S7.DataLink.Core.Interfaces.Internal;

/// <summary>
/// 数据调度器接口
/// </summary>
internal interface IDataSchedulerClient : IDataScheduler
{
    /// <summary>
    /// 开始调度器运行
    /// </summary>
    /// <returns></returns>
    void Start();

    /// <summary>
    /// 停止调度器运行
    /// </summary>
    /// <returns></returns>
    Task<bool> StopAsync();
}
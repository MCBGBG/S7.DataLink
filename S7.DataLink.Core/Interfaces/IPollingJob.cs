using S7.Net;

namespace S7.DataLink.Core.Interfaces;

public interface IPollingJob
{
    /// <summary>
    /// 执行任务
    /// </summary>
    /// <param name="plc">Plc实例</param>
    /// <param name="context">任务上下文</param>
    /// <param name="token">取消令牌</param>
    /// <returns></returns>
    Task ExecuteAsync(Plc plc, IPollingJobContext context, CancellationToken token);
}

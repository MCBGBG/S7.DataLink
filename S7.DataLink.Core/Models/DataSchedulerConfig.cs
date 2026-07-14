using S7.DataLink.Core.Client;
using S7.DataLink.Core.Const;
using S7.DataLink.Core.Context;
using S7.DataLink.Core.Interfaces.Internal;
using S7.Net;

namespace S7.DataLink.Core;

public class DataSchedulerConfig
{
    public DataSchedulerConfig(string name, string host)
    {
        Name = name;
        Host = host;
        Type = CpuType.S71200;
        Port = 102;
        RunCycle = TimeSpan.FromMilliseconds(1);
    }

    public DataSchedulerConfig(string name, string host, int cycle)
    {
        Name = name;
        Host = host;
        Type = CpuType.S71200;
        Port = 102;
        RunCycle = cycle < DataBaseConst.MinCycle
            ? TimeSpan.FromMilliseconds(DataBaseConst.MinCycle)
            : TimeSpan.FromMilliseconds(cycle);
    }

    public DataSchedulerConfig(string name, string host, TimeSpan cycle)
    {
        Name = name;
        Host = host;
        Type = CpuType.S71200;
        Port = 102;
        RunCycle = cycle.TotalMilliseconds < DataBaseConst.MinCycle
            ? TimeSpan.FromMilliseconds(DataBaseConst.MinCycle)
            : cycle;
    }

    /// <summary>
    /// 调度器名称。
    /// <para>每个调度器的名称均唯一，后期需要根据名称来区分不同的调度器。<br /> 所有任务均跑在调度器下。</para>
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 通信地址。
    /// </summary>
    public string Host { get; }

    /// <summary>
    /// 运行周期
    /// </summary>
    public TimeSpan RunCycle { get; }

    /// <summary>
    /// PLC 建立连接的超时时间。
    /// </summary>
    public TimeSpan ConnectTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// 单个轮询任务允许执行的最长时间。
    /// <para>任务实现必须将收到的取消令牌传递给 PLC 异步读写方法。</para>
    /// </summary>
    public TimeSpan JobTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// PLC 连接异常后的重试等待时间。
    /// </summary>
    public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// 处理器类型
    /// </summary>
    public CpuType Type { get; set; }

    /// <summary>
    /// 通信端口。
    /// </summary>
    public int Port { get; set; }

    /// <summary>
    /// CPU 编号。
    /// </summary>
    public short Rack { get; set; }

    /// <summary>
    /// 槽位编号。
    /// </summary>
    public short Slot { get; set; }

    /// <summary>
    /// 构建器
    /// </summary>
    /// <returns></returns>
    internal IDataSchedulerClient Build()
    {
        if (ConnectTimeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ConnectTimeout), "PLC 连接超时时间必须大于零。");
        if (JobTimeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(JobTimeout), "轮询任务超时时间必须大于零。");
        if (ReconnectDelay < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ReconnectDelay), "PLC 重连等待时间不能小于零。");

        return new DataSchedulerClient(new DataSchedulerContext(this));
    }
}

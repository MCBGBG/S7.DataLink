using Microsoft.Extensions.Logging;
using S7.DataLink.Core.Interfaces;
using S7.DataLink.Test.PollingJobs;
using S7.Net;
using DateTime = System.DateTime;

namespace S7.DataLink.Plugin.CollectTask;

public class TemplateTask : IPollingJob
{
    private readonly ILogger<DefaultJob> _logger;

    public TemplateTask(ILogger<DefaultJob> logger) => _logger = logger;

    public async Task ExecuteAsync(Plc plc, IPollingJobContext context, CancellationToken token)
    {
        // 获取外部参数
        var param = context.GetInt32("field1");
        _logger.LogInformation("[{0:HH:mm:ss fff}][{1}-{2}] 获取到的外部参数 field1:{3}", DateTime.Now, context.SchedulerName,
            context.Name, param);

        var parma2 = context.GetInt32("field2");
        _logger.LogInformation("[{0:HH:mm:ss fff}][{1}-{2}] 获取到的外部参数 field2:{3}", DateTime.Now, context.SchedulerName,
            context.Name, parma2);

        // 读取PLC点位数据
        var data = await plc.ReadAsync(DataType.DataBlock, 1, 0, VarType.Real, 1, 0, token);
        Console.WriteLine("[{0:HH:mm:ss fff}][{1}-{2}] 获取到的PLC数据：{3}", DateTime.Now, context.SchedulerName,
            context.Name,
            Convert.ToSingle(data));
    }
}
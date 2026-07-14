using S7.DataLink.Core.Interfaces;
using S7.DataLink.Test.Models;
using S7.Net;

namespace S7.DataLink.Test.PollingJobs;

public class ReadValueJob : IPollingJob
{
    private readonly PlcTestRunRegistry _runs;

    public ReadValueJob(PlcTestRunRegistry runs) => _runs = runs;

    public async Task ExecuteAsync(Plc plc, IPollingJobContext context, CancellationToken token)
    {
        var scenario = context.GetString("scenario") ?? throw new InvalidOperationException("缺少测试场景名称。");
        var role = context.GetString("role") ?? context.Name;
        var startByte = context.GetInt32("startByte");

        var data = await plc.ReadAsync(DataType.DataBlock, 1, startByte, VarType.Real, 1, 0, token);
        var value = Convert.ToSingle(data);

        if (_runs.TryGet(scenario, out var run))
        {
            if (scenario == PlcTestConstants.DelayedWrite) run.RecordDelayedReadStarted();
            run.RecordRead(role, value);
        }
    }
}

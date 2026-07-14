using System.Net.Sockets;
using S7.DataLink.Core.Interfaces;
using S7.DataLink.Test.Models;
using S7.Net;

namespace S7.DataLink.Test.PollingJobs;

public class SocketExceptionOnceJob : IPollingJob
{
    private readonly PlcTestRunRegistry _runs;
    private bool _hasThrown;

    public SocketExceptionOnceJob(PlcTestRunRegistry runs) => _runs = runs;

    public Task ExecuteAsync(Plc plc, IPollingJobContext context, CancellationToken token)
    {
        if (_hasThrown) return Task.CompletedTask;

        _hasThrown = true;
        if (_runs.TryGet(PlcTestConstants.SocketReconnect, out var run)) run.RecordSocketException();
        throw new SocketException((int)SocketError.ConnectionReset);
    }
}

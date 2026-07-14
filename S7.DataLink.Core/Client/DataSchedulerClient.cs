using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using S7.DataLink.Core.Context;
using S7.DataLink.Core.Exceptions;
using S7.DataLink.Core.Interfaces.Internal;
using S7.DataLink.Core.Models;
using S7.Net;

namespace S7.DataLink.Core.Client;

/// <summary>
/// 数据调度器
/// </summary>
/// <inheritdoc cref="IDataSchedulerClient"/>
internal partial class DataSchedulerClient : IDataSchedulerClient
{
    /// <summary>
    /// 当前调度器配置
    /// </summary>
    private readonly DataSchedulerContext _context;

    /// <summary>
    /// 连接异常后的重试等待时间
    /// </summary>
    private readonly TimeSpan _reconnectDelay;

    /// <summary>
    /// PLC 连接
    /// </summary>
    private Plc? _client;

    /// <summary>
    /// 取消令牌
    /// </summary>
    private CancellationTokenSource _cts;

    /// 计时器
    private readonly Stopwatch _stopwatch;

    /// <summary>
    /// 写入点队列
    /// </summary>
    private readonly ConcurrentQueue<DataPointModel> _writeQueue;

    /// <summary>
    /// 日志记录器
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// 系统当前任务
    /// </summary>
    private Task? _task;

    public DataSchedulerClient(DataSchedulerContext context)
    {
        // 设置当前配置
        _context = context;

        _task = null;

        // 创建默认设备客户端
        _client = CreateClient();

        // 设置异常重试间隔
        _reconnectDelay = context.Config.ReconnectDelay;

        // 计时器
        _stopwatch = new Stopwatch();

        // 初始化写入点队列
        _writeQueue = new ConcurrentQueue<DataPointModel>();

        // 创建日志记录器
        _logger = LoggerContext.CreateLogger<DataSchedulerClient>();

        // 创建默认取消令牌
        _cts = new CancellationTokenSource();
        _cts.Cancel();
    }

    /// <summary>
    /// 创建 PLC 客户端。
    /// </summary>
    private Plc CreateClient()
    {
        var client = new Plc(_context.Config.Type, _context.Config.Host, _context.Config.Port,
            _context.Config.Rack, _context.Config.Slot)
        {
            ReadTimeout = 5000,
            WriteTimeout = 5000
        };

        return client;
    }

    /// <summary>
    /// 获取已经连接的 PLC 客户端。
    /// </summary>
    private async Task<Plc> EnsureConnectedAsync(CancellationToken token)
    {
        var client = _client ??= CreateClient();
        if (client.IsConnected) return client;

        using var connectTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token);
        connectTokenSource.CancelAfter(_context.Config.ConnectTimeout);

        try
        {
            await client.OpenAsync(connectTokenSource.Token);
            _logger.LogInformation("PLC {host} 连接成功", _context.Config.Host);
            return client;
        }
        catch (OperationCanceledException ex) when (!token.IsCancellationRequested &&
                                                    connectTokenSource.IsCancellationRequested)
        {
            throw new PlcCommunicationException($"连接 PLC {_context.Config.Host} 超时。", ex);
        }
    }

    /// <summary>
    /// 释放已经失效的 PLC 客户端。后续循环会创建一个全新的连接实例。
    /// </summary>
    private void ResetClient()
    {
        var client = _client;
        _client = null;

        if (client == null) return;

        try
        {
            client.Close();
        }
        catch (Exception ex)
        {
            // 连接已经损坏时关闭操作也可能抛出异常，不能影响后续重连。
            _logger.LogDebug(ex, "关闭 PLC {host} 连接时发生异常", _context.Config.Host);
        }

        try
        {
            ((IDisposable)client).Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "释放 PLC {host} 客户端时发生异常", _context.Config.Host);
        }
    }

    private async Task ExecuteLoop()
    {
        try
        {
            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    // 重新启动计时
                    _stopwatch.Restart();

                    // 获取可用的 PLC 连接
                    var client = await EnsureConnectedAsync(_cts.Token);

                    // 循环检查触发器，如果到达时间则执行
                    foreach (var trigger in _context.GetTriggersSnapshot())
                    {
                        await trigger.ExecuteAsync(client, _context.Config.JobTimeout, _cts.Token);
                    }

                    // 移除已经完成的单次执行触发器
                    _context.RemoveSignalTrigger();

                    // 写数据
                    while (_writeQueue.TryDequeue(out var item))
                    {
                        using var writeTokenSource = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
                        writeTokenSource.CancelAfter(_context.Config.JobTimeout);

                        try
                        {
                            await client.WriteAsync(item.Area, item.AreaNumber, item.StartByte, item.Value,
                                item.BitOffset, writeTokenSource.Token);
                        }
                        catch (OperationCanceledException ex) when (!_cts.Token.IsCancellationRequested &&
                                                                   writeTokenSource.IsCancellationRequested)
                        {
                            throw new PlcCommunicationException($"写入 PLC {_context.Config.Host} 超时。", ex);
                        }
                        catch (Exception ex) when (ex.IsPlcCommunicationException())
                        {
                            // 当前点可能已经写入但响应丢失，不能在未知结果下自动重复写入。
                            _logger.LogWarning(ex,
                                "写入 PLC {host} 点位 {area} {areaNumber} {startByte} 时连接中断，写入结果未知",
                                _context.Config.Host, item.Area, item.AreaNumber, item.StartByte);
                            throw;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "写入点 {area} {areaNumber} {startByte} {value} 异常", item.Area,
                                item.AreaNumber, item.StartByte, item.Value);
                        }
                    }

                    // 停止计时
                    _stopwatch.Stop();

                    // 计算延时
                    var waitTime = _context.Config.RunCycle - _stopwatch.Elapsed;
                    if (waitTime < TimeSpan.Zero) waitTime = TimeSpan.Zero;
                    await Task.Delay(waitTime, _cts.Token);
                }
                catch (OperationCanceledException) when (_cts.Token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex.IsPlcCommunicationException())
                {
                    // TcpClient.Connected 不能可靠表示连接仍然可用。通讯异常后必须
                    // 丢弃整个 Plc 实例，避免继续复用半开连接或被阻塞的内部任务队列。
                    ResetClient();

                    _logger.LogWarning(ex,
                        "PLC {host} 连接失效，端口：{port}，Rack：{rack}，Slot：{slot}，将在 {delay} 后重连",
                        _context.Config.Host,
                        _context.Config.Port,
                        _context.Config.Rack,
                        _context.Config.Slot,
                        _reconnectDelay);

                    await Task.Delay(_reconnectDelay, _cts.Token);
                }
                catch (Exception ex)
                {
                    // 非通讯异常不销毁 PLC 连接，避免业务错误造成无意义的重连。
                    _logger.LogError(ex, "任务 {task} 循环异常", _context.Config.Name);
                    await Task.Delay(_reconnectDelay, _cts.Token);
                }
            }
        }
        catch (OperationCanceledException) when (_cts.Token.IsCancellationRequested)
        {
            // Token 被取消
            _logger.LogInformation("任务 {task} 循环已取消", _context.Config.Name);
        }
    }
}

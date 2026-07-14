using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using S7.DataLink.Core.Interfaces;
using S7.DataLink.Core.Interfaces.Internal;
using S7.DataLink.Core.Models;

namespace S7.DataLink.Core.Client;

/// <summary>
/// 数据调度器公共方法
/// </summary>
internal partial class DataSchedulerClient
{
    public string Name => _context.Config.Name;

    /// <summary>
    /// 当前触发器数量，仅向测试程序集公开。
    /// </summary>
    internal int TriggerCount => _context.TriggerCount;

    /// <inheritdoc />
    public void Start()
    {
        try
        {
            if (!_cts.Token.IsCancellationRequested)
            {
                // 任务已启动，直接跳过
                _logger.LogInformation("调度器 {scheduler} 已启动！", Name);
                return;
            }

            // 创建新的取消令牌
            _cts = new CancellationTokenSource();

            // 日志
            _logger.LogInformation("正在启动调度器 {scheduler} 。", Name);

            // 执行循环委托
            _task = Task.Run(ExecuteLoop, _cts.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "任务 {task} 启动异常", _context.Config.Name);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> StopAsync()
    {
        try
        {
            // 取消令牌并等待
            _cts.Cancel();

            _logger.LogInformation("准备取消调度器 {scheduler}。", Name);

            // 等待任务取消
            if (_task is { IsCompleted: false })
            {
                await _task;
            }

            _logger.LogInformation("调度 {scheduelr} 已被取消！", Name);

            // 关闭并释放 PLC 连接
            ResetClient();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "任务 {task} 停止异常", _context.Config.Name);

            return false;
        }
    }

    /// <inheritdoc />
    public void ScheduleJob(IDataJob job)
    {
        // 添加调度任务
        _context.AddDataJob((IDataJobClient)job);

        _logger.LogInformation("已将调度任务 {jobName} 添加至 {interval} ms 间隔触发。", job.Name, job.Interval.TotalMilliseconds);
    }


    /// <inheritdoc />
    public void RemoveJob(string jobName)
    {
        // 移除调度任务
        _context.RemoveDataJob(jobName);

        _logger.LogInformation("已移除调度任务 {jobName} 。", jobName);
    }

    /// <inheritdoc />
    public void AddWritePoint(DataPointModel point)
    {
        // 添加写入点
        _writeQueue.Enqueue(point);

        _logger.LogInformation("已添加写入点 {point} 。", point.ToString());
    }

    /// <inheritdoc />
    public bool HasScheduleJob(string jobName)
    {
        return _context.HasDataJob(jobName);
    }

    /// <inheritdoc />
    public bool TryGetScheduleJob(string jobName, [NotNullWhen(true)] out IDataJob? job)
    {
        if (_context.TryGetDataJob(jobName, out var original))
        {
            job = (IDataJob)original;
            return true;
        }

        job = null;
        return false;
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        _cts.Cancel();
        ResetClient();
        GC.SuppressFinalize(this);
    }
}

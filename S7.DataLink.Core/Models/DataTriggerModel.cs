using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using S7.DataLink.Core.Context;
using S7.DataLink.Core.Exceptions;
using S7.DataLink.Core.Interfaces.Internal;
using S7.Net;

namespace S7.DataLink.Core.Models;

/// <summary>
/// 数据触发器模型
/// </summary>
internal class DataTriggerModel
{
    /// <summary>
    /// 已被执行
    /// </summary>
    private bool _executed;

    /// <summary>
    /// 单次执行任务
    /// </summary>
    private readonly bool _isSignal;

    /// <summary>
    /// 执行间隔
    /// </summary>
    private readonly TimeSpan _interval;

    /// <summary>
    /// 调度任务集合
    /// </summary>
    private readonly Dictionary<string, IDataJobClient> _pollingJobs;

    /// <summary>
    /// 信号量锁
    /// </summary>
    private readonly SemaphoreSlim _semaphore;

    /// <summary>
    /// 下次执行时间
    /// </summary>
    private DateTime _nextExecutionTime;

    /// <summary>
    /// 日志
    /// </summary>
    private readonly ILogger<DataTriggerModel> _logger;

    public DataTriggerModel(TimeSpan interval, bool isSignal = false)
    {
        _interval = interval;
        _isSignal = isSignal;
        _pollingJobs = new Dictionary<string, IDataJobClient>();
        _semaphore = new SemaphoreSlim(1, 1);

        // 创建日志记录器
        _logger = LoggerContext.CreateLogger<DataTriggerModel>();
    }

    /// <summary>
    /// 是否为当前触发器
    /// </summary>
    /// <param name="interval">任务执行间隔</param>
    /// <returns></returns>
    public bool IsTrigger(TimeSpan interval) => interval.Equals(_interval);

    /// <summary>
    /// 是否包含调度任务
    /// </summary>
    /// <param name="jobName">调度任务名称</param>
    /// <returns></returns>
    public bool HasDataJob(string jobName)
    {
        _semaphore.Wait();

        try
        {
            return _pollingJobs.ContainsKey(jobName);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 可以被删除
    /// </summary>
    public bool CanRemove => _isSignal && _executed;

    /// <summary>
    /// 任务数量
    /// </summary>
    public int Count
    {
        get
        {
            _semaphore.Wait();

            try
            {
                return _pollingJobs.Count;
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    /// <summary>
    /// 尝试获取调度任务
    /// </summary>
    /// <param name="jobName">调度任务名称</param>
    /// <param name="job">调度任务</param>
    /// <returns></returns>
    public bool TryGetDataJob(string jobName, [NotNullWhen(true)] out IDataJobClient? job)
    {
        _semaphore.Wait();

        try
        {
            return _pollingJobs.TryGetValue(jobName, out job);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 获取当前调度任务快照。
    /// </summary>
    private KeyValuePair<string, IDataJobClient>[] GetDataJobsSnapshot()
    {
        _semaphore.Wait();

        try
        {
            return _pollingJobs.ToArray();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 添加调度任务
    /// </summary>
    /// <param name="job">调度任务</param>
    public void AddDataJob(IDataJobClient job)
    {
        // 等待信号量
        _semaphore.Wait();

        try
        {
            _pollingJobs[job.Name] = job;
        }
        finally
        {
            // 释放信号量
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 移除调度任务
    /// </summary>
    /// <param name="name">调度名称</param>
    public void RemoveDataJob(string name)
    {
        // 等待信号量
        _semaphore.Wait();

        try
        {
            // 移除任务
            _pollingJobs.Remove(name);
        }
        finally
        {
            // 释放信号量
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 执行委托
    /// </summary>
    /// <param name="plc">设备</param>
    /// <param name="jobTimeout">单个任务的执行超时时间</param>
    /// <param name="token">取消令牌</param>
    public async Task ExecuteAsync(Plc plc, TimeSpan jobTimeout, CancellationToken token)
    {
        // 判断是否需要执行
        if (DateTime.Now < _nextExecutionTime)
        {
            return;
        }

        // 同一触发器中的任务仍然顺序执行，避免并发访问同一个 PLC 连接。
        foreach (var job in GetDataJobsSnapshot())
        {
            try
            {
                await ExecuteJobAsync(plc, job.Value, jobTimeout, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex.IsPlcCommunicationException())
            {
                // 通讯异常必须交给调度器销毁当前连接并重新创建，不能在任务层吞掉。
                throw new PlcCommunicationException($"调度任务 “{job.Key}” 与 PLC 通讯异常。", ex);
            }
            catch (Exception ex)
            {
                // 普通任务异常只影响当前任务，后续任务仍然继续执行。
                _logger.LogError(ex, "执行触发时间 {interval} 任务异常，异常任务 {task}", _interval, job.Key);
            }
        }

        // 设置触发器已执行
        _executed = true;

        // 设置下次执行时间
        _nextExecutionTime = DateTime.Now.Add(_interval);
    }

    /// <summary>
    /// 在限定时间内执行单个轮询任务。
    /// </summary>
    private static async Task ExecuteJobAsync(Plc plc, IDataJobClient job, TimeSpan timeout,
        CancellationToken schedulerToken)
    {
        using var jobTokenSource = CancellationTokenSource.CreateLinkedTokenSource(schedulerToken);
        jobTokenSource.CancelAfter(timeout);

        try
        {
            var executionTask = job.ExecuteAsync(plc, jobTokenSource.Token);
            await executionTask.WaitAsync(timeout, schedulerToken);
        }
        catch (Exception ex) when (!schedulerToken.IsCancellationRequested &&
                                   (ex is TimeoutException ||
                                    ex is OperationCanceledException && jobTokenSource.IsCancellationRequested))
        {
            // WaitAsync 超时不会自动停止原任务。取消令牌并关闭连接可以解除
            // S7netplus 内部仍在等待的 NetworkStream 异步读写。
            jobTokenSource.Cancel();

            try
            {
                plc.Close();
            }
            catch
            {
                // 连接已经损坏时 Close 也可能失败，后续由调度器统一释放 Plc 实例。
            }

            throw new PlcCommunicationException($"调度任务 “{job.Name}” 执行超过 {timeout}。", ex);
        }
    }
}

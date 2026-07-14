using System.Diagnostics.CodeAnalysis;
using S7.DataLink.Core.Exceptions;
using S7.DataLink.Core.Interfaces.Internal;
using S7.DataLink.Core.Models;

namespace S7.DataLink.Core.Context;

/// <summary>
/// 数据调度器配置
/// </summary>
internal class DataSchedulerContext
{
    public DataSchedulerContext(DataSchedulerConfig config)
    {
        Config = config;
        _triggers = new List<DataTriggerModel>();
    }

    /// <summary>
    /// 调度器配置
    /// </summary>
    public DataSchedulerConfig Config { get; }

    /// <summary>
    /// 触发器列表
    /// </summary>
    private readonly List<DataTriggerModel> _triggers;

    /// <summary>
    /// 信号量
    /// </summary>
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <summary>
    /// 当前调度器中的触发器数量。
    /// <para>仅用于测试工程验证相同周期任务是否共享触发器。</para>
    /// </summary>
    internal int TriggerCount
    {
        get
        {
            _semaphore.Wait();

            try
            {
                return _triggers.Count;
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    /// <summary>
    /// 是否存在调度任务
    /// </summary>
    /// <param name="jobName">调度任务名称</param>
    /// <returns></returns>
    public bool HasDataJob(string jobName)
    {
        _semaphore.Wait();

        try
        {
            return _triggers.Any(x => x.HasDataJob(jobName));
        }
        finally
        {
            _semaphore.Release();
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
            // 循环所有的触发器
            foreach (var trigger in _triggers)
            {
                if (trigger.TryGetDataJob(jobName, out job)) return true;
            }

            job = null;
            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 获取当前触发器快照。
    /// </summary>
    public DataTriggerModel[] GetTriggersSnapshot()
    {
        _semaphore.Wait();

        try
        {
            return _triggers.ToArray();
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
    /// <returns></returns>
    public void AddDataJob(IDataJobClient job)
    {
        // 等待信号量
        _semaphore.Wait();

        try
        {
            // 任务名称在当前调度器内必须唯一，不区分任务周期和是否为单次任务。
            if (_triggers.Any(x => x.HasDataJob(job.Name)))
                throw new DataLinkException($"调度器 “{Config.Name}” 中已存在任务 “{job.Name}”。");

            // 为任务设置调度器名称
            job.SetSchedulerName(Config.Name);

            // 查看是否为单次任务
            DataTriggerModel? trigger;
            if (job.IsSignal)
            {
                // 单独创建触发器并添加执行
                trigger = new DataTriggerModel(job.Interval, true);
                trigger.AddDataJob(job);
                _triggers.Add(trigger);
                return;
            }

            // 查询任务所在触发器
            trigger = _triggers.FirstOrDefault(x => x.IsTrigger(job.Interval));
            if (trigger == null)
            {
                // 创建新的触发器
                trigger = new DataTriggerModel(job.Interval);
                trigger.AddDataJob(job);
                _triggers.Add(trigger);
                return;
            }

            // 单独添加任务
            trigger.AddDataJob(job);
        }
        finally
        {
            // 释放资源
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 移除调度任务
    /// </summary>
    /// <param name="jobName">调度任务名称</param>
    public void RemoveDataJob(string jobName)
    {
        // 等待信号量
        _semaphore.Wait();

        try
        {
            // 通过调度任务名称查找触发器
            var trigger = _triggers.FirstOrDefault(x => x.HasDataJob(jobName));
            if (trigger == null) return;

            // 移除任务
            trigger.RemoveDataJob(jobName);

            // 移除任务列表为空的 触发器
            if (trigger.Count == 0) _triggers.Remove(trigger);
        }
        finally
        {
            // 释放资源
            _semaphore.Release();
        }
    }

    /// <summary>
    /// 移除单次调度任务
    /// </summary>
    public void RemoveSignalTrigger()
    {
        // 等待信号量
        _semaphore.Wait();

        try
        {
            // 移除触发器
            _triggers.RemoveAll(x => x.CanRemove);
        }
        finally
        {
            // 释放资源
            _semaphore.Release();
        }
    }
}

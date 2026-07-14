using System.Diagnostics.CodeAnalysis;
using S7.DataLink.Core.Exceptions;
using S7.DataLink.Core.Interfaces;
using S7.DataLink.Core.Interfaces.Internal;

namespace S7.DataLink.Core;

/// <summary>
/// 数据调度管理器 
/// </summary>
/// <inheritdoc cref="IDataSchedulerManager"/>
public class DataSchedulerManager : IDataSchedulerManager
{
    private readonly object _syncRoot = new();

    private readonly Dictionary<string, IDataSchedulerClient> _schedulers = new();

    private readonly HashSet<string> _removingSchedulers = new();

    /// <inheritdoc />
    public IDataScheduler GetScheduler(string name)
    {
        lock (_syncRoot)
        {
            return _schedulers[name];
        }
    }

    /// <inheritdoc />
    public bool TryGetScheduler(string name, [NotNullWhen(true)] out IDataScheduler? scheduler)
    {
        lock (_syncRoot)
        {
            if (_schedulers.TryGetValue(name, out var original))
            {
                scheduler = original;
                return true;
            }

            scheduler = null;
            return false;
        }
    }

    /// <inheritdoc />
    public bool HasScheduler(string name)
    {
        lock (_syncRoot)
        {
            return _schedulers.ContainsKey(name);
        }
    }

    /// <inheritdoc />
    public IDataScheduler AddScheduler(DataSchedulerConfig config)
    {
        // 创建调度器
        var client = config.Build();

        lock (_syncRoot)
        {
            if (_schedulers.ContainsKey(config.Name) || _removingSchedulers.Contains(config.Name))
            {
                client.Dispose();
                throw new DataLinkException($"调度器名称 “{config.Name}” 已存在或正在移除。");
            }

            // 先占用调度器名称，启动失败时再从集合回滚。
            _schedulers.Add(config.Name, client);

            try
            {
                client.Start();
            }
            catch
            {
                _schedulers.Remove(config.Name);
                client.Dispose();
                throw;
            }
        }

        return client;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveSchedulerAsync(string name)
    {
        IDataSchedulerClient client;

        lock (_syncRoot)
        {
            // 在停止前从查询集合移除，同时保留名称，防止旧连接停止前创建同名调度器。
            if (!_schedulers.Remove(name, out var original)) return true;

            client = original;
            _removingSchedulers.Add(name);
        }

        try
        {
            return await client.StopAsync();
        }
        finally
        {
            try
            {
                client.Dispose();
            }
            finally
            {
                lock (_syncRoot)
                {
                    _removingSchedulers.Remove(name);
                }
            }
        }
    }
}

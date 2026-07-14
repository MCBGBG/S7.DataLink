using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using S7.DataLink.Core.Interfaces;

namespace S7.DataLink.Core.Context;

/// <summary>
/// 调度任务上下文
/// </summary>
public class PollingJobContext : IPollingJobContext
{
    /// <summary>
    /// 字段数据
    /// </summary>
    private readonly ConcurrentDictionary<string, object> _jobDataMap = new();

    internal PollingJobContext(string name)
    {
        SchedulerName = string.Empty;
        Name = name;
        IsSignal = false;
        Interval = TimeSpan.FromSeconds(1);
    }

    /// <inheritdoc />
    public string SchedulerName { get; set; }

    /// <inheritdoc />
    public bool IsSignal { get; internal set; }

    /// <inheritdoc />
    public TimeSpan Interval { get; internal set; }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public void AddOrUpdateField(string key, object value)
    {
        _jobDataMap.AddOrUpdate(key, value, (_, _) => value);
    }

    /// <inheritdoc />
    public void RemoveField(string key)
    {
        _jobDataMap.Remove(key, out _);
    }

    /// <inheritdoc />
    public T? GetValue<T>(string key)
    {
        if (_jobDataMap.TryGetValue(key, out var value))
        {
            return (T)value;
        }

        return default;
    }

    private object? GetValue(string key)
    {
        return _jobDataMap.GetValueOrDefault(key);
    }

    /// <inheritdoc />
    public string? GetString(string key)
    {
        if (_jobDataMap.TryGetValue(key, out var value))
        {
            return (string)value;
        }

        return null;
    }

    /// <inheritdoc />
    public bool GetBoolean(string key)
    {
        return Convert.ToBoolean(GetValue(key));
    }

    /// <inheritdoc />
    public short GetInt16(string key)
    {
        return Convert.ToInt16(GetValue(key));
    }

    /// <inheritdoc />
    public int GetInt32(string key)
    {
        return Convert.ToInt32(GetValue(key));
    }

    /// <inheritdoc />
    public long GetInt64(string key)
    {
        return Convert.ToInt64(GetValue(key));
    }

    /// <inheritdoc />
    public ushort GetUInt16(string key)
    {
        return Convert.ToUInt16(GetValue(key));
    }

    /// <inheritdoc />
    public uint GetUInt32(string key)
    {
        return Convert.ToUInt32(GetValue(key));
    }

    /// <inheritdoc />
    public ulong GetUInt64(string key)
    {
        return Convert.ToUInt64(GetValue(key));
    }

    /// <inheritdoc />
    public float GetSingle(string key)
    {
        return Convert.ToSingle(GetValue(key));
    }

    /// <inheritdoc />
    public double GetDouble(string key)
    {
        return Convert.ToDouble(GetValue(key));
    }

    /// <inheritdoc />
    public decimal GetDecimal(string key)
    {
        return Convert.ToDecimal(GetValue(key));
    }

    /// <inheritdoc />
    public DateTime GetDateTime(string key)
    {
        return Convert.ToDateTime(GetValue(key));
    }

    /// <inheritdoc />
    public TimeSpan GetTimeSpan(string key)
    {
        return GetValue<TimeSpan>(key);
    }

    /// <summary>
    /// 获取枚举器
    /// </summary>
    /// <returns></returns>
    public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
    {
        return _jobDataMap.GetEnumerator();
    }

    /// <summary>
    /// 获取枚举器
    /// </summary>
    /// <returns></returns>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    /// 获取键值对数量
    /// </summary>
    public int Count => _jobDataMap.Count;

    /// <summary>
    /// 是否包含键
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    public bool ContainsKey(string key)
    {
        return _jobDataMap.ContainsKey(key);
    }

    /// <summary>
    /// 尝试获取值
    /// </summary>
    /// <param name="key">键</param>
    /// <param name="value">值</param>
    public bool TryGetValue(string key, [MaybeNullWhen(false)] out object value)
    {
        return _jobDataMap.TryGetValue(key, out value);
    }

    /// <summary>
    /// 获取值
    /// </summary>
    /// <param name="key">键</param>
    public object this[string key] => _jobDataMap[key];

    /// <summary>
    /// 获取键集合
    /// </summary>
    public IEnumerable<string> Keys => _jobDataMap.Keys;

    /// <summary>
    /// 获取值集合
    /// </summary>
    public IEnumerable<object> Values => _jobDataMap.Values;
}

namespace S7.DataLink.Core.Interfaces;

/// <summary>
/// 调度任务上下文
/// </summary>
public interface IPollingJobContext : IReadOnlyDictionary<string, object>
{
    /// <summary>
    /// 调度器名称
    /// </summary>
    string SchedulerName { get; set; }

    /// <summary>
    /// 单次任务
    /// </summary>
    bool IsSignal { get; }

    /// <summary>
    /// 执行间隔
    /// </summary>
    TimeSpan Interval { get; }

    /// <summary>
    /// 调度名称
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 添加字段
    /// </summary>
    /// <param name="key">键</param>
    /// <param name="value">值</param>
    void AddOrUpdateField(string key, object value);

    /// <summary>
    /// 移除字段
    /// </summary>
    /// <param name="key">键</param>
    void RemoveField(string key);

    /// <summary>
    /// 获取字段值
    /// </summary>
    /// <param name="key">键</param>
    /// <typeparam name="T">值类型</typeparam>
    /// <returns></returns>
    T? GetValue<T>(string key);

    /// <summary>
    /// 获取字符串值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    string? GetString(string key);

    /// <summary>
    /// 获取布尔值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    bool GetBoolean(string key);

    /// <summary>
    /// 获取短整值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    short GetInt16(string key);

    /// <summary>
    /// 获取整值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    int GetInt32(string key);

    /// <summary>
    /// 获取长整值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    long GetInt64(string key);

    /// <summary>
    /// 获取无符号短整值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    ushort GetUInt16(string key);

    /// <summary>
    /// 获取无符号整值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    uint GetUInt32(string key);

    /// <summary>
    /// 获取无符号长整值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    ulong GetUInt64(string key);

    /// <summary>
    /// 获取单精度浮点值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    float GetSingle(string key);

    /// <summary>
    /// 获取双精度浮点值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    double GetDouble(string key);

    /// <summary>
    /// 获取高精度浮点值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    decimal GetDecimal(string key);

    /// <summary>
    /// 获取日期时间值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    DateTime GetDateTime(string key);

    /// <summary>
    /// 获取时间间隔值
    /// </summary>
    /// <param name="key">键</param>
    /// <returns></returns>
    TimeSpan GetTimeSpan(string key);
}

using S7.DataLink.Core.Client;
using S7.DataLink.Core.Const;
using S7.DataLink.Core.Context;
using S7.DataLink.Core.Interfaces;

namespace S7.DataLink.Core;

/// <summary>
/// 任务调度构建器
/// </summary>
public class DataJobBuilder
{
    private readonly PollingJobContext _context;

    private readonly Type _jobType;

    private DataJobBuilder(string name, Type jobType)
    {
        _context = new PollingJobContext(name);
        _jobType = jobType;
    }

    /// <summary>
    /// 创建任务调度
    /// </summary>
    /// <returns></returns>
    public static DataJobBuilder Create<T>(string name) where T : IPollingJob
    {
        var builder = new DataJobBuilder(name, typeof(T));
        return builder;
    }

    /// <summary>
    /// 设置执行周期
    /// </summary>
    /// <param name="interval">执行周期</param>
    /// <returns></returns>
    public DataJobBuilder WithInterval(int interval)
    {
        if (interval < DataBaseConst.MinCycle) interval = DataBaseConst.MinCycle;
        _context.Interval = TimeSpan.FromMilliseconds(interval);
        return this;
    }

    /// <summary>
    /// 设置执行周期
    /// </summary>
    /// <param name="interval">执行周期</param>
    /// <returns></returns>
    public DataJobBuilder WithInterval(TimeSpan interval)
    {
        if (interval.TotalMilliseconds <= DataBaseConst.MinCycle)
            interval = TimeSpan.FromMilliseconds(DataBaseConst.MinCycle);
        _context.Interval = interval;
        return this;
    }

    /// <summary>
    /// 设置为单次执行任务
    /// </summary>
    /// <returns></returns>
    public DataJobBuilder IsSignal()
    {
        _context.IsSignal = true;
        return this;
    }

    /// <summary>
    /// 添加数据
    /// </summary>
    /// <param name="key">键</param>
    /// <param name="value">值</param>
    /// <returns></returns>
    public DataJobBuilder UseData(string key, object value)
    {
        _context.AddOrUpdateField(key, value);
        return this;
    }

    /// <summary>
    /// 添加数据
    /// </summary>
    /// <param name="values">键值</param>
    /// <returns></returns>
    public DataJobBuilder UseData(Dictionary<string, object> values)
    {
        foreach (var val in values)
        {
            _context.AddOrUpdateField(val.Key, val.Value);
        }

        return this;
    }

    /// <summary>
    /// 添加数据
    /// </summary>
    /// <param name="obj">对象</param>
    /// <typeparam name="T">对象类型</typeparam>
    /// <returns></returns>
    public DataJobBuilder UseData<T>(T obj) where T : class
    {
        // 获取 Person 类型
        var personType = typeof(T);

        // 通过反射获取 Name 字段值
        var properties = personType.GetProperties();

        foreach (var property in properties)
        {
            _context.AddOrUpdateField(property.Name, property.GetValue(obj) ?? "");
        }

        return this;
    }

    /// <summary>
    /// 构建任务调度
    /// </summary>
    /// <returns></returns>
    public IDataJob Build()
    {
        return new DataJobClient(_context, _jobType);
    }
}

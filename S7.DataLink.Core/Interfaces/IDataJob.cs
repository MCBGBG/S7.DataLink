namespace S7.DataLink.Core.Interfaces;

/// <summary>
/// 任务调度接口
/// </summary>
public interface IDataJob
{
    /// <summary>
    /// 任务名称
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 单次任务
    /// </summary>
    bool IsSignal { get; }

    /// <summary>
    /// 执行间隔
    /// </summary>
    TimeSpan Interval { get; }

    /// <summary>
    /// 添加数据
    /// </summary>
    /// <param name="fieldName">字段名称</param>
    /// <param name="fieldValue">字段值</param>
    void AddData(string fieldName, object fieldValue);
}
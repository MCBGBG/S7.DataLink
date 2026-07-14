using S7.DataLink.Core.Models;

namespace S7.DataLink.Test.Models;

public interface IPluginService
{
    /// <summary>
    /// 开始任务
    /// </summary>
    /// <param name="schedulerName">调度器名称</param>
    /// <param name="jobName">任务名称</param>
    public void StartTask(string schedulerName, string jobName);

    /// <summary>
    /// 移除任务
    /// </summary>
    /// <param name="schedulerName">调度器名称</param>
    /// <param name="jobName">任务名称</param>
    public void RemoveTask(string schedulerName, string jobName);

    /// <summary>
    /// 写入点
    /// </summary>
    /// <param name="schedulerName">调度器名称</param>
    /// <param name="point">点</param>
    public void WritePoint(string schedulerName, DataPointModel point);

    /// <summary>
    /// 任务是否存在
    /// </summary>
    /// <param name="schedulerName">调度器名称</param>
    /// <param name="jobName">任务名称</param>
    public bool HasJob(string schedulerName, string jobName);

    /// <summary>
    /// 添加任务数据
    /// </summary>
    /// <param name="schedulerName">调度器名称</param>
    /// <param name="jobName">任务名称</param>
    /// <param name="fieldName">字段名称</param>
    /// <param name="fieldValue">字段值</param>
    public void AddJobData(string schedulerName, string jobName, string fieldName, object fieldValue);
}
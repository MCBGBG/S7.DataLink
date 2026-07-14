using Microsoft.Extensions.Logging;
using S7.DataLink.Core.Exceptions;

namespace S7.DataLink.Core.Context;

/// <summary>
/// 日志上下文
/// </summary>
public static class LoggerContext
{
    private static ILoggerFactory? _loggerFactory;

    /// <summary>
    /// 使用日志工厂
    /// </summary>
    /// <param name="factory">日志工厂</param>
    public static void UseLoggerFactory(ILoggerFactory factory)
    {
        _loggerFactory = factory;
    }

    /// <summary>
    /// 创建Logger
    /// </summary>
    /// <typeparam name="T">类</typeparam>
    /// <returns></returns>
    public static ILogger<T> CreateLogger<T>() =>
        _loggerFactory?.CreateLogger<T>() ?? throw new DataLinkException("未设置LoggerFactory");

    /// <summary>
    /// 创建Logger
    /// </summary>
    /// <param name="category">名称</param>
    /// <returns></returns>
    public static ILogger CreateLogger(string category) =>
        _loggerFactory?.CreateLogger(category) ?? throw new DataLinkException("未设置LoggerFactory");
}
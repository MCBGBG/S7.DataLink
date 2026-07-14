using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using S7.DataLink.Core.Context;
using S7.DataLink.Core.Exceptions;
using S7.DataLink.Core.Interfaces;

namespace S7.DataLink.Core;

/// <summary>
/// 服务控制器扩展
/// </summary>
public static class ServiceCollectionExtensions
{
    private static IServiceProvider? _serviceProvider;

    /// <summary>
    /// 添加S7数据链路
    /// </summary>
    /// <param name="service">服务控制器</param>
    /// <returns></returns>
    public static IServiceCollection AddS7DataLink(this IServiceCollection service)
    {
        // 注册调度器管理器
        service.AddSingleton<IDataSchedulerManager, DataSchedulerManager>();

        return service;
    }

    /// <summary>
    /// 使用S7数据链路
    /// </summary>
    /// <param name="app">应用构建器</param>
    /// <returns></returns>
    public static IApplicationBuilder UseS7DataLink(this IApplicationBuilder app)
    {
        // 缓存 Service
        _serviceProvider = app.ApplicationServices;

        // 添加调度器管理器
        var factory = _serviceProvider.GetService<ILoggerFactory>();

        // 判断服务是否注册, 否则自己创建一个工厂
        LoggerContext.UseLoggerFactory(factory ?? LoggerFactory.Create(builder => builder.AddConsole()));

        return app;
    }

    /// <summary>
    /// 获取服务
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    internal static IPollingJob GetPolingJobService(Type jobType)
    {
        if (_serviceProvider == null)
            return (IPollingJob?)Activator.CreateInstance(jobType) ?? throw new DataLinkException("创建调度任务实例失败！");
        var service = _serviceProvider.GetService(jobType);
        if (service == null)
            return (IPollingJob?)Activator.CreateInstance(jobType) ?? throw new DataLinkException("创建调度任务实例失败！");
        return (IPollingJob)service;
    }
}
using Microsoft.Extensions.DependencyInjection;
using S7.DataLink.Plugin.CollectTask;
using S7.DataLink.Plugin.Service;

namespace S7.DataLink.Plugin;

public static class PluginRegister
{
    public static void Register(IServiceCollection service)
    {
        // 注册Job
        service.AddTransient<TemplateTask>();


        // 服务注册
        service.AddTransient<DefaultService>();
    }
}
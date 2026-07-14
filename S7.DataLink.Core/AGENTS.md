# S7.DataLink.Core

## 项目定位

`S7.DataLink.Core` 是一个面向西门子 S7 PLC 的 .NET 类库（目标框架 `net6.0`），基于 `S7netplus` 提供进程内的轮询调度能力。它负责 PLC 连接复用、周期触发、单次任务、异步写入队列和日志接入；实际采集或控制逻辑由使用方实现 `IPollingJob`。

这是 NuGet 包工程，不是可直接运行的应用程序。包元数据和依赖见 `S7.DataLink.Core.csproj`；当前包版本为 `1.0.3`。

## 主要依赖

- `S7netplus`：PLC 通讯与 `Plc` 实例。
- `Microsoft.Extensions.DependencyInjection`：任务实例从 DI 容器解析。
- `Microsoft.Extensions.Logging`：调度器、触发器和写入失败日志。
- `Microsoft.AspNetCore.Http.Abstractions`：为 `IApplicationBuilder` 扩展提供类型。

## 关键组件与职责

| 位置 | 职责 |
| --- | --- |
| `DataSchedulerManager` | 按名称创建、查询和移除多个 PLC 调度器，并同步管理名称注册与异步停止生命周期。 |
| `DataSchedulerConfig` | 配置 PLC 主机、CPU 类型、端口、Rack/Slot、主循环周期以及连接、任务和重连超时。 |
| `Client/DataSchedulerClient` | 维护当前 `Plc` 连接，执行调度循环；通讯失败时释放旧实例并创建新连接。 |
| `Context/DataSchedulerContext` | 管理触发器；相同 `Interval` 的常规任务共享一个触发器。 |
| `Models/DataTriggerModel` | 判断触发时间并串行执行该间隔下的任务；单次任务执行后可移除。 |
| `DataJobBuilder` / `Client/DataJobClient` | 构造任务参数、周期、单次标记，并将 `PollingJobContext` 传递给 `IPollingJob`。 |
| `Context/PollingJobContext` | 保存任务元数据和参数字典，并提供 `GetInt32()` 等类型读取方法。 |
| `IPollingJob` | 使用方实现 `ExecuteAsync(Plc, IPollingJobContext, CancellationToken)`，每次执行时直接读取上下文参数。 |
| `Models/DataPointModel` | 表示待写入 PLC 的点位，支持例如 `DB1.0.0` 的地址格式。 |
| `ServiceCollectionExtensions` | `AddS7DataLink()` 注册管理器，`UseS7DataLink()` 初始化日志工厂和服务提供器。 |

## 运行流程

1. 应用调用 `AddS7DataLink()` 和 `UseS7DataLink()`，以注册管理器并初始化 `LoggerContext`。
2. 使用 `IDataSchedulerManager.AddScheduler(new DataSchedulerConfig(...))` 创建调度器；创建时即启动后台循环。
3. 使用 `DataJobBuilder.Create<TJob>()` 配置任务名称、间隔、单次执行标记及任务参数；参数直接保存在 `PollingJobContext` 中，再调用 `scheduler.ScheduleJob(job)`。
4. `DataSchedulerClient` 每个 `RunCycle` 检查 PLC 连接并遍历触发器；已到期的触发器依次调用 `IPollingJob.ExecuteAsync()`，并传入完整的 `IPollingJobContext`。
5. `scheduler.AddWritePoint()` 将写请求加入线程安全队列；主循环随后调用 `Plc.WriteAsync()` 写入。
6. 每个轮询任务受 `JobTimeout` 限制；超时或 PLC 通讯异常会向调度器传播。
7. 调度器收到通讯异常后会关闭并释放当前 `Plc`，等待 `ReconnectDelay` 后创建全新实例重连。

## 约束与维护注意事项

- `DataBaseConst.MinCycle` 为 100ms。`DataSchedulerConfig` 的带周期构造函数和 `DataJobBuilder.WithInterval(TimeSpan)` 会应用该下限。
- PLC 连接、任务和重连等待默认分别为 10 秒、30 秒和 30 秒，可通过 `ConnectTimeout`、`JobTimeout`、`ReconnectDelay` 调整，配置值在构建调度器时校验。
- 任务实例由根 `IServiceProvider` 解析；不要将轮询任务注册为 scoped 服务，否则其生命周期无法在调度器中正确释放。
- 同一触发器中的任务是串行 `await` 执行的。一个任务耗时过长会拖慢同一间隔的其他任务及主循环。
- `IPollingJob.ExecuteAsync()` 必须将收到的 `CancellationToken` 传递给每次 PLC 异步读写，否则任务超时时无法及时终止底层请求。
- `TcpClient.Connected` 不能证明连接实时可用；通讯异常后必须重建整个 `Plc` 实例，不能继续复用旧连接。
- 任务参数属于 `IPollingJobContext`；在 `ExecuteAsync()` 中通过 `GetValue<T>()`、`GetInt32()` 等方法直接读取，不存在单独的配置变更生命周期。
- `DataPointModel` 的区域前缀为 `DB`、`CT`、`IN`、`OT`、`ME`、`TM`；地址格式校验和映射在该模型中实现。
- 任务名称在所属调度器内唯一，不同 PLC 调度器可以复用同一任务名；重复添加会抛出 `DataLinkException`。
- 调度器管理集合使用短时 `lock` 保证同步操作一致；异步停止在锁外执行，停止期间名称保留在移除集合中，不能创建同名调度器。
- 触发器列表和触发器内的任务字典均由信号量保护；执行前使用数组快照，避免添加或移除任务时触发集合枚举异常。快照建立后被移除的任务最多可能再执行一次。
- 写入发生通讯异常时结果可能处于未知状态，当前实现不会自动重试该点位，以避免重复执行脉冲或控制命令。

## 构建与测试

核心项目可使用 `dotnet build` 构建；完整联调时应在上级目录构建 `S7.DataLink.sln`，以同时验证 `S7.DataLink.Plugin` 和 `S7.DataLink.Test` 对公开接口的调用。

核心仓库内没有独立的自动化测试工程。后续至少应添加覆盖任务参数读取、任务调度、单次任务移除、写入队列和异常重试策略的测试。

# S7.DataLink.Test 测试场景

启动测试站点后打开 Swagger（开发配置默认地址为 `http://localhost:5000/swagger/index.html`）。

## PLC 读取与异常场景

以下接口使用固定测试配置：`127.0.0.1:102`、`S71200`、Rack `0`、Slot `0`。启动接口返回 `202 Accepted`；用对应状态接口轮询，直到
`state` 为 `passed`、`failed` 或 `stopped`。同一场景运行期间再次启动会返回 `409 Conflict`。

| 场景        | 启动接口                                         | 通过条件                                                                                     |
|-----------|----------------------------------------------|------------------------------------------------------------------------------------------|
| 正常读取      | `POST /plc-tests/normal-read/start`          | `lastReadValue` 有值，`normal_read_count` 大于零。                                              |
| 相同触发器     | `POST /plc-tests/shared-trigger/start`       | `triggerCount` 为 `1`，且 `shared-first_read_count`、`shared-second_read_count` 均大于零。        |
| 长任务超时     | `POST /plc-tests/long-running-timeout/start` | 约 30 秒出现 `long_task_cancelled`，之后出现 `long_probe_recovered_after_cancellation`。           |
| Socket 重连 | `POST /plc-tests/socket-reconnect/start`     | 出现一次 `socket_exception_injected`，随后出现 `recovery_probe_succeeded_after_socket_exception`。 |
| 延迟写入      | `POST /plc-tests/delayed-write/start`        | 首次读取 10 秒后出现 `write_queued`，随后 `written_value_observed` 出现。                              |

所有场景的状态查询接口为 `GET /plc-tests/{scenario}/status`。`scenario` 分别为 `normal-read`、`shared-trigger`、
`long-running-timeout`、`socket-reconnect` 或 `delayed-write`。

每个场景通过后会自动停止并释放调度器。若需提前结束，请调用 `POST /plc-tests/{scenario}/stop`；调用
`POST /plc-tests/stop-all` 可停止所有运行中的 PLC 测试。

> 注意：延迟写入场景会在首次成功读取 `DB1.4`（REAL）十秒后，向该点位实际写入 `123.456F`，只应连接到专用测试 PLC。

## 无 PLC 场景

`GET /test-scenarios/core-contracts` 会创建唯一名称的调度器，验证以下契约，然后自动停止并移除该调度器：

- 调度器可查询；
- `WithInterval(int)` 和 `WithInterval(TimeSpan)` 均会将过小周期限制为 100 ms；
- 周期任务、单次任务、任务参数更新和任务移除可用；
- 重复任务名及重复调度器名会被拒绝；
- 移除不存在任务不会影响仍在调度的任务。

请求成功时响应中的 `passed` 应为 `true`，`checks` 中每一项均为 `true`。该接口只短暂发起后台 PLC 连接，不等待连接完成，因此没有
PLC 时同样可以执行。

`GET /test-scenarios/data-point-addresses` 验证 `DB1.2.3`、`IN5.8` 等地址的解析、格式化和非法地址拒绝行为。期望同样是
`passed: true`。

## 真实 PLC 联调场景

先将 [GatherController.cs](/D:/S7.DataLink/S7.DataLink.Test/Controllers/GatherController.cs) 中的 PLC 地址替换为测试
PLC，再按以下顺序在 Swagger 调用：

1. `GET /Gather/start-test`：建立 `Scheduler1` 并添加 200 ms 周期读取任务；日志应持续打印 `field1` 和 DB1 的 Real 值。
2. `GET /Gather/add-job`：添加第二个 500 ms 任务；用返回的日志确认两个任务都在执行。
3. `GET /Gather/add-job-data?jobName=<任务名>`：追加 `field2`，日志应显示转换后的整数值。
4. `GET /Gather/write-point`：向 `DB1.0` 写入随机 `float`；在 PLC 侧验证该点位变化。
5. `GET /Gather/remove-job?jobName=<任务名>`：随后 `GET /Gather/has-job?jobName=<任务名>` 应返回 `false`。
6. `GET /Gather/stop`：停止并释放调度器；之后 `GET /Gather/has-job` 应不再找到调度器。

还可在运行中断开 PLC 网络，再恢复连接，观察日志中的“连接失效”和后续“连接成功”，以验证连接重建和重连等待行为。

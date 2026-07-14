using Microsoft.AspNetCore.Mvc;
using S7.DataLink.Core;
using S7.DataLink.Core.Exceptions;
using S7.DataLink.Core.Models;
using S7.DataLink.Test.PollingJobs;

namespace S7.DataLink.Test.Controllers;

/// <summary>
/// 不需要 PLC 的核心契约测试场景。
/// </summary>
[ApiController]
[Route("test-scenarios")]
public class TestScenariosController : ControllerBase
{
    private readonly IDataSchedulerManager _schedulerManager;

    public TestScenariosController(IDataSchedulerManager schedulerManager)
    {
        _schedulerManager = schedulerManager;
    }

    /// <summary>
    /// 验证调度器、任务构建、重复名称和清理生命周期。
    /// <para>本场景不等待 PLC 建立连接，因此可在没有 PLC 的环境中运行。</para>
    /// </summary>
    [HttpGet("core-contracts")]
    public async Task<ActionResult<ScenarioResult>> VerifyCoreContracts()
    {
        var schedulerName = $"scenario-{Guid.NewGuid():N}";
        var checks = new Dictionary<string, bool>();

        try
        {
            var scheduler = _schedulerManager.AddScheduler(
                new DataSchedulerConfig(schedulerName, "127.0.0.1", TimeSpan.FromMilliseconds(1))
                {
                    ConnectTimeout = TimeSpan.FromSeconds(1),
                    ReconnectDelay = TimeSpan.Zero
                });

            checks.Add("scheduler_can_be_found", _schedulerManager.HasScheduler(schedulerName));

            var periodicJob = DataJobBuilder.Create<DefaultJob>("periodic-job")
                .WithInterval(1)
                .UseData("field1", 1)
                .Build();
            scheduler.ScheduleJob(periodicJob);

            checks.Add("integer_interval_is_limited_to_100ms",
                periodicJob.Interval == TimeSpan.FromMilliseconds(100));
            checks.Add("periodic_job_can_be_found", scheduler.HasScheduleJob(periodicJob.Name));

            periodicJob.AddData("field2", "2");
            checks.Add("job_data_can_be_updated",
                scheduler.TryGetScheduleJob(periodicJob.Name, out var updatedJob) &&
                ReferenceEquals(periodicJob, updatedJob));

            var singleJob = DataJobBuilder.Create<DefaultJob>("single-job")
                .WithInterval(TimeSpan.FromMilliseconds(1))
                .IsSignal()
                .Build();
            scheduler.ScheduleJob(singleJob);
            checks.Add("single_job_is_marked_and_scheduled",
                singleJob.IsSignal && scheduler.HasScheduleJob(singleJob.Name));

            checks.Add("duplicate_job_name_is_rejected", IsDuplicateJobRejected(scheduler));
            checks.Add("duplicate_scheduler_name_is_rejected", IsDuplicateSchedulerRejected(schedulerName));

            scheduler.RemoveJob(periodicJob.Name);
            scheduler.RemoveJob("missing-job");
            checks.Add("job_removal_is_idempotent",
                !scheduler.HasScheduleJob(periodicJob.Name) && scheduler.HasScheduleJob(singleJob.Name));

            return Ok(new ScenarioResult("core-contracts", checks, checks.Values.All(value => value)));
        }
        finally
        {
            await _schedulerManager.RemoveSchedulerAsync(schedulerName);
        }
    }

    /// <summary>
    /// 验证支持的 PLC 地址解析及非法地址拒绝行为。
    /// </summary>
    [HttpGet("data-point-addresses")]
    public ActionResult<ScenarioResult> VerifyDataPointAddresses()
    {
        var dataBlock = new DataPointModel("DB1.2.3", true);
        var input = new DataPointModel("IN5.8", 12);

        var checks = new Dictionary<string, bool>
        {
            ["data_block_address_is_parsed"] = dataBlock.AreaNumber == 1 && dataBlock.StartByte == 2 &&
                                               dataBlock.BitOffset == 3,
            ["input_address_defaults_to_bit_zero_when_displayed"] = input.BitOffset == -1 &&
                                                                      input.ToString() == "IN5.8.0:[12]",
            ["invalid_area_is_rejected"] = IsInvalidAddress("XX1.0"),
            ["invalid_start_byte_is_rejected"] = IsInvalidAddress("DB1.invalid"),
            ["invalid_bit_offset_is_rejected"] = IsInvalidAddress("DB1.0.invalid")
        };

        return Ok(new ScenarioResult("data-point-addresses", checks, checks.Values.All(value => value)));
    }

    private static bool IsDuplicateJobRejected(S7.DataLink.Core.Interfaces.IDataScheduler scheduler)
    {
        try
        {
            scheduler.ScheduleJob(DataJobBuilder.Create<DefaultJob>("single-job").Build());
            return false;
        }
        catch (DataLinkException)
        {
            return true;
        }
    }

    private bool IsDuplicateSchedulerRejected(string schedulerName)
    {
        try
        {
            _schedulerManager.AddScheduler(new DataSchedulerConfig(schedulerName, "127.0.0.1"));
            return false;
        }
        catch (DataLinkException)
        {
            return true;
        }
    }

    private static bool IsInvalidAddress(string address)
    {
        try
        {
            _ = new DataPointModel(address, 0);
            return false;
        }
        catch (DataLinkException)
        {
            return true;
        }
    }
}

public record ScenarioResult(string Scenario, IReadOnlyDictionary<string, bool> Checks, bool Passed);

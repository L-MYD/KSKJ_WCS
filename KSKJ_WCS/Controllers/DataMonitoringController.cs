using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WCS_Common.Helper;
using WCS_IServices;
using WCS_Models.LoginViewModel;
using WCS_Models.SqlModel;
using WCS_Models.WCSModel;

namespace WCS_Api.Controllers
{
    /// <summary>
    /// nan_T 2026-09-09：数据监控控制器（参考 DTcms.Core 控制器的瘦身写法）。
    /// 控制器只负责接收查询参数、调用服务、返回分页数据；
    /// 查询过程中的异常由 Service 抛出 <see cref="WCS_Common.Helper.ResponseException"/>，
    /// 经 GlobalExceptionFilter 统一转换为错误响应。
    /// 查询类接口成功时直接返回分页数据（与 DTcms 列表接口风格一致）。
    /// </summary>
    //[ApiController]
    [Route("api/Data")]
    public class DataMonitoringController : ControllerBase
    {
        /// <summary>nan_T 2026-09-09：数据监控服务（面向接口调用）</summary>
        private readonly IDataMonitoringService _dataMonitoringService;

        /// <summary>nan_T 2026-12-14：前端监控数据服务（仪表盘/实时监控/日志/重发表）</summary>
        private readonly IMonitorDataService _monitorDataService;

        /// <summary>
        /// 构造函数：依赖注入数据监控服务
        /// </summary>
        public DataMonitoringController(IDataMonitoringService dataMonitoringService, IMonitorDataService monitorDataService)
        {
            _dataMonitoringService = dataMonitoringService;
            _monitorDataService = monitorDataService;
        }

        /// <summary>
        /// 分页获取当前任务列表（默认查询当天任务）。
        /// 示例：GET /api/Data/task?page=1&amp;pageSize=20&amp;status=到达目的地&amp;keyword=WMS001
        /// </summary>
        /// <param name="taskQueryDto">查询条件（页码、页大小、日期范围、状态、类型、关键词、容器号、位置、排序等）</param>
        /// <returns>分页任务数据：list 当前页数据、total 总数、page/pageSize 分页信息</returns>
        [HttpGet("task")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTasklistAll([FromQuery] TaskQueryDto taskQueryDto)
        {
            // nan_T 2026-09-09：分页参数兜底，防止非法页码导致 Skip 负数
            NormalizePaging(taskQueryDto);
            var result = await _dataMonitoringService.GetTasklistAll(taskQueryDto);
            return Ok(result);
        }

        /// <summary>
        /// 分页获取历史任务列表（默认查询最近 7 天任务）。
        /// 示例：GET /api/Data/task/history?page=1&amp;pageSize=20&amp;startDate=2026-09-01&amp;endDate=2026-09-09
        /// </summary>
        /// <param name="taskHistoryQueryParams">历史任务查询条件（页码、页大小、日期范围、状态、类型、关键词等）</param>
        /// <returns>分页任务数据：list 当前页数据、total 总数、page/pageSize 分页信息</returns>
        [HttpGet("task/history")]
        [AllowAnonymous]
        public async Task<IActionResult> GetHistoryTasklistAll([FromQuery] TaskHistoryQueryParams taskHistoryQueryParams)
        {
            // nan_T 2026-09-09：分页参数兜底，防止非法页码导致 Skip 负数
            if (taskHistoryQueryParams.page < 1) taskHistoryQueryParams.page = 1;
            if (taskHistoryQueryParams.pageSize < 1) taskHistoryQueryParams.pageSize = 20;

            var result = await _dataMonitoringService.GetHistoryTasklistAll(taskHistoryQueryParams);
            return Ok(result);
        }

        // ==================== nan_T 2026-12-14：前端监控数据接口 ====================

        /// <summary>仪表盘统计：任务数、失败消息数、PLC 连接状态</summary>
        [HttpGet("stats")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDashboardStats()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetDashboardStatsAsync()));
        }

        /// <summary>任务统计卡片数据</summary>
        [HttpGet("task/stats")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTaskStats()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetTaskStatsAsync()));
        }

        /// <summary>最近 N 天任务趋势</summary>
        [HttpGet("task-trend")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTaskTrend([FromQuery] int days = 7)
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetTaskTrendAsync(days)));
        }

        /// <summary>同一 WMS 任务号/WCS 流水号下的关联任务</summary>
        [HttpGet("task/related")]
        [AllowAnonymous]
        public async Task<IActionResult> GetRelatedTasks([FromQuery] string? wmsTaskId, [FromQuery] string? wcsId)
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetTaskRelatedAsync(wmsTaskId, wcsId)));
        }

        /// <summary>强制完成任务（人工介入）</summary>
        [HttpPost("force-update-task-status")]
        [AllowAnonymous]
        public async Task<IActionResult> ForceUpdateTaskStatus([FromBody] TaskForceUpdateDto dto)
        {
            string? userId = User?.Identity?.Name;
            return Ok(ResponseMessage.Success(await _monitorDataService.ForceUpdateTaskStatusAsync(dto, userId)));
        }

        /// <summary>WMS-TES 货位映射分页查询</summary>
        [HttpGet("storagelocations")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStorageLocations([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetStorageLocationsAsync(query));
        }

        /// <summary>nan_T 2026-12-15：拣选待下发任务分页查询（sorting_pending_task）</summary>
        [HttpGet("sorting-pending")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSortingPendingTasks([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetSortingPendingTasksAsync(query));
        }

        /// <summary>系统日志</summary>
        [HttpGet("system/log")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSystemLogs([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetLogsAsync("系统日志", query));
        }

        /// <summary>WEB 操作日志</summary>
        [HttpGet("web/log")]
        [AllowAnonymous]
        public async Task<IActionResult> GetWebLogs([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetLogsAsync("操作日志", query));
        }

        /// <summary>WCS-API 接口日志</summary>
        [HttpGet("wcsapi/log")]
        [AllowAnonymous]
        public async Task<IActionResult> GetWcsApiLogs([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetLogsAsync("接口日志", query));
        }

        /// <summary>按容器号检索接口日志（任务详情页使用）</summary>
        [HttpGet("resendwcsapi/log")]
        [AllowAnonymous]
        public async Task<IActionResult> GetResendWcsApiLogs([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetLogsAsync("接口日志", query));
        }

        /// <summary>TES/RCS 日志</summary>
        [HttpGet("tesorrcs/log")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTesOrRcsLogs([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetLogsAsync("TES/RCS", query));
        }

        /// <summary>PLC 通讯日志</summary>
        [HttpGet("plc/log")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlcLogs([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetLogsAsync("PLC日志", query));
        }

        /// <summary>PLC 配置列表</summary>
        [HttpGet("plc")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlcList()
        {
            return Ok(await _monitorDataService.GetPlcListAsync());
        }

        /// <summary>WMS 上报记录（失败重发记录）</summary>
        [HttpGet("wms-report/records")]
        [AllowAnonymous]
        public async Task<IActionResult> GetWmsReportRecords([FromQuery] WmsReportQuery query)
        {
            return Ok(await _monitorDataService.GetWmsReportRecordsAsync(query));
        }

        /// <summary>重发指定 WMS 上报记录</summary>
        [HttpPost("wms-report/retry/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> RetryWmsReport(int id)
        {
            bool success = await _monitorDataService.RetryWmsReportAsync(id);
            return Ok(ResponseMessage.Success(new { success, message = success ? "重发成功" : "重发失败，详见错误信息" }));
        }

        /// <summary>修改报文后重发指定 WMS 上报记录</summary>
        [HttpPost("wms-report/retry-modified/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> RetryWmsReportModified(int id, [FromBody] WmsRetryModifiedRequest request)
        {
            bool success = await _monitorDataService.RetryWmsReportModifiedAsync(id, request?.RequestJson);
            return Ok(ResponseMessage.Success(new { success, message = success ? "重发成功" : "重发失败，详见错误信息" }));
        }

        /// <summary>失败消息重发表</summary>
        [HttpGet("retry-messages")]
        [AllowAnonymous]
        public async Task<IActionResult> GetRetryMessages([FromQuery] RetryMessageQuery query)
        {
            return Ok(await _monitorDataService.GetRetryMessagesAsync(query));
        }

        /// <summary>立即重发指定失败消息</summary>
        [HttpPost("retry-messages/{id:int}/retry")]
        [AllowAnonymous]
        public async Task<IActionResult> RetryMessageNow(int id)
        {
            bool success = await _monitorDataService.RetryMessageNowAsync(id);
            return Ok(ResponseMessage.Success(new { success, message = success ? "重发成功" : "重发失败，详见错误信息" }));
        }

        /// <summary>标记失败消息为死信</summary>
        [HttpPost("retry-messages/{id:int}/discard")]
        [AllowAnonymous]
        public async Task<IActionResult> DiscardRetryMessage(int id)
        {
            bool success = await _monitorDataService.DiscardRetryMessageAsync(id);
            return Ok(ResponseMessage.Success(new { success, message = success ? "已标记为死信" : "记录不存在" }));
        }

        /// <summary>站点名称映射</summary>
        [HttpGet("station-names")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStationNames()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetStationNamesAsync()));
        }

        /// <summary>站点流向状态</summary>
        [HttpGet("station-status")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStationStatus()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetStationStatusAsync()));
        }

        /// <summary>AGV 接驳口占用状态</summary>
        [HttpGet("agv-docks")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAgvDocks()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetAgvDocksAsync()));
        }

        /// <summary>输送线可视化数据</summary>
        [HttpGet("conveyor/status")]
        [AllowAnonymous]
        public async Task<IActionResult> GetConveyorStatus()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetConveyorStatusAsync()));
        }

        /// <summary>PLC 连接状态与 DB5/DB6 快照</summary>
        [HttpGet("plc-status")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlcStatus()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetPlcStatusAsync()));
        }

        /// <summary>牙叉机 6001/6004 实时状态</summary>
        [HttpGet("forklifts")]
        [AllowAnonymous]
        public async Task<IActionResult> GetForklifts()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetForkliftsAsync()));
        }

        /// <summary>手工重发 API 请求</summary>
        [HttpPost("resend-api")]
        [AllowAnonymous]
        public async Task<IActionResult> ResendApi([FromBody] ResendApiDto dto)
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.ResendApiAsync(dto)));
        }

        /// <summary>nan_T 2026-12-14：修改报文重发的请求体</summary>
        public class WmsRetryModifiedRequest
        {
            public string? RequestJson { get; set; }
        }

        /// <summary>
        /// nan_T 2026-09-09：规范化当前任务查询的分页参数（页码最小 1，每页条数最小 1、最大 200 防止一次拉取过多）。
        /// </summary>
        private static void NormalizePaging(TaskQueryDto dto)
        {
            if (dto.page < 1) dto.page = 1;
            if (dto.pageSize < 1) dto.pageSize = 20;
            if (dto.pageSize > 200) dto.pageSize = 200;
        }
    }
}

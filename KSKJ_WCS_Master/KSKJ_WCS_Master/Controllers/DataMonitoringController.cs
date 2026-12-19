using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WCS_Common.Helper;
using WCS_IServices;
using WCS_Models.WCSModel;

namespace KSKJ_WCS_Master.Controllers
{
    /// <summary>
    /// 前端监控数据接口（框架版）。
    /// 只保留通用能力：仪表盘、任务统计、日志、PLC 配置/状态、失败消息重发。
    /// 业务看板接口（货位映射、站点状态、拣选队列等）请在本控制器按项目需求追加。
    /// </summary>
    [ApiController]
    [Route("api/Data")]
    public class DataMonitoringController : ControllerBase
    {
        private readonly IMonitorDataService _monitorDataService;

        public DataMonitoringController(IMonitorDataService monitorDataService)
        {
            _monitorDataService = monitorDataService;
        }

        /// <summary>仪表盘统计</summary>
        [HttpGet("stats")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStats()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetDashboardStatsAsync()));
        }

        /// <summary>任务统计</summary>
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
        public async Task<IActionResult> GetTaskRelated([FromQuery] string? wmsTaskId, [FromQuery] string? wcsId)
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetTaskRelatedAsync(wmsTaskId, wcsId)));
        }

        /// <summary>任务列表（框架占位：项目实现自己的任务分页查询后可替换）</summary>
        [HttpGet("task")]
        [AllowAnonymous]
        public IActionResult GetTask([FromQuery] MonitorLogQuery query)
        {
            // TODO: 新项目接入自己的任务查询服务后返回真实数据
            return Ok(new { list = Array.Empty<object>(), total = 0, page = query?.page ?? 1, pageSize = query?.pageSize ?? 20 });
        }

        /// <summary>历史任务（框架占位）</summary>
        [HttpGet("task/history")]
        [AllowAnonymous]
        public IActionResult GetTaskHistory([FromQuery] MonitorLogQuery query)
        {
            return Ok(new { list = Array.Empty<object>(), total = 0, page = query?.page ?? 1, pageSize = query?.pageSize ?? 20 });
        }

        /// <summary>强制完成任务（人工介入）</summary>
        [HttpPost("force-update-task-status")]
        [AllowAnonymous]
        public async Task<IActionResult> ForceUpdateTaskStatus([FromBody] TaskForceUpdateDto dto)
        {
            string? userId = User?.Identity?.Name;
            return Ok(ResponseMessage.Success(await _monitorDataService.ForceUpdateTaskStatusAsync(dto, userId)));
        }

        // ==================== 日志 ====================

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

        // ==================== PLC ====================

        /// <summary>PLC 配置列表</summary>
        [HttpGet("plc")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlcList()
        {
            return Ok(await _monitorDataService.GetPlcListAsync());
        }

        /// <summary>PLC 待下发指令队列</summary>
        [HttpGet("plc/queue")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlcQueue([FromQuery] MonitorLogQuery query)
        {
            return Ok(await _monitorDataService.GetPlcLogsAsync(query));
        }

        /// <summary>PLC 连接状态与数据块快照</summary>
        [HttpGet("plc-status")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlcStatus()
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.GetPlcStatusAsync()));
        }

        // ==================== WMS 上报 / 重发 ====================

        /// <summary>WMS 上报记录</summary>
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
        public async Task<IActionResult> RetryWmsReportModified(int id, [FromBody] RetryModifiedDto dto)
        {
            bool success = await _monitorDataService.RetryWmsReportModifiedAsync(id, dto?.RequestJson);
            return Ok(ResponseMessage.Success(new { success, message = success ? "重发成功" : "重发失败，详见错误信息" }));
        }

        /// <summary>失败消息重发表分页查询</summary>
        [HttpGet("retry-messages")]
        [AllowAnonymous]
        public async Task<IActionResult> GetRetryMessages([FromQuery] RetryMessageQuery query)
        {
            return Ok(await _monitorDataService.GetRetryMessagesAsync(query));
        }

        /// <summary>立即重发指定失败消息</summary>
        [HttpPost("retry-messages/{id:int}/retry")]
        [AllowAnonymous]
        public async Task<IActionResult> RetryMessage(int id)
        {
            bool success = await _monitorDataService.RetryMessageNowAsync(id);
            return Ok(ResponseMessage.Success(new { success, message = success ? "重发成功" : "重发失败" }));
        }

        /// <summary>标记指定失败消息为死信</summary>
        [HttpPost("retry-messages/{id:int}/discard")]
        [AllowAnonymous]
        public async Task<IActionResult> DiscardMessage(int id)
        {
            bool success = await _monitorDataService.DiscardRetryMessageAsync(id);
            return Ok(ResponseMessage.Success(new { success, message = success ? "已标记为死信" : "操作失败" }));
        }

        /// <summary>手工重发 API 请求</summary>
        [HttpPost("resend-api")]
        [AllowAnonymous]
        public async Task<IActionResult> ResendApi([FromBody] ResendApiDto dto)
        {
            return Ok(ResponseMessage.Success(await _monitorDataService.ResendApiAsync(dto)));
        }
    }

    /// <summary>修改报文后重发的请求体</summary>
    public class RetryModifiedDto
    {
        public string? RequestJson { get; set; }
    }
}

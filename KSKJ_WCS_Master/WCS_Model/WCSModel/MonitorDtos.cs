using System;

namespace WCS_Models.WCSModel
{
    /// <summary>
    /// nan_T 2026-12-14：日志/失败消息通用查询条件。
    /// 字段名与前端传参保持一致（小写），由 ASP.NET Core 查询字符串绑定。
    /// </summary>
    public class MonitorLogQuery
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 20;
        public string? level { get; set; }
        public string? userId { get; set; }
        public string? containerNo { get; set; }
        public string? keyword { get; set; }
        public string? startDate { get; set; }
        public string? endDate { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-14：失败消息重发表查询条件。
    /// </summary>
    public class RetryMessageQuery : MonitorLogQuery
    {
        /// <summary>消息来源：PLC / API</summary>
        public string? source { get; set; }

        /// <summary>状态：0=待重发，1=已成功，2=已死信</summary>
        public int? status { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-14：WMS 上报记录查询条件。
    /// </summary>
    public class WmsReportQuery : MonitorLogQuery
    {
        public string? category { get; set; }
        public string? messType { get; set; }
        public string? reportResult { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-14：强制完成任务参数。
    /// </summary>
    public class TaskForceUpdateDto
    {
        public string? TaskId { get; set; }
        public string? Reason { get; set; }
        public string? UserId { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-14：手工重发 API 请求参数。
    /// </summary>
    public class ResendApiDto
    {
        public string? ApiUrl { get; set; }
        public string? RequestData { get; set; }
        public string? UserId { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-14：WMS 上报记录（由 retry_messages 中 Source=API 的记录转换而来）。
    /// 属性名与前端 WmsReport 页面字段一致（前端会做首字母大写转换）。
    /// </summary>
    public class WmsReportRecordDto
    {
        public int Id { get; set; }
        public string? WmsTaskID { get; set; }
        public string? MessType { get; set; }
        public string? Category { get; set; }
        public string? FromLocation { get; set; }
        public string? ToLocation { get; set; }
        public string? LoadUnitId { get; set; }
        public string? OperationName { get; set; }
        public string? ReportResult { get; set; }
        public string? HttpStatusCode { get; set; }
        public int DurationMs { get; set; }
        public DateTime CreateTime { get; set; }
        public string? ResultDesc { get; set; }
        public string? RequestJson { get; set; }
        public int RetryCount { get; set; }
        public int MaxRetry { get; set; }
        public int Status { get; set; }
    }
}

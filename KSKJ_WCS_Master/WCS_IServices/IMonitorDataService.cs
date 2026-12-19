namespace WCS_IServices
{
    /// <summary>
    /// 前端监控数据服务（框架版）。
    /// 提供仪表盘、任务统计、日志查询、PLC 配置/指令队列、失败消息重发等通用能力。
    /// 业务看板（货位映射、站点状态、拣选队列等）由项目自行新增接口。
    /// </summary>
    public interface IMonitorDataService : IBaseService
    {
        /// <summary>仪表盘统计（任务数、失败消息数、PLC 连接状态）</summary>
        Task<object> GetDashboardStatsAsync();

        /// <summary>任务统计（总数/待处理/执行中/已完成/失败）</summary>
        Task<object> GetTaskStatsAsync();

        /// <summary>最近 N 天任务趋势</summary>
        Task<object> GetTaskTrendAsync(int days = 7);

        /// <summary>查询同一 WMS 任务号/WCS 流水号下的关联任务</summary>
        Task<object> GetTaskRelatedAsync(string? wmsTaskId, string? wcsId);

        /// <summary>强制完成任务</summary>
        Task<object> ForceUpdateTaskStatusAsync(WCS_Models.WCSModel.TaskForceUpdateDto dto, string? operatorId);

        /// <summary>按日志类型分页查询 logs 表</summary>
        Task<object> GetLogsAsync(string logType, WCS_Models.WCSModel.MonitorLogQuery query);

        /// <summary>PLC 配置列表（ConveInfo）</summary>
        Task<object> GetPlcListAsync();

        /// <summary>PLC 待下发指令队列（ConveSendMess）</summary>
        Task<object> GetPlcLogsAsync(WCS_Models.WCSModel.MonitorLogQuery query);

        /// <summary>PLC 连接状态与数据块快照</summary>
        Task<object> GetPlcStatusAsync();

        /// <summary>WMS 上报记录（retry_messages 中 Source=API 的记录）</summary>
        Task<object> GetWmsReportRecordsAsync(WCS_Models.WCSModel.WmsReportQuery query);

        /// <summary>重发指定 WMS 上报记录</summary>
        Task<bool> RetryWmsReportAsync(int id);

        /// <summary>修改报文后重发指定 WMS 上报记录</summary>
        Task<bool> RetryWmsReportModifiedAsync(int id, string? requestJson);

        /// <summary>失败消息重发表分页查询</summary>
        Task<object> GetRetryMessagesAsync(WCS_Models.WCSModel.RetryMessageQuery query);

        /// <summary>立即重发指定失败消息</summary>
        Task<bool> RetryMessageNowAsync(int id);

        /// <summary>标记指定失败消息为死信</summary>
        Task<bool> DiscardRetryMessageAsync(int id);

        /// <summary>手工重发 API 请求</summary>
        Task<object> ResendApiAsync(WCS_Models.WCSModel.ResendApiDto dto);
    }
}

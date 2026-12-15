namespace WCS_IServices
{
    /// <summary>
    /// nan_T 2026-12-14：宁波 WCS 前端监控数据服务。
    /// 为数据监控、实时监控、异常处理、日志管理、WMS 上报记录等页面提供查询与操作接口。
    /// 由 WCS_Services 层的 MonitorDataService 实现。
    /// </summary>
    public interface IMonitorDataService : IBaseService
    {
        /// <summary>仪表盘统计（任务数、失败消息数、PLC 连接状态）</summary>
        Task<object> GetDashboardStatsAsync();

        /// <summary>任务统计（总数/待处理/执行中/已完成/失败/未完成入库/未完成出库）</summary>
        Task<object> GetTaskStatsAsync();

        /// <summary>最近 N 天任务趋势</summary>
        Task<object> GetTaskTrendAsync(int days = 7);

        /// <summary>查询同一 WMS 任务号/WCS 流水号下的关联任务</summary>
        Task<object> GetTaskRelatedAsync(string? wmsTaskId, string? wcsId);

        /// <summary>强制完成任务</summary>
        Task<object> ForceUpdateTaskStatusAsync(WCS_Models.WCSModel.TaskForceUpdateDto dto, string? operatorId);

        /// <summary>WMS-TES 货位映射分页查询</summary>
        Task<object> GetStorageLocationsAsync(WCS_Models.WCSModel.MonitorLogQuery query);

        /// <summary>拣选待下发任务分页查询（sorting_pending_task）</summary>
        Task<object> GetSortingPendingTasksAsync(WCS_Models.WCSModel.MonitorLogQuery query);

        /// <summary>按日志类型分页查询 logs 表</summary>
        Task<object> GetLogsAsync(string logType, WCS_Models.WCSModel.MonitorLogQuery query);

        /// <summary>PLC 配置列表（ConveInfo）</summary>
        Task<object> GetPlcListAsync();

        /// <summary>PLC 已发送指令记录（ConveSendMess）</summary>
        Task<object> GetPlcLogsAsync(WCS_Models.WCSModel.MonitorLogQuery query);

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

        /// <summary>站点名称映射（StationName）</summary>
        Task<object> GetStationNamesAsync();

        /// <summary>站点流向状态（stationstatus）</summary>
        Task<object> GetStationStatusAsync();

        /// <summary>AGV 接驳口占用状态（AgvPalletStation）</summary>
        Task<object> GetAgvDocksAsync();

        /// <summary>输送线可视化数据（ConveVisu）</summary>
        Task<object> GetConveyorStatusAsync();

        /// <summary>PLC 连接状态与 DB5/DB6 快照</summary>
        Task<object> GetPlcStatusAsync();

        /// <summary>牙叉机 6001/6004 实时状态</summary>
        Task<object> GetForkliftsAsync();

        /// <summary>手工重发 API 请求</summary>
        Task<object> ResendApiAsync(WCS_Models.WCSModel.ResendApiDto dto);
    }
}

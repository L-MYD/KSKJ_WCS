using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using System.Text;
using WCS_Common.Enums;
using WCS_Common.Helper;
using WCS_Helper.Database;
using WCS_IServices;
using WCS_Models.LoginViewModel;
using WCS_Models.PLCModel;
using WCS_Models.SqlModel;
using WCS_Models.WCSModel;
using WCS_Models.WCSModel.LogModel;

namespace WCS_Services
{
    /// <summary>
    /// 前端监控数据服务（框架版）。
    /// 只保留任务统计、日志、失败消息重发、PLC 配置/指令队列等通用能力；
    /// 业务字典/业务看板（货位映射、站点状态、牙叉机等）由项目自行扩展。
    /// </summary>
    public class MonitorDataService : BaseService, IMonitorDataService
    {
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        private readonly ILogService _logService;
        private readonly IRetryService _retryService;

        public MonitorDataService(IDbContextFactory contextFactory, ILogService logService, IRetryService retryService)
            : base(contextFactory)
        {
            _logService = logService;
            _retryService = retryService;
        }

        /// <summary>待执行状态（按项目实际状态值调整）</summary>
        private static readonly string[] PendingStatuses =
        {
            "待执行", "任务创建中", "首段任务创建中", "派单结果待核对"
        };

        /// <summary>执行中状态</summary>
        private static readonly string[] ExecutingStatuses =
        {
            "入库开始执行", "出库开始执行", "搬运中", "到达拣选点", "SO", "IS", "YC"
        };

        /// <summary>已完成状态</summary>
        private static readonly string[] CompletedStatuses =
        {
            "入库完成", "出库完成", "回库完成", "FO", "PF"
        };

        // ==================== 仪表盘 ====================
        public async Task<object> GetDashboardStatsAsync()
        {
            object taskStats = await GetTaskStatsAsync();
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            int faultOpen = await context.RetryMessages.CountAsync(m => m.Status != 1);

            return new
            {
                tasks = taskStats,
                faults = new { open = faultOpen },
                plc = new { connected = PLCService.PlcConnected }
            };
        }

        public async Task<object> GetTaskStatsAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);

            var tasks = await context.TescorrespondsWms
                .AsNoTracking()
                .Where(t => t.CreationTime >= today && t.CreationTime < tomorrow)
                .Select(t => new { t.Statu, t.WmsTaskType })
                .ToListAsync();

            int pending = tasks.Count(t => PendingStatuses.Contains(t.Statu ?? ""));
            int executing = tasks.Count(t => ExecutingStatuses.Contains(t.Statu ?? ""));
            int completed = tasks.Count(t => CompletedStatuses.Contains(t.Statu ?? ""));
            int failed = tasks.Count(t => IsFailedStatus(t.Statu));
            int inboundUnfinished = tasks.Count(t => (t.WmsTaskType == "01" || t.WmsTaskType == "03")
                                                      && !CompletedStatuses.Contains(t.Statu ?? ""));
            int outboundUnfinished = tasks.Count(t => (t.WmsTaskType == "02" || t.WmsTaskType == "04")
                                                       && !CompletedStatuses.Contains(t.Statu ?? ""));

            return new
            {
                total = tasks.Count,
                pending,
                executing,
                completed,
                failed,
                inboundUnfinished,
                outboundUnfinished
            };
        }

        public async Task<object> GetTaskTrendAsync(int days = 7)
        {
            if (days < 1) days = 7;
            if (days > 31) days = 31;

            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            DateTime start = DateTime.Today.AddDays(-(days - 1));
            DateTime end = DateTime.Today.AddDays(1);

            var tasks = await context.TescorrespondsWms
                .AsNoTracking()
                .Where(t => t.CreationTime >= start && t.CreationTime < end)
                .Select(t => new { t.CreationTime, t.Statu, t.WmsTaskType })
                .ToListAsync();

            var dates = new List<string>();
            var created = new List<int>();
            var completed = new List<int>();
            var inbound = new List<int>();
            var outbound = new List<int>();

            for (int i = 0; i < days; i++)
            {
                DateTime day = start.AddDays(i);
                var dayTasks = tasks.Where(t => t.CreationTime >= day && t.CreationTime < day.AddDays(1)).ToList();
                dates.Add(day.ToString("MM-dd"));
                created.Add(dayTasks.Count);
                completed.Add(dayTasks.Count(t => CompletedStatuses.Contains(t.Statu ?? "")));
                inbound.Add(dayTasks.Count(t => t.WmsTaskType == "01" || t.WmsTaskType == "03"));
                outbound.Add(dayTasks.Count(t => t.WmsTaskType == "02" || t.WmsTaskType == "04"));
            }

            return new { dates, created, completed, inbound, outbound };
        }

        public async Task<object> GetTaskRelatedAsync(string? wmsTaskId, string? wcsId)
        {
            if (string.IsNullOrWhiteSpace(wmsTaskId) && string.IsNullOrWhiteSpace(wcsId))
            {
                return new List<TescorrespondsWms>();
            }

            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var query = context.TescorrespondsWms.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(wmsTaskId))
            {
                query = query.Where(t => t.WmsTaskID == wmsTaskId);
            }
            if (!string.IsNullOrWhiteSpace(wcsId))
            {
                query = query.Where(t => t.WcsId == wcsId || t.WmsTaskID == wmsTaskId);
            }

            return await query.OrderByDescending(t => t.CreationTime).Take(50).ToListAsync();
        }

        public async Task<object> ForceUpdateTaskStatusAsync(TaskForceUpdateDto dto, string? operatorId)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.TaskId))
            {
                throw new ResponseException("任务ID不能为空", ErrorCode.ParameterError, 422);
            }

            using var context = _contextFactory.CreateContext(WriteRoRead.Write);
            var task = await context.TescorrespondsWms.FirstOrDefaultAsync(t => t.WcsId == dto.TaskId);
            if (task == null && int.TryParse(dto.TaskId, out int numericId))
            {
                task = await context.TescorrespondsWms.FirstOrDefaultAsync(t => t.id == numericId);
            }
            if (task == null)
            {
                throw new ResponseException($"任务不存在: {dto.TaskId}", ErrorCode.NotFound, 404);
            }

            // TODO: 新项目按自己的完成状态值调整
            task.Statu = "出库完成";
            task.CompletionTime = DateTimeHelper.CnNow;
            await context.SaveChangesAsync();

            _logService.AddWebLog("任务强制完成", "强制完成任务",
                $"任务={dto.TaskId}, 原因={dto.Reason}, 操作人={operatorId ?? dto.UserId}", "WARN", "Task", operatorId ?? dto.UserId ?? "system");

            return new { success = true, message = "任务已强制完成" };
        }

        // ==================== 日志 ====================
        public async Task<object> GetLogsAsync(string logType, MonitorLogQuery query)
        {
            NormalizePaging(query);
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.Logs.AsNoTracking().AsQueryable();

            // 按页面分类归集：既兼容中文 LogType，也兼容接口报文日志（英文类型 + Module 区分来源）
            switch (logType)
            {
                case "TES/RCS":
                    source = source.Where(l =>
                        l.LogType == "TES日志" || l.LogType == "RCS日志" || l.LogType == "接口日志"
                        || l.Module == "ToTesApiService" || l.Module == "TESApi");
                    break;
                case "接口日志":
                    source = source.Where(l =>
                        l.LogType == "接口日志"
                        || l.Module == "ToWmsApiService" || l.Module == "WMSApi");
                    break;
                case "系统日志":
                    source = source.Where(l =>
                        l.LogType == "系统日志" || l.LogType == "Database Info" || l.LogType == "Database Error"
                        || l.LogType == "Error" || l.LogType == "Add Method Error");
                    break;
                default:
                    if (!string.IsNullOrEmpty(logType))
                    {
                        source = source.Where(l => l.LogType == logType);
                    }
                    break;
            }

            if (!string.IsNullOrWhiteSpace(query.level))
            {
                // 库里级别存在 Info/INFO 混写，忽略大小写比较
                string level = query.level.Trim().ToLower();
                source = source.Where(l => (l.Level ?? "").ToLower() == level);
            }
            if (!string.IsNullOrWhiteSpace(query.userId))
            {
                string userId = query.userId.Trim();
                source = source.Where(l => (l.UserId ?? "").Contains(userId));
            }
            if (!string.IsNullOrWhiteSpace(query.containerNo))
            {
                string containerNo = query.containerNo.Trim();
                source = source.Where(l => (l.Details ?? "").Contains(containerNo) || (l.Message ?? "").Contains(containerNo));
            }
            if (!string.IsNullOrWhiteSpace(query.keyword))
            {
                string keyword = query.keyword.Trim();
                source = source.Where(l =>
                    (l.Message ?? "").Contains(keyword) ||
                    (l.Operation ?? "").Contains(keyword) ||
                    (l.Module ?? "").Contains(keyword) ||
                    (l.Details ?? "").Contains(keyword));
            }

            (DateTime? start, DateTime? end) = ParseDateRange(query.startDate, query.endDate);
            if (start.HasValue) source = source.Where(l => l.CreateTime >= start.Value);
            if (end.HasValue) source = source.Where(l => l.CreateTime <= end.Value);

            int total = await source.CountAsync();
            var list = await source
                .OrderByDescending(l => l.CreateTime)
                .Skip((query.page - 1) * query.pageSize)
                .Take(query.pageSize)
                .ToListAsync();

            return new QueryModel<LogModel> { list = list, total = total, page = query.page, pageSize = query.pageSize };
        }

        // ==================== PLC 配置 / 指令队列 ====================
        public async Task<object> GetPlcListAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var list = await context.ConveInfo.AsNoTracking().OrderBy(c => c.PLCIP).ToListAsync();
            return new { list, total = list.Count, page = 1, pageSize = list.Count };
        }

        public async Task<object> GetPlcLogsAsync(MonitorLogQuery query)
        {
            NormalizePaging(query);
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.ConveSendMess.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.keyword))
            {
                string keyword = query.keyword.Trim();
                source = source.Where(m =>
                    (m.StUintID ?? "").Contains(keyword) ||
                    (m.MessType ?? "").Contains(keyword) ||
                    (m.FromLocation ?? "").Contains(keyword) ||
                    (m.ToLocation ?? "").Contains(keyword));
            }

            int total = await source.CountAsync();
            var list = await source
                .Skip((query.page - 1) * query.pageSize)
                .Take(query.pageSize)
                .ToListAsync();

            return new QueryModel<ConveSendMess> { list = list, total = total, page = query.page, pageSize = query.pageSize };
        }

        public Task<object> GetPlcStatusAsync()
        {
            string plcIp = PlcConfig.GetPlcIpAddress();
            string db5 = "";
            string db6 = "";
            if (!string.IsNullOrEmpty(plcIp))
            {
                PLCService.PlcDbDic.TryGetValue($"{plcIp}:DB5", out db5);
                PLCService.PlcDbDic.TryGetValue($"{plcIp}:DB6", out db6);
            }

            object result = new
            {
                connected = PLCService.PlcConnected,
                plcIp,
                db5 = db5 ?? "",
                db6 = db6 ?? "",
                readTime = DateTimeHelper.CnNow
            };
            return Task.FromResult(result);
        }

        // ==================== WMS 上报 / 重发记录 ====================
        public async Task<object> GetWmsReportRecordsAsync(WmsReportQuery query)
        {
            NormalizePaging(query);
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.RetryMessages.AsNoTracking().Where(m => m.Source == "API");

            if (!string.IsNullOrWhiteSpace(query.messType))
            {
                string messType = query.messType.Trim();
                source = source.Where(m => m.MsgType == messType);
            }
            if (!string.IsNullOrWhiteSpace(query.reportResult))
            {
                if (query.reportResult == "succe") source = source.Where(m => m.Status == 1);
                else if (query.reportResult == "fail") source = source.Where(m => m.Status != 1);
            }
            if (!string.IsNullOrWhiteSpace(query.category))
            {
                if (query.category == "上报") source = source.Where(m => m.Status == 1);
                else if (query.category == "补发") source = source.Where(m => m.Status != 1);
            }
            if (!string.IsNullOrWhiteSpace(query.keyword))
            {
                string keyword = query.keyword.Trim();
                source = source.Where(m =>
                    (m.BizKey ?? "").Contains(keyword) ||
                    (m.TargetUrl ?? "").Contains(keyword) ||
                    (m.MsgType ?? "").Contains(keyword) ||
                    (m.Payload ?? "").Contains(keyword));
            }

            (DateTime? start, DateTime? end) = ParseDateRange(query.startDate, query.endDate);
            if (start.HasValue) source = source.Where(m => m.CreateTime >= start.Value);
            if (end.HasValue) source = source.Where(m => m.CreateTime <= end.Value);

            int total = await source.CountAsync();
            var records = await source
                .OrderByDescending(m => m.CreateTime)
                .Skip((query.page - 1) * query.pageSize)
                .Take(query.pageSize)
                .ToListAsync();

            var list = records.Select(m => new WmsReportRecordDto
            {
                Id = m.Id,
                WmsTaskID = m.BizKey,
                MessType = m.MsgType,
                Category = m.Status == 1 ? "上报" : "补发",
                LoadUnitId = TryGetPalno(m.Payload),
                OperationName = m.MsgType,
                ReportResult = m.Status == 1 ? "succe" : "fail",
                DurationMs = 0,
                CreateTime = m.CreateTime,
                ResultDesc = m.Status == 1 ? "发送成功" : (m.LastError ?? "发送失败"),
                RequestJson = m.Payload,
                RetryCount = m.RetryCount,
                MaxRetry = m.MaxRetry,
                Status = m.Status
            }).ToList();

            return new QueryModel<WmsReportRecordDto> { list = list, total = total, page = query.page, pageSize = query.pageSize };
        }

        public async Task<bool> RetryWmsReportAsync(int id)
        {
            return await _retryService.ProcessByIdAsync(id);
        }

        public async Task<bool> RetryWmsReportModifiedAsync(int id, string? requestJson)
        {
            if (string.IsNullOrWhiteSpace(requestJson))
            {
                throw new ResponseException("请求报文不能为空", ErrorCode.ParameterError, 422);
            }

            using (var context = _contextFactory.CreateContext(WriteRoRead.Write))
            {
                var message = await context.RetryMessages.FirstOrDefaultAsync(m => m.Id == id);
                if (message == null)
                {
                    throw new ResponseException("上报记录不存在", ErrorCode.NotFound, 404);
                }
                message.Payload = requestJson;
                message.UpdateTime = DateTimeHelper.CnNow;
                await context.SaveChangesAsync();
            }

            return await _retryService.ProcessByIdAsync(id);
        }

        public async Task<object> GetRetryMessagesAsync(RetryMessageQuery query)
        {
            NormalizePaging(query);
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.RetryMessages.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.source))
            {
                string sourceFilter = query.source.Trim();
                source = source.Where(m => m.Source == sourceFilter);
            }
            if (query.status.HasValue)
            {
                int status = query.status.Value;
                source = source.Where(m => m.Status == status);
            }
            if (!string.IsNullOrWhiteSpace(query.keyword))
            {
                string keyword = query.keyword.Trim();
                source = source.Where(m =>
                    (m.BizKey ?? "").Contains(keyword) ||
                    (m.MsgType ?? "").Contains(keyword) ||
                    (m.TargetUrl ?? "").Contains(keyword) ||
                    (m.Payload ?? "").Contains(keyword));
            }

            (DateTime? start, DateTime? end) = ParseDateRange(query.startDate, query.endDate);
            if (start.HasValue) source = source.Where(m => m.CreateTime >= start.Value);
            if (end.HasValue) source = source.Where(m => m.CreateTime <= end.Value);

            int total = await source.CountAsync();
            var list = await source
                .OrderByDescending(m => m.CreateTime)
                .Skip((query.page - 1) * query.pageSize)
                .Take(query.pageSize)
                .ToListAsync();

            return new QueryModel<RetryMessage> { list = list, total = total, page = query.page, pageSize = query.pageSize };
        }

        public async Task<bool> RetryMessageNowAsync(int id)
        {
            return await _retryService.ProcessByIdAsync(id);
        }

        public async Task<bool> DiscardRetryMessageAsync(int id)
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Write);
            var message = await context.RetryMessages.FirstOrDefaultAsync(m => m.Id == id);
            if (message == null)
            {
                return false;
            }

            message.Status = 2;
            message.LastError = $"{message.LastError}（人工标记死信）".Trim();
            message.UpdateTime = DateTimeHelper.CnNow;
            await context.SaveChangesAsync();
            return true;
        }

        // ==================== 手工重发 API ====================
        public async Task<object> ResendApiAsync(ResendApiDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.ApiUrl))
            {
                throw new ResponseException("API 地址不能为空", ErrorCode.ParameterError, 422);
            }
            if (!Uri.TryCreate(dto.ApiUrl, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ResponseException($"API 地址格式非法: {dto.ApiUrl}", ErrorCode.ParameterError, 422);
            }

            try
            {
                using var content = new StringContent(dto.RequestData ?? "{}", Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(uri, content);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logService.AddApiLog("手工重发API失败", "手工重发",
                        $"地址={dto.ApiUrl}, HTTP={(int)response.StatusCode}, 返回={body}", dto.UserId ?? "web", "ERROR", "API");
                    throw new ResponseException($"重发失败：HTTP {(int)response.StatusCode} {body}", ErrorCode.Fail, 500);
                }

                _logService.AddApiLog("手工重发API成功", "手工重发",
                    $"地址={dto.ApiUrl}, 返回={body}", dto.UserId ?? "web", "INFO", "API");

                return new { success = true, message = "重发成功", response = body };
            }
            catch (ResponseException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logService.AddApiLog("手工重发API异常", "手工重发",
                    $"地址={dto.ApiUrl}, 异常={ex.Message}", dto.UserId ?? "web", "ERROR", "API");
                throw new ResponseException($"重发异常：{ex.Message}", ErrorCode.UnknownError, 500);
            }
        }

        // ==================== 辅助方法 ====================
        private static bool IsFailedStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status)) return false;
            return status.Contains("异常") || status.Contains("失败") || status == "取消";
        }

        private static void NormalizePaging(MonitorLogQuery query)
        {
            if (query == null) return;
            if (query.page < 1) query.page = 1;
            if (query.pageSize < 1) query.pageSize = 20;
            if (query.pageSize > 500) query.pageSize = 500;
        }

        private static (DateTime? start, DateTime? end) ParseDateRange(string? startDate, string? endDate)
        {
            DateTime? start = null;
            DateTime? end = null;
            if (!string.IsNullOrWhiteSpace(startDate) && DateTime.TryParse(startDate, out DateTime s)) start = s;
            if (!string.IsNullOrWhiteSpace(endDate) && DateTime.TryParse(endDate, out DateTime e)) end = e;
            return (start, end);
        }

        /// <summary>从请求报文里提取托盘号（兼容 palno / podId 字段）</summary>
        private static string? TryGetPalno(string? payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return null;
            try
            {
                var obj = JObject.Parse(payload);
                return (obj["palno"] ?? obj["Palno"] ?? obj["podId"] ?? obj["PodId"] ?? obj["podID"])?.ToString();
            }
            catch
            {
                return null;
            }
        }
    }
}

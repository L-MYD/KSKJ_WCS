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
using WCS_Models.WMSModel;

namespace WCS_Services
{
    /// <summary>
    /// nan_T 2026-12-14：宁波 WCS 前端监控数据服务实现。
    /// 复用 IDbContextFactory 创建只读上下文完成各类查询；写操作（强制完成、重发、死信）走写库。
    /// 失败消息重发复用 <see cref="IRetryService"/>，保持与后台自动重发一致的处理逻辑。
    /// </summary>
    public class MonitorDataService : BaseService, IMonitorDataService
    {
        /// <summary>复用 HttpClient，避免频繁创建导致套接字耗尽</summary>
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        private readonly ILogService _logService;
        private readonly IRetryService _retryService;

        public MonitorDataService(IDbContextFactory contextFactory, ILogService logService, IRetryService retryService)
            : base(contextFactory)
        {
            _logService = logService;
            _retryService = retryService;
        }

        // 任务状态分组（与 WCS 业务写入的状态值保持一致）
        private static readonly string[] PendingStatuses =
        {
            "待执行", "任务创建中", "首段任务创建中", "派单结果待核对"
        };

        private static readonly string[] ExecutingStatuses =
        {
            "入库开始执行", "穿梭车开始执行", "通道请求深度", "到达拣选点", "SO", "IS", "YC"
        };

        private static readonly string[] CompletedStatuses =
        {
            "托盘入库完毕", "输送机出库完成", "拆膜完成", "异常处理完成", "FO", "PF"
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
                plc = new { connected = PLCService.PLCConnState }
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

            task.Statu = "输送机出库完成";
            task.CompletionTime = DateTimeHelper.CnNow;
            await context.SaveChangesAsync();

            _logService.AddWebLog("任务强制完成", "强制完成任务",
                $"任务={dto.TaskId}, 原因={dto.Reason}, 操作人={operatorId ?? dto.UserId}", "WARN", "Task", operatorId ?? dto.UserId ?? "system");

            return new { success = true, message = "任务已强制完成" };
        }

        // ==================== 货位映射 ====================
        public async Task<object> GetStorageLocationsAsync(MonitorLogQuery query)
        {
            // 货位映射表可能上万条，任务页需要全量加载做映射，这里放宽分页上限
            if (query.page < 1) query.page = 1;
            if (query.pageSize < 1) query.pageSize = 20;
            if (query.pageSize > 10000) query.pageSize = 10000;
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.Storagelocations.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.keyword))
            {
                string keyword = query.keyword.Trim();
                source = source.Where(s =>
                    (s.Location ?? "").Contains(keyword) ||
                    (s.Originalcode ?? "").Contains(keyword) ||
                    (s.Wmsreference ?? "").Contains(keyword));
            }

            int total = await source.CountAsync();
            var list = await source
                .OrderBy(s => s.Location)
                .Skip((query.page - 1) * query.pageSize)
                .Take(query.pageSize)
                .ToListAsync();

            return new QueryModel<Storagelocation> { list = list, total = total, page = query.page, pageSize = query.pageSize };
        }

        /// <summary>
        /// nan_T 2026-12-15：拣选待下发任务监控。
        /// TES 侧只有 4 个拣选口 + 2 个等待位（最多 6 个并发），超出的拣选任务暂存 sorting_pending_task，
        /// 这里按入队时间升序（FIFO，即实际补发顺序）返回，便于现场确认排队情况。
        /// </summary>
        public async Task<object> GetSortingPendingTasksAsync(MonitorLogQuery query)
        {
            if (query.page < 1) query.page = 1;
            if (query.pageSize < 1) query.pageSize = 20;
            if (query.pageSize > 500) query.pageSize = 500;
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.SortingPendingTasks.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.keyword))
            {
                string keyword = query.keyword.Trim();
                source = source.Where(s =>
                    (s.WmsId ?? "").Contains(keyword) ||
                    (s.Palno ?? "").Contains(keyword) ||
                    (s.FromLocation ?? "").Contains(keyword) ||
                    (s.ToLocation ?? "").Contains(keyword));
            }

            int total = await source.CountAsync();
            var list = await source
                .OrderBy(s => s.CreationTime)
                .ThenBy(s => s.Id)
                .Skip((query.page - 1) * query.pageSize)
                .Take(query.pageSize)
                .ToListAsync();

            return new QueryModel<SortingPendingTask> { list = list, total = total, page = query.page, pageSize = query.pageSize };
        }

        // ==================== 日志 ====================
        public async Task<object> GetLogsAsync(string logType, MonitorLogQuery query)
        {
            NormalizePaging(query);
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var source = context.Logs.AsNoTracking().AsQueryable();

            // nan_T 2026-12-16：按页面的日志分类归集 logs 表实际写入的类型。
            // 早期实现只按 LogType 中文值过滤，而 WMS/TES 接口报文日志实际写成
            // HTTP Request / HTTP Response / HTTP Error / Business Success 等英文类型
            // （Module 区分来源），导致 TES/RCS、WCS-API 页面查不到报文日志。
            switch (logType)
            {
                case "TES/RCS":
                    source = source.Where(l =>
                        l.LogType == "TES日志" || l.LogType == "RCS日志"
                        || l.Module == "ToTesApiService" || l.Module == "TESApi" || l.Module == "TES回调");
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
                // nan_T 2026-12-16：库里级别存在 Info/INFO、Error/ERROR 混写，统一忽略大小写比较，避免筛选不到数据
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

        public async Task<object> GetPlcListAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            var list = await context.ConveInfo.AsNoTracking().OrderBy(c => c.PLCIP).ToListAsync();
            return new { list = list, total = list.Count, page = 1, pageSize = list.Count };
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

        // ==================== WMS 上报 / 重发 ====================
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

        // ==================== 实时监控 ====================
        public async Task<object> GetStationNamesAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            return await context.StationNames.AsNoTracking().OrderBy(s => s.WmsStationName).ToListAsync();
        }

        public async Task<object> GetStationStatusAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            return await context.Stationstatus.AsNoTracking().OrderBy(s => s.StationCode).ToListAsync();
        }

        public async Task<object> GetAgvDocksAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            return await context.AgvPalletStation.AsNoTracking().OrderBy(a => a.Id).ToListAsync();
        }

        public async Task<object> GetConveyorStatusAsync()
        {
            using var context = _contextFactory.CreateContext(WriteRoRead.Read);
            return await context.ConveVisu.AsNoTracking().OrderBy(c => c.IndexNum).ToListAsync();
        }

        public Task<object> GetPlcStatusAsync()
        {
            string plcIp = PlcConfig.GetPlcIpAddress();
            string db5 = "";
            string db6 = "";
            if (!string.IsNullOrEmpty(plcIp))
            {
                PLCService.PLCDB5Dic.TryGetValue($"{plcIp}:DB5", out db5);
                PLCService.PLCDB5Dic.TryGetValue($"{plcIp}:DB6", out db6);
            }

            object result = new
            {
                connected = PLCService.PLCConnState,
                plcIp,
                db5 = db5 ?? "",
                db6 = db6 ?? "",
                readTime = DateTimeHelper.CnNow
            };
            return Task.FromResult(result);
        }

        public Task<object> GetForkliftsAsync()
        {
            var result = new List<ForkliftStateModel>();
            foreach (string code in new[] { ForkliftService.Forklift6001, ForkliftService.Forklift6004 })
            {
                if (PLCService.ForkliftSnapshots.TryGetValue(code, out var state) && state != null)
                {
                    result.Add(state);
                }
                else
                {
                    result.Add(new ForkliftStateModel
                    {
                        ForkliftCode = code,
                        IsHigh = false,
                        IsLow = false,
                        CanPickup = false,
                        CanPlace = false,
                        Palno = ""
                    });
                }
            }

            return Task.FromResult<object>(result);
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
            return status.Contains("异常") || status.Contains("失败") || status == "空取货" || status == "入库双重";
        }

        private static void NormalizePaging(MonitorLogQuery query)
        {
            if (query == null) return;
            if (query.page < 1) query.page = 1;
            if (query.pageSize < 1) query.pageSize = 20;
            if (query.pageSize > 200) query.pageSize = 200;
        }

        private static (DateTime? start, DateTime? end) ParseDateRange(string? startDate, string? endDate)
        {
            DateTime? start = null;
            DateTime? end = null;

            if (!string.IsNullOrWhiteSpace(startDate) && DateTime.TryParse(startDate, out DateTime parsedStart))
            {
                start = parsedStart;
            }
            if (!string.IsNullOrWhiteSpace(endDate) && DateTime.TryParse(endDate, out DateTime parsedEnd))
            {
                end = parsedEnd.Date.AddDays(1).AddTicks(-1);
            }

            return (start, end);
        }

        private static string? TryGetPalno(string? payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return null;
            try
            {
                JObject obj = JObject.Parse(payload);
                foreach (string key in new[] { "Palno", "palno", "PalNo", "LoadUnitId", "loadUnitId" })
                {
                    JToken? token = obj[key];
                    if (token != null && token.Type != JTokenType.Null)
                    {
                        return token.ToString();
                    }
                }
            }
            catch
            {
                // 非 JSON 报文忽略
            }
            return null;
        }
    }
}

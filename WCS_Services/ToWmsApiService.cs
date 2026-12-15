using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WCS_Helper; // nan_T 2026-09-09：日志统一走 LogHelper（落库），不再写 txt
using WCS_Helper.Mapper;
using WCS_Models;
using WCS_Models.SqlModel;
using WCS_Models.TESModel;
using WCS_Models.WCSModel.LogModel;
using WCS_Models.WCSModel;
using WCS_Models.WMSModel;
using WCS_Models.PLCModel;
using WCS_Common.Helper;

using WCS_IServices;
namespace WCS_Services
{
    public class ToWmsApiService : IToWmsApiService
    {
        /// <summary>
        /// 创建搬运任务（按《WMS-WCS对接协议》/api/WCS/WMSTaskDis 的任务类型处理）
        /// </summary>
        public WcsReturn newMoveTask(WMSTaskDisModel model)
        {
            // 记录HTTP请求开始
            var startLog = new LogModel
            {
                UserType = "http",
                LogType = "HTTP Request",
                Level = "Info",
                Message = "开始处理容器搬运任务",
                Module = "ToWmsApiService",
                Operation = "newMoveTask",
                Details = $"任务参数: {JsonConvert.SerializeObject(model)}",
                UserId = "System",
                IpAddress = "System",
                CreateTime = DateTimeHelper.CnNow,
                IsArchived = "False"
            };
            LogsDbContext.Insert(startLog);

            // 初始化日志路径
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            string getWCSTaskID()
            {
                long timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
                string guidPart = Guid.NewGuid().ToString("N").Substring(0, 4);
                return $"WCS{timestamp}{guidPart}";
            }

            void WriteLog(string message)
            {
                try
                {
                    string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";
                    // nan_T 2026-09-09：不再写 newMoveTask_log.txt，API 日志统一落 logs 表（来源=API/接口日志）
                    LogHelper.Api("newMoveTask", logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }

            try
            {
                if (model == null)
                    return new WcsReturn { msgType = "F", msgText = "任务不能为空" };
                // 拣选站任务先进入专用派单流程，按 WmsId 判重并返回逐条处理结果。
                if (SortingStationService.Handles(model))
                    return SortingStationService.CreateTask(model);

                // 检查是否已存在相同的任务（使用数据库唯一约束更可靠）
                TescorrespondsWms tescorrespondsWms = TaskDbContext.GetByWmsTaskIdAsync(model.WmsId);
                if (tescorrespondsWms != null)
                {
                    if (tescorrespondsWms.Podid == model.Palno && tescorrespondsWms.CurrentPosition == model.FromLocation && tescorrespondsWms.TargetLocation == model.ToLocation)
                    {
                        WriteLog($"检测到重复任务: {model.WmsId}, 容器号: {model.Palno}");
                        return new WcsReturn { msgType = "F", msgText = "WMS当前任务号已有成功任务", WmsId = model.WmsId };
                    }
                }

                WriteLog("=== 开始处理容器搬运任务 ===");
                WriteLog($"容器号: {model.Palno}, 任务ID: {model.WmsId}, 任务类型: {model.TaskType}");

                DesExt desext = new DesExt();
                TaskExt taskExt = new TaskExt();

                string fromlococation = model.FromLocation,
                    tolococation = model.ToLocation;

                // 起始地映射：优先按站台（口地址）解析，其次按货位解析，最后保留 WMS 原始编码
                StationNameModel fromstationname = StationNameModelCollection.DataList.FirstOrDefault(x => x.WmsStationName == model.FromLocation);
                Storagelocation fromstoragelocation = StoragelocationCollection.DataList.FirstOrDefault(x => x.Wmsreference == model.FromLocation);
                if (fromstationname != null)
                {
                    fromlococation = fromstationname.TesStationName;
                }
                else if (fromstoragelocation != null)
                {
                    fromlococation = fromstoragelocation.Location;
                }
                // nan_T 2026-10-30：字典缺失时保留模型原始编码，避免空引用

                // 目的地映射：命中站台字典即为站台式任务（出库类），否则按货位解析（入库类）
                StationNameModel tostationname = StationNameModelCollection.DataList.FirstOrDefault(x => x.WmsStationName == model.ToLocation);
                Aisles toaisles = AislesCollection.DataList.FirstOrDefault(x => x.WmsReference == model.ToLocation);
                Storagelocation tostoragelocation = StoragelocationCollection.DataList.FirstOrDefault(x => x.Wmsreference == model.ToLocation);

                bool isOutTask;
                if (tostationname != null)
                {
                    tolococation = tostationname.TesStationName;
                    isOutTask = true;
                }
                else if (toaisles != null)
                {
                    tolococation = toaisles.AislesName;
                    isOutTask = false;
                }
                else if (tostoragelocation != null)
                {
                    tolococation = tostoragelocation.Location;
                    isOutTask = false;
                }
                else
                {
                    // nan_T 2026-10-30：字典未命中时按协议任务类型判断方向
                    tolococation = model.ToLocation;
                    isOutTask = IsOutTaskType(model.TaskType);
                }

                if (isOutTask)
                {
                    desext.Unload = 1;
                    taskExt.AutoToRest = 1;
                }
                else
                {
                    desext.Unload = 0;
                    taskExt.AutoToRest = 0;
                }

                WriteLog($"当前目标位置: {model.ToLocation}, 当前TES目标位置{tolococation},当前WMS初始位置: {model.FromLocation},当前TES初始位置{fromlococation}, 任务ID: {model.WmsId}");

                // 出库类任务需检查目标站台是否被占用，被占用则不创建任务
                if (isOutTask)
                {
                    Stationstatus stationstatus = StationstatusCollection.DataList.FirstOrDefault(x => x.StationCode == tolococation);
                    // nan_T 2026-10-30：字典缺失时按未占用处理，避免空引用
                    if (stationstatus != null && stationstatus.Status == "占用")
                    {
                        // nan_T 2026-12-15：原实现把任务写入无人消费的 WMSTaskDis 表并给 WMS 返回 S，
                        // 任务实际会永久搁置；现改为明确返回 F，由 WMS 在站点释放后重试下发。
                        WriteLog($"目标站台 {tolococation} 当前状态为占用，拒绝创建搬运任务，返回 WMS 重试");
                        return new WcsReturn
                        {
                            msgType = "F",
                            msgText = $"目标站台{tolococation}当前状态为占用，请稍后重试",
                            WmsId = model.WmsId
                        };
                    }
                }

                // 组装 TES 创建任务参数（TES 侧模型保持不变）
                var tesModel = new newMoveTaskModel
                {
                    wmsId = model.WmsId,
                    podId = model.Palno,
                    currentPosition = fromlococation,
                    desPosition = tolococation,
                    wmsTaskMessType = model.TaskType,
                    priority = int.TryParse(model.Num, out var priority) ? priority : 0
                };

                // nan_T 2026-12-15：不把 TES 创建失败同时写入自动重发队列，避免 WMS 重发 + 后台重发各建一条 TES 任务；
                // 失败直接返回 F，由 WMS 按协议重试。
                TaskReqsonModel trm = ToTesApiService.CreateMoveTask(tesModel, desext, taskExt, enqueueOnFailure: false); // 创建搬运任务接口
                if (trm.returnUserMsg.Equals("成功"))
                {
                    WriteLog("搬运任务创建成功，保存到数据库...");

                    string wcsId = getWCSTaskID();
                    TescorrespondsWms tescorresponds = new TescorrespondsWms
                    {
                        TesTaskID = trm.data.taskID.ToString(),
                        WmsTaskID = model.WmsId,
                        // nan_T 2026-11-16：按任务类型记录（01入库/02出库/03回库/04紧急出库）
                        WmsTaskType = GetTaskTypeName(model.TaskType),
                        CurrentPosition = fromlococation,
                        Statu = "待执行",
                        CreationTime = DateTimeHelper.CnNow,
                        // nan_T 2026-12-15：完成时间必须由 TES 完成回调写入，创建时保持 null
                        CompletionTime = null,
                        TargetLocation = tolococation,
                        Podid = model.Palno,
                        WcsId = wcsId,
                    };

                    int reinsert = TaskDbContext.InsertDataAsync(tescorresponds);
                    WriteLog($"数据库插入结果: {reinsert} 条记录受影响 , 任务状态为：{tescorresponds.Statu}");

                    // Pallet-Check 站台创建任务后置为占用
                    if (tescorresponds.TargetLocation == "Pallet-Check-F1" || tescorresponds.TargetLocation == "Pallet-Check-F5")
                    {
                        Stationstatus station = StationstatusCollection.DataList.FirstOrDefault(x => x.StationCode == tescorresponds.TargetLocation);
                        // nan_T 2026-10-30：字典缺失时跳过占用回写，避免空引用
                        if (station != null)
                        {
                            station.Status = "占用";
                            TaskDbContext.UpdateStationstatusAsync(station);
                        }
                    }

                    var successLog = new LogModel
                    {
                        UserType = "http",
                        LogType = "Business Success",
                        Level = "Info",
                        Message = "容器搬运任务创建成功",
                        Module = "ToWmsApiService",
                        Operation = "newMoveTask",
                        Details = $"任务ID: {model.WmsId}, 容器号: {model.Palno}, 数据库插入结果: {reinsert}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(successLog);

                    WriteLog("=== 任务处理成功 ===");
                    return new WcsReturn { msgType = "S", msgText = "成功", WmsId = model.WmsId };
                }
                else
                {
                    WriteLog($"创建搬运任务失败: {trm?.returnUserMsg}");

                    var failureLog = new LogModel
                    {
                        UserType = "http",
                        LogType = "Business Error",
                        Level = "Error",
                        Message = "创建搬运任务失败",
                        Module = "ToWmsApiService",
                        Operation = "newMoveTask",
                        Details = $"任务ID: {model.WmsId}, 容器号: {model.Palno}, 错误信息: {trm?.returnUserMsg}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(failureLog);

                    return new WcsReturn { msgType = "F", msgText = trm?.returnUserMsg, WmsId = model.WmsId };
                }
            }
            catch (Exception ex)
            {
                return new WcsReturn { msgType = "E", msgText = ex.Message, WmsId = model.WmsId };
            }
        }

        /// <summary>
        /// nan_T 2026-11-16：WMS 站点释放（应急出库特殊流程）WMS-->WCS-->TES。
        /// 流程：WMS 将应急出库任务下发到拣选口的应急出库口 → 人工搬走货物 →
        ///       WMS 调用本接口 → WCS 映射 TES 站点编码并调用 TES 站点释放接口 → 清除本地站点占用状态。
        /// </summary>
        public WcsReturn releaseStation(StationReleaseModel model)
        {
            try
            {
                if (model == null || string.IsNullOrEmpty(model.StationCode))
                {
                    return new WcsReturn { msgType = "F", msgText = "缺少 StationCode 字段", WmsId = model?.WmsId };
                }

                string wmsStation = model.StationCode.Trim();

                // 1. WMS 站点名 → TES 站点编码（优先出库口映射，其次站点状态表，最后按原始编码透传）
                string tesStationCode = null;

                StationNameModel stationName = StationNameModelCollection.DataList
                    .FirstOrDefault(x => x.WmsStationName == wmsStation);
                if (stationName != null && !string.IsNullOrEmpty(stationName.TesStationName))
                {
                    tesStationCode = stationName.TesStationName;
                }
                else
                {
                    Stationstatus stationstatus = StationstatusCollection.DataList
                        .FirstOrDefault(x => x.WmsStationName == wmsStation || x.StationCode == wmsStation);
                    if (stationstatus != null && !string.IsNullOrEmpty(stationstatus.StationCode))
                    {
                        tesStationCode = stationstatus.StationCode;
                    }
                }

                // 与任务下发保持一致：字典缺失时按 WMS 原始编码透传，避免本地字典未维护导致无法释放
                if (string.IsNullOrEmpty(tesStationCode))
                {
                    tesStationCode = wmsStation;
                }

                // 2. 调用 TES 站点释放接口
                string tesIp = ApiServerCollection.DataList.FirstOrDefault(x => x.Name == "TES")?.IP;
                if (string.IsNullOrEmpty(tesIp))
                {
                    return new WcsReturn { msgType = "F", msgText = "TES接口未配置", WmsId = model.WmsId };
                }

                ToWcsPublicReturnValueL tesResult = ToTesApiService.releaseStation(tesStationCode);
                if (tesResult == null || tesResult.ReturnCode != 0)
                {
                    // nan_T 2026-11-16：优先用业务提示；本地兜底提示为“失败”时改用 ReturnMsg（网络异常等），便于现场定位
                    string userMsg = tesResult?.ReturnUserMsgg?.ToString();
                    string retMsg = tesResult?.ReturnMsg;
                    string msg = (!string.IsNullOrEmpty(userMsg) && userMsg != "失败")
                        ? userMsg
                        : (!string.IsNullOrEmpty(retMsg) ? retMsg : "TES站点释放失败");

                    LogsDbContext.Insert(new LogModel
                    {
                        UserType = "api",
                        LogType = "Business Error",
                        Level = "Error",
                        Message = "应急出库站点释放失败",
                        Module = "ToWmsApiService",
                        Operation = "releaseStation",
                        Details = $"WmsId: {model.WmsId}, WMS站点: {wmsStation}, TES站点: {tesStationCode}, 原因: {model.Reason}, 失败信息: {msg}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    });

                    return new WcsReturn { msgType = "F", msgText = $"TES站点释放失败: {msg}", WmsId = model.WmsId };
                }

                // 3. 清除本地站点占用状态
                Stationstatus localStation = StationstatusCollection.DataList
                    .FirstOrDefault(x => x.StationCode == tesStationCode || x.WmsStationName == wmsStation);
                if (SortingStationService.FindStation(tesStationCode) != null)
                {
                    SortingStationService.ReleaseStation(tesStationCode);
                }
                else if (localStation != null && localStation.Status == "占用")
                {
                    // TES 确认释放成功后，四个拣选口的本地状态写回“空闲”。
                    bool sortingStation = SortingStationService.IsWmsStation(localStation.WmsStationName)
                        || SortingStationService.IsWmsStation(wmsStation)
                        || SortingStationService.FindStation(tesStationCode) != null;
                    localStation.Status = sortingStation ? "空闲" : "出库";
                    int updated = TaskDbContext.UpdateStationstatusAsync(localStation);
                    if (sortingStation)
                    {
                        LogHelper.Api(nameof(releaseStation),
                            $"紧急出库站点释放: WmsId={model.WmsId}, WMS站点={localStation.WmsStationName}, " +
                            $"TES站点={tesStationCode}, 站点状态=占用 → 空闲, 数据库更新行数={updated}",
                            isError: updated <= 0);
                    }
                }

                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Success",
                    Level = "Info",
                    Message = "应急出库站点释放成功",
                    Module = "ToWmsApiService",
                    Operation = "releaseStation",
                    Details = $"WmsId: {model.WmsId}, WMS站点: {wmsStation}, TES站点: {tesStationCode}, 原因: {model.Reason}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new WcsReturn { msgType = "S", msgText = "成功", WmsId = model.WmsId };
            }
            catch (Exception ex)
            {
                return new WcsReturn { msgType = "E", msgText = ex.Message, WmsId = model?.WmsId };
            }
        }

        /// <summary>WMS 全量设置紧急出库站点，不向 TES 下发搬运或释放指令。</summary>
        public EmergencyStationReturn setEmergencyStations(List<string> stationCodes)
        {
            return SortingStationService.SetEmergencyStations(stationCodes);
        }

        /// <summary>
        /// nan_T 2026-11-18：WMS 查询站点流向（WMS-->WCS）。
        /// 数据来源为本地 stationstatus（站点流向）与 stationname（TES 站点映射），不依赖 TES 实时可用。
        /// 入参 StationCodes 为空时返回全部站点。
        /// </summary>
        public StationFlowReturn getStationFlow(StationFlowQueryModel model)
        {
            try
            {
                // 1. 读取站点流向与站点映射字典
                var stationStatusList = StationstatusCollection.DataList ?? new List<Stationstatus>();
                var stationNameList = StationNameModelCollection.DataList ?? new List<StationNameModel>();

                // 2. 按入参过滤（WMS 站点名或 TES 站点编码均可），为空取全部
                var queryCodes = model?.StationCodes?
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .ToList();

                if (queryCodes != null && queryCodes.Count > 0)
                {
                    stationStatusList = stationStatusList
                        .Where(x => queryCodes.Contains(x.StationCode) || queryCodes.Contains(x.WmsStationName))
                        .ToList();
                }

                // 3. 组装返回：补全 TES 出库口映射
                var data = stationStatusList.Select(x =>
                {
                    StationNameModel nameModel = stationNameList
                        .FirstOrDefault(n => n.WmsStationName == x.WmsStationName);

                    return new StationFlowModel
                    {
                        StationCode = x.StationCode,
                        WmsStationName = x.WmsStationName,
                        TesStationName = nameModel?.TesStationName,
                        TesCheckName = string.IsNullOrEmpty(x.TesCheckName) ? nameModel?.TesCheckName : x.TesCheckName,
                        // 查询时将拣选口历史状态“出库”按“空闲”返回给 WMS。
                        Flow = SortingStationService.IsWmsStation(x.WmsStationName) && x.Status == "出库"
                            ? "空闲" : x.Status,
                        IsEmergencyOutbound = x.IsEmergencyOutbound
                    };
                }).ToList();

                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Success",
                    Level = "Info",
                    Message = "WMS查询站点流向成功",
                    Module = "ToWmsApiService",
                    Operation = "getStationFlow",
                    Details = $"查询条件: {(queryCodes != null && queryCodes.Count > 0 ? string.Join(",", queryCodes) : "全部")}, 返回条数: {data.Count}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new StationFlowReturn
                {
                    msgType = "S",
                    msgText = "成功",
                    data = data
                };
            }
            catch (Exception ex)
            {
                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Error",
                    Level = "Error",
                    Message = "WMS查询站点流向异常",
                    Module = "ToWmsApiService",
                    Operation = "getStationFlow",
                    Details = $"查询条件: {JsonConvert.SerializeObject(model?.StationCodes)}, 异常信息: {ex.Message}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new StationFlowReturn
                {
                    msgType = "E",
                    msgText = ex.Message,
                    data = new List<StationFlowModel>()
                };
            }
        }

        /// <summary>
        /// nan_T 2026-12-12：WMS 修改站点流向（WMS-->WCS-->TES）。
        /// 入参沿用 TES 修改流向接口的字段：stationCode / status（11 出库、12 入库、1 禁用）/ ignoreChangeFlowCmd。
        /// WCS 负责 WMS 站点名到 TES 站点编码的映射，TES 调用成功后再同步本地 stationstatus。
        /// </summary>
        public StationFlowSetReturn setStationFlow(TessetStationStatus model)
        {
            try
            {
                if (model == null || string.IsNullOrWhiteSpace(model.stationCode))
                {
                    return new StationFlowSetReturn { msgType = "F", msgText = "缺少 stationCode 字段" };
                }

                if (model.status != 11 && model.status != 12 && model.status != 1)
                {
                    return new StationFlowSetReturn
                    {
                        msgType = "F",
                        msgText = "status 取值错误：11 出库、12 入库、1 禁用",
                        Status = model.status
                    };
                }

                string wmsStation = model.stationCode.Trim();

                // 1. WMS 站点名（或 TES 编码）→ TES 站点编码，口径与 releaseStation 保持一致
                StationNameModel stationName = StationNameModelCollection.DataList
                    .FirstOrDefault(x => x.WmsStationName == wmsStation || x.TesStationName == wmsStation);
                Stationstatus localStation = StationstatusCollection.DataList
                    .FirstOrDefault(x => x.WmsStationName == wmsStation || x.StationCode == wmsStation);

                string tesStationCode = stationName?.TesStationName;
                if (string.IsNullOrEmpty(tesStationCode))
                {
                    tesStationCode = localStation?.StationCode;
                }
                // 字典缺失时按 WMS 原始编码透传，由 TES 侧判定是否存在该站点
                if (string.IsNullOrEmpty(tesStationCode))
                {
                    tesStationCode = wmsStation;
                }

                // nan_T 2026-12-12：站点存在在途任务（预占/占用）时拒绝切换流向，
                // 避免把拣选口派单/释放依赖的状态直接覆盖掉。
                if (localStation != null && (localStation.Status == "预占" || localStation.Status == "占用"))
                {
                    LogsDbContext.Insert(new LogModel
                    {
                        UserType = "api",
                        LogType = "Business Error",
                        Level = "Error",
                        Message = "WMS修改站点流向被拒绝",
                        Module = "ToWmsApiService",
                        Operation = "setStationFlow",
                        Details = $"WMS站点: {wmsStation}, TES站点: {tesStationCode}, 当前状态: {localStation.Status}, 目标流向: {model.status}（存在在途任务）",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    });

                    return new StationFlowSetReturn
                    {
                        msgType = "F",
                        msgText = $"站点{localStation.WmsStationName}当前状态为{localStation.Status}，存在在途任务，请先完成任务或释放后再切换流向",
                        StationCode = tesStationCode,
                        Status = model.status
                    };
                }

                // 2. 调用 TES 修改流向接口
                StationReturn tesResult = new ToTesApiService().setStationStatus(new TessetStationStatus
                {
                    stationCode = tesStationCode,
                    status = model.status,
                    ignoreChangeFlowCmd = model.ignoreChangeFlowCmd
                });

                if (tesResult == null || !"成功".Equals(tesResult.ReturnUserMsg))
                {
                    string userMsg = tesResult?.ReturnUserMsg;
                    string retMsg = tesResult?.ReturnMsg;
                    string msg = !string.IsNullOrEmpty(userMsg) && userMsg != "失败" && userMsg != "系统内部错误"
                        ? userMsg
                        : (!string.IsNullOrEmpty(retMsg) ? retMsg : "TES修改流向失败");

                    LogsDbContext.Insert(new LogModel
                    {
                        UserType = "api",
                        LogType = "Business Error",
                        Level = "Error",
                        Message = "WMS修改站点流向失败",
                        Module = "ToWmsApiService",
                        Operation = "setStationFlow",
                        Details = $"WMS站点: {wmsStation}, TES站点: {tesStationCode}, 目标流向: {model.status}, 失败信息: {msg}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    });

                    return new StationFlowSetReturn
                    {
                        msgType = "F",
                        msgText = $"修改流向失败: {msg}",
                        StationCode = tesStationCode,
                        Status = model.status
                    };
                }

                // 3. TES 成功后同步本地流向，保证任务下发与流向查询口径一致
                string newStatus = model.status == 11 ? "出库" : (model.status == 12 ? "入库" : "禁用");
                string oldStatus = localStation?.Status;
                if (localStation != null)
                {
                    localStation.Status = newStatus;
                    TaskDbContext.UpdateStationstatusAsync(localStation);
                }

                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Success",
                    Level = "Info",
                    Message = "WMS修改站点流向成功",
                    Module = "ToWmsApiService",
                    Operation = "setStationFlow",
                    Details = $"WMS站点: {wmsStation}, TES站点: {tesStationCode}, 流向: {model.status}（{oldStatus ?? "未登记"} → {newStatus}）",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new StationFlowSetReturn
                {
                    msgType = "S",
                    msgText = "成功",
                    StationCode = tesStationCode,
                    Status = model.status,
                    OperationStatus = tesResult.data?.operationStatus
                };
            }
            catch (Exception ex)
            {
                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Error",
                    Level = "Error",
                    Message = "WMS修改站点流向异常",
                    Module = "ToWmsApiService",
                    Operation = "setStationFlow",
                    Details = $"请求参数: {JsonConvert.SerializeObject(model)}, 异常信息: {ex.Message}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new StationFlowSetReturn { msgType = "E", msgText = ex.Message };
            }
        }

        /// <summary>
        /// nan_T 2026-12-12：AGV 卸货完成上报（WMS-->WCS）。
        /// 蓝图：WMS 先创建二段立库入库任务，再调用本接口通知已卸到牙叉机上的具体托盘号。
        /// WCS 登记接驳口托盘号，供外检回退时匹配使用。
        /// </summary>
        public WcsReturn agvUnload(AgvUnloadModel model)
        {
            try
            {
                if (model == null || string.IsNullOrWhiteSpace(model.StationCode))
                {
                    return new WcsReturn { msgType = "F", msgText = "缺少 StationCode 字段", WmsId = model?.WmsId };
                }

                if (string.IsNullOrWhiteSpace(model.Palno))
                {
                    return new WcsReturn { msgType = "F", msgText = "缺少 Palno 字段", WmsId = model.WmsId };
                }

                string stationCode = model.StationCode.Trim();
                string palno = model.Palno.Trim();

                // nan_T 2026-12-12：统一用 WMS 站点名作为登记键，保证外检时能按 st.WmsStationName 查到
                Stationstatus station = StationstatusCollection.DataList
                    .FirstOrDefault(x => x.WmsStationName == stationCode || x.StationCode == stationCode);
                string stationKey = !string.IsNullOrWhiteSpace(station?.WmsStationName)
                    ? station.WmsStationName
                    : stationCode;
                if (station == null)
                {
                    // 字典未配置时不阻断，只告警，避免现场字典未维护导致卸货上报失败
                    LogHelper.Api("agvUnload", $"接驳口{stationCode}在stationstatus中不存在，仅登记托盘号{palno}", true);
                }

                ForkliftService.SetStationPallet(stationKey, palno);

                // nan_T 2026-12-14：WMS 传的 StationCode 是 WMS 站点名（如 OUT01），
                // 需要先经 stationstatus 映射为 TES/PLC 牙叉机编号（OUT01→6001、OUT02→6004），再下发 TO。
                // 映射：6001 → 6002，6004 → 6005。
                string? forkliftCode = ForkliftService.GetForkliftByStation(stationCode);
                string? toTarget = forkliftCode switch
                {
                    ForkliftService.Forklift6001 => "6002",
                    ForkliftService.Forklift6004 => "6005",
                    _ => null
                };

                // nan_T 2026-12-15：AGV 入库托盘离开接驳口（6001/6004）后需释放站点。
                // 收到 AgvUnload 即登记，等 PLC 报牙叉机托盘号由有变空（托盘被 TO 送走）时调用 /api/WMS/PalnoRelease。
                if (forkliftCode != null)
                {
                    ForkliftService.SetInboundRelease(forkliftCode, palno, stationCode, model.WcsId);
                    ForkliftService.SetPendingRelease(forkliftCode, model.WcsId, stationCode);
                    LogHelper.Api("agvUnload",
                        $"AGV入库登记接驳口释放: 牙叉机={forkliftCode}, 站点={stationCode}, 托盘号={palno}, WcsId={model.WcsId}");
                }

                if (toTarget != null)
                {
                    ConveSendMessCollection.Add(new ConveSendMess
                    {
                        MessType = "TO",
                        PLCIP = PlcConfig.GetPlcIpAddress(),
                        // FromLocation 必须是 PLC 工位号（6001/6004），不能直接用 WMS 站点名 OUT01
                        FromLocation = forkliftCode!,
                        ToLocation = toTarget,
                        StUintID = palno,
                        StUnitHeight = "",
                        StUnitWeight = "",
                        CanWrite = "01",
                    });
                }
                else
                {
                    LogHelper.Api("agvUnload", $"接驳口{stationCode}未映射到牙叉机6001/6004，未生成TO指令", true);
                }

                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Success",
                    Level = "Info",
                    Message = "AGV卸货完成上报",
                    Module = "ToWmsApiService",
                    Operation = "agvUnload",
                    Details = $"WmsId: {model.WmsId}, WcsId: {model.WcsId}, 接驳口: {stationCode}, 托盘号: {palno}, TO指令: {(toTarget != null ? $"{forkliftCode}({stationCode})→{toTarget}" : "未生成")}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new WcsReturn { msgType = "S", msgText = "成功", WmsId = model.WmsId };
            }
            catch (Exception ex)
            {
                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Error",
                    Level = "Error",
                    Message = "AGV卸货完成上报异常",
                    Module = "ToWmsApiService",
                    Operation = "agvUnload",
                    Details = $"请求参数: {JsonConvert.SerializeObject(model)}, 异常信息: {ex.Message}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new WcsReturn { msgType = "E", msgText = ex.Message, WmsId = model?.WmsId };
            }
        }

        /// <summary>
        /// nan_T 2026-12-12：查询牙叉机状态（WMS-->WCS）。
        /// WMS 在允许 AGV 卸货前查询，确认牙叉机处于低位。
        /// </summary>
        public ForkliftStateReturn getForkliftState(ForkliftQueryModel model)
        {
            try
            {
                var states = ForkliftService.ReadStates(model?.ForkliftCodes);

                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Success",
                    Level = "Info",
                    Message = "WMS查询牙叉机状态成功",
                    Module = "ToWmsApiService",
                    Operation = "getForkliftState",
                    Details = $"查询条件: {(model?.ForkliftCodes != null && model.ForkliftCodes.Count > 0 ? string.Join(",", model.ForkliftCodes) : "全部")}, 返回条数: {states.Count}, 数据: {JsonConvert.SerializeObject(states)}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new ForkliftStateReturn
                {
                    msgType = "S",
                    msgText = "成功",
                    data = states
                };
            }
            catch (Exception ex)
            {
                LogsDbContext.Insert(new LogModel
                {
                    UserType = "api",
                    LogType = "Business Error",
                    Level = "Error",
                    Message = "WMS查询牙叉机状态异常",
                    Module = "ToWmsApiService",
                    Operation = "getForkliftState",
                    Details = $"查询条件: {JsonConvert.SerializeObject(model?.ForkliftCodes)}, 异常信息: {ex.Message}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });

                return new ForkliftStateReturn
                {
                    msgType = "E",
                    msgText = ex.Message,
                    data = new List<ForkliftStateModel>()
                };
            }
        }

        /// <summary>
        /// 任务类型名称
        /// nan_T 2026-11-16：本项目任务流程只有四种：01 入库任务、02 出库任务、03 回库任务、04 紧急出库任务
        /// </summary>
        private static string GetTaskTypeName(string taskType)
        {
            switch (taskType)
            {
                case "01": return "入库任务";
                case "02": return "出库任务";
                case "03": return "回库任务";
                case "04": return "紧急出库任务";
                default: return taskType;
            }
        }

        /// <summary>
        /// 字典未命中时按任务类型判断是否为出库类任务
        /// nan_T 2026-11-16：02 出库、04 紧急出库为出库方向；01 入库、03 回库为入库方向
        /// </summary>
        private static bool IsOutTaskType(string taskType)
        {
            return taskType == "02" || taskType == "04";
        }
    }
}

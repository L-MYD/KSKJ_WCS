using WCS_Models.TESModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using WCS_Models;
using WCS_Models.WMSModel;
using System.ComponentModel;
using Newtonsoft.Json.Linq;
using WCS_Helper.Mapper;
using WCS_Models.SqlModel;
//using WCS_Common.Enum;
using System.Diagnostics.Eventing.Reader;
using System.Collections;
using WCS_Models.PLCModel;
using WCS_Models.WCSModel;
using WCS_Models.WCSModel.LogModel;
using WCS_Common.Helper;
using System.Security.Cryptography;
//using S7.Net;
using System.Text.RegularExpressions;
using static WCS_Services.AislesCollection;

using WCS_IServices;
namespace WCS_Services
{
    public class ToTesApiService : IToTesApiService
    {
        // nan_T 2026-09-14：WMS 回调基址。数据库可能存尾部带斜杠（如 http://…:5000/），
        // 统一 TrimEnd('/')，避免拼接 "/matrix/sendMsg/…" 时产生双斜杠导致 404
        // nan_T 2026-11-20：Name 去空格并忽略大小写（避免表里写成 "Wms"、"WMS " 时取不到地址导致 Invalid URI）
        string wmsapiip = (ApiServerCollection.DataList
            .FirstOrDefault(x => string.Equals((x.Name ?? "").Trim(), "WMS", StringComparison.OrdinalIgnoreCase))?.IP ?? "")
            .Trim().TrimEnd('/');
        // nan_T 2026-11-09：TES 接口基址。apiserver 表无 TES 记录时取空串，避免静态字段 NRE 导致整个类型初始化失败；
        // 各调用点在 tesapiip 为空时返回“TES接口未配置”，不再抛 TypeInitializationException。
        static string tesapiip = (ApiServerCollection.DataList.FirstOrDefault(x => x.Name == "TES")?.IP ?? "").TrimEnd('/');

        private static readonly SemaphoreSlim InspectionInboundGate = new SemaphoreSlim(1, 1);

        // nan_T 2026-12-13：检测设备（52号外检消息）外检失败时，TES 返回搬运任务的固定起终点
        private const string InspectionReturnFrom = "siaz-H-01";
        private const string InspectionReturnTo = "sion-H-01";

        /// <summary>
        /// nan_T 2026-11-20：WMS 接口基址是否可用。
        /// apiserver 表缺少 Name=WMS 记录、IP 为空或不是 http/https 绝对地址时返回 false，
        /// 避免拼出 "/api/WMS/xxx" 这类相对地址、在 WebRequest.Create 处抛 Invalid URI 直接冒到接口层。
        /// </summary>
        bool IsWmsBaseUrlValid()
        {
            return Uri.TryCreate(wmsapiip, UriKind.Absolute, out Uri uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        /// <summary>
        /// nan_T 2026-11-20：WMS 接口地址不可用时的统一提示
        /// </summary>
        string WmsBaseUrlError()
        {
            return $"WMS接口地址未配置或格式非法：请检查 apiserver 表中 Name=WMS 的 IP（应为 http://IP:端口），当前值：\"{wmsapiip}\"";
        }
        /// <summary>
        /// 从 ErrorReason 中提取托盘号（使用正则表达式，支持多种括号格式）
        /// </summary>
        /// <param name="errorReason">错误原因字符串</param>
        /// <returns>提取的托盘号，如果不符合条件则返回空字符串</returns>
        public static string ExtractPodIdFromErrorReasonRegex(string errorReason)
        {
            // 使用统一的日志方法
            void WriteLog(string message, bool isError = false) => LogHelper.WriteLog("ExtractPodIdFromErrorReasonRegex", message, isError);

            try
            {
                WriteLog($"开始解析 ErrorReason: {errorReason}");

                // 1. 检查 ErrorReason 是否为空或空白
                if (string.IsNullOrWhiteSpace(errorReason))
                {
                    WriteLog("ErrorReason 为空，无法提取托盘号");
                    return string.Empty;
                }

                // 2. 使用正则表达式匹配大括号 {} 或圆括号 () 中的内容
                // 匹配模式：{内容} 或 (内容)
                var pattern = @"[{(]([^)}]+)[})]";
                var match = System.Text.RegularExpressions.Regex.Match(errorReason, pattern);

                if (match.Success)
                {
                    string extractedPodId = match.Groups[1].Value.Trim();
                    WriteLog($"使用正则表达式成功提取托盘号: {extractedPodId}");
                    return extractedPodId;
                }

                WriteLog("ErrorReason 中未找到大括号 {} 或圆括号 () 包裹的内容");
                return string.Empty;
            }
            catch (Exception ex)
            {
                WriteLog($"提取托盘号时发生异常: {ex.Message}", true);
                return string.Empty;
            }
        }

        /// <summary>
        /// nan_T 2026-10-30：判断 TES 任务是否为出库类任务。
        /// 目的地命中站台字典（TesStationName）即为出库；否则按入库（货位/通道）处理。
        /// </summary>
        private static bool IsOutTask(TescorrespondsWms trw)
        {
            if (trw == null || string.IsNullOrEmpty(trw.TargetLocation))
                return false;
            if (trw.WmsTaskType == SortingStationService.PickingTaskType)
                return true;
            // nan_T 2026-12-15：回库任务即使目标命中站台（如外检失败退回 6001/6004），也不能按出库 FO 处理
            if (trw.WmsTaskType == "回库任务")
                return false;
            return StationNameModelCollection.DataList.Any(x => x.TesStationName == trw.TargetLocation);
        }

        /// <summary>
        /// 发送任务
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        /// <param name="enqueueOnFailure">是否把 HTTP 或网络异常的请求写入后台重试队列。</param>
        public static TaskReqsonModel CreateMoveTask(newMoveTaskModel model, DesExt desExt, TaskExt tempte,
            bool enqueueOnFailure = true)
        {
            // 初始化日志路径
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }
            void WriteLog(string message)
            {
                try
                {
                    string logFilePath = Path.Combine(logPath, "CreateMoveTask_log.txt");
                    string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";
                    // nan_T 2026-09-09：不再写 *_log.txt，API 日志统一落 logs 表（来源=API/接口日志）；
                    // 用完全限定名避免被本类内部嵌套的同名 LogHelper 类遮蔽
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }
            // nan_T 2026-09-09：请求地址与报文在 try 外声明，catch 中失败时可直接落重发表
            string serviceAddress = null;
            string strJson = null;
            string requestId = null;
            try
            {
                // nan_T 2026-11-09：本地/未配置 TES 时直接返回明确失败，避免 WebRequest 抛出不透明异常
                if (string.IsNullOrWhiteSpace(tesapiip))
                {
                    return new TaskReqsonModel
                    {
                        returnCode = -1,
                        returnMsg = "TES接口地址未配置（apiserver 表无 Name=TES 记录）",
                        returnUserMsg = "TES接口未配置"
                    };
                }

                serviceAddress = tesapiip + "/tes/apiv2/newMovePodTask";

                // 记录HTTP请求
                TesNewMovePodTaskModel taskmodel = new TesNewMovePodTaskModel();
                taskmodel.PodID = model.podId;
                taskmodel.Destination = model.desPosition;
                taskmodel.SrcType = 1;
                // 沿用 TES 搬运模型自动生成的请求号，BizID 保持模型的默认值 null。
                requestId = taskmodel.RequestID;
                //taskmodel.DesExt = new DesExt();
                //TaskExt tempte = new TaskExt();
                //tempte.AutoToRest = 1;
                //desExt.Unload = 1;
                taskmodel.DesExt = desExt;
                taskmodel.Priority = model.priority; //获取WMS下发的优先级
                taskmodel.TaskExt = tempte;//小车搬运后立即离开                
                //taskmodel.ReplacePodTask = ReplacePodTask;//允许替换托盘任务

                string requestJson = JsonConvert.SerializeObject(taskmodel);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES创建搬运任务API",
                    Module = "ToTesApiService",
                    Operation = "CreateMoveTask",
                    Details = $"请求路径: {serviceAddress}\nWmsId: {model.wmsId}, 托盘: {model.podId}, RequestID: {requestId}" +
                        $"\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                WriteLog("参数为：" + requestJson);

                HttpClient client = new HttpClient();
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                strJson = JsonConvert.SerializeObject(taskmodel);
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                    dataStream.Close();
                }

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                string encoding = response.ContentEncoding;
                if (encoding == null || encoding.Length < 1)
                {
                    encoding = "UTF-8"; //默认编码  
                }

                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding));
                string retString = reader.ReadToEnd();

                TaskReqsonModel result = null;
                try
                {
                    result = JsonConvert.DeserializeObject<TaskReqsonModel>(retString);
                    return result;
                }
                finally
                {
                    // HTTP 请求成功时，TES 仍可能返回业务错误。列表显示结果，详情保留原始报文。
                    // 即使 JSON 反序列化失败，也记录 TES 返回的原文。
                    bool created = result?.returnCode == 0 && result.data?.taskID > 0;
                    string resultMessage = result == null
                        ? "响应为空或无法解析"
                        : $"returnCode={result.returnCode}，{result.returnUserMsg ?? result.returnMsg}，taskID={result.data?.taskID.ToString() ?? "无"}";

                    LogsDbContext.Insert(new LogModel
                    {
                        UserType = "http",
                        LogType = "HTTP Response",
                        Level = created ? "Info" : "Error",
                        Message = $"TES创建搬运任务API响应（WmsId={model.wmsId}）{resultMessage}",
                        Module = nameof(ToTesApiService),
                        Operation = nameof(CreateMoveTask),
                        Details = $"WmsId: {model.wmsId}, 托盘: {model.podId}, RequestID: {requestId}" +
                            $"\n响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    });
                }
            }
            catch (WebException webEx) when (webEx.Response is HttpWebResponse httpResponse)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES创建搬运任务API调用异常",
                    Module = "ToTesApiService",
                    Operation = "CreateMoveTask",
                    Details = $"异常信息: {webEx.Message}\n堆栈跟踪: {webEx.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误响应
                string errorContent;
                using (var stream = webEx.Response.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    errorContent = reader.ReadToEnd();
                }

                // 记录HTTP错误响应
                var errorResponseLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error Response",
                    Level = "Error",
                    Message = $"TES创建搬运任务API错误响应（WmsId={model?.wmsId}）HTTP {(int)httpResponse.StatusCode}",
                    Module = "ToTesApiService",
                    Operation = "CreateMoveTask",
                    Details = $"WmsId: {model?.wmsId}, 托盘: {model?.podId}, RequestID: {requestId}" +
                        $"\nHTTP状态码: {(int)httpResponse.StatusCode}\n错误响应内容: {errorContent}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorResponseLog);

                // nan_T 2026-09-09：HTTP 错误响应，请求落 retry_messages 表由后台自动重发（不再只写 txt）
                if (enqueueOnFailure)
                    RetryRecorder.EnqueueApi(serviceAddress, strJson, model?.podId, "CreateMoveTask",
                        $"HTTP {(int)httpResponse.StatusCode} {httpResponse.StatusCode}: {errorContent}");

                return new TaskReqsonModel
                {
                    returnCode = (int)httpResponse.StatusCode,
                    returnMsg = $"HTTP错误: {httpResponse.StatusCode}",
                    returnUserMsg = errorContent
                };
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = $"TES创建搬运任务API系统异常（WmsId={model?.wmsId}）{ex.Message}",
                    Module = "ToTesApiService",
                    Operation = "CreateMoveTask",
                    Details = $"WmsId: {model?.wmsId}, 托盘: {model?.podId}, RequestID: {requestId}" +
                        $"\n异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // nan_T 2026-09-09：网络/系统异常（连接超时、对端不可达等），请求落 retry_messages 表由后台自动重发
                if (enqueueOnFailure)
                    RetryRecorder.EnqueueApi(serviceAddress, strJson, model?.podId, "CreateMoveTask",
                        $"系统异常: {ex.Message}");

                // nan_T 2026-11-09：区分网络不可达（本地环境无 TES）与其它系统异常，给调用方明确信号
                bool isNetworkError = ex is System.Net.WebException ||
                                      ex is System.Net.Sockets.SocketException ||
                                      ex is System.IO.IOException ||
                                      (ex is HttpRequestException) ||
                                      ex.Message.Contains("无法连接") || ex.Message.Contains("refused") ||
                                      ex.Message.Contains("timed out") || ex.Message.Contains("不可达");
                string userMsg = isNetworkError ? "TES接口不可达" : "系统内部错误";

                return new TaskReqsonModel
                {
                    returnCode = -1,
                    returnMsg = $"调用CreateMoveTask接口失败: {ex.Message}",
                    returnUserMsg = userMsg
                };
            }
        }

        /// <summary>
        /// 更新任务状态
        /// </summary>
        /// <summary>
        /// 更新任务状态（从TES回调接收任务状态）
        /// </summary>
        public async Task receiveTask(ToWcsPublicParameters model, TaskInfo content)
        {
            void WriteLog(string message, bool isError = false) => LogHelper.WriteLog("receiveTask", message, isError);

            try
            {
                model.Content = content;
                WriteLog("=== 开始处理 receiveTask ===");
                WriteLog($"接收到消息: messageID={model.MessageID}, taskID={content.TaskID}");

                // 按 TES 任务号关联本地记录。缺少映射时返回异常，等映射可用后再处理回调。
                WriteLog("开始查询数据库任务映射...");
                TescorrespondsWms trw = TaskDbContext.GetByTesTaskIdAsync(content.TaskID.ToString());

                if (trw == null)
                {
                    WriteLog($"错误: 未找到taskID {content.TaskID} 对应的数据库记录", true);
                    throw new Exception($"未找到taskID {content.TaskID} 对应的WMS任务映射");
                }

                WriteLog($"数据库查询成功: WmsTaskID={trw.WmsTaskID}, WmsTaskType={trw.WmsTaskType}");

                // 拣选站点任务仅处理 TES 的开始、完成和失败消息。
                bool managedSortingTask = SortingStationService.IsManagedTask(trw);
                if (managedSortingTask && content.Status != 2 && content.Status != 4 && content.Status != 5)
                    return;
                // 完成后的延迟开始/失败消息不能覆盖终态，否则重复完成会重新占用已释放站点。
                if (managedSortingTask && content.Status != 4 &&
                    (trw.Statu == "到达拣选点" || trw.Statu == "输送机出库完成" || trw.Statu == "托盘入库完毕" || trw.Statu == "已取消"))
                    return;

                // nan_T 2026-10-30：按《WMS-WCS对接协议》构建任务完成上报请求（POST /api/WMS/WCSTaskFinish）
                WCSTaskFinishModel taskmodel = new WCSTaskFinishModel
                {
                    WcsId = trw.WcsId,
                    WmsId = trw.WmsTaskID,
                    Palno = trw.Podid
                };
                WriteLog($"构建请求对象: wcsid={taskmodel.WcsId}, palno={taskmodel.Palno}");
                // nan_T 2026-12-15：WCS 自发任务（外检失败返回、入库失败退回）没有真实 WMS 任务号，
                // WmsTaskID 直接沿用了 WcsId，用于和 WMS 下发任务区分。
                bool wcsTriggeredTask = !string.IsNullOrWhiteSpace(trw.WmsTaskID)
                    && string.Equals(trw.WmsTaskID, trw.WcsId, StringComparison.OrdinalIgnoreCase);
                int statu = content.Status;
                switch (statu)
                {
                    case 2: // 任务开始
                        if (IsOutTask(trw))
                        {
                            taskmodel.Statu = "SO";
                            trw.Statu = "穿梭车开始执行";
                            WriteLog("任务状态: 穿梭车开始执行 (2 → SO)");
                        }
                        else
                        {
                            taskmodel.Statu = "IS";
                            trw.Statu = "入库开始执行";
                            WriteLog("任务状态: 入库开始执行 (2 → IS)");
                        }
                        break;
                    case 4: // 任务完成
                        if (trw.WmsTaskType == SortingStationService.PickingTaskType)
                        {
                            // 优先用 TES 回报的站点编码或节点查实际站点，无法映射时沿用派单目标。
                            // 本地保存 TES 站点编码，FJ 的 port 回传对应的 WMS 站点编码。
                            var actualStation = SortingStationService.FindStation(content.DesStationCodes)
                                ?? SortingStationService.FindStation(content.DesNodeID)
                                ?? SortingStationService.FindStation(trw.TargetLocation)
                                ?? throw new InvalidOperationException("拣选完成任务缺少OUT04～OUT07实际目标映射");
                            trw.TargetLocation = actualStation.TesStationName;
                            taskmodel.Statu = "FJ";
                            taskmodel.Port = actualStation.WmsStationName;
                            trw.Statu = "到达拣选点";
                            WriteLog($"任务状态: 到达拣选点 (4 → FJ)，实际目标 port={taskmodel.Port}");
                        }
                        else if (IsOutTask(trw))
                        {
                            taskmodel.Statu = "FO";
                            trw.Statu = "输送机出库完成";
                            WriteLog("任务状态: 输送机出库完成 (4 → FO)");
                        }
                        else if (AislesCollection.DataList.FirstOrDefault(x => x.AislesName == trw.TargetLocation) !=
                                 null)
                        {
                            taskmodel.Statu = "IF";
                            trw.Statu = "通道请求深度";
                            WriteLog("任务状态: 通道请求深度 (4 → IF)");
                        }
                        else
                        {
                            taskmodel.Statu = "PF";
                            trw.Statu = "托盘入库完毕";
                            WriteLog("任务状态: 托盘入库完毕 (4 → PF)");
                        }
                        break;
                    case 5: // 任务失败
                        if (content.ErrorCode == 1330012)
                        {
                            taskmodel.Statu = "K";
                            trw.Statu = "空取货";
                            WriteLog("任务状态: 空取货 (5 → K)");
                        }
                        else if (content.ErrorCode == 1330003 || content.ErrorCode == 1380059)
                        {
                            taskmodel.Statu = "C";
                            trw.Statu = "入库双重";
                            WriteLog("任务状态: 入库双重 (5 → C)");
                        }
                        else
                        {
                            // nan_T 2026-10-30：协议未定义其它异常状态，不上报 WMS，仅更新本地状态
                            trw.Statu = "其它异常";
                            WriteLog($"任务状态: 其它异常，异常代码：{content.ErrorCode}，异常内容：{content.ErrorReason}", true);
                            var errorTask = new TescorrespondsWms
                            {
                                TesTaskID = content.TaskID.ToString(),
                                Statu = trw.Statu,
                                CompletionTime = DateTimeHelper.CnNow,
                                TargetLocation = trw.TargetLocation,
                                WcsId = trw.WcsId
                            };
                            int reupdateError = managedSortingTask
                                ? TaskDbContext.UpdateSortingTaskState(errorTask)
                                : TaskDbContext.UpdateStatusAsync(errorTask);
                            WriteLog($"数据库更新结果: {reupdateError} 条记录受影响");
                            return;
                        }
                        break;
                }

                // nan_T 2026-12-15：WCS 自发任务只更新本地状态，
                // 不向 WMS 上报 FO/PF/YC，也不登记 PalnoRelease（WMS 侧没有对应的 WMS 任务号）。
                if (wcsTriggeredTask)
                {
                    var localTask = new TescorrespondsWms
                    {
                        TesTaskID = content.TaskID.ToString(),
                        Statu = trw.Statu,
                        TargetLocation = trw.TargetLocation,
                        WcsId = trw.WcsId,
                        CompletionTime = (content.Status == 4 || content.Status == 5) ? DateTimeHelper.CnNow : null
                    };
                    int localUpdated = TaskDbContext.UpdateStatusAsync(localTask);
                    WriteLog($"WCS自发任务仅更新本地状态: {trw.Statu}, WcsId={trw.WcsId}, TES任务={content.TaskID}, 更新行数={localUpdated}");
                    return;
                }

                // 收到拣选或紧急出库完成时占用目标站点，回库收到最终货位完成 PF 时释放起点。
                // 先保存站点状态再向 WMS 回报，到通道的 IF 继续走申请具体货位流程。
                bool sortingStationCompleted = content.Status == 4 && managedSortingTask
                    && SortingStationService.ApplyCompletion(trw, taskmodel);

                // ★★★ 判断是否需要缓存回调（避免在HTTP响应返回前转发） ★★★
                if (CallbackCache.IsPending(trw.WmsTaskID))
                {
                    // 该任务所属批次尚未返回HTTP响应，缓存此回调
                    CallbackCache.Enqueue(trw.WmsTaskID, taskmodel);
                    WriteLog($"任务 {trw.WmsTaskID} 的回调已缓存，待HTTP响应返回后补发");
                    // 不转发，直接返回
                    return;
                }

                // 否则正常转发给WMS
                WCSTaskFinishReturn getwmsreceiveTaskreturn = await GetWmsreceiveTask(taskmodel);
                WriteLog($"WMS返回状态:{getwmsreceiveTaskreturn?.msgType}");

                if (getwmsreceiveTaskreturn != null && getwmsreceiveTaskreturn.msgType == "S")
                {
                    // nan_T 2026-10-30：Statu=IF 时 WMS 返回具体货位，WCS 按该货位再创建一条搬运任务
                    if (taskmodel.Statu == "IF")
                    {
                        Storagelocation storagelocation = StoragelocationCollection.DataList.FirstOrDefault(x => x.Wmsreference == getwmsreceiveTaskreturn.Addre);
                        if (storagelocation == null)
                        {
                            WriteLog($"WMS 返回货位 {getwmsreceiveTaskreturn.Addre} 在 WCS 货位字典中不存在，无法创建搬运任务", true);
                            return;
                        }

                        newMoveTaskModel tesmodel = new newMoveTaskModel
                        {
                            wmsId = trw.WmsTaskID,
                            podId = trw.Podid,
                            currentPosition = content.DesNodeID,
                            desPosition = storagelocation.Location,
                            priority = 3
                        };
                        DesExt desExt = new DesExt { Unload = 1 };
                        TaskExt taskExt = new TaskExt { AutoToRest = 1 };
                        TaskReqsonModel trm = CreateMoveTask(tesmodel, desExt, taskExt, enqueueOnFailure: false);
                        if (trm?.returnUserMsg == "成功")
                        {
                            WriteLog($"更新任务状态:{trw.Statu}");
                            TescorrespondsWms tcm1 = new TescorrespondsWms
                            {
                                TesTaskID = trm.data.taskID.ToString(),
                                Statu = trw.Statu,
                                CompletionTime = DateTimeHelper.CnNow,
                                TargetLocation = tesmodel.desPosition,
                                WcsId = trw.WcsId
                            };
                            int reupdate1 = TaskDbContext.UpdateStatusAsync(tcm1);
                            WriteLog($"数据库更新结果: {reupdate1} 条记录受影响");
                            WriteLog("=== 处理成功完成 ===");
                        }
                        else
                        {
                            WriteLog($"通道深度搬运任务创建失败: {trm?.returnUserMsg}", true);
                        }
                        return;
                    }

                    WriteLog($"更新任务状态:{trw.Statu}");
                    TescorrespondsWms tcm = new TescorrespondsWms
                    {
                        TesTaskID = content.TaskID.ToString(),
                        Statu = trw.Statu,
                        CompletionTime = DateTimeHelper.CnNow,
                        TargetLocation = trw.TargetLocation,
                        WcsId = trw.WcsId
                    };

                    int reupdate = sortingStationCompleted ? 1 : managedSortingTask
                        ? TaskDbContext.UpdateSortingTaskState(tcm) : TaskDbContext.UpdateStatusAsync(tcm);
                    WriteLog($"数据库更新结果: {reupdate} 条记录受影响");

                    // nan_T 2026-12-14：按现场要求，给 PLC 的指令只保留 AgvUnload 下发的 TO；
                    // 任务完成后原有的 TT（空托盘回垛）、OM（清位）指令不再生成，原有逻辑整体停用。
                    WriteLog("=== 处理成功完成 ===");
                }

                // nan_T 2026-12-12：出库任务送达接驳口后，单独上报托盘到位状态 YC，WMS 据此下发 AGV 任务。
                // 放在 WMS 对 FO 的回执判断之外：托盘已实际到位，即使 FO 回执失败或超时也必须通知 WMS。
                if (taskmodel.Statu == "FO")
                {
                    // nan_T 2026-12-15：出库口释放登记同样放在 FO 回执判断之外。
                    // 原实现只在 WMS 回执 msgType=S 时登记，一旦回执失败/超时就会出现
                    // “YC 已上报、AGV 取货后却没有 PostPalnoRelease”的情况（现场 B0017 即此现象），
                    // 出库口因此一直被占用。这里与 YC 保持一致：托盘实际到位即登记，等 PLC 报
                    // 牙叉机托盘号由有变空（托盘被 AGV 取走）时再调用 /api/WMS/PalnoRelease。
                    string releaseForklift = ForkliftService.GetForkliftByStation(trw.TargetLocation);
                    if (releaseForklift != null)
                    {
                        string? livePalno = PLCService.ForkliftSnapshots.TryGetValue(releaseForklift, out var liveState)
                            ? (liveState?.Palno ?? "").Trim()
                            : null;

                        // 快照尚未建立、或 PLC 未回写牙叉机托盘码时按“未知”处理；
                        // 已有托盘码时必须与本次任务托盘号一致，避免 FO 重复回调时把接驳口上的下一托误登记成待释放。
                        if (string.IsNullOrEmpty(livePalno)
                            || string.Equals(livePalno, (trw.Podid ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            ForkliftService.SetPendingRelease(releaseForklift, trw.WcsId);
                            WriteLog($"FO完成，登记出库口释放: 牙叉机={releaseForklift}, WcsId={trw.WcsId}, " +
                                     $"当前托盘={(string.IsNullOrEmpty(livePalno) ? "未知" : livePalno)}");
                        }
                        else
                        {
                            WriteLog($"FO完成，但牙叉机{releaseForklift}当前托盘{livePalno}与任务托盘{trw.Podid}不一致，不登记出库口释放", true);
                        }
                    }
                    else
                    {
                        // nan_T 2026-12-15：站点未映射到牙叉机时明确留痕，便于现场区分“人工取货口”与“stationstatus 映射缺失”
                        WriteLog($"FO完成，但站点{trw.TargetLocation}未映射到牙叉机6001/6004，不登记出库口释放" +
                                 $"（如该站点为AGV接驳口，请在stationstatus中配置 站点→牙叉机 映射）", true);
                    }

                    await ReportPalletArrive(trw, taskmodel);
                }
            }
            catch (NullReferenceException)
            {
                // 异常处理（略，与原代码相同）
                throw;
            }
            catch (WebException webEx) when (webEx.Response is HttpWebResponse)
            {
                // 异常处理（略）
                throw;
            }
            catch (JsonException)
            {
                // 异常处理（略）
                throw;
            }
            catch (Exception)
            {
                // 异常处理（略）
                throw;
            }
        }

        /// <summary>
        /// 查询TES任务详情
        /// </summary>
        /// <param name="TesTskID">TES任务ID</param>
        public TaskInfo getTaskDetail(string TesTskID)
        {
            try
            {
                HttpClient client = new HttpClient();
                string serviceAddress = tesapiip + "/tes/apiv2/getTaskDetail";

                // 记录HTTP请求
                var requestModel = new getTaskDetail { taskID = TesTskID };
                string requestJson = JsonConvert.SerializeObject(requestModel);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES任务详情API",
                    Module = "ToTesApiService",
                    Operation = "getTaskDetail",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";
                getTaskDetail taskmodel = new getTaskDetail();
                taskmodel.taskID = TesTskID;
                string strJson = JsonConvert.SerializeObject(taskmodel);

                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                    dataStream.Close();
                }

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                string encoding = response.ContentEncoding;
                if (encoding == null || encoding.Length < 1)
                {
                    encoding = "UTF-8"; //默认编码  
                }

                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding));
                string retString = reader.ReadToEnd();

                // 记录HTTP响应
                var httpResponseLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Response",
                    Level = "Info",
                    Message = "TES任务详情API响应",
                    Module = "ToTesApiService",
                    Operation = "getTaskDetail",
                    Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpResponseLog);

                TaskInfo getTask = JsonConvert.DeserializeObject<TaskInfo>(retString);
                return getTask;
            }
            catch (Exception ex)
            {
                // 记录异常信息
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES任务详情API调用异常",
                    Module = "ToTesApiService",
                    Operation = "getTaskDetail",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);
                throw;
            }
        }

        /// <summary>
        /// tes托盘号站点绑定
        /// </summary>
        /// <param name="postPodModel"></param>
        /// <returns></returns>
        public static ContainerShelvingReqson addRongqizd(newMoveTaskModel wmstaskmodel)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/occupyStation";

                // 记录HTTP请求
                ContainerBinding taskmodel2 = new ContainerBinding();
                taskmodel2.warehouseID = "HETU";
                taskmodel2.requestID = wmstaskmodel.wmsId;
                taskmodel2.clientCode = "WCS";
                taskmodel2.podID = wmstaskmodel.podId;
                //TODO 改layoutID
                taskmodel2.layoutID = "600874436849041427";
                taskmodel2.stationCode = wmstaskmodel.currentPosition;
                taskmodel2.podFace = "3.14";//容器朝向

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES站点占用API",
                    Module = "ToTesApiService",
                    Operation = "addRongqizd",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES站点占用API响应",
                            Module = "ToTesApiService",
                            Operation = "addRongqizd",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson result = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES站点占用API调用异常",
                    Module = "ToTesApiService",
                    Operation = "addRongqizd",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES站点占用API错误响应",
                            Module = "ToTesApiService",
                            Operation = "addRongqizd",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ContainerShelvingReqson>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return new ContainerShelvingReqson
                            {
                                returnCode = (int)errorResponse.StatusCode,
                                returnMsg = errorContent,
                                returnUserMsg = $"HTTP错误: {errorResponse.StatusCode}"
                            };
                        }
                    }
                }

                // 其他类型的异常
                return new ContainerShelvingReqson
                {
                    returnCode = -1,
                    returnMsg = ex.Message,
                    returnUserMsg = "网络请求异常"
                };
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES站点占用API系统异常",
                    Module = "ToTesApiService",
                    Operation = "addRongqizd",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return new ContainerShelvingReqson
                {
                    returnCode = -1,
                    returnMsg = ex.Message,
                    returnUserMsg = "系统异常"
                };
            }
        }

        /// <summary>
        /// 清除站点
        /// </summary>
        /// <param name="station"></param>
        /// <returns></returns>
        public static ToWcsPublicReturnValueL releaseStation(string station)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/releaseStation";

                // 记录HTTP请求
                releaseStation taskmodel2 = new releaseStation();
                taskmodel2.RequestID = Guid.NewGuid().ToString("N");
                taskmodel2.stationCode = station;

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES释放站点API",
                    Module = "ToTesApiService",
                    Operation = "releaseStation",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES释放站点API响应",
                            Module = "ToTesApiService",
                            Operation = "releaseStation",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson parm = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        ToWcsPublicReturnValueL result = new ToWcsPublicReturnValueL(parm.returnCode, parm.returnMsg, parm.returnUserMsg, parm.data);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES释放站点API调用异常",
                    Module = "ToTesApiService",
                    Operation = "releaseStation",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES释放站点API错误响应",
                            Module = "ToTesApiService",
                            Operation = "releaseStation",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ToWcsPublicReturnValueL>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return ToWcsPublicReturnValueL.Error($"HTTP错误: {errorResponse.StatusCode}");
                        }
                    }
                }

                // 其他类型的异常
                return ToWcsPublicReturnValueL.Error("网络请求异常");
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES释放站点API系统异常",
                    Module = "ToTesApiService",
                    Operation = "releaseStation",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return ToWcsPublicReturnValueL.Error("系统异常");
            }
        }

        /// <summary>
        /// 取消任务
        /// </summary>
        /// <param name="cancelTask"></param>
        /// <returns></returns>
        public static ToWcsPublicReturnValueL cancelTask(CancelTask cancelTask)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/cancelTask";

                // 记录HTTP请求
                CancelTask taskmodel2 = new CancelTask();
                taskmodel2 = cancelTask;
                taskmodel2.taskID = cancelTask.taskID;
                taskmodel2.RequestID = cancelTask.taskID.ToString();

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES取消任务API",
                    Module = "ToTesApiService",
                    Operation = "cancelTask",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES取消任务API响应",
                            Module = "ToTesApiService",
                            Operation = "cancelTask",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson parm = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        ToWcsPublicReturnValueL result = new ToWcsPublicReturnValueL(parm.returnCode, parm.returnMsg, parm.returnUserMsg, parm.data);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES取消任务API调用异常",
                    Module = "ToTesApiService",
                    Operation = "cancelTask",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES取消任务API错误响应",
                            Module = "ToTesApiService",
                            Operation = "cancelTask",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ToWcsPublicReturnValueL>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return ToWcsPublicReturnValueL.Error($"HTTP错误: {errorResponse.StatusCode}");
                        }
                    }
                }

                // 其他类型的异常
                return ToWcsPublicReturnValueL.Error("网络请求异常");
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES取消任务API系统异常",
                    Module = "ToTesApiService",
                    Operation = "cancelTask",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return ToWcsPublicReturnValueL.Error("系统异常");
            }
        }

        /// <summary>
        /// 申请入库
        /// </summary>
        /// <returns></returns>
        public async Task receiveTaskPallent(ToWcsPublicParameters model, InspectionContent content)
        {
            // 初始化日志路径
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            void WriteLog(string message, bool isError = false)
            {
                try
                {
                    string logFilePath = Path.Combine(logPath, "receiveTaskPallent_log.txt");
                    string logMessage = $"[{DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}] {(isError ? "错误" : "信息")}: {message}{Environment.NewLine}";
                    // nan_T 2026-09-09：不再写 *_log.txt，API 日志统一落 logs 表（来源=API/接口日志）；
                    // 用完全限定名避免被本类内部嵌套的同名 LogHelper 类遮蔽
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }

            await InspectionInboundGate.WaitAsync();
            try
            {
                if (model == null || model.MessageID <= 0 || content?.Signal == null)
                    throw new ArgumentException("外检消息缺少有效的messageID、content或signal");

                model.Content = content;
                WriteLog("=== 开始处理 receiveTaskPallent ===");
                WriteLog($"接收到外检消息: messageType={model.MessageType}, messageID={model.MessageID}, 检测设备号={content.RobotId}, 站点={content.StationCode}, 托盘={content.Signal.BarCode}");

                // 拿到对应的对象之后，我们就把这个对象中的wmsid,跟wms的类型一起拿到
                if (content.Signal.ErrorCode == 0)
                {
                    if (string.IsNullOrWhiteSpace(content.StationCode) || string.IsNullOrWhiteSpace(content.Signal.BarCode))
                        throw new ArgumentException("外检消息缺少stationCode或托盘条码");
                    if (content.Signal.SignalBody?.SizeCheck == null)
                        throw new ArgumentException("外检消息缺少signalBody.sizeCheck");

                    // nan_T 2026-10-30：按《WMS-WCS对接协议》构建托盘入库申请（POST /api/WMS/PalnoApply）
                    PalnoApplyModel taskmodel = new PalnoApplyModel
                    {
                        // 同一TES消息重发沿用同一流水号，重启后也能识别已派任务。
                        WcsId = $"WCS{model.MessageID}",
                        Palno = content.Signal.BarCode          // 容器号
                    };
                    TescorrespondsWms existingTask = TaskDbContext.GetInspectionInboundTask(taskmodel.WcsId);
                    if (existingTask != null)
                    {
                        if (existingTask.Podid != taskmodel.Palno || string.IsNullOrWhiteSpace(existingTask.TesTaskID))
                            throw new InvalidOperationException($"外检流水{taskmodel.WcsId}已有派单记录，状态={existingTask.Statu}，请核对TES任务后处理，不自动重复派单");
                        WriteLog($"外检消息已处理，跳过重复派单: wcsId={existingTask.WcsId}, TES任务={existingTask.TesTaskID}");
                        return;
                    }
                    //WriteLog($"接收到消息: StationCode={content.StationCode}, WMSstationName={StationNameModelCollection.DataList.FirstOrDefault(x => x.TesCheckName == content.StationCode).WmsStationName} ,");
                    // nan_T 2026-12-19：匹配入库站点时去掉两侧空格并兼容数字流向（12），
                    // 快照落后于数据库时先强制刷新一次，仍找不到则在异常里带上当前实际配置，便于现场定位。
                    string stationCodeKey = (content.StationCode ?? "").Trim();
                    Stationstatus st = FindInboundStation(stationCodeKey);
                    if (st == null)
                    {
                        StationstatusCollection.Reload();
                        st = FindInboundStation(stationCodeKey);
                    }
                    if (st == null)
                    {
                        string currentConfig = string.Join(" / ", StationstatusCollection.DataList
                            .Where(x => (x.TesCheckName ?? "").Trim() == stationCodeKey || (x.StationCode ?? "").Trim() == stationCodeKey)
                            .Select(x => $"站点={x.StationCode}, 检查点={x.TesCheckName}, 当前流向={x.Status}")
                            .DefaultIfEmpty("stationstatus 中无该站点/检查点配置"));
                        throw new InvalidOperationException(
                            $"未找到入库站点: tescheckname={stationCodeKey}，当前配置: {currentConfig}；" +
                            $"请先由 WMS 调用 SetStationFlow 将该站点切换为入库流向（status=12）");
                    }
                    if (string.IsNullOrWhiteSpace(st.WmsStationName))
                        throw new InvalidOperationException($"外检站点{content.StationCode}未配置WMS申请点wmsstationname");

                    // nan_T 2026-12-12：校验 AGV 卸货上报的托盘号与外检扫码是否一致，不一致时以外检扫码为准并告警
                    string registeredPalno = ForkliftService.GetStationPallet(st.WmsStationName);
                    if (!string.IsNullOrWhiteSpace(registeredPalno) && registeredPalno != taskmodel.Palno)
                    {
                        WriteLog($"AGV卸货上报托盘={registeredPalno}，外检扫码={taskmodel.Palno}，不一致，以外检扫码为准", true);
                    }
                    // 外检已取到实际托盘号，清掉该站点的卸货登记，避免影响下一托
                    ForkliftService.SetStationPallet(st.WmsStationName, "");

                    taskmodel.ApplyLocation = st.WmsStationName;//申请点（站点号）

                    // nan_T 2026-10-30：容器高度 2100mm 按高（H）上报，其余按矮（L）上报
                    int heightMm = content.Signal.SignalBody.SizeCheck.Height;
                    taskmodel.Height = heightMm >= 2100 ? "H" : "L";

                    WriteLog($"构建请求对象: wcsId={taskmodel.WcsId}, palno={taskmodel.Palno}, height={taskmodel.Height}");

                    PalnoApplyReturn wmsToWcsReturn = await GetPalnoApply(taskmodel);
                    if (wmsToWcsReturn == null || wmsToWcsReturn.msgType != "S")
                    {
                        // nan_T 2026-12-14：申请入库失败（返回 F/异常）时，按「未组盘」同一套规则退回托盘，
                        // 不再只抛异常把托盘丢在外检工位。
                        string applyFailReason = $"WMS托盘入库申请失败({wmsToWcsReturn?.msgType} {wmsToWcsReturn?.msgText})";
                        WriteLog(applyFailReason, true);
                        await HandleInspectionInboundFailed(model, content, st, taskmodel.Palno, applyFailReason);
                    }

                    // nan_T 2026-12-12：场景二 WMS 未返回通道号，说明托盘未组盘。
                    // 先上报入库回退通知；回退成功后再把该入库站点在 TES 的流向切换为出库，等待人工处理。
                    // 注意：必须先判断 ToLocation，避免 WMS 同时不返回 WmsId 时漏掉回退通知。
                    if (string.IsNullOrWhiteSpace(wmsToWcsReturn.ToLocation))
                    {
                        await HandleInspectionInboundFailed(model, content, st, taskmodel.Palno, "WMS未返回通道号，托盘未组盘");
                    }

                    if (string.IsNullOrWhiteSpace(wmsToWcsReturn.WmsId))
                        throw new InvalidOperationException("WMS入库申请成功回执缺少WmsId，无法创建首段搬运任务");

                    existingTask = TaskDbContext.GetInspectionInboundTask(taskmodel.WcsId, wmsToWcsReturn.WmsId);
                    if (existingTask != null)
                    {
                        if (existingTask.Podid != taskmodel.Palno || string.IsNullOrWhiteSpace(existingTask.TesTaskID))
                            throw new InvalidOperationException($"WMS任务{wmsToWcsReturn.WmsId}已有派单记录，状态={existingTask.Statu}，请核对TES任务后处理，不自动重复派单");
                        WriteLog($"WMS任务已派单，跳过重复创建: WMS任务={existingTask.WmsTaskID}, TES任务={existingTask.TesTaskID}");
                        return;
                    }

                    Aisles aisle = AislesCollection.DataList.FirstOrDefault(x => x.WmsReference == wmsToWcsReturn.ToLocation);
                    if (aisle == null || string.IsNullOrWhiteSpace(aisle.AislesName))
                        throw new InvalidOperationException($"WMS通道{wmsToWcsReturn.ToLocation}未配置有效的Aisles.WmsReference→AislesName映射");

                    // 业务起点使用外检上报的TES站点；TES接口仍按托盘当前位置取货。
                    TescorrespondsWms inboundTask = new TescorrespondsWms
                    {
                        WcsId = taskmodel.WcsId,
                        WmsTaskID = wmsToWcsReturn.WmsId,
                        TesTaskID = "",
                        WmsTaskType = "入库任务",
                        CurrentPosition = content.StationCode,
                        TargetLocation = aisle.AislesName,
                        Podid = taskmodel.Palno,
                        Statu = "首段任务创建中",
                        CreationTime = DateTimeHelper.CnNow
                    };
                    // 先持久化派单记录；TES超时或结果无法保存时，重发消息不盲目再次派车。
                    if (TaskDbContext.InsertDataAsync(inboundTask) <= 0)
                        throw new InvalidOperationException("保存入库首段派单记录失败，未调用TES创建任务");

                    newMoveTaskModel tesModel = new newMoveTaskModel
                    {
                        wmsId = inboundTask.WmsTaskID,
                        podId = inboundTask.Podid,
                        currentPosition = inboundTask.CurrentPosition,
                        desPosition = inboundTask.TargetLocation,
                        wmsTaskMessType = "01",
                        priority = 3
                    };
                    WriteLog($"创建入库首段任务: wcsId={inboundTask.WcsId}, WMS任务={inboundTask.WmsTaskID}, 托盘={inboundTask.Podid}, TES起点={inboundTask.CurrentPosition}, WMS通道={wmsToWcsReturn.ToLocation}, TES通道={inboundTask.TargetLocation}");
                    TaskReqsonModel tesResult = CreateMoveTask(tesModel,
                        new DesExt { Unload = 0 }, new TaskExt { AutoToRest = 0 }, enqueueOnFailure: false);
                    if (tesResult == null || tesResult.returnCode != 0 || tesResult.data == null || tesResult.data.taskID <= 0)
                        throw new InvalidOperationException($"TES首段任务未确认创建成功: {tesResult?.returnMsg} {tesResult?.returnUserMsg}；已保留派单记录，请核对TES后处理");

                    inboundTask.TesTaskID = tesResult.data.taskID.ToString();
                    inboundTask.Statu = "待执行";
                    if (TaskDbContext.UpdateStatusAsync(inboundTask) <= 0)
                        throw new InvalidOperationException($"TES首段任务{inboundTask.TesTaskID}已创建，但任务关联保存失败，请核对后补录，不要重复派单");
                    WriteLog($"入库首段任务创建并保存成功: wcsId={inboundTask.WcsId}, WMS任务={inboundTask.WmsTaskID}, TES任务={inboundTask.TesTaskID}");
                    TaskDbContext.DeleteEmptyPodIDApply(taskmodel.Palno);//成功后删除
                    return;
                }
                else
                {
                    // nan_T 2026-12-12：场景一 TES 上报外检失败，托盘退回立库接驳口，
                    // 上报 WMS 入库回退通知；WMS 归档原入库任务并下发 AGV 返线任务。
                    // nan_T 2026-12-13：按外检工位分流：
                    //   检测设备（52号）：给 TES 下发返回搬运任务（siaz-H-01→sion-H-01，到达后放下托盘），不调 WMS 回退；
                    //   6002/6005：PLC 会自动把托盘退回牙叉机（6002→6001、6005→6004），这里只登记待回退，
                    //              等牙叉机“低位 + 可以取货”时由 PLC 采集循环调用入库回退接口上报托盘号和外检失败原因；
                    //   其他工位：保持原有立即上报逻辑。
                    string backPalno = content.Signal.BarCode;
                    // nan_T 2026-12-15：52号外检的托盘号在 content.result.podID，扫码失败时 signal.barCode 可能为空，
                    // 用 podID 兜底，保证外检失败仍能下发 TES 返回任务。
                    if (string.IsNullOrWhiteSpace(backPalno) && model.MessageType == 52)
                    {
                        backPalno = (content.PodId ?? "").Trim();
                    }
                    string backReason = $"外检失败(ErrorCode={content.Signal.ErrorCode})";
                    if (content.Signal.ErrorReasons != null && content.Signal.ErrorReasons.Count > 0)
                    {
                        backReason = $"{backReason}:{string.Join(";", content.Signal.ErrorReasons)}";
                    }

                    if (string.IsNullOrWhiteSpace(backPalno))
                    {
                        // nan_T 2026-12-14：托盘线扫码失败（50 消息没有托盘条码）时，托盘号改由 PLC DB102 牙叉机托盘码提供：
                        // 先登记待回退（托盘号留空），等牙叉机“低位 + 可以取货”时读取 DB102 托盘码再上报 PalnoInboundRollback。
                        string failStation = (content.StationCode ?? "").Trim();
                        string failForklift = ForkliftService.GetForkliftByInspectionStation(failStation);
                        if (model.MessageType == 50 && failForklift != null)
                        {
                            Stationstatus failStationStatus = StationstatusCollection.DataList
                                .FirstOrDefault(x => (x.TesCheckName ?? "").Trim() == failStation)
                                ?? StationstatusCollection.DataList.FirstOrDefault(x => (x.StationCode ?? "").Trim() == failStation);
                            string failPort = !string.IsNullOrWhiteSpace(failStationStatus?.WmsStationName)
                                ? failStationStatus.WmsStationName
                                : failStation;

                            // 托盘已退回，清掉 AGV 卸货登记
                            ForkliftService.SetStationPallet(failPort, "");
                            ForkliftService.SetPendingRollback(failForklift, new PalletReturnModel
                            {
                                WcsId = $"WCS{model.MessageID}",
                                Palno = "",
                                OutPort = failPort,
                                Reason = $"{backReason}(扫码失败)"
                            });
                            WriteLog($"外检扫码失败，已登记待回退: 外检工位={failStation}, 牙叉机={failForklift}，托盘号待牙叉机到位后从DB102读取");
                        }
                        else
                        {
                            // nan_T 2026-12-15：52号已用 result.podID 兜底，仍为空说明报文既无条码也无托盘号
                            WriteLog($"外检失败且无法取得托盘号（signal.barCode 与 result.podID 均为空），无法下发返回任务/回退上报: messageType={model.MessageType}, 站点={content.StationCode}", true);
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(backPalno))
                    {
                        // nan_T 2026-12-13：检测设备（52号外检消息）外检失败，给 TES 下发返回搬运任务
                        // （siaz-H-01→sion-H-01，到达后放下托盘），按约定不再调用 WMS 入库回退接口。
                        if (model.MessageType == 52)
                        {
                            await CreateInspectionFailReturnTask(model, backPalno, backReason);
                            return;
                        }

                        try
                        {
                            Stationstatus backStation = StationstatusCollection.DataList
                                .FirstOrDefault(x => (x.TesCheckName ?? "").Trim() == (content.StationCode ?? "").Trim())
                                ?? StationstatusCollection.DataList.FirstOrDefault(x => (x.StationCode ?? "").Trim() == (content.StationCode ?? "").Trim());
                            string outPort = !string.IsNullOrWhiteSpace(backStation?.WmsStationName)
                                ? backStation.WmsStationName
                                : content.StationCode;

                            // nan_T 2026-12-12：托盘已退回，清掉 AGV 卸货登记
                            ForkliftService.SetStationPallet(outPort, "");

                            string rollbackForklift = ForkliftService.GetForkliftByInspectionStation(content.StationCode);
                            if (rollbackForklift != null)
                            {
                                ForkliftService.SetPendingRollback(rollbackForklift, new PalletReturnModel
                                {
                                    WcsId = $"WCS{model.MessageID}",
                                    Palno = backPalno,
                                    OutPort = outPort,
                                    Reason = backReason
                                });
                                WriteLog($"外检失败，托盘待回退: palno={backPalno}, 外检工位={content.StationCode}, 牙叉机={rollbackForklift}，等待牙叉机低位可取货后上报入库回退");
                            }
                            else
                            {
                                WmsSimpleReturn backReturn = await PostPalletReturn(new PalletReturnModel
                                {
                                    WcsId = $"WCS{model.MessageID}",
                                    Palno = backPalno,
                                    OutPort = outPort,
                                    Reason = backReason
                                });
                                WriteLog($"入库回退通知: palno={backPalno}, 接驳口={outPort}, WMS返回={backReturn?.msgType} {backReturn?.msgText}");
                            }
                        }
                        catch (Exception backEx)
                        {
                            // 回退上报失败不能影响外检主流程异常处理
                            WriteLog($"入库回退通知失败: palno={backPalno}, 异常={backEx.Message}", true);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 记录异常信息
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "轨道申请入库处理异常",
                    Module = "ToTesApiService",
                    Operation = "receiveTaskPallent",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 原有的异常处理逻辑保持不变
                if (ex is NullReferenceException nullEx)
                {
                    string errorDetail = "空引用异常 - ";
                    if (content == null) errorDetail += "model.content 为null";
                    else if (content.Signal?.BarCode == null) errorDetail += "content.Signal.BarCode托盘号 为null";
                    else errorDetail += nullEx.Message;

                    WriteLog($"{errorDetail}{Environment.NewLine}堆栈跟踪: {nullEx.StackTrace}", true);
                    throw new Exception($"空引用错误: {errorDetail}", nullEx);
                }
                else if (ex is WebException webEx && webEx.Response is HttpWebResponse httpResponse)
                {
                    string responseContent;
                    using (var stream = webEx.Response.GetResponseStream())
                    using (var reader = new StreamReader(stream))
                    {
                        responseContent = reader.ReadToEnd();
                    }

                    WriteLog($"HTTP请求失败: {httpResponse.StatusCode} {httpResponse.StatusDescription}{Environment.NewLine}响应内容: {responseContent}{Environment.NewLine}堆栈跟踪: {webEx.StackTrace}", true);
                    throw new Exception($"WMS API调用失败: {httpResponse.StatusCode} - {responseContent}", webEx);
                }
                else if (ex is JsonException jsonEx)
                {
                    WriteLog($"JSON解析错误: {jsonEx.Message}{Environment.NewLine}堆栈跟踪: {jsonEx.StackTrace}", true);
                    throw new Exception("响应数据格式错误", jsonEx);
                }
                else
                {
                    string exceptionType = ex.GetType().FullName;
                    string errorMessage = $"{exceptionType}: {ex.Message}{Environment.NewLine}堆栈跟踪: {ex.StackTrace}";

                    // 根据异常类型提供更具体的错误信息
                    if (ex is ArgumentException) errorMessage = $"参数错误 - {ex.Message}";
                    else if (ex is IOException) errorMessage = $"IO操作错误 - {ex.Message}";
                    else if (ex is TimeoutException) errorMessage = $"请求超时 - {ex.Message}";

                    WriteLog(errorMessage, true);
                    throw new Exception($"处理任务时发生错误: {ex.Message}", ex);
                }
            }
            finally
            {
                InspectionInboundGate.Release();
            }
        }

        /// <summary>
        /// nan_T 2026-12-13：检测设备外检失败时给 TES 下发返回搬运任务。
        /// 固定从 siaz-H-01 搬到 sion-H-01。
        /// </summary>
        /// <param name="model">TES 外检消息头</param>
        /// <param name="palno">实际退回的托盘号</param>
        /// <param name="reason">外检失败原因</param>
        private Task CreateInspectionFailReturnTask(ToWcsPublicParameters model, string palno, string reason)
        {
            return CreateTesReturnTask(model, palno, InspectionReturnFrom, InspectionReturnTo, reason, "InspectionReturnTask");
        }

        /// <summary>
        /// nan_T 2026-12-13：通用 TES 返回搬运任务（WCS 触发，没有 WMS 任务号）。
        /// DesExt.Unload=1（到达后放下托盘，必须传），并写入 TescorrespondsWms 供后续任务状态回调匹配。
        /// </summary>
        /// <param name="model">TES 外检消息头</param>
        /// <param name="palno">退回的托盘号</param>
        /// <param name="fromPosition">退回起点（外检工位）</param>
        /// <param name="toPosition">退回终点（牙叉机）</param>
        /// <param name="reason">退回原因</param>
        /// <param name="logOperation">日志操作名</param>
        private Task CreateTesReturnTask(ToWcsPublicParameters model, string palno, string fromPosition,
            string toPosition, string reason, string logOperation)
        {
            string wcsId = $"WCS{model.MessageID}";
            TescorrespondsWms existing = TaskDbContext.GetInspectionInboundTask(wcsId);
            if (existing != null)
            {
                if (existing.Podid != palno || string.IsNullOrWhiteSpace(existing.TesTaskID))
                    throw new InvalidOperationException($"外检流水{wcsId}已有返回任务记录，状态={existing.Statu}，请核对TES任务后处理，不自动重复派单");
                WCS_Helper.LogHelper.Api(logOperation,
                    $"返回搬运任务已下发，跳过重复派单: palno={palno}, TES任务={existing.TesTaskID}");
                return Task.CompletedTask;
            }

            WCS_Helper.LogHelper.Api(logOperation,
                $"下发TES返回搬运任务: palno={palno}, {fromPosition}→{toPosition}, 原因={reason}");

            var returnTask = new TescorrespondsWms
            {
                WcsId = wcsId,
                // 该任务由 WCS 触发，没有 WMS 任务号，沿用 WCS 流水号便于回调时能带到 WMS
                WmsTaskID = wcsId,
                TesTaskID = "",
                WmsTaskType = "回库任务",
                CurrentPosition = fromPosition,
                TargetLocation = toPosition,
                Podid = palno,
                Statu = "首段任务创建中",
                CreationTime = DateTimeHelper.CnNow
            };
            if (TaskDbContext.InsertDataAsync(returnTask) <= 0)
                throw new InvalidOperationException("保存返回搬运任务记录失败，未调用TES创建任务");

            newMoveTaskModel tesModel = new newMoveTaskModel
            {
                wmsId = wcsId,
                podId = palno,
                currentPosition = fromPosition,
                desPosition = toPosition,
                wmsTaskMessType = "03",
                priority = 3
            };
            // Unload=1：到达后退回位置后放下托盘，不能漏传
            TaskReqsonModel tesResult = CreateMoveTask(tesModel,
                new DesExt { Unload = 1 }, new TaskExt { AutoToRest = 1 }, enqueueOnFailure: false);
            if (tesResult == null || tesResult.returnCode != 0 || tesResult.data == null || tesResult.data.taskID <= 0)
                throw new InvalidOperationException($"TES返回搬运任务未确认创建成功: {tesResult?.returnMsg} {tesResult?.returnUserMsg}；已保留任务记录，请核对TES后处理");

            returnTask.TesTaskID = tesResult.data.taskID.ToString();
            returnTask.Statu = "待执行";
            if (TaskDbContext.UpdateStatusAsync(returnTask) <= 0)
                throw new InvalidOperationException($"TES返回搬运任务{returnTask.TesTaskID}已创建，但任务关联保存失败，请核对后补录，不要重复派单");

            WCS_Helper.LogHelper.Api(logOperation,
                $"返回搬运任务创建成功: palno={palno}, TES任务={returnTask.TesTaskID}, {fromPosition}→{toPosition}, Unload=1");
            return Task.CompletedTask;
        }

        /// <summary>
        /// nan_T 2026-12-14：外检成功后入库环节失败（WMS 申请入库失败，或申请成功但未返回通道号）的统一退回处理。
        /// 6002/6005（有牙叉机映射）：先把工位流向切为出库，再下 TES 返回任务退回牙叉机（6002→6001、6005→6004），
        /// 不调 WMS 回退接口；其他工位：调 /api/WMS/PalnoInboundRollback，成功后再把入库站点切为出库。
        /// 处理完抛异常终止派单（托盘已退回，不再建入库任务）。
        /// </summary>
        private async Task HandleInspectionInboundFailed(ToWcsPublicParameters model, InspectionContent content,
            Stationstatus st, string palno, string reason)
        {
            void WriteLog(string message, bool isError = false)
            {
                WCS_Helper.LogHelper.Api("HandleInspectionInboundFailed", message, isError);
                Console.WriteLine($"[{DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}] {(isError ? "错误" : "信息")}: {message}");
            }

            string inspectionStation = (content.StationCode ?? "").Trim();
            string rollbackForklift = ForkliftService.GetForkliftByInspectionStation(inspectionStation);
            if (rollbackForklift != null)
            {
                // nan_T 2026-12-14：切换流向的是牙叉机 6001/6004，不是外检工位 6002/6005
                try
                {
                    StationReturn switchResult = setStationStatus(new TessetStationStatus
                    {
                        stationCode = rollbackForklift,
                        status = 11
                    });
                    WriteLog($"{reason}，牙叉机{rollbackForklift}流向切换为出库: {switchResult?.ReturnUserMsg}");
                }
                catch (Exception switchEx)
                {
                    WriteLog($"{reason}，牙叉机{rollbackForklift}流向切换失败: {switchEx.Message}", true);
                }

                await CreateTesReturnTask(model, palno, inspectionStation, rollbackForklift, reason, "InspectionReturnTask");
                throw new InvalidOperationException($"{reason}；已将牙叉机{rollbackForklift}切换为出库流向并下发TES返回任务 {inspectionStation}→{rollbackForklift}，不调用入库回退接口");
            }

            string outPort = !string.IsNullOrWhiteSpace(st.WmsStationName)
                ? st.WmsStationName
                : (content.StationCode ?? "");
            WriteLog($"{reason}: palno={palno}, 接驳口={outPort}", true);

            bool rollbackSuccess = false;
            try
            {
                WmsSimpleReturn backReturn = await PostPalletReturn(new PalletReturnModel
                {
                    WcsId = $"WCS{model.MessageID}",
                    Palno = palno,
                    OutPort = outPort,
                    Reason = reason
                });
                rollbackSuccess = backReturn != null && backReturn.msgType == "S";
                WriteLog($"{reason}，入库回退通知: palno={palno}, 接驳口={outPort}, WMS返回={backReturn?.msgType} {backReturn?.msgText}");
            }
            catch (Exception backEx)
            {
                WriteLog($"{reason}，入库回退通知失败: palno={palno}, 异常={backEx.Message}", true);
            }

            string inboundStationCode = !string.IsNullOrWhiteSpace(st.StationCode)
                ? st.StationCode
                : (content.StationCode ?? "");

            if (rollbackSuccess)
            {
                // 只有 WMS 已受理回退并下发返线任务，才把站点切为出库，避免托盘仍在牙叉机时被当作可用出库口
                try
                {
                    StationReturn switchResult = setStationStatus(new TessetStationStatus
                    {
                        stationCode = inboundStationCode,
                        status = 11
                    });
                    WriteLog($"{reason}，入库站点{inboundStationCode}流向切换为出库: {switchResult?.ReturnUserMsg}");
                }
                catch (Exception switchEx)
                {
                    WriteLog($"{reason}，入库站点{inboundStationCode}流向切换失败: {switchEx.Message}", true);
                }
            }
            else
            {
                WriteLog($"{reason}，入库回退未成功，站点{inboundStationCode}保持入库流向，等待人工处理", true);
            }

            throw new InvalidOperationException(rollbackSuccess
                ? $"{reason}；已上报入库回退并切换入库站点为出库流向"
                : $"{reason}；入库回退未成功，站点保持入库流向，请人工处理");
        }

        /// <summary>接收 TES 的 61 号流向通知，先落库，再同步 GetStationFlow 使用的内存快照。</summary>
        /// <summary>
        /// nan_T 2026-12-19：查找入库站点。
        /// 兼容 TES 编码两侧空格，以及库里存中文（入库）或 TES 数字流向（12）两种写法。
        /// </summary>
        private static Stationstatus FindInboundStation(string stationCode)
        {
            if (string.IsNullOrWhiteSpace(stationCode)) return null;
            string key = stationCode.Trim();

            return StationstatusCollection.DataList.FirstOrDefault(x =>
            {
                string checkName = (x.TesCheckName ?? "").Trim();
                if (!string.Equals(checkName, key, StringComparison.OrdinalIgnoreCase)) return false;

                string status = (x.Status ?? "").Trim();
                return status == "入库" || status == "12";
            });
        }

        public Task UpdateStationOperation(MessageType61 content)
        {
            if (content == null || string.IsNullOrWhiteSpace(content.StationCode))
                throw new ArgumentException("缺少有效的 content.stationCode");
            if (content.Status != 11 && content.Status != 12 && content.Status != 1)
                throw new ArgumentException($"不支持的站点流向: {content.Status}，仅支持11出库、12入库、1禁用");

            string stationCode = content.StationCode.Trim();
            // 本地业务使用中文状态（外检按“入库”查站），TES 的数字协议只在接口边界使用。
            string status = content.Status switch
            {
                11 => "出库",
                12 => "入库",
                1 => "禁用",
                _ => throw new ArgumentException($"不支持的站点流向: {content.Status}")
            };
            StationstatusCollection.UpdateFlow(stationCode, status);
            WCS_Helper.LogHelper.Api(nameof(UpdateStationOperation),
                $"TES站点流向已同步到数据库和快照: TES站点={stationCode}, TES流向={content.Status}, 本地流向={status}, " +
                $"切换状态={content.OperationStatus}, 交互状态={content.InteractiveStatus}");
            return Task.CompletedTask;
        }

        /// <summary>
        /// 切换流向
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public StationReturn setStationStatus(TessetStationStatus model)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/setStationStatus";

                // 记录HTTP请求
                TessetStationStatus taskmodel = new TessetStationStatus
                {
                    stationCode = model.stationCode,
                    status = model.status,
                    ignoreChangeFlowCmd = model.ignoreChangeFlowCmd,
                };

                string requestJson = JsonConvert.SerializeObject(taskmodel);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES设置站点状态API",
                    Module = "ToTesApiService",
                    Operation = "setStationStatus",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel);

                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                    dataStream.Close();
                }

                // 处理可能的HTTP错误
                try
                {
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        string encoding = response.ContentEncoding;
                        if (string.IsNullOrEmpty(encoding))
                        {
                            encoding = "UTF-8";
                        }

                        using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                        {
                            string retString = reader.ReadToEnd();

                            // 记录HTTP响应
                            var httpResponseLog = new LogModel
                            {
                                UserType = "http",
                                LogType = "HTTP Response",
                                Level = "Info",
                                Message = "TES设置站点状态API响应",
                                Module = "ToTesApiService",
                                Operation = "setStationStatus",
                                Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                                UserId = "System",
                                IpAddress = "System",
                                CreateTime = DateTimeHelper.CnNow,
                                IsArchived = "False"
                            };
                            LogsDbContext.Insert(httpResponseLog);

                            // 反序列化为 TaskReqsonModel
                            var result = JsonConvert.DeserializeObject<StationReturn>(retString);

                            // 确保不会返回null
                            return result ?? new StationReturn
                            {
                                ReturnCode = -1,
                                ReturnMsg = "反序列化返回null",
                                ReturnUserMsg = "系统错误",
                            };
                        }
                    }
                }
                catch (WebException webEx) when (webEx.Response is HttpWebResponse httpResponse)
                {
                    // 记录HTTP异常
                    var errorLog = new LogModel
                    {
                        UserType = "http",
                        LogType = "HTTP Error",
                        Level = "Error",
                        Message = "TES设置站点状态API调用异常",
                        Module = "ToTesApiService",
                        Operation = "setStationStatus",
                        Details = $"异常信息: {webEx.Message}\n堆栈跟踪: {webEx.StackTrace}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(errorLog);

                    // 处理HTTP错误响应
                    string errorContent;
                    using (var stream = webEx.Response.GetResponseStream())
                    using (var reader = new StreamReader(stream))
                    {
                        errorContent = reader.ReadToEnd();
                    }

                    // 记录HTTP错误响应
                    var errorResponseLog = new LogModel
                    {
                        UserType = "http",
                        LogType = "HTTP Error Response",
                        Level = "Error",
                        Message = "TES设置站点状态API错误响应",
                        Module = "ToTesApiService",
                        Operation = "setStationStatus",
                        Details = $"HTTP状态码: {(int)httpResponse.StatusCode}\n错误响应内容: {errorContent}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(errorResponseLog);

                    return new StationReturn
                    {
                        ReturnCode = (int)httpResponse.StatusCode,
                        ReturnMsg = $"HTTP错误: {httpResponse.StatusCode}",
                        ReturnUserMsg = errorContent
                    };
                }
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES设置站点状态API系统异常",
                    Module = "ToTesApiService",
                    Operation = "setStationStatus",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return new StationReturn
                {
                    ReturnCode = -1,
                    ReturnMsg = $"调用setStationStatus接口失败: {ex.Message}",
                    ReturnUserMsg = "系统内部错误"
                };
            }
        }

        /// <summary>
        /// 调用WMS接收任务状态更新接口
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<WCSTaskFinishReturn> GetWmsreceiveTask(WCSTaskFinishModel model)
        {
            // 初始化日志路径
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            void WriteLog(string message, bool isError = false)
            {
                try
                {
                    string logFilePath = Path.Combine(logPath, "GetWmsreceiveTask_log.txt");
                    string logMessage = $"[{DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}] {(isError ? "错误" : "信息")}: {message}{Environment.NewLine}";
                    // nan_T 2026-09-09：不再写 *_log.txt，API 日志统一落 logs 表（来源=API/接口日志）；
                    // 用完全限定名避免被本类内部嵌套的同名 LogHelper 类遮蔽
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }

            // 配置重试参数
            int maxRetries = 3; // 最大重试次数
            int retryDelayMs = 10000; // 重试延迟时间（毫秒）
            int retryCount = 0;

            // nan_T 2026-11-20：WMS 回调地址未配置时直接返回失败，避免 WebRequest.Create 抛 Invalid URI
            if (!IsWmsBaseUrlValid())
            {
                string configError = WmsBaseUrlError();
                WriteLog(configError, true);
                LogsDbContext.Insert(new LogModel
                {
                    UserType = "http",
                    LogType = "Business Error",
                    Level = "Error",
                    Message = "WMS接口地址未配置，无法回调任务状态",
                    Module = "ToTesApiService",
                    Operation = "GetWmsreceiveTask",
                    Details = configError,
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });
                return new WCSTaskFinishReturn { msgType = "F", msgText = configError };
            }

            while (retryCount <= maxRetries)
            {
                try
                {
                    // 记录HTTP请求 - 完整的请求信息
                    string serviceAddress = wmsapiip + "/api/WMS/WCSTaskFinish";
                    string requestJson = JsonConvert.SerializeObject(model);
                    var httpRequestLog = new LogModel
                    {
                        UserType = "http",
                        LogType = retryCount == 0 ? "HTTP Request" : $"HTTP Request Retry {retryCount}",
                        Level = "Info",
                        Message = retryCount == 0 ? "调用WMS API - 接收任务状态更新" : $"重试调用WMS API - 接收任务状态更新 (第{retryCount}次)",
                        Module = "ToTesApiService",
                        Operation = "GetWmsreceiveTask",
                        Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(httpRequestLog);

                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                    request.Method = "POST";
                    request.ContentType = "application/json";
                    string strJson = JsonConvert.SerializeObject(model);
                    WriteLog($"请求JSON: {strJson}");

                    // 写入请求体
                    using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                    {
                        dataStream.Write(strJson);
                        dataStream.Close();
                    }

                    WriteLog("请求发送成功，等待响应...");

                    // 发送请求并获取响应
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        string encoding = response.ContentEncoding;
                        if (string.IsNullOrEmpty(encoding))
                        {
                            encoding = "UTF-8"; //默认编码  
                        }

                        WriteLog($"收到响应，状态码: {(int)response.StatusCode} {response.StatusCode}");

                        if ((int)response.StatusCode == 200)
                        {
                            // 读取响应内容
                            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                            {
                                string retString = reader.ReadToEnd();
                                WriteLog($"响应内容: {retString}");

                                // 记录HTTP响应 - 完整的响应信息
                                var httpResponseLog = new LogModel
                                {
                                    UserType = "http",
                                    LogType = "HTTP Response",
                                    Level = "Info",
                                    Message = "WMS API响应 - 接收任务状态更新",
                                    Module = "ToTesApiService",
                                    Operation = "GetWmsreceiveTask",
                                    Details = $"WmsId: {model.WmsId}, WcsId: {model.WcsId}, 托盘: {model.Palno}, 上报状态: {model.Statu}" +
                                        $"\n响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                                    UserId = "System",
                                    IpAddress = "System",
                                    CreateTime = DateTimeHelper.CnNow,
                                    IsArchived = "False"
                                };
                                LogsDbContext.Insert(httpResponseLog);

                                var result = JObject.Parse(retString).ToObject<WCSTaskFinishReturn>();
                                return result;
                            }
                        }
                        else
                        {
                            // 非200状态码，准备重试
                            RecordWmsErrorResponse(response, nameof(GetWmsreceiveTask), model.WcsId, model.WmsId);
                            WriteLog($"收到非200状态码: {(int)response.StatusCode}，准备重试", true);

                            // 如果已达最大重试次数，则抛出异常
                            if (retryCount >= maxRetries)
                            {
                                throw new Exception($"达到最大重试次数({maxRetries})，最后一次状态码: {(int)response.StatusCode}");
                            }

                            // 等待指定时间后重试
                            retryCount++;
                            WriteLog($"第{retryCount}次重试，{retryDelayMs / 1000}秒后执行...");
                            await Task.Delay(retryDelayMs);
                        }
                    }
                }
                catch (WebException webEx)
                {
                    // 处理网络异常
                    if (webEx.Response is HttpWebResponse errorResponse)
                    {
                        using (errorResponse)
                            RecordWmsErrorResponse(errorResponse, nameof(GetWmsreceiveTask), model.WcsId, model.WmsId);
                    }
                    WriteLog($"网络请求异常: {webEx.Message}", true);

                    // 如果已达最大重试次数，则抛出异常
                    if (retryCount >= maxRetries)
                    {
                        throw new Exception($"达到最大重试次数({maxRetries})，最后错误: {webEx.Message}");
                    }

                    // 等待指定时间后重试
                    retryCount++;
                    WriteLog($"第{retryCount}次重试，{retryDelayMs / 1000}秒后执行...");
                    await Task.Delay(retryDelayMs);
                }
                catch (Exception ex)
                {
                    // 其他异常直接抛出
                    WriteLog($"发生未预期异常: {ex.Message}", true);
                    throw;
                }
            }

            // 理论上不会执行到这里，因为要么成功返回，要么抛出异常
            throw new Exception("未知错误：重试逻辑异常");
        }

        /// <summary>
        /// 请求容器入库终点
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task<PalnoApplyReturn> GetPalnoApply(PalnoApplyModel model)
        {
            // 初始化日志路径
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            void WriteLog(string message, bool isError = false)
            {
                try
                {
                    string logFilePath = Path.Combine(logPath, "GetPalnoApply_log.txt");
                    string logMessage = $"[{DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}] {(isError ? "错误" : "信息")}: {message}{Environment.NewLine}";
                    // nan_T 2026-09-09：不再写 *_log.txt，API 日志统一落 logs 表（来源=API/接口日志）；
                    // 用完全限定名避免被本类内部嵌套的同名 LogHelper 类遮蔽
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }

            // 配置重试参数
            int maxRetries = 3; // 最大重试次数
            int retryDelayMs = 10000; // 重试延迟时间（毫秒）
            int retryCount = 0;

            // nan_T 2026-11-20：WMS 地址未配置时直接返回失败，避免 WebRequest.Create 抛 Invalid URI
            if (!IsWmsBaseUrlValid())
            {
                string configError = WmsBaseUrlError();
                WriteLog(configError, true);
                LogsDbContext.Insert(new LogModel
                {
                    UserType = "http",
                    LogType = "Business Error",
                    Level = "Error",
                    Message = "WMS接口地址未配置，无法申请容器终点",
                    Module = "ToTesApiService",
                    Operation = "GetPalnoApply",
                    Details = configError,
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                });
                return new PalnoApplyReturn { msgType = "F", msgText = configError, WcsId = model?.WcsId };
            }

            while (retryCount <= maxRetries)
            {
                try
                {
                    // 记录HTTP请求 - 完整的请求信息
                    string serviceAddress = wmsapiip + "/api/WMS/PalnoApply";
                    string requestJson = JsonConvert.SerializeObject(model);
                    var httpRequestLog = new LogModel
                    {
                        UserType = "http",
                        LogType = retryCount == 0 ? "HTTP Request" : $"HTTP Request Retry {retryCount}",
                        Level = "Info",
                        Message = retryCount == 0 ? "调用WMS API - 托盘入库申请" : $"重试调用WMS API - 托盘入库申请 (第{retryCount}次)",
                        Module = "ToTesApiService",
                        Operation = "GetPalnoApply",
                        Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(httpRequestLog);

                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                    request.Method = "POST";
                    request.ContentType = "application/json";
                    string strJson = JsonConvert.SerializeObject(model);
                    WriteLog($"请求JSON: {strJson}");

                    // 写入请求体
                    using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                    {
                        dataStream.Write(strJson);
                        dataStream.Close();
                    }

                    WriteLog("请求发送成功，等待响应...");

                    // 发送请求并获取响应
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        string encoding = response.ContentEncoding;
                        if (string.IsNullOrEmpty(encoding))
                        {
                            encoding = "UTF-8"; //默认编码  
                        }

                        WriteLog($"收到响应，状态码: {(int)response.StatusCode} {response.StatusCode}");

                        if ((int)response.StatusCode == 200)
                        {
                            // 读取响应内容
                            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                            {
                                string retString = reader.ReadToEnd();
                                WriteLog($"响应内容: {retString}");

                                // 记录HTTP响应 - 完整的响应信息
                                var httpResponseLog = new LogModel
                                {
                                    UserType = "http",
                                    LogType = "HTTP Response",
                                    Level = "Info",
                                    Message = "WMS API响应 - 托盘入库申请",
                                    Module = "ToTesApiService",
                                    Operation = "GetPalnoApply",
                                    Details = $"WcsId: {model.WcsId}, 托盘: {model.Palno}, 申请点: {model.ApplyLocation}" +
                                        $"\n响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                                    UserId = "System",
                                    IpAddress = "System",
                                    CreateTime = DateTimeHelper.CnNow,
                                    IsArchived = "False"
                                };
                                LogsDbContext.Insert(httpResponseLog);

                                var result = JObject.Parse(retString).ToObject<PalnoApplyReturn>();
                                return result;
                            }
                        }
                        else
                        {
                            // 非200状态码，准备重试
                            RecordWmsErrorResponse(response, nameof(GetPalnoApply), model.WcsId);
                            WriteLog($"收到非200状态码: {(int)response.StatusCode}，准备重试", true);

                            // 如果已达最大重试次数，则抛出异常
                            if (retryCount >= maxRetries)
                            {
                                throw new Exception($"达到最大重试次数({maxRetries})，最后一次状态码: {(int)response.StatusCode}");
                            }

                            // 等待指定时间后重试
                            retryCount++;
                            WriteLog($"第{retryCount}次重试，{retryDelayMs / 1000}秒后执行...");
                            await Task.Delay(retryDelayMs);
                        }
                    }
                }
                catch (WebException webEx)
                {
                    // 处理网络异常
                    if (webEx.Response is HttpWebResponse errorResponse)
                    {
                        using (errorResponse)
                            RecordWmsErrorResponse(errorResponse, nameof(GetPalnoApply), model.WcsId);
                    }
                    WriteLog($"网络请求异常: {webEx.Message}", true);

                    // 如果已达最大重试次数，则抛出异常
                    if (retryCount >= maxRetries)
                    {
                        throw new Exception($"达到最大重试次数({maxRetries})，最后错误: {webEx.Message}");
                    }

                    // 等待指定时间后重试
                    retryCount++;
                    WriteLog($"第{retryCount}次重试，{retryDelayMs / 1000}秒后执行...");
                    await Task.Delay(retryDelayMs);
                }
                catch (Exception ex)
                {
                    // 其他异常直接抛出
                    WriteLog($"发生未预期异常: {ex.Message}", true);
                    throw;
                }
            }

            // 理论上不会执行到这里，因为要么成功返回，要么抛出异常
            throw new Exception("未知错误：重试逻辑异常");
        }

        /// <summary>保存 WMS 错误响应，读取日志正文失败时保留原有重试流程。</summary>
        /// <param name="wcsId">关联原请求日志的 WCS 流水号。</param>
        /// <param name="wmsId">任务回报的 WMS 任务号。托盘入库申请尚未分配该任务号。</param>
        private static void RecordWmsErrorResponse(HttpWebResponse response, string operation, string wcsId, string wmsId = null)
        {
            string body = string.Empty;
            try
            {
                using var stream = response.GetResponseStream();
                if (stream != null)
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    body = reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                body = $"读取响应正文失败: {ex.Message}";
            }

            LogsDbContext.Insert(new LogModel
            {
                UserType = "http",
                LogType = "HTTP Error Response",
                Level = "Error",
                Message = "WMS API错误响应",
                Module = nameof(ToTesApiService),
                Operation = operation,
                Details = $"请求路径: {response.ResponseUri}\nWcsId: {wcsId}, WmsId: {wmsId}" +
                    $"\n响应状态码: {(int)response.StatusCode}\n完整响应内容:\n{body}",
                UserId = "System",
                IpAddress = "System",
                CreateTime = DateTimeHelper.CnNow,
                IsArchived = "False"
            });
        }

        /// <summary>
        /// nan_T 2026-10-30：设备状态上报（POST /api/WMS/DeviceStatu）。
        /// 协议备注：触发时调用，不要频繁调用。
        /// </summary>
        public async Task<WmsSimpleReturn> PostDeviceStatu(DeviceStatuModel model)
        {
            // nan_T 2026-12-16：设备状态上报按现场要求不记录日志（WMS 侧接口尚未迁移，避免高频刷日志）
            return await PostWmsSimple("api/WMS/DeviceStatu", model, "PostDeviceStatu", "设备状态上报", writeLog: false);
        }

        /// <summary>
        /// nan_T 2026-10-30：LED 显示（POST /WMS/Bqs/LED）。
        /// Statu：Open 打开 / Close 熄灭。
        /// </summary>
        public async Task<WmsSimpleReturn> PostLed(LEDModel model)
        {
            return await PostWmsSimple("WMS/Bqs/LED", model, "PostLed", "LED显示");
        }

        /// <summary>
        /// nan_T 2026-12-12：入库回退通知（POST /api/WMS/PalnoInboundRollback）。
        /// 场景一：TES 上报外检失败；场景二：WMS 未返回通道号（托盘未组盘）。
        /// WMS 收到后归档原立库入库任务、释放货位预占，并下发 AGV 返线任务。
        /// </summary>
        public async Task<WmsSimpleReturn> PostPalletReturn(PalletReturnModel model)
        {
            return await PostWmsSimple("api/WMS/PalnoInboundRollback", model, "PostPalletReturn", "入库回退通知");
        }

        /// <summary>
        /// nan_T 2026-12-12：托盘到位上报（POST /api/WMS/WCSTaskFinish，Statu=YC）。
        /// 蓝图：托盘到达牙叉机后 WCS 单独上报到位状态，WMS 据此下发 AGV 任务。
        /// 状态码暂定 YC，现场如有调整只需改此处。
        /// </summary>
        public async Task<WmsSimpleReturn> PostPalletArrive(WCSTaskFinishModel model)
        {
            return await PostWmsSimple("api/WMS/WCSTaskFinish", model, "PostPalletArrive", "托盘到位上报(YC)");
        }

        /// <summary>
        /// nan_T 2026-12-15：出库口释放（POST /api/WMS/PalnoRelease）。
        /// 整托出库 FO 回报成功后，等待托盘被 AGV 取走（牙叉机托盘号由有变空），
        /// 按实际接驳口（OUT01/OUT02）调用一次，WMS 据此释放口位并归档任务。
        /// </summary>
        public async Task<WmsSimpleReturn> PostPalnoRelease(PalnoReleaseModel model)
        {
            return await PostWmsSimple("api/WMS/PalnoRelease", model, "PostPalnoRelease", "出库口释放");
        }

        /// <summary>
        /// nan_T 2026-12-12：出库任务完成后上报托盘到位（YC）。失败只记日志，不影响任务主流程。
        /// 配置了 AgvStations 时只对名单内的 WMS 站点上报，避免人工取货口被误派 AGV。
        /// nan_T 2026-12-13：接驳口（6001/6004）先登记待报，等 PLC 报牙叉机「低位 + 可以取货」为 TRUE 后再发 YC。
        /// </summary>
        private async Task ReportPalletArrive(TescorrespondsWms trw, WCSTaskFinishModel taskmodel)
        {
            try
            {
                List<string> agvStations = WCS_Helper.ConfigurationHelper.GetAgvStations();
                if (agvStations.Count > 0)
                {
                    string wmsStation = StationstatusCollection.DataList
                        .FirstOrDefault(x => x.StationCode == trw.TargetLocation)?.WmsStationName;
                    if (string.IsNullOrWhiteSpace(wmsStation) || !agvStations.Contains(wmsStation))
                    {
                        WCS_Helper.LogHelper.Api("PostPalletArrive",
                            $"站点{wmsStation ?? trw.TargetLocation}不在AGV接驳口名单，跳过YC上报");
                        return;
                    }
                }

                var arriveModel = new WCSTaskFinishModel
                {
                    WcsId = taskmodel.WcsId,
                    WmsId = taskmodel.WmsId,
                    Palno = taskmodel.Palno,
                    Statu = "YC"
                };

                // nan_T 2026-12-13：AGV 接驳口出库，等牙叉机「低位 + 可以取货」都为 TRUE 再报 YC，
                // 避免托盘还没落到接驳口 WMS 就派 AGV。人工取货口无牙叉机映射时仍立即上报。
                string forkliftCode = ForkliftService.GetForkliftByStation(trw.TargetLocation);
                if (forkliftCode != null)
                {
                    ForkliftService.SetPendingArrive(forkliftCode, arriveModel);
                    WCS_Helper.LogHelper.Api("PostPalletArrive",
                        $"托盘到位(YC)待上报：等待牙叉机{forkliftCode}低位+可以取货, wmsId={arriveModel.WmsId}, palno={arriveModel.Palno}");
                    return;
                }

                WmsSimpleReturn result = await PostPalletArrive(arriveModel);
                WCS_Helper.LogHelper.Api("PostPalletArrive", $"托盘到位(YC)上报: wmsId={arriveModel.WmsId}, palno={arriveModel.Palno}, 返回={result?.msgType} {result?.msgText}");
            }
            catch (Exception ex)
            {
                WCS_Helper.LogHelper.Api("PostPalletArrive", $"托盘到位(YC)上报失败: wmsId={taskmodel?.WmsId}, palno={taskmodel?.Palno}, 异常={ex.Message}", true);
            }
        }

        /// <summary>
        /// nan_T 2026-10-30：WMS 简单返回（msgType/msgText/WcsId）接口的通用 POST 实现，
        /// 复用既有 3 次重试、请求/响应落 logs 表、日志落库的方式。
        /// nan_T 2026-12-16：新增 writeLog 开关。DeviceStatu 这类高频/轮询类接口传 false，
        /// 不写 logs 表、不写 txt、不输出控制台，避免刷日志。
        /// </summary>
        private async Task<WmsSimpleReturn> PostWmsSimple(string path, object model, string operation, string message, bool writeLog = true)
        {
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            void WriteLog(string text, bool isError = false)
            {
                // nan_T 2026-12-16：调用方显式关闭日志时不落任何日志与文件
                if (!writeLog) return;
                try
                {
                    string logFilePath = Path.Combine(logPath, operation + "_log.txt");
                    string logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {(isError ? "错误" : "信息")}: {text}{Environment.NewLine}";
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }

            // nan_T 2026-11-20：WMS 地址未配置时直接返回失败，避免 WebRequest.Create 抛 Invalid URI
            if (!IsWmsBaseUrlValid())
            {
                string configError = WmsBaseUrlError();
                WriteLog(configError, true);
                if (writeLog)
                {
                    LogsDbContext.Insert(new LogModel
                    {
                        UserType = "http",
                        LogType = "Business Error",
                        Level = "Error",
                        Message = $"WMS接口地址未配置，无法调用 - {message}",
                        Module = "ToTesApiService",
                        Operation = operation,
                        Details = configError,
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    });
                }
                return new WmsSimpleReturn { msgType = "F", msgText = configError };
            }

            string serviceAddress = wmsapiip.TrimEnd('/') + "/" + path.TrimStart('/');
            string strJson = JsonConvert.SerializeObject(model);
            int maxRetries = 3;
            int retryDelayMs = 10000;
            int retryCount = 0;

            while (retryCount <= maxRetries)
            {
                try
                {
                    if (writeLog)
                    {
                        var httpRequestLog = new LogModel
                        {
                            UserType = "http",
                            LogType = retryCount == 0 ? "HTTP Request" : $"HTTP Request Retry {retryCount}",
                            Level = "Info",
                            Message = retryCount == 0 ? $"调用WMS API - {message}" : $"重试调用WMS API - {message} (第{retryCount}次)",
                            Module = "ToTesApiService",
                            Operation = operation,
                            Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{strJson}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpRequestLog);
                    }

                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                    request.Method = "POST";
                    request.ContentType = "application/json";
                    WriteLog($"请求JSON: {strJson}");

                    using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                    {
                        dataStream.Write(strJson);
                        dataStream.Close();
                    }

                    WriteLog("请求发送成功，等待响应...");

                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        string encoding = response.ContentEncoding;
                        if (string.IsNullOrEmpty(encoding))
                        {
                            encoding = "UTF-8";
                        }

                        WriteLog($"收到响应，状态码: {(int)response.StatusCode} {response.StatusCode}");

                        if ((int)response.StatusCode == 200)
                        {
                            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                            {
                                string retString = reader.ReadToEnd();
                                WriteLog($"响应内容: {retString}");

                                if (writeLog)
                                {
                                    var httpResponseLog = new LogModel
                                    {
                                        UserType = "http",
                                        LogType = "HTTP Response",
                                        Level = "Info",
                                        Message = $"WMS API响应 - {message}",
                                        Module = "ToTesApiService",
                                        Operation = operation,
                                        Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                                        UserId = "System",
                                        IpAddress = "System",
                                        CreateTime = DateTimeHelper.CnNow,
                                        IsArchived = "False"
                                    };
                                    LogsDbContext.Insert(httpResponseLog);
                                }

                                // nan_T 2026-12-16：WMS 部分接口（如 DeviceStatu）尚未迁移时返回的是 JSON 字符串
                                // （例如 "接口尚未迁移: DeviceStatu"），直接 JObject.Parse 会抛
                                // “Current JsonReader item is not an object”，这里按纯字符串容错处理。
                                string trimmed = (retString ?? "").Trim();
                                if (trimmed.StartsWith("{"))
                                {
                                    return JObject.Parse(trimmed).ToObject<WmsSimpleReturn>();
                                }

                                string plain = trimmed.Trim('"').Trim();
                                bool plainSuccess = plain.IndexOf("succ", StringComparison.OrdinalIgnoreCase) >= 0
                                    || plain.IndexOf("成功", StringComparison.Ordinal) >= 0
                                    || string.Equals(plain, "ok", StringComparison.OrdinalIgnoreCase);
                                return new WmsSimpleReturn
                                {
                                    msgType = plainSuccess ? "S" : "F",
                                    msgText = plain
                                };
                            }
                        }
                        else
                        {
                            WriteLog($"收到非200状态码: {(int)response.StatusCode}，准备重试", true);

                            if (retryCount >= maxRetries)
                            {
                                throw new Exception($"达到最大重试次数({maxRetries})，最后一次状态码: {(int)response.StatusCode}");
                            }

                            retryCount++;
                            WriteLog($"第{retryCount}次重试，{retryDelayMs / 1000}秒后执行...");
                            await Task.Delay(retryDelayMs);
                        }
                    }
                }
                catch (WebException webEx)
                {
                    WriteLog($"网络请求异常: {webEx.Message}", true);

                    if (retryCount >= maxRetries)
                    {
                        throw new Exception($"达到最大重试次数({maxRetries})，最后错误: {webEx.Message}");
                    }

                    retryCount++;
                    WriteLog($"第{retryCount}次重试，{retryDelayMs / 1000}秒后执行...");
                    await Task.Delay(retryDelayMs);
                }
                catch (Exception ex)
                {
                    WriteLog($"发生未预期异常: {ex.Message}", true);
                    throw;
                }
            }

            throw new Exception("未知错误：重试逻辑异常");
        }

        /// <summary>
        /// 日志辅助类 - 消除重复的日志代码
        /// </summary>
        public static class LogHelper
        {
            public static void WriteLog(string operation, string message, bool isError = false)
            {
                try
                {
                    string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                    if (!Directory.Exists(logPath))
                    {
                        Directory.CreateDirectory(logPath);
                    }

                    string logFilePath = Path.Combine(logPath, $"{operation}_log.txt");
                    string logMessage = $"[{DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}] {(isError ? "错误" : "信息")}: {message}{Environment.NewLine}";

                    // nan_T 2026-09-09：不再写 *_log.txt，API 日志统一落 logs 表（来源=API/接口日志）；
                    // 用完全限定名避免被本类内部嵌套的同名 LogHelper 类遮蔽
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }
        }

        /// <summary>
        /// 切换站点交互状态setStationInteractiveStatus
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public static ToTesPublicReturnValue setStationInteractiveStatus(string stationCode,int interactiveStatus)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/setStationInteractiveStatus";

                // 记录HTTP请求
                SetStationInteractiveStatus taskmodel = new SetStationInteractiveStatus();
                taskmodel.stationCodes = stationCode;
                taskmodel.interactiveStatus = interactiveStatus;

                string requestJson = JsonConvert.SerializeObject(taskmodel);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES切换站点交互状态API",
                    Module = "ToTesApiService",
                    Operation = "setStationInteractiveStatus",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpClient client = new HttpClient();
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel);
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                    dataStream.Close();
                }

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                string encoding = response.ContentEncoding;
                if (encoding == null || encoding.Length < 1)
                {
                    encoding = "UTF-8"; //默认编码  
                }

                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding));
                string retString = reader.ReadToEnd();

                // 记录HTTP响应
                var httpResponseLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Response",
                    Level = "Info",
                    Message = "TES切换站点交互状态API响应",
                    Module = "ToTesApiService",
                    Operation = "setStationInteractiveStatus",
                    Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpResponseLog);

                // 将JSON字符串反序列化为GetStationReturn对象
                GetStationReturn result = JsonConvert.DeserializeObject<GetStationReturn>(retString);
                return result;
            }
            catch (WebException webEx) when (webEx.Response is HttpWebResponse httpResponse)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES切换站点交互状态API调用异常",
                    Module = "ToTesApiService",
                    Operation = "setStationInteractiveStatus",
                    Details = $"异常信息: {webEx.Message}\n堆栈跟踪: {webEx.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误响应
                string errorContent;
                using (var stream = webEx.Response.GetResponseStream())
                using (var reader = new StreamReader(stream))
                {
                    errorContent = reader.ReadToEnd();
                }

                // 记录HTTP错误响应
                var errorResponseLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error Response",
                    Level = "Error",
                    Message = "TES切换站点交互状态API错误响应",
                    Module = "ToTesApiService",
                    Operation = "setStationInteractiveStatus",
                    Details = $"HTTP状态码: {(int)httpResponse.StatusCode}\n错误响应内容: {errorContent}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorResponseLog);

                return new GetStationReturn
                {
                    ReturnCode = (int)httpResponse.StatusCode,
                    ReturnMsg = $"HTTP错误: {httpResponse.StatusCode}",
                    ReturnUserMsg = errorContent
                };
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES切换站点交互状态API系统异常",
                    Module = "ToTesApiService",
                    Operation = "setStationInteractiveStatus",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                return new GetStationReturn
                {
                    ReturnCode = -1,
                    ReturnMsg = $"调用setStationInteractiveStatus接口失败: {ex.Message}",
                    ReturnUserMsg = "系统内部错误"
                };
            }
        }

        /// <summary>
        /// 查询托盘列表
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        public static async Task<ContainerReqsonInfo> SendAgvTaskAsync(ContainerInfoModel task)
        {
            // 记录HTTP请求开始
            var httpRequestLog = new LogModel
            {
                UserType = "http",
                LogType = "HTTP Request",
                Level = "Info",
                Message = "开始查询托盘列表",
                Module = "ToTesApiService",
                Operation = "SendAgvTaskAsync",
                Details = $"请求参数: {JsonConvert.SerializeObject(task)}",
                UserId = "System",
                IpAddress = "System",
                CreateTime = DateTimeHelper.CnNow,
                IsArchived = "False"
            };
            LogsDbContext.Insert(httpRequestLog);

            // 初始化日志路径
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            void WriteLog(string message)
            {
                try
                {
                    string logFilePath = Path.Combine(logPath, "SendAgvTask_log.txt");
                    string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";
                    // nan_T 2026-09-09：不再写 *_log.txt，API 日志统一落 logs 表（来源=API/接口日志）；
                    // 用完全限定名避免被本类内部嵌套的同名 LogHelper 类遮蔽
                    WCS_Helper.LogHelper.Api(logFilePath, logMessage);
                    Console.WriteLine(logMessage);
                }
                catch (Exception logEx)
                {
                    Console.WriteLine($"写入日志失败: {logEx.Message}");
                }
            }

            WriteLog("=== 开始发送AGV任务请求 ===");

            if (task == null)
            {
                WriteLog("错误: 传入的task参数为null");

                // 记录参数错误
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "查询托盘列表参数错误",
                    Module = "ToTesApiService",
                    Operation = "SendAgvTaskAsync",
                    Details = "传入的task参数为null",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                return new ContainerReqsonInfo { returnCode = -1, returnMsg = "任务参数不能为空" };
            }

            WriteLog($"任务对象: {JsonConvert.SerializeObject(task, Formatting.Indented)}");

            string PostUrl = tesapiip + "/tes/apiv2/getPodList";
            WriteLog($"请求URL: {PostUrl}");

            try
            {
                string jsonData = JsonConvert.SerializeObject(task);
                WriteLog($"序列化后的JSON: {jsonData}");

                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(30);

                    WriteLog("开始发送POST请求...");
                    HttpResponseMessage response = await client.PostAsync(PostUrl, content);

                    if (response == null)
                    {
                        WriteLog("错误: HTTP响应为null");

                        // 记录响应为空错误
                        var responseErrorLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error",
                            Level = "Error",
                            Message = "HTTP响应为空",
                            Module = "ToTesApiService",
                            Operation = "SendAgvTaskAsync",
                            Details = $"请求URL: {PostUrl}, 请求参数: {jsonData}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(responseErrorLog);

                        return new ContainerReqsonInfo { returnCode = -1, returnMsg = "HTTP响应为空" };
                    }

                    WriteLog($"收到响应，状态码: {(int)response.StatusCode} {response.StatusCode}");

                    if (response.Content == null)
                    {
                        WriteLog("错误: 响应内容为null");

                        // 记录响应内容为空错误
                        var contentErrorLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error",
                            Level = "Error",
                            Message = "响应内容为空",
                            Module = "ToTesApiService",
                            Operation = "SendAgvTaskAsync",
                            Details = $"请求URL: {PostUrl}, 状态码: {(int)response.StatusCode}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(contentErrorLog);

                        return new ContainerReqsonInfo
                        {
                            returnCode = (int)response.StatusCode,
                            returnMsg = "响应内容为空"
                        };
                    }

                    string responseJson = await response.Content.ReadAsStringAsync();
                    WriteLog($"响应内容: {responseJson}");

                    // 记录HTTP响应
                    var httpResponseLog = new LogModel
                    {
                        UserType = "http",
                        LogType = "HTTP Response",
                        Level = "Info",
                        Message = "查询托盘列表响应",
                        Module = "ToTesApiService",
                        Operation = "SendAgvTaskAsync",
                        Details = $"请求URL: {PostUrl}, 状态码: {(int)response.StatusCode}, 完整响应内容: {responseJson}",
                        UserId = "System",
                        IpAddress = "System",
                        CreateTime = DateTimeHelper.CnNow,
                        IsArchived = "False"
                    };
                    LogsDbContext.Insert(httpResponseLog);

                    if (response.IsSuccessStatusCode)
                    {
                        try
                        {
                            var result = JsonConvert.DeserializeObject<ContainerReqsonInfo>(responseJson);

                            if (result == null)
                            {
                                WriteLog("错误: 反序列化结果为null");

                                // 记录反序列化错误
                                var deserializeErrorLog = new LogModel
                                {
                                    UserType = "http",
                                    LogType = "HTTP Error",
                                    Level = "Error",
                                    Message = "反序列化结果为空",
                                    Module = "ToTesApiService",
                                    Operation = "SendAgvTaskAsync",
                                    Details = $"请求URL: {PostUrl}, 响应内容: {responseJson}",
                                    UserId = "System",
                                    IpAddress = "System",
                                    CreateTime = DateTimeHelper.CnNow,
                                    IsArchived = "False"
                                };
                                LogsDbContext.Insert(deserializeErrorLog);

                                return new ContainerReqsonInfo { returnCode = -1, returnMsg = "反序列化失败" };
                            }

                            WriteLog("反序列化响应成功");
                            WriteLog($"返回结果 - returnCode: {result.returnCode}, returnMsg: {result.returnMsg}");

                            // 详细记录data内容
                            if (result.data != null)
                            {
                                WriteLog($"Data内容 - count: {result.data.count}, curPageNum: {result.data.curPageNum}");

                                if (result.data.podList != null && result.data.podList.Any())
                                {
                                    WriteLog($"Pod列表数量: {result.data.podList.Count}");
                                    foreach (var pod in result.data.podList.Take(3)) // 只记录前3个pod
                                    {
                                        WriteLog($"Pod: {pod.podID}, 位置: {pod.curPosition}, 区域: {pod.regionCode}");
                                    }
                                    if (result.data.podList.Count > 3)
                                    {
                                        WriteLog($"... 还有 {result.data.podList.Count - 3} 个pod未显示");
                                    }
                                }
                                else
                                {
                                    WriteLog("Pod列表为空");
                                }
                            }
                            else
                            {
                                WriteLog("Data为null");
                            }

                            WriteLog("=== 请求成功完成 ===");

                            return result;
                        }
                        catch (JsonException jsonEx)
                        {
                            WriteLog($"响应JSON反序列化失败: {jsonEx.Message}");
                            WriteLog($"原始响应内容: {responseJson}");

                            // 记录JSON解析异常
                            var jsonErrorLog = new LogModel
                            {
                                UserType = "http",
                                LogType = "HTTP Error",
                                Level = "Error",
                                Message = "JSON解析错误",
                                Module = "ToTesApiService",
                                Operation = "SendAgvTaskAsync",
                                Details = $"请求URL: {PostUrl}, 异常信息: {jsonEx.Message}, 响应内容: {responseJson}",
                                UserId = "System",
                                IpAddress = "System",
                                CreateTime = DateTimeHelper.CnNow,
                                IsArchived = "False"
                            };
                            LogsDbContext.Insert(jsonErrorLog);

                            return new ContainerReqsonInfo
                            {
                                returnCode = -1,
                                returnMsg = $"JSON解析错误: {jsonEx.Message}"
                            };
                        }
                    }
                    else
                    {
                        WriteLog($"请求失败，状态码: {(int)response.StatusCode} {response.StatusCode}");
                        WriteLog($"错误响应内容: {responseJson}");

                        // 记录HTTP错误响应
                        var httpErrorLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "查询托盘列表HTTP错误",
                            Module = "ToTesApiService",
                            Operation = "SendAgvTaskAsync",
                            Details = $"请求URL: {PostUrl}, 状态码: {(int)response.StatusCode}, 错误响应内容: {responseJson}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpErrorLog);

                        // 尝试解析错误响应
                        try
                        {
                            var errorResult = JsonConvert.DeserializeObject<ContainerReqsonInfo>(responseJson);
                            if (errorResult != null)
                            {
                                return errorResult;
                            }
                        }
                        catch
                        {
                            // 如果解析失败，返回原始错误信息
                        }

                        return new ContainerReqsonInfo
                        {
                            returnCode = (int)response.StatusCode,
                            returnMsg = $"请求失败: {response.StatusCode}",
                            returnUserMsg = responseJson
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog($"发生异常: {ex.Message}");
                WriteLog($"异常类型: {ex.GetType().FullName}");
                WriteLog($"异常堆栈: {ex.StackTrace}");

                // 记录异常信息
                var exceptionLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "查询托盘列表异常",
                    Module = "ToTesApiService",
                    Operation = "SendAgvTaskAsync",
                    Details = $"请求URL: {PostUrl}, 异常信息: {ex.Message}, 堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(exceptionLog);

                return new ContainerReqsonInfo
                {
                    returnCode = -1,
                    returnMsg = $"系统错误: {ex.Message}"
                };
            }
            finally
            {
                WriteLog("=== 请求处理结束 ===");
            }
        }

        /// <summary>
        /// 获取站点消息
        /// </summary>
        /// <returns></returns>
        public async Task GetStationMess(MessageType60 model)
        {
            // 四个拣选站点按任务完成维护；站点通知不触发旧PLC清位指令。
            // nan_T 2026-12-13：拣选口占用/释放（messageType=60）时，补发拣选待下发任务。
            if (SortingStationService.FindStation(model?.stationCode) != null)
            {
                SortingStationService.DispatchPendingTasks($"messageType60-occupyStatus{model.occupyStatus}");
                return;
            }
            // nan_T 2026-12-14：按现场要求，给 PLC 的指令只保留 AgvUnload 下发的 TO；
            // 站点释放（occupyStatus=3）原有的 CL 指令不再生成，原逻辑整体停用。
            //else if (model.occupyStatus == 2)
            //{
            //    Stationstatus stationstatus = StationstatusCollection.DataList.FirstOrDefault(x => x.StationCode == model.stationCode);
            //    if (stationstatus == null) return;
            //    string tolocation = "";
            //    if (stationstatus.TesCheckName == "6006")
            //    {
            //        tolocation = "6004";
            //    }
            //    else if (stationstatus.TesCheckName == "6003")
            //    {
            //        tolocation = "6002";
            //    }
            //    ConveSendMessCollection.Add(new ConveSendMess
            //    {
            //        MessType = "TO",
            //        PLCIP = PlcConfig.GetPlcIpAddress(),
            //        FromLocation = stationstatus.TesCheckName,
            //        ToLocation = tolocation,
            //        StUintID = model.podID,
            //        StUnitHeight = "",
            //        StUnitWeight = "",
            //        CanWrite = "01",
            //    });
            //}
        }

        /// <summary>
        /// 修改任务优先级
        /// </summary>
        /// <param name="updateTaskPriority"></param>
        /// <returns></returns>
        public static ToWcsPublicReturnValueL updateTaskPriority(UpdateTaskPriorityModel updateTaskPriority)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/updateTaskPriority";

                // 记录HTTP请求
                UpdateTaskPriorityModel taskmodel2 = new UpdateTaskPriorityModel();
                taskmodel2 = updateTaskPriority;
                taskmodel2.taskID = updateTaskPriority.taskID;
                taskmodel2.RequestID = updateTaskPriority.taskID.ToString();

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES修改任务优先级API",
                    Module = "ToTesApiService",
                    Operation = "updateTaskPriority",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES修改任务优先级API响应",
                            Module = "ToTesApiService",
                            Operation = "updateTaskPriority",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson parm = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        ToWcsPublicReturnValueL result = new ToWcsPublicReturnValueL(parm.returnCode, parm.returnMsg, parm.returnUserMsg, parm.data);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES修改任务优先级API调用异常",
                    Module = "ToTesApiService",
                    Operation = "updateTaskPriority",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES修改任务优先级API错误响应",
                            Module = "ToTesApiService",
                            Operation = "updateTaskPriority",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ToWcsPublicReturnValueL>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return ToWcsPublicReturnValueL.Error($"HTTP错误: {errorResponse.StatusCode}");
                        }
                    }
                }

                // 其他类型的异常
                return ToWcsPublicReturnValueL.Error("网络请求异常");
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES修改任务优先级API系统异常",
                    Module = "ToTesApiService",
                    Operation = "updateTaskPriority",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return ToWcsPublicReturnValueL.Error("系统异常");
            }
        }

        /// <summary>
        /// 暂停任务
        /// </summary>
        /// <param name="pauseTasks"></param>
        /// <returns></returns>
        public static ToWcsPublicReturnValueL pauseTasks(PauseTasksModel pauseTasks)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/pauseTasks";

                // 记录HTTP请求
                PauseTasksModel taskmodel2 = new PauseTasksModel();
                taskmodel2 = pauseTasks;
                taskmodel2.taskIDs = pauseTasks.taskIDs;
                taskmodel2.RequestID = pauseTasks.taskIDs.ToString();

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES暂停任务API",
                    Module = "ToTesApiService",
                    Operation = "pauseTasks",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES暂停任务API响应",
                            Module = "ToTesApiService",
                            Operation = "pauseTasks",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson parm = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        ToWcsPublicReturnValueL result = new ToWcsPublicReturnValueL(parm.returnCode, parm.returnMsg, parm.returnUserMsg, parm.data);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES暂停任务API调用异常",
                    Module = "ToTesApiService",
                    Operation = "pauseTasks",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES暂停任务API错误响应",
                            Module = "ToTesApiService",
                            Operation = "pauseTasks",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ToWcsPublicReturnValueL>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return ToWcsPublicReturnValueL.Error($"HTTP错误: {errorResponse.StatusCode}");
                        }
                    }
                }

                // 其他类型的异常
                return ToWcsPublicReturnValueL.Error("网络请求异常");
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES暂停任务API系统异常",
                    Module = "ToTesApiService",
                    Operation = "pauseTasks",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return ToWcsPublicReturnValueL.Error("系统异常");
            }
        }

        /// <summary>
        /// 取消任务
        /// </summary>
        /// <param name="resumeTasks"></param>
        /// <returns></returns>
        public static ToWcsPublicReturnValueL resumeTasks(PauseTasksModel resumeTasks)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/resumeTasks";

                // 记录HTTP请求
                PauseTasksModel taskmodel2 = new PauseTasksModel();
                taskmodel2 = resumeTasks;
                taskmodel2.taskIDs = resumeTasks.taskIDs;
                taskmodel2.RequestID = resumeTasks.taskIDs.ToString();

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES暂停任务API",
                    Module = "ToTesApiService",
                    Operation = "resumeTasks",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES暂停任务API响应",
                            Module = "ToTesApiService",
                            Operation = "resumeTasks",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson parm = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        ToWcsPublicReturnValueL result = new ToWcsPublicReturnValueL(parm.returnCode, parm.returnMsg, parm.returnUserMsg, parm.data);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES暂停任务API调用异常",
                    Module = "ToTesApiService",
                    Operation = "resumeTasks",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES暂停任务API错误响应",
                            Module = "ToTesApiService",
                            Operation = "resumeTasks",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ToWcsPublicReturnValueL>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return ToWcsPublicReturnValueL.Error($"HTTP错误: {errorResponse.StatusCode}");
                        }
                    }
                }

                // 其他类型的异常
                return ToWcsPublicReturnValueL.Error("网络请求异常");
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES暂停任务API系统异常",
                    Module = "ToTesApiService",
                    Operation = "resumeTasks",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return ToWcsPublicReturnValueL.Error("系统异常");
            }
        }

        /// <summary>
        /// 重试任务
        /// </summary>
        /// <param name="retryTask"></param>
        /// <returns></returns>
        public static ToWcsPublicReturnValueL retryTask(TESretryTaskModel testaskid)
        {
            try
            {
                string serviceAddress = tesapiip + "/tes/apiv2/retryTask";

                // 记录HTTP请求
                TESretryTaskModel taskmodel2 = testaskid;

                string requestJson = JsonConvert.SerializeObject(taskmodel2);
                var httpRequestLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Request",
                    Level = "Info",
                    Message = "调用TES重试任务API",
                    Module = "ToTesApiService",
                    Operation = "cancelTask",
                    Details = $"请求路径: {serviceAddress}\n完整请求参数JSON:\n{requestJson}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(httpRequestLog);

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(serviceAddress);
                request.Method = "POST";
                request.ContentType = "application/json";

                string strJson = JsonConvert.SerializeObject(taskmodel2);

                // 写入请求体
                using (StreamWriter dataStream = new StreamWriter(request.GetRequestStream()))
                {
                    dataStream.Write(strJson);
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    string encoding = response.ContentEncoding;
                    if (string.IsNullOrEmpty(encoding))
                    {
                        encoding = "UTF-8";
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding(encoding)))
                    {
                        string retString = reader.ReadToEnd();

                        // 记录HTTP响应
                        var httpResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Response",
                            Level = "Info",
                            Message = "TES重试任务API响应",
                            Module = "ToTesApiService",
                            Operation = "cancelTask",
                            Details = $"响应状态码: {(int)response.StatusCode}\n完整响应内容JSON:\n{retString}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(httpResponseLog);

                        // 将JSON字符串反序列化为ContainerShelvingReqson对象
                        ContainerShelvingReqson parm = JsonConvert.DeserializeObject<ContainerShelvingReqson>(retString);
                        ToWcsPublicReturnValueL result = new ToWcsPublicReturnValueL(parm.returnCode, parm.returnMsg, parm.returnUserMsg, parm.data);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                // 记录HTTP异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES重试任务API调用异常",
                    Module = "ToTesApiService",
                    Operation = "cancelTask",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理HTTP错误
                if (ex.Response is HttpWebResponse errorResponse)
                {
                    using (Stream stream = errorResponse.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string errorContent = reader.ReadToEnd();

                        // 记录HTTP错误响应
                        var errorResponseLog = new LogModel
                        {
                            UserType = "http",
                            LogType = "HTTP Error Response",
                            Level = "Error",
                            Message = "TES重试任务API错误响应",
                            Module = "ToTesApiService",
                            Operation = "cancelTask",
                            Details = $"HTTP状态码: {(int)errorResponse.StatusCode}\n错误响应内容: {errorContent}",
                            UserId = "System",
                            IpAddress = "System",
                            CreateTime = DateTimeHelper.CnNow,
                            IsArchived = "False"
                        };
                        LogsDbContext.Insert(errorResponseLog);

                        // 尝试解析错误响应
                        try
                        {
                            return JsonConvert.DeserializeObject<ToWcsPublicReturnValueL>(errorContent);
                        }
                        catch
                        {
                            // 如果无法解析为JSON，返回一个包含错误信息的对象
                            return ToWcsPublicReturnValueL.Error($"HTTP错误: {errorResponse.StatusCode}");
                        }
                    }
                }

                // 其他类型的异常
                return ToWcsPublicReturnValueL.Error("网络请求异常");
            }
            catch (Exception ex)
            {
                // 记录其他异常
                var errorLog = new LogModel
                {
                    UserType = "http",
                    LogType = "HTTP Error",
                    Level = "Error",
                    Message = "TES重试任务API系统异常",
                    Module = "ToTesApiService",
                    Operation = "cancelTask",
                    Details = $"异常信息: {ex.Message}\n堆栈跟踪: {ex.StackTrace}",
                    UserId = "System",
                    IpAddress = "System",
                    CreateTime = DateTimeHelper.CnNow,
                    IsArchived = "False"
                };
                LogsDbContext.Insert(errorLog);

                // 处理其他异常
                return ToWcsPublicReturnValueL.Error("系统异常");
            }
        }
    }
}

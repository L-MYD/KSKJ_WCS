using WCS_Models.PLCModel;
using WCS_Models.SqlModel;
using WCS_Models.TESModel;
using WCS_Models.WCSModel.LogModel;
using WCS_Models.WMSModel;
using WCS_Helper;
using Newtonsoft.Json;
using PLCFunc.ConnSocket;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WCS_Models.WCSModel;
using WCS_Common;
using WCS_Models;
using System.Collections.Concurrent;
using WCS_Helper.Mapper;
using WCS_Common.Helper;

using WCS_IServices;
namespace WCS_Services
{
    public class PLCService : IPLCService
    {
        private readonly ConveMessageEvent _ConveEvent = new ConveMessageEvent();

        readonly string _ConveIP;
        readonly string _ConveSymbol;

        readonly int _DB04Num;
        readonly int _DB05Num;
        readonly int _DB06Num;

        readonly int _DB04Len;
        readonly int _DB05Len;
        readonly int _DB06Len;

        readonly int _Rack;
        readonly int _Slot;

        S7Client _s7Client = new S7Client();
        private bool _isConnected = false;
        private readonly object _clientLock = new object();

        readonly ConveInfo _ConveInfo;

        // nan_T 2026-09-23：移除未使用的 _RecvConnState / _SendConnState（原字段无任何读取点，属死代码）。

        // nan_T 2026-09-09：PLCDB5Dic 会被 Recv/Send 等多个线程并发读写，
        // 原普通 Dictionary 非线程安全，并发写入可能导致死循环/数据丢失，改为 ConcurrentDictionary。
        public static ConcurrentDictionary<string, string> PLCDB5Dic = new ConcurrentDictionary<string, string>();

        // nan_T 2026-12-14：牙叉机 6001/6004 最近一次采集状态快照，供前端实时监控页面读取（避免每次请求重复连 PLC）
        public static ConcurrentDictionary<string, ForkliftStateModel> ForkliftSnapshots =
            new ConcurrentDictionary<string, ForkliftStateModel>(StringComparer.OrdinalIgnoreCase);

        // nan_T 2026-12-15：牙叉机上一周期的托盘号，用于检测“有托盘号 → 空”的边沿（出库口释放触发条件）
        private static readonly ConcurrentDictionary<string, string> _lastForkliftPalno =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // nan_T 2026-09-23：移除未使用的静态预留字段 plcstationcode/plcstationOutCode/tesstationcodeIn/tesstationcodeOut/wmsapiip
        // （原字段已被赋值但无任何读取点，编译器警告 CS0414；如后续业务需要，再从配置或常量补充）。

        // nan_T 2026-09-23：标记为 volatile，保证多实例并发写入时对其他线程立即可见。
        // 该字段仅在 _clientLock 锁内写入，bool 写入本身原子；volatile 解决可见性问题。
        public static volatile bool PLCConnState = false;
        // nan_T 2026-09-23：移除未使用的 _processedMessages 与 _messageExpiry（原字段无任何读取点，属死代码）。
        // nan_T 2026-09-09：合并重复字段，原 tesservice 与 toTesApiService 是两个完全相同的实例，统一为一个
        ToTesApiService toTesApiService = new ToTesApiService();

        private int _retryDelayRecv = 1000;
        private int _retryDelaySend = 1000;
        private const int MAX_RETRY_DELAY = 30000;

        // nan_T 2026-10-30：记录上一次已上报的联机状态，用于设备状态变化去重（协议要求触发时调用，不要频繁调用）
        private bool? _lastDeviceStatuOnline;

        // nan_T 2026-12-15：设备状态上报最小间隔，避免 PLC 连接抖动时 A/B 状态反复上报
        private static readonly TimeSpan DeviceStatuMinInterval = TimeSpan.FromMinutes(5);
        private DateTime _lastDeviceStatuSendTime = DateTime.MinValue;

        // nan_T 2026-12-13：牙叉机“低位 + 可以取货”上一周期状态，用于外检失败托盘回退的上升沿检测
        private bool _forklift6001Ready;
        private bool _forklift6004Ready;
        private bool _forkliftReadErrorLogged;

        public PLCService(string PLCIP)
        {
            // nan_T 2026-12-13：PLC IP 以数据库 ConveInfo 表为准；未传入时取表里第一条有效配置
            if (string.IsNullOrWhiteSpace(PLCIP))
                PLCIP = PlcConfig.GetPlcIpAddress();

            _ConveInfo = ConveInfoColleciton.DataList.FirstOrDefault(x =>
                string.Equals((x.PLCIP ?? "").Trim(), PLCIP.Trim(), StringComparison.OrdinalIgnoreCase));

            if (_ConveInfo == null)
            {
                SaveLogText("PLCServer", "PLC服务启动失败");
                return;
            }

            // nan_T 2026-12-14：统一去掉库里的空格，避免 _ConveIP 与指令 PLCIP 因空格/大小写不一致而永远匹配不上
            _ConveIP = (_ConveInfo.PLCIP ?? "").Trim();
            _Rack = _ConveInfo.Rack;
            _Slot = _ConveInfo.Slot;

            _DB04Len = _ConveInfo.DB4Len;
            _DB04Num = _ConveInfo.DB4Num;

            _DB05Len = _ConveInfo.DB5Len;
            _DB05Num = _ConveInfo.DB5Num;

            _DB06Len = _ConveInfo.DB6Len;
            _DB06Num = _ConveInfo.DB6Num;

            _ConveSymbol = _ConveInfo.PLCSymbol;

            string DB5Name = $"{_ConveIP}:DB5";
            string DB6Name = $"{_ConveIP}:DB6";

            // nan_T 2026-09-09：ConcurrentDictionary 用 TryAdd 替代 ContainsKey+Add（原写法非原子，且 Add 重复键会抛异常）
            PLCDB5Dic.TryAdd(DB5Name, "");
            PLCDB5Dic.TryAdd(DB6Name, "");

            // 设置超时时间（10秒）
            _s7Client.ConnTimeout = 10000;
            _s7Client.RecvTimeout = 10000;
            _s7Client.SendTimeout = 10000;

            SaveLogText("PLCServer", "PLC服务启动成功，超时设置为10秒");

            // nan_T 2026-09-09：Recv/Send 由 async void 改为 async Task。
            // async void 的未捕获异常会直接终止整个进程；改为 Task 后用 Task.Run 启动，
            // 并挂接 OnlyOnFaulted 延续记录致命错误，避免后台循环异常无声拖垮进程。
            Task.Run(Recv).ContinueWith(
                t => SaveErrToText("PLCServer", $"Recv 循环致命异常: {t.Exception}"),
                TaskContinuationOptions.OnlyOnFaulted);
            Task.Run(Send).ContinueWith(
                t => SaveErrToText("PLCServer", $"Send 循环致命异常: {t.Exception}"),
                TaskContinuationOptions.OnlyOnFaulted);

            // nan_T 2026-09-09：注册本实例的 PLC 指令自动重发委托。
            // 后台重发服务会按消息中的 plcip 路由：不属于本 PLC 的消息返回 null 交由其他实例处理。
            RetryRecorder.RegisterPlcSender(ResendPlcMessageAsync);
        }

        /// <summary>
        /// nan_T 2026-09-09：PLC 指令自动重发回调（由 RetryBackgroundService 经 RetryRecorder 调用）。
        /// 解析重发记录中的指令元数据 JSON（plcip/db/start/length/hex），
        /// plcip 不属于本实例时返回 null（交其他 PLCService 实例处理）；
        /// 属于本实例则确保连接并重新执行 DBWrite，返回写入是否成功。
        /// </summary>
        /// <param name="message">重发记录</param>
        /// <returns>null=非本PLC消息；true=重发成功；false=重发失败</returns>
        private Task<bool?> ResendPlcMessageAsync(WCS_Models.WCSModel.RetryMessage message)
        {
            try
            {
                // nan_T 2026-09-09：解析指令元数据（hex 为 BitConverter.ToString 格式：AA-BB-CC）
                var payload = JsonConvert.DeserializeObject<PlcRetryPayload>(message.Payload ?? "{}");
                if (payload == null || string.IsNullOrEmpty(payload.Plcip))
                {
                    return Task.FromResult<bool?>(false);
                }

                // 按 plcip 路由：不是本实例的 PLC 直接返回 null
                if (!string.Equals(payload.Plcip, _ConveIP, StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult<bool?>(null);
                }

                // HEX 字符串还原为字节数组
                byte[] bytes;
                try
                {
                    bytes = payload.Hex.Split('-', StringSplitOptions.RemoveEmptyEntries)
                        .Select(h => Convert.ToByte(h, 16))
                        .ToArray();
                }
                catch (Exception hexEx)
                {
                    SaveErrToText("自动重发", $"HEX 解析失败: {hexEx.Message}, 原始: {payload.Hex}");
                    return Task.FromResult<bool?>(false);
                }

                if (bytes.Length != payload.Length)
                {
                    SaveErrToText("自动重发", $"指令长度不符，期望 {payload.Length} 实际 {bytes.Length}，业务键 {message.BizKey}");
                    return Task.FromResult<bool?>(false);
                }

                // 确保连接后在锁内重新写入（与 Send 循环使用同一把连接锁，避免并发写冲突）
                if (!EnsureConnection())
                {
                    SaveErrToText("自动重发", $"PLC 连接未就绪，业务键 {message.BizKey}，等待下轮重试");
                    return Task.FromResult<bool?>(false);
                }

                lock (_clientLock)
                {
                    var writeResult = _s7Client.DBWrite(payload.Db, payload.Start, payload.Length, bytes);
                    if (writeResult == 0)
                    {
                        SaveLogText($"自动重发成功 业务键:{message.BizKey} 类型:{message.MsgType}", "RESEND");
                        return Task.FromResult<bool?>(true);
                    }
                    else
                    {
                        SaveErrToText("自动重发", $"DBWrite 失败 ErrorCode:{writeResult}，业务键 {message.BizKey}");
                        _isConnected = false;
                        PLCConnState = false;
                        return Task.FromResult<bool?>(false);
                    }
                }
            }
            catch (Exception ex)
            {
                SaveErrToText("自动重发", $"重发异常: {ex.Message}，业务键 {message.BizKey}");
                return Task.FromResult<bool?>(false);
            }
        }

        // nan_T 2026-09-09：PLC 重发报文模型 PlcRetryPayload 已移至模型层 WCS_Models.WCSModel（WCS_Model/WCSModel/PlcRetryPayload.cs），
        // 服务层不再定义数据模型，统一由 WCS_Model 承载。

        private bool EnsureConnection()
        {
            lock (_clientLock)
            {
                if (_isConnected)
                    return true;

                try
                {
                    _s7Client.Disconnect();
                    // 等待 2 秒，让 PLC 释放连接
                    System.Threading.Thread.Sleep(2000);
                }
                catch { }

                _s7Client = new S7Client();
                _s7Client.ConnTimeout = 10000;
                _s7Client.RecvTimeout = 10000;
                _s7Client.SendTimeout = 10000;

                var result = _s7Client.ConnectTo(_ConveIP, _Rack, _Slot);
                if (result == 0)
                {
                    _isConnected = true;
                    PLCConnState = true;
                    SaveLogText("连接建立", $"成功连接到 {_ConveIP}");
                    return true;
                }
                else
                {
                    _isConnected = false;
                    PLCConnState = false;
                    string errMsg = _s7Client.ErrorText(result);
                    SaveErrToText("连接失败", $"ErrorCode:{result} ({errMsg})");
                    return false;
                }
            }
        }

        /// <summary>
        /// nan_T 2026-10-30：设备状态变化时上报 WMS（POST /api/WMS/DeviceStatu）。
        /// 沿用现有 PLC 连接状态判定逻辑，仅在联机状态发生变化时上报一次，避免频繁调用。
        /// </summary>
        private void ReportDeviceStatu(bool online, string errorReason)
        {
            // 状态没变化不报
            if (_lastDeviceStatuOnline.HasValue && _lastDeviceStatuOnline.Value == online)
                return;

            // nan_T 2026-12-15：状态变化后 5 分钟内最多上报一次，抑制 PLC 抖动导致的反复上报；
            // 冷却期间不更新 _lastDeviceStatuOnline，冷却结束后若状态仍不同，会补报最新状态。
            DateTime now = DateTimeHelper.CnNow;
            if (_lastDeviceStatuSendTime != DateTime.MinValue
                && now - _lastDeviceStatuSendTime < DeviceStatuMinInterval)
                return;

            _lastDeviceStatuOnline = online;
            _lastDeviceStatuSendTime = now;

            string wcsId = $"WCS{DateTimeOffset.Now.ToUnixTimeSeconds()}{Guid.NewGuid().ToString("N").Substring(0, 4)}";
            DeviceStatuModel model = new DeviceStatuModel
            {
                Deviceno = string.IsNullOrEmpty(_ConveSymbol) ? _ConveIP : _ConveSymbol,
                Statu = online ? "A" : "B",  // A：联机 B：脱机
                ErrorReason = errorReason ?? "",
                WcsId = wcsId
            };

            // 异步上报，避免 HTTP 重试阻塞 PLC 采集循环
            _ = Task.Run(async () =>
            {
                try
                {
                    await toTesApiService.PostDeviceStatu(model);
                }
                catch
                {
                    // nan_T 2026-12-16：按现场要求 DeviceStatu 接口不记录任何日志（WMS 侧尚未迁移），
                    // 异常静默忽略，避免每 5 分钟刷一条错误日志。
                }
            });
        }

        // nan_T 2026-09-09：async void → async Task，异常可被 Task 观测而不是直接崩溃进程
        async Task Recv()
        {
            while (true)
            {
                try
                {
                    if (!CheckConnection.Ping(_ConveIP))
                    {
                        lock (_clientLock)
                        {
                            _s7Client.Disconnect();
                            _isConnected = false;
                            PLCConnState = false;
                        }
                        ReportDeviceStatu(false, "PLC Ping 失败");
                        await Task.Delay(2000);
                        continue;
                    }

                    bool connected = EnsureConnection();
                    ReportDeviceStatu(connected, connected ? "" : "PLC连接失败");
                    if (!connected)
                    {
                        await Task.Delay(_retryDelayRecv);
                        _retryDelayRecv = Math.Min(_retryDelayRecv * 2, MAX_RETRY_DELAY);
                        continue;
                    }
                    _retryDelayRecv = 1000;

                    lock (_clientLock)
                    {
                        // ---- DB5 ----
                        if (_DB05Num > 0 && _DB05Len > 0)
                        {
                            var DB05 = new byte[_DB05Len];
                            var DB05ReadResult = _s7Client.DBRead(_DB05Num, 0, _DB05Len, DB05);

                            if (DB05ReadResult != 0)
                            {
                                _isConnected = false;
                                PLCConnState = false;
                                SaveErrToText("DB5读失败", $"DB{_DB05Num} 起始0 长度{_DB05Len} ErrorCode:{DB05ReadResult}");
                                continue;   // 原为 return，改为 continue 保持循环
                            }

                            string DB5Name = $"{_ConveIP}:DB5";
                            PLCDB5Dic[DB5Name] = ByteToString(DB05);

                            byte[] MessageTypeBytes = new byte[2],
                                   StUintIDBytes = new byte[30],
                                   FromLocationBytes = new byte[4],
                                   ToLacationBytes = new byte[4],
                                   StUnitHeightBytes = new byte[4],
                                   StUnitWeightBytes = new byte[6],
                                   ReasonCodeBytes = new byte[8],
                                   CanWriteBytes = new byte[2];

                            Array.Copy(DB05, 2, MessageTypeBytes, 0, 2);
                            Array.Copy(DB05, 6, StUintIDBytes, 0, 30);
                            Array.Copy(DB05, 38, FromLocationBytes, 0, 4);
                            Array.Copy(DB05, 44, ToLacationBytes, 0, 4);
                            Array.Copy(DB05, 50, StUnitHeightBytes, 0, 4);
                            Array.Copy(DB05, 56, StUnitWeightBytes, 0, 6);
                            Array.Copy(DB05, 64, ReasonCodeBytes, 0, 8);
                            Array.Copy(DB05, 74, CanWriteBytes, 0, 2);

                            MessageTypeBytes = ClearNullChar(MessageTypeBytes.ToList());
                            StUintIDBytes = ClearNullChar(StUintIDBytes.ToList());
                            FromLocationBytes = ClearNullChar(FromLocationBytes.ToList());
                            ToLacationBytes = ClearNullChar(ToLacationBytes.ToList());
                            StUnitHeightBytes = ClearNullChar(StUnitHeightBytes.ToList());
                            StUnitWeightBytes = ClearNullChar(StUnitWeightBytes.ToList());
                            ReasonCodeBytes = ClearNullChar(ReasonCodeBytes.ToList());
                            CanWriteBytes = ClearNullChar(CanWriteBytes.ToList());

                            string MessageType = Encoding.ASCII.GetString(MessageTypeBytes);
                            string StUintID = Encoding.ASCII.GetString(StUintIDBytes);
                            string FromLocation = Encoding.ASCII.GetString(FromLocationBytes);
                            string ToLacation = Encoding.ASCII.GetString(ToLacationBytes);
                            string StUnitHeight = Encoding.ASCII.GetString(StUnitHeightBytes);
                            string StUnitWeight = Encoding.ASCII.GetString(StUnitWeightBytes);
                            string ReasonCode = Encoding.ASCII.GetString(ReasonCodeBytes);
                            string CanWrite = Encoding.ASCII.GetString(CanWriteBytes);

                            if (CanWrite == "01")
                            {
                                byte[] data = CreatSubByets("10").ToArray();

                                if (!_isConnected)
                                {
                                    SaveLogText("Recv", "写入前连接已断开，跳过本次回复");
                                    continue;
                                }

                                var writeResult = _s7Client.DBWrite(_DB05Num, 72, 4, data);
                                if (writeResult != 0)
                                {
                                    _isConnected = false;
                                    PLCConnState = false;
                                    SaveErrToText("DB5写回复失败", $"DB{_DB05Num} 起始72 长度4 ErrorCode:{writeResult}");
                                    continue;   // 原为 return，改为 continue
                                }

                                string hexString = BitConverter.ToString(data).Replace("-", " ");
                                SaveLogText($"{_ConveInfo.PLCSymbol}:Recv—DB5",
                                    $"已写入CanWriter: {hexString}, ASCII: {Encoding.ASCII.GetString(data)}");

                                #region 业务逻辑（完全保留，未改变）
                                if (MessageType == "ET")
                                {
                                    string status = "";
                                    if (FromLocation == "6006") status = "F1-RETURN-02";
                                    else if (FromLocation == "6003") status = "F1-RETURN-01";
                                    //else if (FromLocation == "6008") status = "F1-RETURN-03";
                                    ToTesApiService.releaseStation(status);
                                    SaveLogText($"{_ConveInfo.PLCSymbol}:Recv—DB5", $"ET命令：站点{FromLocation}");
                                }
                                else if (MessageType == "RF")
                                {
                                    FromLocation = DeleteChar(FromLocation);
                                    ReasonCode = DeleteChar(ReasonCode);
                                    TessetStationStatus stationStatus = new TessetStationStatus();
                                    stationStatus.stationCode = FromLocation;
                                    // nan_T 2026-09-09：使用合并后的统一服务实例
                                    toTesApiService.setStationStatus(stationStatus);
                                    SaveLogText($"{_ConveInfo.PLCSymbol}:Recv—DB5", $"RF命令：站点{FromLocation}，流向切换成功");
                                }
                                #endregion
                            }
                        }

                        // ---- DB6 ----
                        if (_DB06Num > 0 && _DB06Len > 0)
                        {
                            var DB06 = new byte[_DB06Len];
                            // nan_T 2026-12-14：现场确认 DB6 与 DB4/DB5 一致，从块内偏移 0 开始读取，不再跳过前 2 字节
                            var DB06ReadResult = _s7Client.DBRead(_DB06Num, 0, _DB06Len, DB06);

                            if (DB06ReadResult != 0)
                            {
                                _isConnected = false;
                                PLCConnState = false;
                                SaveErrToText("DB6读失败", $"DB{_DB06Num} 起始2 长度{_DB06Len} ErrorCode:{DB06ReadResult}");
                                continue;   // 原为 return，改为 continue
                            }

                            string DB6Name = $"{_ConveIP}:DB6";
                            PLCDB5Dic[DB6Name] = ByteToString(DB06);

                            // nan_T 2026-12-14：按现场要求，给 PLC 的指令只保留 AgvUnload 下发的 TO；
                            // 空托盘垛叠满后的 TT 指令及 EmptyPodIDApply 登记逻辑整体停用，待确认工艺后再恢复。

                            // nan_T 2026-12-13：牙叉机数据块从块内偏移 0 开始再读一次（上面的读取从偏移 2 开始，
                            // 取不到 6001 的 0.0~0.3 状态位），用于外检失败托盘退回牙叉机后的入库回退上报。
                            var forkliftBuffer = new byte[ForkliftService.DbBlockLength];
                            var forkliftReadResult = _s7Client.DBRead(_DB06Num, 0, forkliftBuffer.Length, forkliftBuffer);
                            if (forkliftReadResult == 0)
                            {
                                _forkliftReadErrorLogged = false;
                                CheckForkliftRollback(forkliftBuffer);
                            }
                            else if (!_forkliftReadErrorLogged)
                            {
                                // 采集循环 100ms 一轮，失败只记一次，恢复后重新允许记录，避免刷日志
                                _forkliftReadErrorLogged = true;
                                SaveErrToText("牙叉机状态读失败", $"DB{_DB06Num} 起始0 长度{forkliftBuffer.Length} ErrorCode:{forkliftReadResult}");
                            }
                        }
                    }
                }
                catch (Exception err)
                {
                    SaveErrToText($"{_ConveInfo.PLCSymbol}:Recv", $"{err.Message}/{err.StackTrace}");
                    lock (_clientLock)
                    {
                        _s7Client.Disconnect();
                        _isConnected = false;
                        PLCConnState = false;
                    }
                }

                await Task.Delay(100);
            }
        }

        /// <summary>
        /// nan_T 2026-12-13：外检失败托盘回退检测。
        /// TES 上报外检失败时按固定映射登记待回退托盘（6002→6001、6005→6004），PLC 自动把托盘退回牙叉机；
        /// 当该牙叉机“低位 + 可以取货”由 false 变 true 时，调用 WMS 入库回退接口上报托盘号与外检失败原因。
        /// </summary>
        private void CheckForkliftRollback(byte[] forkliftBuffer)
        {
            List<ForkliftStateModel> states;
            try
            {
                states = ForkliftService.ParseStates(forkliftBuffer, null);
            }
            catch (Exception ex)
            {
                SaveErrToText("牙叉机状态解析", ex.Message);
                return;
            }

            foreach (ForkliftStateModel state in states)
            {
                // nan_T 2026-12-15：先检测托盘号“有→空”的边沿（出库口释放），再刷新快照
                CheckPalletRelease(state);

                // nan_T 2026-12-14：刷新牙叉机状态快照，供前端实时监控页面读取
                ForkliftSnapshots[state.ForkliftCode] = state;

                bool ready = state.IsLow && state.CanPickup;
                bool lastReady = state.ForkliftCode == ForkliftService.Forklift6001 ? _forklift6001Ready : _forklift6004Ready;

                if (state.ForkliftCode == ForkliftService.Forklift6001)
                    _forklift6001Ready = ready;
                else
                    _forklift6004Ready = ready;

                // 只在 false → true 的上升沿处理，避免托盘停在牙叉机期间反复上报
                if (!ready || lastReady) continue;

                // nan_T 2026-12-13：出库托盘到位，牙叉机低位+可以取货后补报 YC，WMS 据此派 AGV
                WCSTaskFinishModel pendingArrive = ForkliftService.TakePendingArrive(state.ForkliftCode);
                if (pendingArrive != null)
                {
                    string arriveForklift = state.ForkliftCode;
                    SaveLogText($"{_ConveInfo.PLCSymbol}:YC上报",
                        $"牙叉机{arriveForklift}低位可取货，上报托盘到位(YC): palno={pendingArrive.Palno}, wmsId={pendingArrive.WmsId}");
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            WmsSimpleReturn arriveReturn = await toTesApiService.PostPalletArrive(pendingArrive);
                            if (arriveReturn != null && arriveReturn.msgType == "S")
                            {
                                SaveLogText($"{_ConveInfo.PLCSymbol}:YC上报",
                                    $"托盘到位(YC)上报成功: palno={pendingArrive.Palno}, WMS返回={arriveReturn.msgType} {arriveReturn.msgText}");
                            }
                            else
                            {
                                // 上报失败重新登记，等牙叉机下一次到达低位可取货再试
                                ForkliftService.SetPendingArrive(arriveForklift, pendingArrive);
                                SaveErrToText("YC上报",
                                    $"托盘到位(YC)上报失败: palno={pendingArrive.Palno}, WMS返回={arriveReturn?.msgType} {arriveReturn?.msgText}，已保留待上报登记");
                            }
                        }
                        catch (Exception ex)
                        {
                            ForkliftService.SetPendingArrive(arriveForklift, pendingArrive);
                            SaveErrToText("YC上报", $"托盘到位(YC)上报异常: palno={pendingArrive.Palno}, {ex.Message}，已保留待上报登记");
                        }
                    });
                }

                PalletReturnModel pending = ForkliftService.TakePendingRollback(state.ForkliftCode);
                if (pending == null) continue;

                string forkliftCode = state.ForkliftCode;

                // nan_T 2026-12-13：先比对 PLC 读到的牙叉机托盘码与登记的待回退托盘号，
                // 避免牙叉机上停着别的托盘时误报本次入库回退。
                string plcPalno = (state.Palno ?? "").Trim();
                string registeredPalno = (pending.Palno ?? "").Trim();
                if (string.IsNullOrEmpty(registeredPalno))
                {
                    // nan_T 2026-12-14：托盘线扫码失败登记时托盘号为空，托盘号改用 DB102 读到的牙叉机托盘码
                    if (string.IsNullOrEmpty(plcPalno))
                    {
                        ForkliftService.SetPendingRollback(forkliftCode, pending);
                        SaveErrToText("外检回退",
                            $"牙叉机{forkliftCode}低位可取货但DB102未读到托盘码，无法上报入库回退，继续等待");
                        continue;
                    }
                    pending.Palno = plcPalno;
                    SaveLogText($"{_ConveInfo.PLCSymbol}:外检回退",
                        $"牙叉机{forkliftCode}登记托盘号为空，按DB102托盘码{plcPalno}上报入库回退");
                }
                else if (!string.IsNullOrEmpty(plcPalno) && !string.Equals(plcPalno, registeredPalno, StringComparison.OrdinalIgnoreCase))
                {
                    // 不是登记的托盘：保留登记，等真正的托盘到位（下一次上升沿）再报
                    ForkliftService.SetPendingRollback(forkliftCode, pending);
                    SaveErrToText("外检回退",
                        $"牙叉机{forkliftCode}托盘码{plcPalno}与待回退托盘{registeredPalno}不一致，暂不上报入库回退");
                    continue;
                }
                else if (string.IsNullOrEmpty(plcPalno))
                {
                    SaveLogText($"{_ConveInfo.PLCSymbol}:外检回退",
                        $"牙叉机{forkliftCode}未读到托盘码，按登记托盘{registeredPalno}上报入库回退");
                }

                SaveLogText($"{_ConveInfo.PLCSymbol}:外检回退",
                    $"牙叉机{forkliftCode}低位可取货且托盘码匹配，开始上报入库回退: palno={pending.Palno}, 接驳口={pending.OutPort}");

                // 当前处于 PLC 采集锁内，回退上报放后台执行，避免阻塞 PLC 轮询
                _ = Task.Run(async () =>
                {
                    try
                    {
                        WmsSimpleReturn backReturn = await toTesApiService.PostPalletReturn(pending);
                        if (backReturn != null && backReturn.msgType == "S")
                        {
                            SaveLogText($"{_ConveInfo.PLCSymbol}:外检回退",
                                $"入库回退上报成功: palno={pending.Palno}, WMS返回={backReturn.msgType} {backReturn.msgText}");
                        }
                        else
                        {
                            // 上报失败重新登记，等牙叉机下一次上升到低位可取货时再试
                            ForkliftService.SetPendingRollback(forkliftCode, pending);
                            SaveErrToText("外检回退",
                                $"入库回退上报失败: palno={pending.Palno}, WMS返回={backReturn?.msgType} {backReturn?.msgText}，已保留待回退登记");
                        }
                    }
                    catch (Exception ex)
                    {
                        ForkliftService.SetPendingRollback(forkliftCode, pending);
                        SaveErrToText("外检回退", $"入库回退上报异常: palno={pending.Palno}, {ex.Message}，已保留待回退登记");
                    }
                });
            }
        }

        /// <summary>
        /// nan_T 2026-12-15：检测牙叉机托盘号“有 → 空”的边沿，触发一次出库口释放。
        /// 只有 ToTesApiService 在整托 FO 回报成功后登记过待释放时才真正调用 PalnoRelease；
        /// 取出登记即删除，保证同一次取离事件只上报一次；接驳口接下一位托盘时作废旧登记。
        /// </summary>
        private void CheckPalletRelease(ForkliftStateModel state)
        {
            if (state == null || string.IsNullOrWhiteSpace(state.ForkliftCode))
                return;

            string forkliftCode = state.ForkliftCode.Trim();
            string currentPalno = (state.Palno ?? "").Trim();

            // 启动/首次采集只记录基线，不补报历史
            if (!_lastForkliftPalno.TryGetValue(forkliftCode, out string lastPalno))
            {
                _lastForkliftPalno[forkliftCode] = currentPalno;
                return;
            }

            bool lastHasPallet = !string.IsNullOrWhiteSpace(lastPalno);
            bool currentHasPallet = !string.IsNullOrWhiteSpace(currentPalno);

            if (lastHasPallet && !currentHasPallet)
            {
                // 有 → 空：托盘已从接驳口被取走/送走，检查是否有待释放登记（出库 FO 或 AGV 入库 AgvUnload）
                var pendingRelease = ForkliftService.TakePendingRelease(forkliftCode);
                // 本托已离开接驳口，清掉对应的 AGV 入库登记，避免影响下一托匹配
                ForkliftService.ClearInboundRelease(forkliftCode);
                if (pendingRelease == null)
                {
                    // 无登记（例如托盘由人工搬走），不释放接驳口
                    SaveLogText($"{_ConveSymbol}:出库口释放",
                        $"牙叉机{forkliftCode}托盘号由{lastPalno}变空，但无待释放登记，跳过");
                }
                else
                {
                    string wcsId = pendingRelease.Value.WcsId;
                    // AGV 入库场景登记时已带入 AgvUnload 的 WMS 站点名，优先使用；出库场景按 stationstatus 反查
                    string outPort = pendingRelease.Value.OutPort;
                    if (string.IsNullOrEmpty(outPort))
                    {
                        Stationstatus station = StationstatusCollection.DataList.FirstOrDefault(x =>
                            string.Equals((x.StationCode ?? "").Trim(), forkliftCode, StringComparison.OrdinalIgnoreCase)
                            || string.Equals((x.TesCheckName ?? "").Trim(), forkliftCode, StringComparison.OrdinalIgnoreCase));
                        outPort = (station?.WmsStationName ?? "").Trim();
                    }

                    if (string.IsNullOrEmpty(outPort))
                    {
                        SaveErrToText("出库口释放",
                            $"牙叉机{forkliftCode}在stationstatus中未配置WMS站点名，无法调用PalnoRelease，WcsId={wcsId}");
                    }
                    else
                    {
                        var releaseModel = new PalnoReleaseModel { OutPort = outPort, WcsId = wcsId };
                        SaveLogText($"{_ConveSymbol}:出库口释放",
                            $"牙叉机{forkliftCode}托盘号由{lastPalno}变空，调用PalnoRelease: OutPort={outPort}, WcsId={wcsId}");

                        // 当前处于 PLC 采集锁内，HTTP 调用放后台执行，避免阻塞 PLC 轮询
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                WmsSimpleReturn releaseReturn = await toTesApiService.PostPalnoRelease(releaseModel);
                                if (releaseReturn != null && releaseReturn.msgType == "S")
                                {
                                    SaveLogText($"{_ConveSymbol}:出库口释放",
                                        $"PalnoRelease成功: OutPort={outPort}, WcsId={wcsId}, 返回={releaseReturn.msgType} {releaseReturn.msgText}");
                                }
                                else
                                {
                                    // 接口说明：超时或响应丢失时先核对本轮结果，不自动补报，避免重复释放
                                    SaveErrToText("出库口释放",
                                        $"PalnoRelease未成功: OutPort={outPort}, WcsId={wcsId}, 返回={releaseReturn?.msgType} {releaseReturn?.msgText}，请核对后再决定是否补报");
                                }
                            }
                            catch (Exception ex)
                            {
                                SaveErrToText("出库口释放", $"PalnoRelease异常: OutPort={outPort}, WcsId={wcsId}, {ex.Message}");
                            }
                        });
                    }
                }
            }
            else if (!lastHasPallet && currentHasPallet)
            {
                // nan_T 2026-12-15：AGV 入库时 AgvUnload 可能先于托盘落到牙叉机到达，
                // 这种情况托盘号“空→有”不能作废释放登记，否则托盘被送走时就不会上报 PalnoRelease。
                // 先按托盘号匹配 AgvUnload 登记：匹配则保留/重建待释放，等托盘离开再接驳口释放。
                var inboundRelease = ForkliftService.MatchInboundRelease(forkliftCode, currentPalno);
                if (inboundRelease != null)
                {
                    ForkliftService.SetPendingRelease(forkliftCode, inboundRelease.Value.WcsId, inboundRelease.Value.OutPort);
                    SaveLogText($"{_ConveSymbol}:出库口释放",
                        $"牙叉机{forkliftCode}托盘号由空变为{currentPalno}（AGV入库），保留接驳口释放登记，" +
                        $"待托盘送走后上报: OutPort={inboundRelease.Value.OutPort}, WcsId={inboundRelease.Value.WcsId}");
                }
                else
                {
                    // 接驳口已接下一位托盘（非 AgvUnload 登记的托盘）：上一托尚未完成的释放事件作废
                    ForkliftService.ClearPendingRelease(forkliftCode);
                    SaveLogText($"{_ConveSymbol}:出库口释放",
                        $"牙叉机{forkliftCode}重新有托盘号{currentPalno}，作废上一托未完成的出库口释放登记");
                }
            }

            _lastForkliftPalno[forkliftCode] = currentPalno;
        }

        // nan_T 2026-09-09：async void → async Task，异常可被 Task 观测而不是直接崩溃进程
        async Task Send()
        {
            while (true)
            {
                try
                {
                    if (!EnsureConnection())
                    {
                        await Task.Delay(_retryDelaySend);
                        _retryDelaySend = Math.Min(_retryDelaySend * 2, MAX_RETRY_DELAY);
                        continue;
                    }
                    _retryDelaySend = 1000;

                    lock (_clientLock)
                    {
                        if (_DB04Num > 0 && _DB04Len > 0)
                        {
                            var DB04 = new byte[_DB04Len];
                            var DB04ReadResult = _s7Client.DBRead(_DB04Num, 0, _DB04Len, DB04);

                            if (DB04ReadResult != 0)
                            {
                                _isConnected = false;
                                PLCConnState = false;
                                SaveErrToText("DB4读失败", $"DB{_DB04Num} 起始0 长度{_DB04Len} ErrorCode:{DB04ReadResult}");
                                continue;   // 原为 return，改为 continue
                            }

                            byte[] LastByte = new byte[2];
                            Array.Copy(DB04, _DB04Len - 2, LastByte, 0, 2);
                            string lastbytestr = Encoding.ASCII.GetString(LastByte);
                            if (lastbytestr == "10")
                            {
                                var datalist = ConveSendMessCollection.Refesh();
                                // nan_T 2026-12-14：PLCIP 比较去掉空格并忽略大小写，避免库里格式差异导致指令一直不被发送
                                var SendMessList = datalist.FindAll(x =>
                                    string.Equals((x.PLCIP ?? "").Trim(), _ConveIP, StringComparison.OrdinalIgnoreCase));

                                if (SendMessList != null && SendMessList.Any())
                                {
                                    var ConveSendMess = SendMessList.First();
                                    if (ConveSendMess != null)
                                    {
                                        byte[] SendMess = CreatTaskMess(ConveSendMess);
                                        var ByteList = SendMess.ToList();
                                        SendMess = ByteList.ToArray();

                                        if (SendMess.Length == _DB04Len)
                                        {
                                            if (!_isConnected)
                                            {
                                                SaveLogText("Send", "写入DB4前连接已断开，跳过");
                                                continue;
                                            }
                                            var sendResult = _s7Client.DBWrite(_DB04Num, 0, _DB04Len, SendMess);
                                            if (sendResult != 0)
                                            {
                                                _isConnected = false;
                                                PLCConnState = false;
                                                SaveErrToText("DB4写失败", $"DB{_DB04Num} 起始0 长度{_DB04Len} ErrorCode:{sendResult}");

                                                // nan_T 2026-09-09：DB4 写入失败，指令落 retry_messages 表，
                                                // 由 RetryBackgroundService 在连接恢复后自动重发（不再只写 txt）
                                                try
                                                {
                                                    var plcRetryPayload = JsonConvert.SerializeObject(new
                                                    {
                                                        plcip = _ConveIP,
                                                        symbol = _ConveSymbol,
                                                        db = _DB04Num,
                                                        start = 0,
                                                        length = _DB04Len,
                                                        hex = BitConverter.ToString(SendMess)
                                                    });
                                                    RetryRecorder.EnqueuePlc(
                                                        plcRetryPayload,
                                                        $"Station:{ConveSendMess.ToLocation}/BoxID:{ConveSendMess.StUintID}",
                                                        "DB4写",
                                                        $"DBWrite ErrorCode:{sendResult}");
                                                }
                                                catch (Exception retryEx)
                                                {
                                                    SaveErrToText("DB4写失败-重发记录异常", retryEx.Message);
                                                }

                                                continue;   // 原为 return，改为 continue
                                            }
                                            else
                                            {
                                                string MessDesc = $"MessType:{ConveSendMess.MessType} / Station:{ConveSendMess.ToLocation} / BoxID:{ConveSendMess.StUintID} / StuType:{ConveSendMess.StUnitHeight} / CanWriter:{ConveSendMess.CanWrite}";
                                                SaveLogText(MessDesc, "SEND");
                                                try
                                                {
                                                    _ConveEvent.OnShowSend(new ConveMessageEventArgs(_ConveIP + "=>  [" + MessDesc + "]      " + DateTimeHelper.CnNow.ToString()));
                                                }
                                                catch { }
                                            }
                                        }
                                        else
                                        {
                                            // nan_T 2026-12-14：报文长度与 ConveInfo.DB4Len 不一致时 DB4 不会被写入，
                                            // 原代码仍会删除指令（表现为“生成了但没下发”），这里补一条错误日志便于定位。
                                            SaveErrToText("Send报文长度不符",
                                                $"指令报文{SendMess.Length}字节与DB4长度{_DB04Len}不一致，未写入DB4，指令已丢弃: " +
                                                $"MessType={ConveSendMess.MessType}, From={ConveSendMess.FromLocation}, To={ConveSendMess.ToLocation}, Palno={ConveSendMess.StUintID}");
                                        }
                                        ConveSendMessCollection.Remove(ConveSendMess.DataGuid);
                                    }
                                }
                                else
                                {
                                    // ★ 心跳：改为读取 DB4 前 2 个字节（保持连接活跃）
                                    if (_isConnected && _DB04Len >= 2)
                                    {
                                        byte[] dummy = new byte[2];
                                        var readResult = _s7Client.DBRead(_DB04Num, 0, 2, dummy);
                                        if (readResult != 0)
                                        {
                                            _isConnected = false;
                                            PLCConnState = false;
                                            SaveErrToText("DB4心跳读失败", $"ErrorCode:{readResult}");
                                            continue;   // 原为 return，改为 continue
                                        }
                                    }
                                    // 如果长度不足，记录日志但不报错
                                    else
                                    {
                                        SaveLogText("Send", "DB4长度不足，跳过心跳读取");
                                    }
                                }
                            }
                            else
                            {
                                // ★ 心跳：同样改为读取
                                if (_isConnected && _DB04Len >= 2)
                                {
                                    byte[] dummy = new byte[2];
                                    var readResult = _s7Client.DBRead(_DB04Num, 0, 2, dummy);
                                    if (readResult != 0)
                                    {
                                        _isConnected = false;
                                        PLCConnState = false;
                                        SaveErrToText("DB4心跳读失败", $"ErrorCode:{readResult}");
                                        continue;   // 原为 return，改为 continue
                                    }
                                }
                                else
                                {
                                    SaveLogText("Send", "DB4长度不足，跳过心跳读取");
                                }
                            }
                        }
                    }
                }
                catch (Exception err)
                {
                    SaveErrToText($"{_ConveInfo.PLCSymbol}:Send", $"{err.Message}/{err.StackTrace}");
                    lock (_clientLock)
                    {
                        _s7Client.Disconnect();
                        _isConnected = false;
                        PLCConnState = false;
                    }
                }

                await Task.Delay(100);
            }
        }

        // ========== 以下辅助方法保持不变 ==========
        public static List<DPJConveVisu> ParseStationData(byte[] rawData)
        {
            if (rawData == null || rawData.Length < 138)
                throw new ArgumentException("数据长度至少需要138字节");

            const int stationDataLen = 42;
            const int stationSize = 14;
            const int podidBlockSize = 32;

            int stationCount = stationDataLen / stationSize;
            var result = new List<DPJConveVisu>(stationCount);

            for (int i = 0; i < stationCount; i++)
            {
                int stationOffset = i * stationSize;
                string deviceId = ExtractString(rawData, stationOffset, 4);
                string deviceStatus = ExtractString(rawData, stationOffset + 4, 2);
                string foldNum = ExtractString(rawData, stationOffset + 6, 2);
                string mode = ExtractString(rawData, stationOffset + 8, 2);
                string foldReady = ExtractString(rawData, stationOffset + 10, 2);

                int podidOffset = stationDataLen + i * podidBlockSize;
                string podId = ExtractString(rawData, podidOffset, podidBlockSize);

                result.Add(new DPJConveVisu
                {
                    DeviceID = deviceId,
                    DeviceStatus = deviceStatus,
                    FoldNum = foldNum.ToString(),
                    Mode = mode,
                    FoldReady = foldReady,
                    Podid = podId
                });
            }
            return result;
        }

        private static string ExtractString(byte[] data, int offset, int length)
        {
            if (offset + length > data.Length)
                throw new ArgumentOutOfRangeException("偏移或长度超出数组范围。");

            string raw = Encoding.ASCII.GetString(data, offset, length);
            string trimmed = raw.TrimEnd('\0', ' ');
            string noStar = trimmed.Replace("*", "");
            var validChars = noStar.Where(c => c >= 32 && c <= 126).ToArray();
            return new string(validChars);
        }

        /// <summary>
        /// nan_T 2026-09-09：原“PLC 错误写 txt（C:\WCSErrLog）”方法，现改为写数据库 logs 表（PLC日志/ERROR），
        /// 不再生成任何 txt 文件；方法签名保留，所有既有调用点无需修改。
        /// </summary>
        /// <param name="Detail">出错环节/操作（如 DB5读失败、连接失败）</param>
        /// <param name="reason">错误原因</param>
        void SaveErrToText(string Detail, string reason)
        {
            LogHelper.Plc(Detail, $"PLC错误: {reason}", isError: true, details: reason);
        }

        public string DeleteChar(string str)
        {
            string temp = "";
            for (int i = 0; i < str.Length; i++)
            {
                char C = str[i];
                if (C != '*')
                    temp += C;
            }
            return temp;
        }

        byte[] CreatTaskMess(ConveSendMess _SendMess)
        {
            var SendBytes = new List<byte>();
            SendBytes.AddRange(CreatSubByets(_SendMess.MessType.PadLeft(2, '0')));
            SendBytes.AddRange(CreatSubByets(_SendMess.StUintID.PadLeft(30, '*')));
            SendBytes.AddRange(CreatSubByets(_SendMess.FromLocation.PadLeft(4, '0')));
            SendBytes.AddRange(CreatSubByets(_SendMess.ToLocation.PadLeft(4, '0')));
            SendBytes.AddRange(CreatSubByets(_SendMess.StUnitHeight.PadLeft(4, '0')));
            SendBytes.AddRange(CreatSubByets(_SendMess.StUnitWeight.PadLeft(6, '0')));
            SendBytes.AddRange(CreatSubByets(_SendMess.ReasonCode.PadLeft(8, '0')));
            SendBytes.AddRange(CreatSubByets(_SendMess.CanWrite));
            return SendBytes.ToArray();
        }

        List<byte> CreatSubByets(string Data)
        {
            var Bytes = new List<byte>();
            var DataLen = Data.Length;
            Bytes.Add((byte)DataLen);
            Bytes.Add((byte)DataLen);
            byte[] DataByte = Encoding.ASCII.GetBytes(Data);
            Bytes.AddRange(DataByte);
            return Bytes;
        }

        byte[] ClearNullChar(List<byte> RecvByteList)
        {
            IEnumerable<byte> bytelist = from t in RecvByteList where t > 31 && t < 126 select t;
            return bytelist.ToArray();
        }

        string ByteToString(byte[] bytes)
        {
            int IndexNum = 0;
            string result = "";
            foreach (var Item in bytes)
            {
                result += $"{IndexNum}={Item} ";
                IndexNum++;
            }
            return result.TrimEnd(' ');
        }

        /// <summary>
        /// nan_T 2026-09-09：原“PLC 运行日志写 txt（C:\PLCLog）”方法，现改为写数据库 logs 表（PLC日志/INFO），
        /// 不再生成任何 txt 文件；方法签名保留，所有既有调用点无需修改。
        /// </summary>
        /// <param name="Detail">日志详情（如消息描述、连接信息）</param>
        /// <param name="MessType">消息类型/环节（如 SEND、PLCServer）</param>
        void SaveLogText(string Detail, string MessType)
        {
            // nan_T 2026-09-09：把原 txt 行内容（MessType=>Detail 时间）完整放进 message，便于在库中检索
            LogHelper.Plc(MessType, $"{MessType}=>{Detail} [{_ConveSymbol}] {DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}");
        }

        string getWMSTaskID()
        {
            long timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
            string guidPart = Guid.NewGuid().ToString("N").Substring(0, 4);
            return $"WCS{timestamp}{guidPart}";
        }
    }
}
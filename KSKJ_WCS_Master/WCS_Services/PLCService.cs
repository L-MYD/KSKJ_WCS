using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PLCFunc.ConnSocket;
using WCS_Common;
using WCS_Common.Helper;
using WCS_Helper;
using WCS_IServices;
using WCS_Models.PLCModel;

namespace WCS_Services
{
    /// <summary>
    /// PLC 通讯服务（框架版）。
    /// 保留：S7 连接与重连、DB5 报文读取与协议回复、DB4 指令下发、DB6 原始快照、设备联机状态上报。
    /// 剥离：所有项目相关的业务分支（站点释放、流向切换、牙叉机、拣选口等）都通过 <see cref="IPlcMessageHandler"/> 扩展。
    /// </summary>
    public class PLCService : IPLCService
    {
        private readonly IPlcMessageHandler _messageHandler;
        private readonly IDeviceStatusReporter _deviceStatusReporter;

        private readonly string _ConveIP;
        private readonly string _ConveSymbol;

        private readonly int _DB04Num;
        private readonly int _DB05Num;
        private readonly int _DB06Num;

        private readonly int _DB04Len;
        private readonly int _DB05Len;
        private readonly int _DB06Len;

        private readonly int _Rack;
        private readonly int _Slot;

        private readonly S7Client _s7Client = new S7Client();
        private bool _isConnected = false;
        private readonly object _clientLock = new object();

        private int _retryDelayRecv = 1000;
        private int _retryDelaySend = 1000;
        private const int MAX_RETRY_DELAY = 30000;

        /// <summary>PLC 状态变化上报去重 + 最小间隔（默认 5 分钟）</summary>
        private static readonly TimeSpan DeviceStatuMinInterval = TimeSpan.FromMinutes(5);
        private bool? _lastDeviceStatuOnline;
        private DateTime _lastDeviceStatuSendTime = DateTime.MinValue;

        /// <summary>各数据块最近一次读取的字节快照（键：IP:DB5 / IP:DB6）</summary>
        public static ConcurrentDictionary<string, string> PlcDbDic = new ConcurrentDictionary<string, string>();

        /// <summary>PLC 连接状态（供前端监控读取）</summary>
        public static volatile bool PlcConnected = false;

        /// <summary>是否已配置 PLC（ConveInfo 有有效记录）</summary>
        public bool IsConfigured { get; }

        public bool IsConnected => _isConnected;

        public PLCService(ConveInfo conveInfo, IPlcMessageHandler messageHandler, IDeviceStatusReporter deviceStatusReporter)
        {
            _messageHandler = messageHandler;
            _deviceStatusReporter = deviceStatusReporter;

            if (conveInfo == null || string.IsNullOrWhiteSpace(conveInfo.PLCIP))
            {
                IsConfigured = false;
                LogHelper.Plc("PLCServer", "PLC 未配置（ConveInfo 表无 PLCIP），PLC 通讯服务不启动");
                return;
            }

            IsConfigured = true;

            _ConveIP = (conveInfo.PLCIP ?? "").Trim();
            _ConveSymbol = conveInfo.PLCSymbol ?? "";
            _Rack = conveInfo.Rack;
            _Slot = conveInfo.Slot;

            _DB04Num = conveInfo.DB4Num;
            _DB04Len = conveInfo.DB4Len;
            _DB05Num = conveInfo.DB5Num;
            _DB05Len = conveInfo.DB5Len;
            _DB06Num = conveInfo.DB6Num;
            _DB06Len = conveInfo.DB6Len;

            PlcDbDic.TryAdd($"{_ConveIP}:DB5", "");
            PlcDbDic.TryAdd($"{_ConveIP}:DB6", "");

            _s7Client.ConnTimeout = 10000;
            _s7Client.RecvTimeout = 10000;
            _s7Client.SendTimeout = 10000;

            // 启动收发循环（后台任务，不阻塞宿主启动）
            _ = Task.Run(Recv);
            if (_DB04Num > 0 && _DB04Len > 0)
            {
                _ = Task.Run(Send);
            }

            LogHelper.Plc("PLCServer", $"PLC 服务已启动，IP={_ConveIP}，DB4={_DB04Num}/{_DB04Len}，DB5={_DB05Num}/{_DB05Len}，DB6={_DB06Num}/{_DB06Len}");
        }

        // ==================== 接收 ====================
        private async Task Recv()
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
                            PlcConnected = false;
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
                        // ---- DB5：PLC 上行报文 ----
                        if (_DB05Num > 0 && _DB05Len > 0)
                        {
                            var buffer = new byte[_DB05Len];
                            if (_s7Client.DBRead(_DB05Num, 0, _DB05Len, buffer) != 0)
                            {
                                MarkDisconnected();
                                SaveErr("DB5读失败", $"DB{_DB05Num} 起始0 长度{_DB05Len} 读取失败");
                                continue;
                            }

                            PlcDbDic[$"{_ConveIP}:DB5"] = ByteToString(buffer);

                            PlcMessage message = ParseDb5Message(buffer);
                            if (!string.IsNullOrEmpty(message.MessageType))
                            {
                                // PLC 写入 CanWrite=01 表示等待 WCS 回复，框架统一回 "10"
                                if (message.CanWrite == "01")
                                {
                                    byte[] ack = CreatSubByets("10").ToArray();
                                    if (_s7Client.DBWrite(_DB05Num, 72, 4, ack) != 0)
                                    {
                                        MarkDisconnected();
                                        SaveErr("DB5写回复失败", $"DB{_DB05Num} 起始72 长度4 写入失败");
                                        continue;
                                    }
                                    LogInfo("Recv—DB5", $"已回复PLC: 10，报文类型={message.MessageType}，托盘={message.StUintID}");
                                }

                                // 业务处理交给项目实现
                                _ = SafeHandleAsync(message);
                            }
                        }

                        // ---- DB6：只保留原始字节快照，业务解析由项目扩展 ----
                        if (_DB06Num > 0 && _DB06Len > 0)
                        {
                            var buffer = new byte[_DB06Len];
                            if (_s7Client.DBRead(_DB06Num, 0, _DB06Len, buffer) == 0)
                            {
                                PlcDbDic[$"{_ConveIP}:DB6"] = ByteToString(buffer);
                            }
                            else
                            {
                                SaveErr("DB6读失败", $"DB{_DB06Num} 起始0 长度{_DB06Len} 读取失败");
                            }
                        }
                    }
                }
                catch (Exception err)
                {
                    SaveErr($"{_ConveSymbol}:Recv", $"{err.Message}/{err.StackTrace}");
                    MarkDisconnected();
                }

                await Task.Delay(100);
            }
        }

        private async Task SafeHandleAsync(PlcMessage message)
        {
            try
            {
                await _messageHandler.HandleAsync(message);
            }
            catch (Exception ex)
            {
                SaveErr("报文处理", $"报文类型={message.MessageType}，托盘={message.StUintID}，异常={ex.Message}");
            }
        }

        /// <summary>解析 DB5 报文（协议偏移按现场约定，如需调整改这里）</summary>
        private static PlcMessage ParseDb5Message(byte[] buffer)
        {
            string Read(int offset, int length)
            {
                if (buffer == null || offset < 0 || offset + length > buffer.Length) return "";
                string raw = Encoding.ASCII.GetString(buffer, offset, length);
                var valid = raw.Where(c => c > 31 && c < 126).ToArray();
                return new string(valid).Trim();
            }

            string messageType = Read(2, 2);
            if (string.IsNullOrWhiteSpace(messageType))
            {
                return new PlcMessage();
            }

            return new PlcMessage
            {
                MessageType = messageType,
                StUintID = Read(6, 30),
                FromLocation = Read(38, 4),
                ToLocation = Read(44, 4),
                StUnitHeight = Read(50, 4),
                StUnitWeight = Read(56, 6),
                ReasonCode = Read(64, 8),
                CanWrite = Read(74, 2),
                ReceivedTime = DateTimeHelper.CnNow
            };
        }

        // ==================== 发送 ====================
        private async Task Send()
        {
            while (true)
            {
                try
                {
                    if (!CheckConnection.Ping(_ConveIP))
                    {
                        MarkDisconnected();
                        await Task.Delay(2000);
                        continue;
                    }

                    if (!EnsureConnection())
                    {
                        await Task.Delay(_retryDelaySend);
                        _retryDelaySend = Math.Min(_retryDelaySend * 2, MAX_RETRY_DELAY);
                        continue;
                    }
                    _retryDelaySend = 1000;

                    lock (_clientLock)
                    {
                        var db4 = new byte[_DB04Len];
                        if (_s7Client.DBRead(_DB04Num, 0, _DB04Len, db4) != 0)
                        {
                            MarkDisconnected();
                            SaveErr("DB4读失败", $"DB{_DB04Num} 起始0 长度{_DB04Len} 读取失败");
                            continue;
                        }

                        // PLC 用最后 2 字节 "10" 表示"可以下发"
                        string lastBytes = Encoding.ASCII.GetString(db4, _DB04Len - 2, 2);
                        if (lastBytes == "10")
                        {
                            ConveSendMess command = TakeNextCommand();
                            if (command != null)
                            {
                                byte[] payload = CreatTaskMess(command);
                                if (payload.Length != _DB04Len)
                                {
                                    SaveErr("Send报文长度不符",
                                        $"报文{payload.Length}字节与DB4长度{_DB04Len}不一致，指令已丢弃: {command.MessType}/{command.StUintID}");
                                    RemoveCommand(command);
                                    continue;
                                }

                                if (_s7Client.DBWrite(_DB04Num, 0, _DB04Len, payload) != 0)
                                {
                                    MarkDisconnected();
                                    SaveErr("DB4写入失败", $"指令未下发: {command.MessType}/{command.StUintID}");
                                    continue;
                                }

                                RemoveCommand(command);
                                LogInfo("Send", $"指令已下发: {command.MessType}, 托盘={command.StUintID}, {command.FromLocation}→{command.ToLocation}");
                            }
                        }
                        else if (_DB04Len >= 2)
                        {
                            // 心跳：读 DB4 前 2 字节保持连接活跃
                            var dummy = new byte[2];
                            if (_s7Client.DBRead(_DB04Num, 0, 2, dummy) != 0)
                            {
                                MarkDisconnected();
                                SaveErr("DB4心跳读失败", "读取前2字节失败");
                                continue;
                            }
                        }
                    }
                }
                catch (Exception err)
                {
                    SaveErr($"{_ConveSymbol}:Send", $"{err.Message}/{err.StackTrace}");
                    MarkDisconnected();
                }

                await Task.Delay(100);
            }
        }

        /// <summary>从 ConveSendMess 取一条本 PLC 的待发指令</summary>
        private ConveSendMess TakeNextCommand()
        {
            try
            {
                using var context = new WcsDbContext();
                return context.ConveSendMess.AsNoTracking()
                    .Where(x => x.PLCIP != null && x.PLCIP.Trim().ToLower() == _ConveIP.ToLower())
                    .OrderBy(x => x.DataGuid)
                    .FirstOrDefault();
            }
            catch (Exception ex)
            {
                SaveErr("读取指令队列失败", ex.Message);
                return null;
            }
        }

        private void RemoveCommand(ConveSendMess command)
        {
            if (command == null || string.IsNullOrEmpty(command.DataGuid)) return;
            try
            {
                using var context = new WcsDbContext();
                var entity = context.ConveSendMess.FirstOrDefault(x => x.DataGuid == command.DataGuid);
                if (entity != null)
                {
                    context.ConveSendMess.Remove(entity);
                    context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                SaveErr("删除已下发指令失败", ex.Message);
            }
        }

        /// <summary>把一条指令写入待下发队列</summary>
        public async Task<bool> EnqueueCommandAsync(ConveSendMess mess)
        {
            if (mess == null) return false;
            try
            {
                mess.PLCIP = _ConveIP;
                using var context = new WcsDbContext();
                context.ConveSendMess.Add(mess);
                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                SaveErr("指令入队失败", ex.Message);
                return false;
            }
        }

        // ==================== 连接管理 ====================
        private bool EnsureConnection()
        {
            lock (_clientLock)
            {
                if (_isConnected) return true;

                int result = _s7Client.ConnectTo(_ConveIP, _Rack, _Slot);
                if (result != 0)
                {
                    _isConnected = false;
                    PlcConnected = false;
                    return false;
                }

                _isConnected = true;
                PlcConnected = true;
                LogInfo("连接建立", $"成功连接到 {_ConveIP}");
                return true;
            }
        }

        private void MarkDisconnected()
        {
            lock (_clientLock)
            {
                try { _s7Client.Disconnect(); } catch { }
                _isConnected = false;
                PlcConnected = false;
            }
        }

        /// <summary>设备联机状态上报（去重 + 最小间隔，异步不阻塞采集）</summary>
        private void ReportDeviceStatu(bool online, string errorReason)
        {
            if (_lastDeviceStatuOnline.HasValue && _lastDeviceStatuOnline.Value == online)
                return;

            DateTime now = DateTimeHelper.CnNow;
            if (_lastDeviceStatuSendTime != DateTime.MinValue
                && now - _lastDeviceStatuSendTime < DeviceStatuMinInterval)
                return;

            _lastDeviceStatuOnline = online;
            _lastDeviceStatuSendTime = now;

            string deviceNo = string.IsNullOrEmpty(_ConveSymbol) ? _ConveIP : _ConveSymbol;
            _ = Task.Run(async () =>
            {
                try
                {
                    await _deviceStatusReporter.ReportAsync(deviceNo, online, errorReason ?? "");
                }
                catch
                {
                    // 上报失败不影响 PLC 采集
                }
            });
        }

        public IDictionary<string, string> GetDbSnapshots()
        {
            return new Dictionary<string, string>(PlcDbDic);
        }

        // ==================== 协议辅助 ====================
        /// <summary>按 DB4 报文格式组装指令（每段：长度字节 + 长度字节 + ASCII 内容）</summary>
        private byte[] CreatTaskMess(ConveSendMess mess)
        {
            var bytes = new List<byte>();
            bytes.AddRange(CreatSubByets((mess.MessType ?? "").PadLeft(2, '0')));
            bytes.AddRange(CreatSubByets((mess.StUintID ?? "").PadLeft(30, '*')));
            bytes.AddRange(CreatSubByets((mess.FromLocation ?? "").PadLeft(4, '0')));
            bytes.AddRange(CreatSubByets((mess.ToLocation ?? "").PadLeft(4, '0')));
            bytes.AddRange(CreatSubByets((mess.StUnitHeight ?? "").PadLeft(4, '0')));
            bytes.AddRange(CreatSubByets((mess.StUnitWeight ?? "").PadLeft(6, '0')));
            bytes.AddRange(CreatSubByets((mess.ReasonCode ?? "").PadLeft(8, '0')));
            bytes.AddRange(CreatSubByets(mess.CanWrite ?? "01"));
            return bytes.ToArray();
        }

        private List<byte> CreatSubByets(string data)
        {
            data ??= "";
            var bytes = new List<byte>();
            bytes.Add((byte)data.Length);
            bytes.Add((byte)data.Length);
            bytes.AddRange(Encoding.ASCII.GetBytes(data));
            return bytes;
        }

        private static string ByteToString(byte[] bytes)
        {
            if (bytes == null) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(i).Append('=').Append(bytes[i]).Append(' ');
            }
            return sb.ToString().TrimEnd(' ');
        }

        private void LogInfo(string operation, string message)
        {
            LogHelper.Plc(operation, $"{_ConveSymbol}=>{message} [{DateTimeHelper.CnNow:yyyy-MM-dd HH:mm:ss}]");
        }

        private void SaveErr(string operation, string reason)
        {
            LogHelper.Plc(operation, $"PLC错误: {reason}", isError: true, details: reason);
        }
    }
}

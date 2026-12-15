using PLCFunc.ConnSocket;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using WCS_Models.WMSModel;

namespace WCS_Services
{
    /// <summary>
    /// nan_T 2026-12-12：牙叉机（提升机）对接服务。
    /// 依据蓝图：牙叉机状态取自 PLC 牙叉机数据块（块号取 ConveInfo.DB6Num，现场为 102），
    /// 6001 起始偏移 0.0，6004 起始偏移 34.0；
    /// 每组包含提升机高位、低位、可以取货、可以放货以及 String[30] 托盘码。
    /// </summary>
    public static class ForkliftService
    {
        public const string Forklift6001 = "6001";
        public const string Forklift6004 = "6004";

        // 6004 托盘码偏移 36.0 + String[30]（含 2 字节长度头）= 68
        public const int DbBlockLength = 68;

        /// <summary>
        /// nan_T 2026-12-13：外检工位 → 牙叉机固定映射。
        /// 外检失败后 PLC 将托盘退回牙叉机：6002 退 6001，6005 退 6004；其他工位（如 6008）返回 null。
        /// </summary>
        public static string GetForkliftByInspectionStation(string inspectionStationCode)
        {
            if (string.IsNullOrWhiteSpace(inspectionStationCode)) return null;
            switch (inspectionStationCode.Trim())
            {
                case "6002": return Forklift6001;
                case "6005": return Forklift6004;
                default: return null;
            }
        }

        /// <summary>
        /// nan_T 2026-12-13：出库口 → 牙叉机映射。
        /// 站点编码（或经 stationstatus 字典换算后的站点/外检编码）为 6001/6004 时返回牙叉机编号，否则返回 null（人工取货口）。
        /// </summary>
        public static string GetForkliftByStation(string stationCode)
        {
            if (string.IsNullOrWhiteSpace(stationCode)) return null;
            string code = stationCode.Trim();
            if (code == Forklift6001 || code == Forklift6004) return code;

            var station = StationstatusCollection.DataList?.FirstOrDefault(x =>
                (x.StationCode ?? "").Trim() == code
                || (x.WmsStationName ?? "").Trim() == code
                || (x.TesCheckName ?? "").Trim() == code);
            if (station == null) return null;

            foreach (string candidate in new[] { station.StationCode, station.TesCheckName })
            {
                string candidateCode = (candidate ?? "").Trim();
                if (candidateCode == Forklift6001 || candidateCode == Forklift6004) return candidateCode;
            }
            return null;
        }

        /// <summary>
        /// nan_T 2026-12-13：待上报的托盘到位（YC）登记（牙叉机编号 → 待报内容）。
        /// 出库任务完成时登记，PLC 采集循环检测到该牙叉机“低位 + 可以取货”由 false 变 true 后再上报 WMS。
        /// </summary>
        private static readonly ConcurrentDictionary<string, WCSTaskFinishModel> PendingArrives =
            new ConcurrentDictionary<string, WCSTaskFinishModel>(StringComparer.OrdinalIgnoreCase);

        /// <summary>登记待上报的 YC（同一牙叉机只保留最新一条）。</summary>
        public static void SetPendingArrive(string forkliftCode, WCSTaskFinishModel model)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode) || model == null) return;
            PendingArrives[forkliftCode.Trim()] = model;
        }

        /// <summary>取出并移除指定牙叉机的待上报 YC，无登记返回 null。</summary>
        public static WCSTaskFinishModel TakePendingArrive(string forkliftCode)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return null;
            PendingArrives.TryRemove(forkliftCode.Trim(), out WCSTaskFinishModel model);
            return model;
        }

        /// <summary>
        /// nan_T 2026-12-13：外检失败待回退托盘登记（牙叉机编号 → 待上报 WMS 的入库回退信息）。
        /// TES 上报外检失败时登记；PLC 采集循环检测到该牙叉机“低位 + 可以取货”由 false 变 true 后取出并上报。
        /// </summary>
        private static readonly ConcurrentDictionary<string, PalletReturnModel> PendingRollbacks =
            new ConcurrentDictionary<string, PalletReturnModel>(StringComparer.OrdinalIgnoreCase);

        /// <summary>登记待回退托盘（同一牙叉机只保留最新一条）。</summary>
        public static void SetPendingRollback(string forkliftCode, PalletReturnModel model)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode) || model == null) return;
            PendingRollbacks[forkliftCode.Trim()] = model;
        }

        /// <summary>取出并移除指定牙叉机的待回退登记，无登记返回 null。</summary>
        public static PalletReturnModel TakePendingRollback(string forkliftCode)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return null;
            PendingRollbacks.TryRemove(forkliftCode.Trim(), out PalletReturnModel model);
            return model;
        }

        /// <summary>
        /// nan_T 2026-12-15：接驳口释放待上报登记（牙叉机编号 → 出库口 + WCS 流水号）。
        /// 整托出库 FO 完成、或 AGV 入库收到 AgvUnload 时登记；
        /// PLC 报牙叉机托盘号由有变空（托盘被 AGV 取走 / 被 TO 送走）时取出并调用 PalnoRelease，
        /// 取出即删除，保证同一次取离事件只上报一次。
        /// </summary>
        private static readonly ConcurrentDictionary<string, (string OutPort, string WcsId)> PendingReleases =
            new ConcurrentDictionary<string, (string OutPort, string WcsId)>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 登记接驳口待释放（同一牙叉机只保留最新一条）。
        /// outPort 为空时由 PLC 采集循环按 stationstatus 反查牙叉机对应的 WMS 站点名。
        /// </summary>
        public static void SetPendingRelease(string forkliftCode, string wcsId, string outPort = null)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return;
            PendingReleases[forkliftCode.Trim()] = ((outPort ?? "").Trim(), wcsId ?? "");
        }

        /// <summary>取出并移除指定牙叉机的待释放登记；无登记返回 null。</summary>
        public static (string OutPort, string WcsId)? TakePendingRelease(string forkliftCode)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return null;
            return PendingReleases.TryRemove(forkliftCode.Trim(), out var release) ? release : null;
        }

        /// <summary>
        /// 作废指定牙叉机的待释放登记。
        /// 用于接驳口已接下一位托盘时，上一托尚未完成的释放事件不再上报。
        /// </summary>
        public static void ClearPendingRelease(string forkliftCode)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return;
            PendingReleases.TryRemove(forkliftCode.Trim(), out _);
        }

        /// <summary>
        /// nan_T 2026-12-15：AGV 入库待释放登记（牙叉机编号 → 托盘号 + 出库口 + WCS 流水号）。
        /// 收到 WMS 的 AgvUnload（AGV 已把托盘卸到 6001/6004）时登记；
        /// 托盘经 TO 指令送出接驳口（牙叉机托盘号由有变空）后调用 /api/WMS/PalnoRelease 释放站点。
        /// </summary>
        private static readonly ConcurrentDictionary<string, (string Palno, string OutPort, string WcsId)> InboundReleases =
            new ConcurrentDictionary<string, (string Palno, string OutPort, string WcsId)>(StringComparer.OrdinalIgnoreCase);

        /// <summary>登记 AGV 入库托盘，等该托盘离开接驳口后释放站点。</summary>
        public static void SetInboundRelease(string forkliftCode, string palno, string outPort, string wcsId)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return;
            InboundReleases[forkliftCode.Trim()] = ((palno ?? "").Trim(), (outPort ?? "").Trim(), wcsId ?? "");
        }

        /// <summary>
        /// 托盘到位时按托盘号匹配 AGV 入库登记：匹配则取出并返回出库口/WCS 流水号，否则返回 null（保留登记）。
        /// </summary>
        public static (string OutPort, string WcsId)? MatchInboundRelease(string forkliftCode, string palno)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return null;
            string code = forkliftCode.Trim();
            if (!InboundReleases.TryGetValue(code, out var release)) return null;
            if (!string.Equals(release.Palno, (palno ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return null;

            InboundReleases.TryRemove(code, out _);
            return (release.OutPort, release.WcsId);
        }

        /// <summary>清掉指定牙叉机的 AGV 入库登记。</summary>
        public static void ClearInboundRelease(string forkliftCode)
        {
            if (string.IsNullOrWhiteSpace(forkliftCode)) return;
            InboundReleases.TryRemove(forkliftCode.Trim(), out _);
        }

        /// <summary>接驳口 → 已卸货托盘号（AGV 卸货完成时由 WMS 上报）。</summary>
        private static readonly ConcurrentDictionary<string, string> StationPallets =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>登记 AGV 卸货完成后的接驳口托盘号。</summary>
        public static void SetStationPallet(string stationCode, string palno)
        {
            if (string.IsNullOrWhiteSpace(stationCode)) return;
            StationPallets[stationCode.Trim()] = palno?.Trim() ?? "";
        }

        /// <summary>读取接驳口已登记的托盘号，未登记返回空串。</summary>
        public static string GetStationPallet(string stationCode)
        {
            if (string.IsNullOrWhiteSpace(stationCode)) return "";
            return StationPallets.TryGetValue(stationCode.Trim(), out string palno) ? palno : "";
        }

        /// <summary>
        /// 读取牙叉机实时状态（直接连 PLC 读 DB102）。
        /// </summary>
        /// <param name="forkliftCodes">需要查询的牙叉机编号，为空时返回全部</param>
        public static List<ForkliftStateModel> ReadStates(IEnumerable<string> forkliftCodes)
        {
            return ParseStates(ReadForkliftBlock(), forkliftCodes);
        }

        /// <summary>
        /// nan_T 2026-12-13：解析牙叉机数据块，供 PLC 采集循环直接复用已读取的字节，避免重复连接 PLC。
        /// </summary>
        /// <param name="buffer">牙叉机数据块（从块内偏移 0 开始）</param>
        /// <param name="forkliftCodes">需要解析的牙叉机编号，为空时返回全部</param>
        public static List<ForkliftStateModel> ParseStates(byte[] buffer, IEnumerable<string> forkliftCodes)
        {
            if (buffer == null || buffer.Length < DbBlockLength)
                throw new ArgumentException($"牙叉机数据块长度不足：期望至少 {DbBlockLength} 字节，实际 {buffer?.Length ?? 0}");

            List<string> codes = forkliftCodes?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToList();

            // 未指定时默认返回全部牙叉机
            if (codes == null || codes.Count == 0)
            {
                codes = new List<string> { Forklift6001, Forklift6004 };
            }

            // 只支持已定义的牙叉机，避免拼出错误的 PLC 偏移
            List<string> unknown = codes
                .Where(x => x != Forklift6001 && x != Forklift6004)
                .ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidOperationException($"不支持的牙叉机编号: {string.Join(",", unknown)}，仅支持 6001 / 6004");
            }

            var result = new List<ForkliftStateModel>();
            foreach (string code in codes.Distinct())
            {
                if (code == Forklift6001)
                {
                    result.Add(new ForkliftStateModel
                    {
                        ForkliftCode = Forklift6001,
                        IsHigh = GetBit(buffer, 0, 0),
                        IsLow = GetBit(buffer, 0, 1),
                        CanPickup = GetBit(buffer, 0, 2),
                        CanPlace = GetBit(buffer, 0, 3),
                        Palno = ReadS7String(buffer, 2)
                    });
                }
                else
                {
                    result.Add(new ForkliftStateModel
                    {
                        ForkliftCode = Forklift6004,
                        IsHigh = GetBit(buffer, 34, 0),
                        IsLow = GetBit(buffer, 34, 1),
                        CanPickup = GetBit(buffer, 34, 2),
                        CanPlace = GetBit(buffer, 34, 3),
                        Palno = ReadS7String(buffer, 36)
                    });
                }
            }

            return result;
        }

        /// <summary>连接 PLC 并读取牙叉机数据块（块号取 ConveInfo.DB6Num）。</summary>
        private static byte[] ReadForkliftBlock()
        {
            // nan_T 2026-12-13：PLC IP / DB 块号 / 机架槽号统一取数据库 ConveInfo 表
            var conveInfo = PlcConfig.GetConveInfo();
            if (conveInfo == null)
            {
                throw new InvalidOperationException("PLC未配置（ConveInfo表为空），无法读取牙叉机状态");
            }

            int dbNum = conveInfo.DB6Num;
            if (dbNum <= 0)
            {
                throw new InvalidOperationException("ConveInfo未配置DB6块号（牙叉机数据块，现场为102）");
            }

            var client = new S7Client
            {
                ConnTimeout = 10000,
                RecvTimeout = 10000,
                SendTimeout = 10000
            };

            try
            {
                int connectResult = client.ConnectTo(conveInfo.PLCIP, conveInfo.Rack, conveInfo.Slot);
                if (connectResult != 0)
                {
                    throw new InvalidOperationException($"PLC连接失败({conveInfo.PLCIP}): {client.ErrorText(connectResult)}");
                }

                var buffer = new byte[DbBlockLength];
                int readResult = client.DBRead(dbNum, 0, DbBlockLength, buffer);
                if (readResult != 0)
                {
                    throw new InvalidOperationException($"读取DB{dbNum}失败: {client.ErrorText(readResult)}");
                }

                return buffer;
            }
            finally
            {
                try { client.Disconnect(); } catch { }
            }
        }

        /// <summary>读取指定字节的指定 bit（S7 位偏移 x.y 对应 byte x、bit y）。</summary>
        private static bool GetBit(byte[] buffer, int byteIndex, int bitIndex)
        {
            if (buffer == null || byteIndex < 0 || byteIndex >= buffer.Length) return false;
            return (buffer[byteIndex] & (1 << bitIndex)) != 0;
        }

        /// <summary>
        /// 解析 S7 String：首字节为最大长度，次字节为实际长度，字符从 +2 开始。
        /// 长度异常时按定长字符兜底，避免个别 PLC 版本未写长度头导致读取为空。
        /// nan_T 2026-12-15：现场 PLC 用 '*' 填充 String[30]（如 *************************B0017），
        /// 这里统一去掉填充符，否则托盘号会与 WMS/TES 下发的 B0017 比对不一致。
        /// </summary>
        private static string ReadS7String(byte[] buffer, int offset)
        {
            if (buffer == null || offset < 0 || offset + 2 >= buffer.Length) return "";

            int length = buffer[offset + 1];
            if (length <= 0 || offset + 2 + length > buffer.Length)
            {
                length = buffer[offset];
            }
            if (length <= 0) return "";

            int safeLength = Math.Min(length, buffer.Length - offset - 2);
            string value = Encoding.ASCII.GetString(buffer, offset + 2, safeLength);
            return value.Trim('\0', ' ', '*', '\t').Trim();
        }
    }
}

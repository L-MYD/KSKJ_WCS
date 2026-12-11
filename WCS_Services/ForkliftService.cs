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
        private const int DbLen = 68;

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

            byte[] buffer = ReadForkliftBlock();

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

        /// <summary>连接 PLC 并读取牙叉机数据块（块号取 ConveInfo.DB6Num，现场为 102）。</summary>
        private static byte[] ReadForkliftBlock()
        {
            var conveInfo = ConveInfoColleciton.DataList?.FirstOrDefault();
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

                var buffer = new byte[DbLen];
                int readResult = client.DBRead(dbNum, 0, DbLen, buffer);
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
            return value.Trim('\0', ' ').Trim();
        }
    }
}

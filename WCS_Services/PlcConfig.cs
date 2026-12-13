using System;
using System.Linq;
using WCS_Helper;
using WCS_Models.PLCModel;

namespace WCS_Services
{
    /// <summary>
    /// nan_T 2026-12-13：PLC 连接参数统一从数据库 ConveInfo 表读取，不在代码里写死。
    /// DB4/DB5/DB6 块号、长度、机架号、槽号同样取 ConveInfo 表字段。
    /// </summary>
    public static class PlcConfig
    {
        /// <summary>取主 PLC 配置（ConveInfo 表中第一条 PLCIP 非空的记录），未配置返回 null。</summary>
        public static ConveInfo GetConveInfo()
        {
            return ConveInfoColleciton.DataList?
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.PLCIP));
        }

        /// <summary>
        /// PLC IP：以数据库 ConveInfo.PLCIP 为准；库里没有配置时回退 appsettings 的 PLC:IPAddress。
        /// 指令里的 PLCIP 必须与 PLCService 的 _ConveIP 完全一致，否则 Send 循环取不到该指令。
        /// </summary>
        public static string GetPlcIpAddress()
        {
            string ip = GetConveInfo()?.PLCIP;
            if (!string.IsNullOrWhiteSpace(ip))
                return ip.Trim();

            return ConfigurationHelper.GetPlcIpAddressFromConfig();
        }
    }
}

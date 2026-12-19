using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using WCS_Helper;
using WCS_Models.PLCModel;

namespace WCS_Services
{
    /// <summary>
    /// PLC 连接参数读取：从数据库 ConveInfo 表取第一条 PLCIP 非空的记录。
    /// DB4/DB5/DB6 块号、长度、机架号、槽号同样取表中字段，不在代码里写死。
    /// </summary>
    public static class PlcConfig
    {
        /// <summary>取主 PLC 配置，未配置返回 null。</summary>
        public static ConveInfo GetConveInfo()
        {
            try
            {
                using var context = new WcsDbContext();
                return context.ConveInfo.AsNoTracking()
                    .Where(x => x.PLCIP != null && x.PLCIP != "")
                    .OrderBy(x => x.DataGuid)
                    .FirstOrDefault();
            }
            catch (Exception ex)
            {
                LogHelper.Plc("PLCServer", $"读取 ConveInfo 失败: {ex.Message}", isError: true, details: ex.Message);
                return null;
            }
        }

        /// <summary>
        /// PLC IP：以数据库 ConveInfo.PLCIP 为准；库里没配置时回退 appsettings 的 PLC:IPAddress。
        /// 指令里的 PLCIP 必须与 PLCService 使用的 IP 完全一致，否则取不到待发指令。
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

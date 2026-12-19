using System.Threading.Tasks;
using WCS_Helper;
using WCS_IServices;

namespace WCS_Services
{
    /// <summary>
    /// 设备联机状态上报（框架默认实现：不对外上报，只记日志）。
    /// 新项目如需对接 WMS/TES 的设备状态接口，新建类实现 <see cref="IDeviceStatusReporter"/> 并替换注册。
    /// </summary>
    public class DefaultDeviceStatusReporter : IDeviceStatusReporter
    {
        public Task ReportAsync(string deviceNo, bool online, string errorReason)
        {
            LogHelper.Plc("设备状态", $"设备{deviceNo} {(online ? "联机" : "脱机")} {errorReason}");
            return Task.CompletedTask;
        }
    }
}

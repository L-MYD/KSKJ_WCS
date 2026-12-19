namespace WCS_IServices
{
    /// <summary>
    /// 设备（PLC）联机状态上报扩展点。
    /// 框架在 PLC 连接状态变化时调用；新项目在这里对接 WMS/TES 的设备状态接口，
    /// 不需要上报时保留默认空实现即可。
    /// </summary>
    public interface IDeviceStatusReporter
    {
        /// <summary>上报设备状态</summary>
        /// <param name="deviceNo">设备编号（取 ConveInfo.PLCSymbol，为空时用 IP）</param>
        /// <param name="online">true 联机 / false 脱机</param>
        /// <param name="errorReason">脱机原因</param>
        System.Threading.Tasks.Task ReportAsync(string deviceNo, bool online, string errorReason);
    }
}

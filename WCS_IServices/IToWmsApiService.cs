using WCS_Models.WMSModel;
using WCS_Models.TESModel;

namespace WCS_IServices
{
    /// <summary>
    /// 对接 WMS（仓储管理系统）的应用服务接口。
    /// 由 WCS_Services 层的 ToWmsApiService 实现。
    /// </summary>
    public interface IToWmsApiService
    {
        /// <summary>根据 WMS 移动任务模型创建新的移动任务，返回 WCS 处理结果</summary>
        WcsReturn newMoveTask(WMSTaskDisModel model);

        /// <summary>
        /// nan_T 2026-11-16：WMS 站点释放（应急出库特殊流程）。
        /// WCS 将 WMS 站点名映射为 TES 站点编码，调用 TES 站点释放接口，并清除本地站点占用状态。
        /// </summary>
        WcsReturn releaseStation(StationReleaseModel model);

        /// <summary>全量设置紧急出库口，空数组解除全部紧急模式。</summary>
        EmergencyStationReturn setEmergencyStations(System.Collections.Generic.List<string> stationCodes);

        /// <summary>
        /// nan_T 2026-11-18：WMS 查询站点流向（入库 / 出库 / 占用）。
        /// StationCodes 为空时返回全部站点。
        /// </summary>
        StationFlowReturn getStationFlow(StationFlowQueryModel model);

        /// <summary>
        /// nan_T 2026-12-12：WMS 修改站点流向。
        /// 参数与 TES 修改流向接口一致（stationCode / status / ignoreChangeFlowCmd），
        /// WCS 负责 WMS 站点名到 TES 站点编码的映射，TES 成功后再同步本地站点状态。
        /// </summary>
        StationFlowSetReturn setStationFlow(TessetStationStatus model);

        /// <summary>
        /// nan_T 2026-12-12：AGV 卸货完成上报。WMS 在二段入库任务建好后告知已卸到牙叉机上的托盘号。
        /// </summary>
        WcsReturn agvUnload(AgvUnloadModel model);

        /// <summary>
        /// nan_T 2026-12-12：查询牙叉机状态（PLC 牙叉机数据块 ConveInfo.DB6Num：高位/低位/可以取货/可以放货/托盘码）。
        /// ForkliftCodes 为空时返回全部（6001、6004）。
        /// </summary>
        ForkliftStateReturn getForkliftState(ForkliftQueryModel model);
    }
}

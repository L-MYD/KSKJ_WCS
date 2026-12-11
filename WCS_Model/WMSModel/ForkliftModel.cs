using System.Collections.Generic;

namespace WCS_Models.WMSModel
{
    /// <summary>
    /// nan_T 2026-12-12：AGV 卸货完成上报（WMS→WCS）。
    /// 蓝图流程：一段 AGV 把托盘送到入库接驳口 → WMS 查询牙叉机高度并确认低位 →
    ///            AGV 卸货完成 → WMS 先建二段入库任务 → 调用本接口把具体托盘号告知 WCS。
    /// </summary>
    public class AgvUnloadModel
    {
        /// <summary>
        /// WMS 二段入库任务号
        /// </summary>
        public string WmsId { get; set; }

        /// <summary>
        /// WCS 流水号（可空）
        /// </summary>
        public string WcsId { get; set; }

        /// <summary>
        /// 接驳口（WMS 站点名，如 OUT04）
        /// </summary>
        public string StationCode { get; set; }

        /// <summary>
        /// 已卸到牙叉机上的托盘号
        /// </summary>
        public string Palno { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-12：牙叉机状态查询请求。
    /// ForkliftCodes 为空时返回全部牙叉机。
    /// </summary>
    public class ForkliftQueryModel
    {
        /// <summary>
        /// 牙叉机编号集合（6001 / 6004）
        /// </summary>
        public List<string> ForkliftCodes { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-12：牙叉机状态（对应 PLC 牙叉机数据块 ConveInfo.DB6Num 中每个提升机的一组信号）。
    /// </summary>
    public class ForkliftStateModel
    {
        /// <summary>
        /// 牙叉机编号（6001 / 6004）
        /// </summary>
        public string ForkliftCode { get; set; }

        /// <summary>
        /// 提升机高位
        /// </summary>
        public bool IsHigh { get; set; }

        /// <summary>
        /// 提升机低位；WMS 需确认低位后才能允许 AGV 卸货
        /// </summary>
        public bool IsLow { get; set; }

        /// <summary>
        /// 提升机可以取货
        /// </summary>
        public bool CanPickup { get; set; }

        /// <summary>
        /// 提升机可以放货
        /// </summary>
        public bool CanPlace { get; set; }

        /// <summary>
        /// 牙叉机上的托盘码
        /// </summary>
        public string Palno { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-12：牙叉机状态查询返回。
    /// </summary>
    public class ForkliftStateReturn
    {
        /// <summary>
        /// S 成功；F 业务失败；E 系统异常
        /// </summary>
        public string msgType { get; set; }

        /// <summary>
        /// 消息文本
        /// </summary>
        public string msgText { get; set; }

        /// <summary>
        /// 牙叉机状态明细
        /// </summary>
        public List<ForkliftStateModel> data { get; set; }
    }

    /// <summary>
    /// nan_T 2026-12-12：托盘回退上报（WCS→WMS）。
    /// 蓝图流程：外检未通过或光电异常导致入库任务未能下发时，托盘自动退回牙叉机，
    ///           WCS 上报该托盘号；WMS 删除原二段任务并生成 AGV 回产线任务。
    /// </summary>
    public class PalletReturnModel
    {
        /// <summary>
        /// WCS 流水号
        /// </summary>
        public string WcsId { get; set; }

        /// <summary>
        /// 牙叉机 / 接驳口（TES 外检站点编码或 WMS 站点名）
        /// </summary>
        public string StationCode { get; set; }

        /// <summary>
        /// 回退的具体托盘号
        /// </summary>
        public string Palno { get; set; }

        /// <summary>
        /// 回退原因（外检不通过、光电异常等）
        /// </summary>
        public string Reason { get; set; }
    }
}

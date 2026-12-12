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
    /// nan_T 2026-12-12：入库回退通知（WCS→WMS，POST /api/WMS/PalnoInboundRollback）。
    /// 场景一：TES 上报外检失败；
    /// 场景二：WMS 未返回通道号（托盘未组盘）。
    /// WMS 将原立库入库任务归档为“入库回退”，释放货位预占，并下发 AGV 返线任务。
    /// </summary>
    public class PalletReturnModel
    {
        /// <summary>
        /// 回退事件编号，最长 50 字节；每次回退用新编号，同一事件重试沿用原编号
        /// </summary>
        public string WcsId { get; set; }

        /// <summary>
        /// 实际退回的托盘号，最长 50 字节
        /// </summary>
        public string Palno { get; set; }

        /// <summary>
        /// 退回的立库接驳口（OUT01/OUT02，兼容 IN01/IN02）
        /// </summary>
        public string OutPort { get; set; }

        /// <summary>
        /// 回退原因，最长 200 字节
        /// </summary>
        public string Reason { get; set; }
    }
}

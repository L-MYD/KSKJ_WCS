namespace WCS_Models.WMSModel
{
    /// <summary>
    /// nan_T 2026-12-15：出库口释放请求（WCS→WMS，POST /api/WMS/PalnoRelease）。
    /// 触发时机：整托出库已完成 FO 回报且 WMS 返回成功，光电/PLC 确认托盘已从接驳口移走
    /// （牙叉机托盘号由有变空）后调用，用于释放 OUT01/OUT02 出库口。
    /// </summary>
    public class PalnoReleaseModel
    {
        /// <summary>WMS 实际接驳口编号（OUT01 / OUT02），必填</summary>
        public string OutPort { get; set; }

        /// <summary>调用方设备标识（WCS 流水号），建议填写便于查日志</summary>
        public string WcsId { get; set; }

        /// <summary>货主（可选，仅用于回报日志）</summary>
        public string CargoOwner { get; set; }
    }
}

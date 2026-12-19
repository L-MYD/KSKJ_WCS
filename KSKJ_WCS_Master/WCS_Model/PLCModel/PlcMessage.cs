using System;

namespace WCS_Models.PLCModel
{
    /// <summary>
    /// PLC 上行报文（DB5 块解析结果）。
    /// 框架只负责解析报文，具体业务含义（ET/RF/入库/出库…）由项目实现 IPlcMessageHandler 处理。
    /// </summary>
    public class PlcMessage
    {
        /// <summary>消息类型（2 位，如 ET、RF、TO 等，按现场协议定义）</summary>
        public string MessageType { get; set; } = "";

        /// <summary>托盘号 / 单元号</summary>
        public string StUintID { get; set; } = "";

        /// <summary>起始位置（PLC 工位号）</summary>
        public string FromLocation { get; set; } = "";

        /// <summary>目标位置（PLC 工位号）</summary>
        public string ToLocation { get; set; } = "";

        /// <summary>托盘高度 / 剁型</summary>
        public string StUnitHeight { get; set; } = "";

        /// <summary>托盘重量</summary>
        public string StUnitWeight { get; set; } = "";

        /// <summary>错误代码</summary>
        public string ReasonCode { get; set; } = "";

        /// <summary>PLC 是否已写入待回复（01 表示需要 WCS 回复 10）</summary>
        public string CanWrite { get; set; } = "";

        /// <summary>收到报文的时间</summary>
        public DateTime ReceivedTime { get; set; } = DateTime.Now;
    }
}

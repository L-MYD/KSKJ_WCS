using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace WCS_Models.TESModel
{
    /// <summary>TES 61号消息的站点流向内容。</summary>
    public class MessageType61
    {
        /// <summary>TES站点或检查点编码。</summary>
        [Required(ErrorMessage = "缺少有效的 content.stationCode")]
        [JsonProperty("stationCode")]
        public string StationCode { get; set; }

        /// <summary>11出库、12入库、1禁用。</summary>
        [JsonProperty("status", Required = Newtonsoft.Json.Required.Always)]
        public int Status { get; set; }

        /// <summary>0切换完成、1切换中；省略时为0。</summary>
        [JsonProperty("operationStatus")]
        public int OperationStatus { get; set; }

        /// <summary>0非外部接驳；1上料就绪、2下料就绪、3上料完成、4下料完成；省略时为0。</summary>
        [JsonProperty("interactiveStatus")]
        public int InteractiveStatus { get; set; }
    }
}

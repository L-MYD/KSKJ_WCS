using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace WCS_Models.TESModel
{
    /// <summary>TES站点流向回调请求，包含公共消息头及强类型content。</summary>
    public class MessageType61Request
    {
        /// <summary>消息类型，必须为61。</summary>
        [Required(ErrorMessage = "缺少 messageType 字段")]
        [JsonProperty("messageType")]
        public int? MessageType { get; set; }

        /// <summary>站点流向内容，必填。</summary>
        [Required(ErrorMessage = "缺少 content 字段")]
        [JsonProperty("content")]
        public MessageType61 Content { get; set; }

        /// <summary>TES消息号，可选。</summary>
        [JsonProperty("messageID")]
        public long? MessageID { get; set; }

        /// <summary>仓库编号，可选。</summary>
        [JsonProperty("warehouseID")]
        public string WarehouseID { get; set; }

        /// <summary>消息产生时间，可选，保留TES原始时间字符串。</summary>
        [JsonProperty("createTime")]
        public string CreateTime { get; set; }
    }
}

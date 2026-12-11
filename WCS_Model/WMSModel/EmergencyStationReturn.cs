using System.Collections.Generic;

namespace WCS_Models.WMSModel
{
    /// <summary>设置完整的紧急出库站点名单的应答；StationCodes 为成功保存后的完整名单。</summary>
    public class EmergencyStationReturn
    {
        public string msgType { get; set; }
        public string msgText { get; set; }
        public List<string> StationCodes { get; set; }
    }
}

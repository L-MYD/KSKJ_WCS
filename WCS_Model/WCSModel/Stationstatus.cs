using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WCS_Models.WCSModel
{
    public class Stationstatus
    {
        /// <summary>
        /// // 新增主键
        /// </summary>
        public int Id { get; set; }          

        /// <summary>
        /// 站点名称
        /// </summary>
        public string StationCode {  get; set; }

        /// <summary>
        /// 站点流向
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// WMS站点名称
        /// </summary>
        public string WmsStationName { get; set; }

        /// <summary>
        /// 入库检查点
        /// </summary>
        public string TesCheckName { get; set; }

        /// <summary>
        /// 紧急出库专用标记；false仅表示非紧急口，拣选候选范围另限定为OUT04～OUT07。独立于空闲、预占、占用状态。
        /// nan_T 2026-12-19：现场库该列存在 NULL（历史数据），非可空 bool 读取会抛
        /// InvalidCastException（DBNull → Boolean），故改为 bool?，使用处按 == true 判断。
        /// </summary>
        public bool? IsEmergencyOutbound { get; set; }
    }
}

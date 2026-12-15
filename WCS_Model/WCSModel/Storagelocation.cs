using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WCS_Models.WCSModel
{
    public class Storagelocation
    {
        /// <summary>
        /// TES点位
        /// </summary>
        public string Location { get; set; }

        /// <summary>
        /// TES巷道号
        /// </summary>
        public string Originalcode { get; set; }

        /// <summary>
        /// WMS货位地址
        /// </summary>
        public string Wmsreference { get; set; }

        /// <summary>
        /// nan_T 2026-12-15：现场 jx_storagelocation 表只有 location/originalcode/wmsreference 三列，
        /// 没有容器号列。保留该属性供旧代码使用，但不参与 EF 映射，避免查询报 Unknown column 'PodID'。
        /// </summary>
        [NotMapped]
        public string PodID { get; set; }
    }
}

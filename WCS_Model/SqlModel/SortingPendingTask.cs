using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WCS_Models.SqlModel
{
    /// <summary>
    /// nan_T 2026-12-13：拣选待下发任务表。
    /// TES 侧只有 4 个拣选口（OUT04～OUT07）和 2 个等待位，最多同时下发 6 个拣选任务；
    /// 超出的 WMS 拣选任务先存本表，等拣选口发 messageType=60 站点消息（占用/释放）时再补发。
    /// </summary>
    [Table("sorting_pending_task")]
    public class SortingPendingTask
    {
        /// <summary>
        /// 唯一自增
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>
        /// WMS 的流水号（唯一，用于判重）
        /// </summary>
        [Column("wms_id")]
        public string WmsId { get; set; }

        /// <summary>
        /// 托盘号
        /// </summary>
        [Column("palno")]
        public string Palno { get; set; }

        /// <summary>
        /// WMS 起始地
        /// </summary>
        [Column("from_location")]
        public string FromLocation { get; set; }

        /// <summary>
        /// WMS 目的地
        /// </summary>
        [Column("to_location")]
        public string ToLocation { get; set; }

        /// <summary>
        /// 是否拣选 0：整盘 1：拣选
        /// </summary>
        [Column("if_picking")]
        public string IfPicking { get; set; }

        /// <summary>
        /// 优先级
        /// </summary>
        [Column("num")]
        public string Num { get; set; }

        /// <summary>
        /// 任务类型 01入库 02出库 03回库 04紧急出库
        /// </summary>
        [Column("task_type")]
        public string TaskType { get; set; }

        /// <summary>
        /// 入队时间
        /// </summary>
        [Column("creation_time")]
        public DateTime? CreationTime { get; set; }
    }
}

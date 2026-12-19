using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WCS_Models.SqlModel
{
    /// <summary>
    /// nan_T 2026-12-19：TES 消息待处理表（持久化兜底）。
    /// 接口收到报文先落库再回 TES 成功，后台处理成功后置 1；
    /// 失败累加重试次数并保持待处理状态，服务重启后自动续跑，确保 TES 消息不丢。
    /// </summary>
    [Table("tes_pending_message")]
    public class TesPendingMessage
    {
        /// <summary>自增主键</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public long Id { get; set; }

        /// <summary>消息类型：10 / 50 / 52 / 60 / 61</summary>
        [Column("message_type")]
        public string MessageType { get; set; }

        /// <summary>TES 消息ID（排查用，可为空）</summary>
        [Column("message_id")]
        public string MessageId { get; set; }

        /// <summary>原始报文 JSON，用于重启后重放</summary>
        [Column("payload")]
        public string Payload { get; set; }

        /// <summary>0 待处理 / 1 已处理 / 2 死信（超过重试上限）</summary>
        [Column("status")]
        public int Status { get; set; }

        /// <summary>已尝试处理次数</summary>
        [Column("retry_count")]
        public int RetryCount { get; set; }

        /// <summary>最后一次失败原因</summary>
        [Column("last_error")]
        public string LastError { get; set; }

        /// <summary>入队时间</summary>
        [Column("create_time")]
        public DateTime CreateTime { get; set; }

        /// <summary>最近一次处理时间</summary>
        [Column("update_time")]
        public DateTime? UpdateTime { get; set; }
    }
}

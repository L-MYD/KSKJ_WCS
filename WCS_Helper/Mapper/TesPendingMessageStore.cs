using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using WCS_Common.Helper;
using WCS_Helper.Mapper;
using WCS_Models.SqlModel;

namespace WCS_Helper.Mapper
{
    /// <summary>
    /// nan_T 2026-12-19：TES 消息待处理表读写。
    /// 接口收到报文先落库（Status=0）再回 TES 成功；后台处理成功置 1，
    /// 失败累加重试次数并保持 0（超过 5 次转死信 2），服务重启后可续跑。
    /// </summary>
    public static class TesPendingMessageStore
    {
        /// <summary>单条消息最大重试次数，超过转死信状态</summary>
        private const int MaxRetry = 5;

        /// <summary>落库一条待处理消息，返回主键；失败返回 0（不阻断接口返回）。</summary>
        public static long Save(string messageType, string messageId, string payload)
        {
            try
            {
                using var context = new WcsDbContext();
                var entity = new TesPendingMessage
                {
                    MessageType = messageType ?? "",
                    MessageId = messageId ?? "",
                    Payload = payload ?? "",
                    Status = 0,
                    RetryCount = 0,
                    CreateTime = DateTimeHelper.CnNow
                };
                context.TesPendingMessages.Add(entity);
                context.SaveChanges();
                return entity.Id;
            }
            catch (Exception ex)
            {
                LogHelper.Error("TesPendingMessageStore", nameof(Save),
                    $"TES消息落库失败: type={messageType}, id={messageId}", ex);
                return 0;
            }
        }

        /// <summary>标记处理成功。</summary>
        public static void MarkProcessed(long id)
        {
            if (id <= 0) return;
            try
            {
                using var context = new WcsDbContext();
                var entity = context.TesPendingMessages.FirstOrDefault(x => x.Id == id);
                if (entity == null) return;

                entity.Status = 1;
                entity.LastError = null;
                entity.UpdateTime = DateTimeHelper.CnNow;
                context.SaveChanges();
            }
            catch (Exception ex)
            {
                LogHelper.Error("TesPendingMessageStore", nameof(MarkProcessed),
                    $"标记TES消息已处理失败: id={id}", ex);
            }
        }

        /// <summary>标记处理失败：累加重试次数，未超上限保持待处理，超限转死信。</summary>
        public static void MarkFailed(long id, string error)
        {
            if (id <= 0) return;
            try
            {
                using var context = new WcsDbContext();
                var entity = context.TesPendingMessages.FirstOrDefault(x => x.Id == id);
                if (entity == null) return;

                entity.RetryCount += 1;
                entity.LastError = error;
                entity.UpdateTime = DateTimeHelper.CnNow;
                // 未超过上限：保持 0，等待服务重启或下次续跑时再次处理
                entity.Status = entity.RetryCount >= MaxRetry ? 2 : 0;
                context.SaveChanges();
            }
            catch (Exception ex)
            {
                LogHelper.Error("TesPendingMessageStore", nameof(MarkFailed),
                    $"标记TES消息处理失败失败: id={id}", ex);
            }
        }

        /// <summary>取出待处理消息（按入队顺序）。</summary>
        public static List<TesPendingMessage> GetPending(int limit = 200)
        {
            try
            {
                using var context = new WcsDbContext();
                return context.TesPendingMessages.AsNoTracking()
                    .Where(x => x.Status == 0)
                    .OrderBy(x => x.Id)
                    .Take(limit <= 0 ? 200 : limit)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogHelper.Error("TesPendingMessageStore", nameof(GetPending), "读取TES待处理消息失败", ex);
                return new List<TesPendingMessage>();
            }
        }

        /// <summary>清理指定时间之前已处理完成的记录，返回删除条数。</summary>
        public static int CleanupProcessedBefore(DateTime cutoff)
        {
            try
            {
                using var context = new WcsDbContext();
                var expired = context.TesPendingMessages
                    .Where(x => x.Status == 1 && x.UpdateTime != null && x.UpdateTime < cutoff)
                    .ToList();
                if (expired.Count == 0) return 0;

                context.TesPendingMessages.RemoveRange(expired);
                context.SaveChanges();
                return expired.Count;
            }
            catch (Exception ex)
            {
                LogHelper.Error("TesPendingMessageStore", nameof(CleanupProcessedBefore),
                    "清理TES已处理消息失败", ex);
                return 0;
            }
        }
    }
}

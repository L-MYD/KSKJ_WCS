using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WCS_Helper.Mapper;
using WCS_Models.SqlModel;
using WCS_Services;

namespace WCS_Api.Services
{
    /// <summary>后台队列项：操作名（用于日志定位） + 待执行业务委托 + 持久化记录主键。</summary>
    public sealed class TesBackgroundItem
    {
        public string Operation { get; init; }
        public Func<Task> Work { get; init; }

        /// <summary>tes_pending_message 主键；0 表示未落库，处理完无需回写状态。</summary>
        public long PersistId { get; init; }
    }

    /// <summary>
    /// nan_T 2026-12-19：TES 消息后台处理队列。
    /// TES 只负责发送数据，不等待 WCS 处理结果；接口收到报文后立即回成功，业务在此串行执行，
    /// 避免 WCS 内部调用 WMS/TES 较慢时把 TES 的回调拖到超时重发。
    /// 单消费者保证同一条 TES 通道上的消息按到达顺序处理（任务状态不会乱序覆盖）。
    /// </summary>
    public sealed class TesBackgroundQueue
    {
        private readonly Channel<TesBackgroundItem> _channel =
            Channel.CreateUnbounded<TesBackgroundItem>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

        /// <summary>入队一个 TES 消息处理任务（不等待执行结果）。</summary>
        /// <param name="operation">操作名（日志定位）</param>
        /// <param name="work">业务处理委托</param>
        /// <param name="persistId">tes_pending_message 主键，用于处理结果回写</param>
        public void Enqueue(string operation, Func<Task> work, long persistId = 0)
        {
            if (work == null) return;
            _channel.Writer.TryWrite(new TesBackgroundItem
            {
                Operation = operation,
                Work = work,
                PersistId = persistId
            });
        }

        /// <summary>供后台服务读取队列。</summary>
        public IAsyncEnumerable<TesBackgroundItem> ReadAllAsync(CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }
    }

    /// <summary>
    /// TES 消息后台消费者：
    /// 1. 启动时先把数据库里未处理完的消息重新入队（进程中断续跑）；
    /// 2. 串行执行队列中的业务，成功后标记已处理，失败累加重试次数；
    /// 3. 异常只记日志，不中断循环。
    /// </summary>
    public sealed class TesBackgroundWorker : BackgroundService
    {
        private readonly TesBackgroundQueue _queue;
        private readonly ILogger<TesBackgroundWorker> _logger;

        public TesBackgroundWorker(TesBackgroundQueue queue, ILogger<TesBackgroundWorker> logger)
        {
            _queue = queue;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // 先把上次进程未处理完的消息放回队列（此时队列为空，顺序与入队顺序一致）
            ReplayPendingMessages();

            try
            {
                await foreach (TesBackgroundItem item in _queue.ReadAllAsync(stoppingToken))
                {
                    try
                    {
                        await item.Work();

                        if (item.PersistId > 0)
                        {
                            TesPendingMessageStore.MarkProcessed(item.PersistId);
                        }
                    }
                    catch (Exception ex)
                    {
                        // 消息已经回 TES 成功，这里失败后依赖持久化记录在下次启动时续跑
                        if (item.PersistId > 0)
                        {
                            TesPendingMessageStore.MarkFailed(item.PersistId, ex.Message);
                        }

                        _logger.LogError(ex, "TES消息后台处理失败: {Operation}", item.Operation);
                        try
                        {
                            WCS_Helper.LogHelper.Error("TES消息处理", item.Operation, "TES消息后台处理失败", ex);
                        }
                        catch
                        {
                            // 日志失败不影响后续消息
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("TES消息后台队列已停止");
            }
        }

        /// <summary>把数据库里待处理的消息重新入队。</summary>
        private void ReplayPendingMessages()
        {
            try
            {
                List<TesPendingMessage> pending = TesPendingMessageStore.GetPending(500);
                foreach (TesPendingMessage message in pending)
                {
                    TesPendingMessage cached = message;
                    _queue.Enqueue($"Replay-{cached.MessageType}",
                        () => TesMessageReplayer.ReplayAsync(cached),
                        cached.Id);
                }

                if (pending.Count > 0)
                {
                    _logger.LogInformation("TES 待处理消息续跑 {Count} 条", pending.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TES 待处理消息续跑失败");
            }
        }
    }
}

using System.Threading.Tasks;
using WCS_Helper;
using WCS_IServices;
using WCS_Models.PLCModel;

namespace WCS_Services
{
    /// <summary>
    /// PLC 上行报文处理（框架默认实现）。
    /// 只把报文写进 PLC 日志，方便新项目联调时确认协议解析是否正确；
    /// 具体业务分支请新建类实现 <see cref="IPlcMessageHandler"/> 并在 Program 中替换注册。
    /// </summary>
    public class PlcMessageHandler : IPlcMessageHandler
    {
        public Task HandleAsync(PlcMessage message)
        {
            if (message == null) return Task.CompletedTask;

            LogHelper.Plc("报文",
                $"收到PLC报文: 类型={message.MessageType}, 托盘={message.StUintID}, " +
                $"起点={message.FromLocation}, 终点={message.ToLocation}, 错误码={message.ReasonCode}");

            // TODO: 按项目业务在此处理报文，例如：
            //   "ET" → 呼叫 TES 释放站点
            //   "RF" → 切换站点流向
            //   其它 → 回调 WMS 任务状态

            return Task.CompletedTask;
        }
    }
}

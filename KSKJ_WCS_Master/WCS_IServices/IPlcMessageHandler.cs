using WCS_Models.PLCModel;

namespace WCS_IServices
{
    /// <summary>
    /// PLC 上行报文处理扩展点。
    /// 框架收到 DB5 报文并完成协议回复后调用本接口，新项目在这里实现自己的业务分支
    /// （例如：站点释放、流向切换、任务完成判定、库存扣减等）。
    /// </summary>
    public interface IPlcMessageHandler
    {
        /// <summary>处理一条 PLC 上行报文</summary>
        System.Threading.Tasks.Task HandleAsync(PlcMessage message);
    }
}

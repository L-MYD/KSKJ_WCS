using WCS_Models.PLCModel;

namespace WCS_IServices
{
    /// <summary>
    /// PLC 通讯服务（框架版）。
    /// 负责 S7 连接、DB4/DB5/DB6 读写与重连，具体业务处理交给 <see cref="IPlcMessageHandler"/>。
    /// </summary>
    public interface IPLCService
    {
        /// <summary>当前 S7 连接是否正常</summary>
        bool IsConnected { get; }

        /// <summary>PLC 是否已配置（ConveInfo 表有有效记录）</summary>
        bool IsConfigured { get; }

        /// <summary>当前各数据块最近一次读取的字节快照（键：IP:DB5 / IP:DB6）</summary>
        System.Collections.Generic.IDictionary<string, string> GetDbSnapshots();

        /// <summary>把一条 PLC 指令写入待下发队列（ConveSendMess 表），由 Send 循环下发</summary>
        System.Threading.Tasks.Task<bool> EnqueueCommandAsync(ConveSendMess mess);
    }
}

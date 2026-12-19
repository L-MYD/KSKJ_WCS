using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using WCS_Models.SqlModel;
using WCS_Models.TESModel;

namespace WCS_Services
{
    /// <summary>
    /// nan_T 2026-12-19：TES 消息重放。
    /// 服务启动时把 tes_pending_message 中未处理完的报文按原始 JSON 重新解析并交给业务层，
    /// 保证接口已回 TES 成功但进程中断的消息不会丢。
    /// </summary>
    public static class TesMessageReplayer
    {
        /// <summary>按消息类型重放一条 TES 报文。</summary>
        public static async Task ReplayAsync(TesPendingMessage message)
        {
            if (message == null || string.IsNullOrWhiteSpace(message.Payload)) return;

            JObject json = JObject.Parse(message.Payload);
            var service = new ToTesApiService();

            switch ((message.MessageType ?? "").Trim())
            {
                case "10":
                {
                    ToWcsPublicParameters parm = json.ToObject<ToWcsPublicParameters>();
                    TaskInfo content = json["content"]?.ToObject<TaskInfo>();
                    if (parm != null && content != null)
                    {
                        await service.receiveTask(parm, content);
                    }
                    break;
                }

                case "50":
                {
                    ToWcsPublicParameters parm = json.ToObject<ToWcsPublicParameters>();
                    InspectionContent content = json["content"]?.ToObject<InspectionContent>();
                    if (parm != null && content != null)
                    {
                        await service.receiveTaskPallent(parm, content);
                    }
                    break;
                }

                case "52":
                {
                    ToWcsPublicParameters parm = json.ToObject<ToWcsPublicParameters>();
                    RailInspectionContent rail = json["content"]?.ToObject<RailInspectionContent>();
                    if (parm != null && rail?.Result?.Signal != null)
                    {
                        var content = new InspectionContent
                        {
                            RobotId = rail.RobotId,
                            StationCode = rail.StationCode,
                            Signal = rail.Result.Signal,
                            PodId = rail.Result.PodId ?? string.Empty
                        };
                        await service.receiveTaskPallent(parm, content);
                    }
                    break;
                }

                case "60":
                {
                    MessageType60 content = json["content"]?.ToObject<MessageType60>();
                    if (content != null)
                    {
                        await service.GetStationMess(content);
                    }
                    break;
                }

                case "61":
                {
                    MessageType61Request request = json.ToObject<MessageType61Request>();
                    if (request?.Content != null)
                    {
                        await service.UpdateStationOperation(request.Content);
                    }
                    break;
                }

                default:
                    // 51/72/100 目前为空实现，无需重放
                    break;
            }
        }
    }
}

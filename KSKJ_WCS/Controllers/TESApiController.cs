using Microsoft.AspNetCore.Mvc;
using System;
using WCS_Models;
using Newtonsoft.Json;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Linq;
using WCS_Models.TESModel;
using WCS_Services;
using WCS_Models.SqlModel;
using WCS_Helper;
using WCS_Models.WMSModel;
using System.Reflection.Metadata;
using WCS_Api.Filters;
using WCS_Api.Services;
using WCS_Helper.Mapper;

namespace WCS_Api.Controllers
{
    [Route("[controller]")]
    // nan_T 2026-12-14：TES 回调只要收到消息就返回成功，WCS 内部处理失败只记日志，避免 TES 重发
    [TesAlwaysSuccess]
    public class TESApiController : ControllerBase
    {
        ToTesApiService service = new ToTesApiService();
        ToWmsApiService wmsApiService = new ToWmsApiService();

        // nan_T 2026-12-19：TES 只发送数据，不等 WCS 处理结果。报文接收后立即回成功，业务入队后台串行处理。
        private readonly TesBackgroundQueue _tesQueue;

        public TESApiController(TesBackgroundQueue tesQueue)
        {
            _tesQueue = tesQueue;
        }
        #region TES回调WCS接口
        /// <summary>
        /// 任务状态更新消息通知messageType=10
        /// 根据返回的任务状态同步更新发送给WMS
        /// </summary>
        /// <param name="jsonInput">JSON输入</param>
        /// <returns>处理结果</returns>
        [HttpPost("GetMessageType10")]
        [InterfaceMessageLog("TES", "jsonInput")]
        public IActionResult GetMessageType10([FromBody] JObject jsonInput)
        {
            try
            {
                // 1. 基础验证
                if (jsonInput == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
                }

                // 2. 验证必要字段
                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                }

                // 3. 只处理类型10的消息
                if (messageTypeToken.ToString() != "10")
                {
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));
                }

                // 4. 验证content结构
                if (!jsonInput.TryGetValue("content", out var contentToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));
                }

                // 5. 反序列化内容部分
                var content = contentToken.ToObject<TaskInfo>();
                if (content == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("content 反序列化失败"));
                }

                // 6. 提取关键信息（安全方式）

                string podId = content.PodID;
                string nodeId = content.PodInfo.NodeID;
                // 7. 反序列化完整参数
                var parm = jsonInput.ToObject<ToWcsPublicParameters>();
                if (parm == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("参数反序列化失败"));
                }

                //发送给WCS：先落库（防进程中断丢失），再入队后台处理，立即回 TES 成功
                long pendingId = TesPendingMessageStore.Save("10", parm.MessageID.ToString(), jsonInput.ToString());
                _tesQueue.Enqueue("GetMessageType10", () => service.receiveTask(parm, content), pendingId);

                // 8. 返回成功响应
                return Ok(ToWcsPublicReturnValue.Success("succ"));
            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        /// <summary>
        /// 托盘线站点外检消息messageType=50
        /// </summary>
        /// <param name="jsonInput"></param>
        /// <returns></returns>
        [HttpPost("GetMessageType50")]
        [InterfaceMessageLog("TES", "jsonInput")]
        public IActionResult GetMessageType50([FromBody] JObject jsonInput)
        {
            try
            {
                // 1. 基础验证
                if (jsonInput == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
                }

                // 2. 验证必要字段
                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                }

                // 3. 只处理类型52的消息
                if (messageTypeToken.ToString() != "50")
                {
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));
                }

                // 4. 验证content结构
                if (!jsonInput.TryGetValue("content", out var contentToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));
                }

                // 5. 反序列化内容部分
                var content = contentToken.ToObject<InspectionContent>();
                if (content == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("content 反序列化失败"));
                }

                // 6. 验证signal结构
                if (content.Signal == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 signal 数据"));
                }

                // 7. 提取关键信息（安全方式）
                string podId = content.Signal.BarCode;
                string barCode = content.Signal?.BarCode;
                int errorCode = content.Signal?.ErrorCode ?? 0;

                // 8. 验证错误代码和原因
                if (errorCode != 0 && (content.Signal?.ErrorReasons == null || !content.Signal.ErrorReasons.Any()))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("错误代码非0时必须有errorReason"));
                }

                // 9. 反序列化完整参数
                var parm = jsonInput.ToObject<ToWcsPublicParameters>();
                if (parm == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("参数反序列化失败"));
                }
                // nan_T 2026-12-19：外检报文先落库，再入队后台处理，立即回 TES 成功，避免 WMS 申请/回退耗时时 TES 超时重发
                long pendingId = TesPendingMessageStore.Save("50", parm.MessageID.ToString(), jsonInput.ToString());
                _tesQueue.Enqueue("GetMessageType50", () => service.receiveTaskPallent(parm, content), pendingId);
                // 10. 返回成功响应
                return Ok(ToWcsPublicReturnValue.Success("succ"));
            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        /// <summary>
        /// 轨道站点外检消息messageType=52
        /// </summary>
        /// <param name="jsonInput">JSON输入</param>
        /// <returns>处理结果</returns>
        [HttpPost("GetMessageType52")]
        [InterfaceMessageLog("TES", "jsonInput")]
        public IActionResult GetMessageType52([FromBody] JObject jsonInput)
        {
            try
            {
                if (!ModelState.IsValid || jsonInput == null)
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空且必须为有效JSON对象"));
                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                if (messageTypeToken.ToString() != "52")
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));

                if (jsonInput["content"] is not JObject contentToken)
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少有效的 content 对象"));
                if (contentToken["result"] is not JObject resultToken)
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少有效的 content.result 对象"));
                if (resultToken["signal"] is not JObject signalToken)
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少有效的 content.result.signal 对象"));

                var railContent = contentToken.ToObject<RailInspectionContent>();
                var signal = railContent.Result.Signal;
                if (string.IsNullOrWhiteSpace(railContent.StationCode))
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content.stationCode"));
                if (signal.ErrorCode != 0 && (signal.ErrorReasons == null || !signal.ErrorReasons.Any()))
                    return BadRequest(ToWcsPublicReturnValue.Error("错误代码非0时必须有errorReason"));
                if (signal.ErrorCode == 0)
                {
                    if (string.IsNullOrWhiteSpace(signal.BarCode))
                        return BadRequest(ToWcsPublicReturnValue.Error("缺少 content.result.signal.barCode"));
                    if (!string.IsNullOrWhiteSpace(railContent.Result.PodId) && railContent.Result.PodId != signal.BarCode)
                        return BadRequest(ToWcsPublicReturnValue.Error("content.result.podID与signal.barCode不一致"));
                    if (signalToken["signalBody"] is not JObject bodyToken || bodyToken["sizeCheck"] is not JObject)
                        return BadRequest(ToWcsPublicReturnValue.Error("缺少 content.result.signal.signalBody.sizeCheck 对象"));
                }
                var parm = jsonInput.ToObject<ToWcsPublicParameters>();
                if (parm == null || parm.MessageID <= 0)
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少有效的 messageID"));

                // 52号比50号多一层result，只在接口边界转换，共用后续申请、判重和派单流程。
                // 站点必须保留外层stationCode，不能用检测设备号或signal.location替代。
                var content = new InspectionContent
                {
                    RobotId = railContent.RobotId,
                    StationCode = railContent.StationCode,
                    Signal = signal,
                    // nan_T 2026-12-15：保留 result.podID，52号外检失败且无条码时用于返回任务兜底
                    PodId = railContent.Result.PodId ?? string.Empty
                };
                long pendingId = TesPendingMessageStore.Save("52", parm.MessageID.ToString(), jsonInput.ToString());
                _tesQueue.Enqueue("GetMessageType52", () => service.receiveTaskPallent(parm, content), pendingId);
                return Ok(ToWcsPublicReturnValue.Success("succ"));
            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        /// <summary>
        /// 站点流向消息messageType=61
        /// </summary>
        /// <param name="request">TES消息头及站点流向内容。</param>
        /// <returns></returns>
        [HttpPost("GetMessageType61")]
        [InterfaceMessageLog("TES", "request")]
        public IActionResult GetMessageType61([FromBody] MessageType61Request request)
        {
            // 本控制器没有[ApiController]，需要显式拦截JSON绑定和DTO校验错误。
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(value => value.Errors)
                    .Select(error => string.IsNullOrEmpty(error.ErrorMessage)
                        ? "请求JSON格式或字段类型错误" : error.ErrorMessage);
                return BadRequest(ToWcsPublicReturnValue.Error(string.Join("; ", errors)));
            }
            if (request == null)
                return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
            if (request.MessageType == null)
                return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
            if (request.MessageType != 61)
                return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {request.MessageType}"));
            if (request.Content == null)
                return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));

            try
            {
                //修改快照和数据库信息：先落库再入队后台串行处理，立即回 TES 成功
                long pendingId = TesPendingMessageStore.Save("61", "", JsonConvert.SerializeObject(request));
                _tesQueue.Enqueue("GetMessageType61", () => service.UpdateStationOperation(request.Content), pendingId);
                return Ok(ToWcsPublicReturnValue.Success("succ"));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ToWcsPublicReturnValue.Error(ex.Message));
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(ToWcsPublicReturnValue.Error(ex.Message));
            }
            catch (Exception ex)
            {
                WCS_Helper.LogHelper.Error(nameof(TESApiController), nameof(GetMessageType61),
                    "TES站点流向更新失败", ex);
                return StatusCode(500, ToWcsPublicReturnValue.Error("站点流向更新失败，请重试并检查服务日志"));
            }
        }

        /// <summary>
        /// 拆叠盘站点消息MessageType51
        /// </summary>
        /// <param name="jsonInput"></param>
        /// <returns></returns>
        [HttpPost("GetMessageType51")]
        public async Task<IActionResult> GetMessageType51([FromBody] JObject jsonInput)
        {
            try
            {
                // 1. 基础验证
                if (jsonInput == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
                }

                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                }

                // 3. 只处理类型51的消息
                if (messageTypeToken.ToString() != "51")
                {
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));
                }

                // 4. 验证content结构
                if (!jsonInput.TryGetValue("content", out var contentToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));
                }

                // 直接反序列化为目标参数对象
                ToWcsPublicParameters parm = jsonInput.ToObject<ToWcsPublicParameters>();
                MessageType51 content = contentToken.ToObject<MessageType51>();
                return Ok(ToWcsPublicReturnValue.Success("succ"));

            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        /// <summary>
        /// 站点容器消息messageType=60
        /// </summary>
        /// <param name="jsonInput"></param>
        /// <returns></returns>
        [HttpPost("GetMessageType60")]
        [InterfaceMessageLog("TES", "jsonInput")]
        public IActionResult GetmessageType60([FromBody] JObject jsonInput)
        {
            try
            {
                // 1. 基础验证
                if (jsonInput == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
                }

                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                }

                // 3. 只处理类型51的消息
                if (messageTypeToken.ToString() != "60")
                {
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));
                }

                // 4. 验证content结构
                if (!jsonInput.TryGetValue("content", out var contentToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));
                }

                // 直接反序列化为目标参数对象
                ToWcsPublicParameters parm = jsonInput.ToObject<ToWcsPublicParameters>();
                MessageType60 content = contentToken.ToObject<MessageType60>();
                // 站点消息：先落库再入队后台处理（内部会补发拣选待下发任务），立即回 TES 成功
                string tesMessageId = (jsonInput["messageID"] ?? jsonInput["messageId"])?.ToString() ?? "";
                long pendingId = TesPendingMessageStore.Save("60", tesMessageId, jsonInput.ToString());
                _tesQueue.Enqueue("GetMessageType60", () => service.GetStationMess(content), pendingId);
                return Ok(ToWcsPublicReturnValue.Success("succ"));

            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        /// <summary>
        /// 小车顶起容器消息messageType=72
        /// </summary>
        /// <param name="jsonInput"></param>
        /// <returns></returns>
        [HttpPost("GetMessageType72")]
        public async Task<IActionResult> GetMessageType72([FromBody] JObject jsonInput)
        {
            try
            {
                // 1. 基础验证
                if (jsonInput == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
                }

                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                }

                // 3. 只处理类型72的消息
                if (messageTypeToken.ToString() != "72")
                {
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));
                }

                // 4. 验证content结构
                if (!jsonInput.TryGetValue("content", out var contentToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));
                }

                // 直接反序列化为目标参数对象
                ToWcsPublicParameters parm = jsonInput.ToObject<ToWcsPublicParameters>();
                MessageType72 content = contentToken.ToObject<MessageType72>();
                return Ok(ToWcsPublicReturnValue.Success("succ"));

            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        /// <summary>
        /// 储位状态更新消息messageType=100
        /// </summary>
        /// <param name="jsonInput"></param>
        /// <returns></returns>
        [HttpPost("GetMessageType100")]
        public async Task<IActionResult> GetMessageType100([FromBody] JObject jsonInput)
        {
            try
            {
                // 1. 基础验证
                if (jsonInput == null)
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("请求体不能为空"));
                }

                if (!jsonInput.TryGetValue("messageType", out var messageTypeToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 messageType 字段"));
                }

                // 3. 只处理类型72的消息
                if (messageTypeToken.ToString() != "100")
                {
                    return BadRequest(ToWcsPublicReturnValue.Error($"不支持的消息类型: {messageTypeToken}"));
                }

                // 4. 验证content结构
                if (!jsonInput.TryGetValue("content", out var contentToken))
                {
                    return BadRequest(ToWcsPublicReturnValue.Error("缺少 content 字段"));
                }

                // 直接反序列化为目标参数对象
                ToWcsPublicParameters parm = jsonInput.ToObject<ToWcsPublicParameters>();
                MessageType100 content = contentToken.ToObject<MessageType100>();
                return Ok(ToWcsPublicReturnValue.Success("succ"));

            }
            catch (JsonException jsonEx)
            {
                return BadRequest(ToWcsPublicReturnValue.Error($"JSON解析错误: {jsonEx.Message}"));
            }
        }

        #endregion

    }
}

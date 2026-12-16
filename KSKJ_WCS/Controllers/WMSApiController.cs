using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WCS_Models.WMSModel;
using WCS_Models.TESModel;
using WCS_Services;
using WCS_Api.Filters;

namespace WCS_Api.Controllers
{
    /// <summary>
    /// WMS 对接接口（按《WMS-WCS对接协议》实现）
    /// </summary>
    [Route("api/WCS")]
    public class WMSApiController : Controller
    {
        ToWmsApiService toWmsApiService = new ToWmsApiService();

        /// <summary>
        /// nan_T 2026-11-07：协议字段必须保持 PascalCase（WmsId 等），
        /// 不能走 MVC 全局 CamelCase 解析器，统一手动序列化后以 Content 返回。
        /// </summary>
        private IActionResult WmsJson(object data, int statusCode = 200)
        {
            string json = JsonConvert.SerializeObject(data);
            var result = Content(json, "application/json", Encoding.UTF8);
            result.StatusCode = statusCode;
            return result;
        }

        /// <summary>
        /// WMS 任务下发：WMS-->WCS
        /// 请求地址：http://XXXXXXXXX/api/WCS/WMSTaskDis
        /// </summary>
        /// <param name="tasklist">任务列表</param>
        /// <returns>每条任务的处理结果</returns>
        [HttpPost("WMSTaskDis")]
        [InterfaceMessageLog("WMS", "tasklist")]
        public async Task<IActionResult> WMSTaskDis([FromBody] List<WMSTaskDisModel> tasklist)
        {
            try
            {
                // 1. 基础验证
                if (tasklist == null || !tasklist.Any())
                {
                    return WmsJson(new List<WcsReturn>
                    {
                        new WcsReturn
                        {
                            msgType = "F",
                            msgText = "请求体不能为空或任务列表为空",
                            WmsId = null
                        }
                    }, 400);
                }

                // 2. 处理每个任务
                var results = new List<WcsReturn>();

                for (int i = 0; i < tasklist.Count; i++)
                {
                    var task = tasklist[i];
                    var taskIndex = i + 1;

                    // 验证当前任务的必需字段（协议：WmsId、Palno、ToLocation 必填）
                    if (string.IsNullOrEmpty(task.WmsId))
                    {
                        results.Add(new WcsReturn
                        {
                            msgType = "F",
                            msgText = $"第{taskIndex}个任务缺少 WmsId 字段",
                            WmsId = null
                        });
                        continue;
                    }

                    if (string.IsNullOrEmpty(task.Palno))
                    {
                        results.Add(new WcsReturn
                        {
                            msgType = "F",
                            msgText = $"第{taskIndex}个任务缺少 Palno 字段",
                            WmsId = task.WmsId
                        });
                        continue;
                    }

                    if (string.IsNullOrEmpty(task.ToLocation))
                    {
                        results.Add(new WcsReturn
                        {
                            msgType = "F",
                            msgText = $"第{taskIndex}个任务缺少 ToLocation 字段",
                            WmsId = task.WmsId
                        });
                        continue;
                    }

                    // 调用服务处理任务
                    try
                    {
                        var wcsResult = toWmsApiService.newMoveTask(task);
                        results.Add(wcsResult);
                    }
                    catch (Exception ex)
                    {
                        results.Add(new WcsReturn
                        {
                            msgType = "E",
                            msgText = $"第{taskIndex}个任务处理异常: {ex.Message}",
                            WmsId = task.WmsId
                        });
                    }
                }

                // 3. 直接返回所有任务的结果列表
                return WmsJson(results);
            }
            catch (JsonException jsonEx)
            {
                return WmsJson(new List<WcsReturn>
                {
                    new WcsReturn
                    {
                        msgType = "F",
                        msgText = $"JSON解析错误: {jsonEx.Message}",
                        WmsId = null
                    }
                }, 400);
            }
            catch (Exception ex)
            {
                return WmsJson(new List<WcsReturn>
                {
                    new WcsReturn
                    {
                        msgType = "E",
                        msgText = $"系统错误: {ex.Message}",
                        WmsId = null
                    }
                }, 500);
            }
        }

        /// <summary>
        /// 站点释放（应急出库特殊流程）：WMS-->WCS-->TES
        /// 请求地址：http://XXXXXXXXX/api/WCS/StationRelease
        /// 流程：应急出库任务下发到拣选口的应急出库口 → 人工搬走货物 →
        ///       WMS 调用本接口 → WCS 调用 TES 站点释放接口并清除本地站点占用状态。
        /// </summary>
        /// <param name="model">站点释放请求（StationCode 必填）</param>
        [HttpPost("StationRelease")]
        [InterfaceMessageLog("WMS", "model")]
        public IActionResult StationRelease([FromBody] StationReleaseModel model)
        {
            try
            {
                if (model == null)
                {
                    return WmsJson(new WcsReturn
                    {
                        msgType = "F",
                        msgText = "请求体不能为空",
                        WmsId = null
                    }, 400);
                }

                if (string.IsNullOrEmpty(model.StationCode))
                {
                    return WmsJson(new WcsReturn
                    {
                        msgType = "F",
                        msgText = "缺少 StationCode 字段",
                        WmsId = model.WmsId
                    }, 400);
                }

                var result = toWmsApiService.releaseStation(model);
                return WmsJson(result, result.msgType == "E" ? 500 : 200);
            }
            catch (JsonException jsonEx)
            {
                return WmsJson(new WcsReturn
                {
                    msgType = "F",
                    msgText = $"JSON解析错误: {jsonEx.Message}",
                    WmsId = null
                }, 400);
            }
            catch (Exception ex)
            {
                return WmsJson(new WcsReturn
                {
                    msgType = "E",
                    msgText = $"系统错误: {ex.Message}",
                    WmsId = model?.WmsId
                }, 500);
            }
        }

        /// <summary>
        /// 查询站点流向：WMS-->WCS
        /// 请求地址：http://XXXXXXXXX/api/WCS/GetStationFlow
        /// 请求体：{ "StationCodes": ["A","B"] }，为空时返回全部站点。
        /// 返回每个站点的 TES 站点编码、WMS 站点名称、TES 出库口/入库检查点及当前状态（入库/出库/空闲/预占/占用）。
        /// </summary>
        /// <param name="model">站点编码集合（可空）</param>
        // nan_T 2026-12-16：WMS 会持续轮询该接口查询站点流向，不再记录请求/应答日志，避免刷爆 logs 表
        [HttpPost("GetStationFlow")]
        public IActionResult GetStationFlow([FromBody] StationFlowQueryModel model)
        {
            try
            {
                var result = toWmsApiService.getStationFlow(model);
                return WmsJson(result, result.msgType == "E" ? 500 : 200);
            }
            catch (JsonException jsonEx)
            {
                return WmsJson(new StationFlowReturn
                {
                    msgType = "F",
                    msgText = $"JSON解析错误: {jsonEx.Message}",
                    data = new List<StationFlowModel>()
                }, 400);
            }
            catch (Exception ex)
            {
                return WmsJson(new StationFlowReturn
                {
                    msgType = "E",
                    msgText = $"系统错误: {ex.Message}",
                    data = new List<StationFlowModel>()
                }, 500);
            }
        }

        /// <summary>
        /// 修改站点流向：WMS-->WCS-->TES
        /// 请求地址：http://XXXXXXXXX/api/WCS/SetStationStatus
        /// 请求体与 TES 修改流向接口一致：
        /// { "stationCode": "OUT04", "status": 12, "ignoreChangeFlowCmd": 0 }
        /// status：11 出库、12 入库、1 禁用；stationCode 可传 WMS 站点名或 TES 站点编码。
        /// </summary>
        /// <param name="jsonInput">站点流向修改参数</param>
        [HttpPost("SetStationStatus")]
        [InterfaceMessageLog("WMS", "jsonInput")]
        public IActionResult SetStationStatus([FromBody] JObject jsonInput)
        {
            try
            {
                if (jsonInput == null)
                {
                    return WmsJson(new WcsReturn { msgType = "F", msgText = "请求体不能为空" }, 400);
                }

                if (!jsonInput.TryGetValue("stationCode", out var stationCodeToken) || string.IsNullOrWhiteSpace(stationCodeToken?.ToString()))
                {
                    return WmsJson(new WcsReturn { msgType = "F", msgText = "缺少 stationCode 字段" }, 400);
                }
                if (!jsonInput.TryGetValue("status", out var statusToken) || string.IsNullOrWhiteSpace(statusToken?.ToString()))
                {
                    return WmsJson(new WcsReturn { msgType = "F", msgText = "缺少 status 字段" }, 400);
                }

                var stationStatus = jsonInput.ToObject<TessetStationStatus>();
                StationFlowSetReturn flowResult = toWmsApiService.setStationFlow(stationStatus);

                var result = new WcsReturn
                {
                    msgType = flowResult.msgType,
                    msgText = flowResult.msgType == "S" ? "成功" : flowResult.msgText
                };

                return WmsJson(result, flowResult.msgType == "E" ? 500 : flowResult.msgType == "F" ? 400 : 200);
            }
            catch (JsonException jsonEx)
            {
                return WmsJson(new WcsReturn { msgType = "F", msgText = $"JSON解析错误: {jsonEx.Message}" }, 400);
            }
            catch (Exception ex)
            {
                return WmsJson(new WcsReturn { msgType = "E", msgText = $"系统错误: {ex.Message}" }, 500);
            }
        }

        /// <summary>
        /// AGV 卸货完成上报：WMS-->WCS
        /// 请求地址：http://XXXXXXXXX/api/WCS/AgvUnload
        /// 请求体：{ "WmsId": "WMS001", "StationCode": "OUT04", "Palno": "TP0001" }
        /// 蓝图流程：WMS 确认牙叉机低位并允许 AGV 卸货 → 建二段入库任务 → 调用本接口上报托盘号。
        /// </summary>
        [HttpPost("AgvUnload")]
        [InterfaceMessageLog("WMS", "model")]
        public IActionResult AgvUnload([FromBody] AgvUnloadModel model)
        {
            try
            {
                if (model == null)
                {
                    return WmsJson(new WcsReturn { msgType = "F", msgText = "请求体不能为空" }, 400);
                }

                var result = toWmsApiService.agvUnload(model);
                return WmsJson(result, result.msgType == "E" ? 500 : result.msgType == "F" ? 400 : 200);
            }
            catch (JsonException jsonEx)
            {
                return WmsJson(new WcsReturn { msgType = "F", msgText = $"JSON解析错误: {jsonEx.Message}", WmsId = model?.WmsId }, 400);
            }
            catch (Exception ex)
            {
                return WmsJson(new WcsReturn { msgType = "E", msgText = $"系统错误: {ex.Message}", WmsId = model?.WmsId }, 500);
            }
        }

        /// <summary>
        /// 查询牙叉机高度/状态：WMS-->WCS
        /// 请求地址：http://XXXXXXXXX/api/WCS/GetForkliftHeight
        /// 请求体：{ "ForkliftCodes": ["6001","6004"] }，为空返回全部
        /// 返回 PLC 牙叉机数据块（块号取 ConveInfo.DB6Num，现场为 102）的高位、低位、可以取货、可以放货及托盘码，
        /// WMS 需确认低位后才允许 AGV 卸货。
        /// </summary>
        [HttpPost("GetForkliftHeight")]
        [InterfaceMessageLog("WMS", "model")]
        public IActionResult GetForkliftHeight([FromBody] ForkliftQueryModel model)
        {
            try
            {
                var result = toWmsApiService.getForkliftState(model);
                return WmsJson(result, result.msgType == "E" ? 500 : 200);
            }
            catch (JsonException jsonEx)
            {
                return WmsJson(new ForkliftStateReturn
                {
                    msgType = "F",
                    msgText = $"JSON解析错误: {jsonEx.Message}",
                    data = new List<ForkliftStateModel>()
                }, 400);
            }
            catch (Exception ex)
            {
                return WmsJson(new ForkliftStateReturn
                {
                    msgType = "E",
                    msgText = $"系统错误: {ex.Message}",
                    data = new List<ForkliftStateModel>()
                }, 500);
            }
        }

        /// <summary>全量设置紧急出库口。请求体为["OUT04","OUT06"]；[]解除全部，null或无效请求不会清空名单。</summary>
        [HttpPost("SetEmergencyStations")]
        [InterfaceMessageLog("WMS", "stationCodes")]
        public IActionResult SetEmergencyStations([FromBody] List<string> stationCodes)
        {
            if (!ModelState.IsValid || stationCodes == null)
                return WmsJson(new EmergencyStationReturn
                {
                    msgType = "F", msgText = "请求体必须为站点名数组，例如[\"OUT04\",\"OUT06\"]，解除全部请传[]"
                }, 400);
            var result = toWmsApiService.setEmergencyStations(stationCodes);
            return WmsJson(result, result.msgType == "E" ? 500 : result.msgType == "F" ? 400 : 200);
        }
    }
}

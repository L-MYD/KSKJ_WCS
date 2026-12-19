using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using WCS_Common.Helper;
using WCS_Models.WCSModel.LogModel;

namespace KSKJ_WCS_Master.Filters
{
    /// <summary>按接口方向记录 WMS、TES 进站请求和 WCS 应答，沿用 logs 表的 HTTP 日志分类。</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class InterfaceMessageLogAttribute : ActionFilterAttribute, IAlwaysRunResultFilter
    {
        private readonly string _system;
        private readonly string _bodyArgument;

        /// <param name="system">请求来源系统，写入数据库日志标题。</param>
        /// <param name="bodyArgument">控制器方法中接收请求体的参数名。</param>
        public InterfaceMessageLogAttribute(string system, string bodyArgument)
        {
            _system = system;
            _bodyArgument = bodyArgument;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // TES 的 JObject 保留回调字段，WMS 的任务模型保留协议字段名。
            context.ActionArguments.TryGetValue(_bodyArgument, out var body);
            WriteLog(context, "HTTP Request", $"收到{_system}请求",
                $"完整请求参数JSON:\n{JsonConvert.SerializeObject(body)}");
        }

        public override void OnResultExecuting(ResultExecutingContext context)
        {
            // 记录校验失败和全局异常过滤器生成的应答，保留接口使用的 JSON 字段格式。
            string body;
            int? statusCode;
            switch (context.Result)
            {
                case ContentResult content:
                    body = content.Content;
                    statusCode = content.StatusCode;
                    break;
                case ObjectResult result:
                    body = JsonConvert.SerializeObject(result.Value, GetJsonSettings(context));
                    statusCode = result.StatusCode;
                    break;
                case JsonResult json:
                    body = JsonConvert.SerializeObject(json.Value,
                        json.SerializerSettings as JsonSerializerSettings ?? GetJsonSettings(context));
                    statusCode = json.StatusCode;
                    break;
                default:
                    return;
            }

            // 日志级别按 HTTP 状态码判定。WMS 批量任务的逐条结果在响应体 msgType 中。
            int responseStatus = statusCode ?? context.HttpContext.Response.StatusCode;
            bool isError = responseStatus >= 400;
            WriteLog(context, isError ? "HTTP Error Response" : "HTTP Response", $"回复{_system}请求",
                $"响应状态码: {responseStatus}\n完整响应内容JSON:\n{body}", isError);
        }

        private static JsonSerializerSettings GetJsonSettings(FilterContext context) => context.HttpContext
            .RequestServices.GetRequiredService<IOptions<MvcNewtonsoftJsonOptions>>().Value.SerializerSettings;

        private static void WriteLog(FilterContext context, string logType, string message, string details, bool isError = false)
        {
            var http = context.HttpContext;
            var action = (ControllerActionDescriptor)context.ActionDescriptor;
            LogsDbContext.Insert(new LogModel
            {
                UserType = "http",
                LogType = logType,
                Level = isError ? "Error" : "Info",
                Message = message,
                Module = action.ControllerName,
                Operation = action.ActionName,
                // 同一次请求和应答共用 TraceIdentifier，可用请求标识在 logs 表中对照两条报文。
                Details = $"请求路径: {http.Request.Method} {http.Request.Path}\n请求标识: {http.TraceIdentifier}\n{details}",
                UserId = "System",
                IpAddress = http.Connection.RemoteIpAddress?.ToString() ?? "System",
                CreateTime = DateTimeHelper.CnNow,
                IsArchived = "False"
            });
        }
    }
}

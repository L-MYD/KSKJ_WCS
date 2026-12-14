using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Newtonsoft.Json;
using WCS_Helper;

namespace WCS_Api.Filters
{
    /// <summary>
    /// nan_T 2026-12-14：TES 回调只要收到消息就返回成功。
    /// WCS 内部处理是否成功与 TES 无关，避免 TES 因 WCS 校验失败/异常反复重发；
    /// 处理失败只记 logs 表日志，HTTP 响应统一改为 succ。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class TesAlwaysSuccessAttribute : Attribute, IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
            string operation = context.ActionDescriptor?.DisplayName ?? "TES回调";

            // 1) 未处理异常：记日志后按成功返回，避免 TES 重发
            if (context.Exception != null && !context.ExceptionHandled)
            {
                LogHelper.Error("TES回调", operation,
                    $"TES消息处理失败，已按成功返回: {context.Exception.Message}", context.Exception);
                context.ExceptionHandled = true;
                context.Result = Success();
                return;
            }

            // 2) 校验失败/BadRequest/500 等非成功响应：记日志后改为成功
            if (context.Result is ObjectResult result
                && result.StatusCode.HasValue && result.StatusCode.Value >= 400)
            {
                string detail;
                try
                {
                    detail = JsonConvert.SerializeObject(result.Value);
                }
                catch
                {
                    detail = result.Value?.ToString() ?? "";
                }
                LogHelper.Error("TES回调", operation,
                    $"TES消息未正常处理（HTTP {result.StatusCode}），已按成功返回: {detail}");
                context.Result = Success();
            }
        }

        private static IActionResult Success()
        {
            return new OkObjectResult(WCS_Models.ToWcsPublicReturnValue.Success("succ"));
        }
    }
}

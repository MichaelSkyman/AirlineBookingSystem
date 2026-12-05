using AirlineBooking.Common.Loi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AirlineBooking.Web.BaoMat;

public sealed class LoiGiaoDichFilter(ILogger<LoiGiaoDichFilter> logger) : IExceptionFilter, IAlwaysRunResultFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is NghiepVuException
            || context.Exception is OperationCanceledException && context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            return;
        }

        // Chỉ log loại lỗi và trace ID. Lỗi SQL có thể chứa giá trị đã gửi xuống CSDL.
        logger.LogError("Giao dịch thất bại. Trace ID {TraceId}. Loại lỗi {LoaiLoi}.",
            context.HttpContext.TraceIdentifier, context.Exception.GetType().Name);
        context.Result = new ViewResult { ViewName = "LoiGiaoDich", StatusCode = StatusCodes.Status500InternalServerError };
        context.ExceptionHandled = true;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is IAntiforgeryValidationFailedResult)
        {
            context.Result = new ViewResult { ViewName = "LoiGiaoDich", StatusCode = StatusCodes.Status400BadRequest };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}

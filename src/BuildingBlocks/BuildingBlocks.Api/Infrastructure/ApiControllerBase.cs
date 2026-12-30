using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Shared.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Api.Infrastructure
{
    // أساس كل كنترولرات الخدمات: نفس الغلاف { data, message, errors, statusCode }
    // الكنترولر رفيع: يبني الـ Command/Query ويرسله عبر Sender فقط
    [ApiController]
    [Produces("application/json")]
    public abstract class ApiControllerBase : ControllerBase
    {
        private ISender? _sender;
        private ICurrentUser? _currentUser;

        protected ISender Sender => _sender ??= HttpContext.RequestServices.GetRequiredService<ISender>();
        protected ICurrentUser CurrentUser => _currentUser ??= HttpContext.RequestServices.GetRequiredService<ICurrentUser>();
        protected ActorInfo Actor => CurrentUser.Actor;

        protected IActionResult Ok<T>(T data, string? message = null)
            => base.Ok(new ApiResponse { Data = data, Message = message, StatusCode = "200" });

        protected IActionResult FromResult(OperationResult result)
            => result.IsSuccess
                ? base.Ok(new ApiResponse { Message = result.Message, StatusCode = "200" })
                : BadRequest(new ApiResponse { Errors = result.Message, StatusCode = "400" });

        protected IActionResult FromResult<T>(OperationResult<T> result)
            => result.IsSuccess
                ? base.Ok(new ApiResponse { Data = result.Data, Message = result.Message, StatusCode = "200" })
                : BadRequest(new ApiResponse { Errors = result.Message, StatusCode = "400" });

        protected IActionResult OkOrNotFound<T>(T? data, string message = "غير موجود") where T : class
            => data == null ? NotFoundMessage(message) : Ok(data);

        protected IActionResult Fail(string message, int status = 400)
            => StatusCode(status, new ApiResponse { Errors = message, StatusCode = status.ToString() });

        protected IActionResult NotFoundMessage(string message = "غير موجود")
            => NotFound(new ApiResponse { Errors = message, StatusCode = "404" });
    }

    public static class JsonOpts
    {
        public static readonly System.Text.Json.JsonSerializerOptions Web = new(System.Text.Json.JsonSerializerDefaults.Web);
    }
}

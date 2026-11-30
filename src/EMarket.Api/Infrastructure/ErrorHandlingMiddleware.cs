using EMarket.BLL.Common;

namespace EMarket.Api.Infrastructure
{
    // Catches every error and returns a clean JSON message
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException)
            {
                // Client left: nobody is waiting, so no error log
                if (context.RequestAborted.IsCancellationRequested)
                {
                    context.Response.StatusCode = 499;
                }
                else
                {
                    throw;
                }
            }
            catch (AppException ex)
            {
                // Expected rule error (400, 401, 409, 429...)
                if (ex.StatusCode >= 500)
                {
                    _logger.LogError(ex, "App error. CorrelationId: {Id}", context.TraceIdentifier);
                }

                context.Response.StatusCode = ex.StatusCode;

                if (ex.RetryAfterSeconds.HasValue)
                {
                    context.Response.Headers["Retry-After"] = ex.RetryAfterSeconds.Value.ToString();
                }

                string message = ex.Message;
                if (ex.StatusCode >= 500)
                {
                    message = "Something went wrong.";
                }

                await context.Response.WriteAsJsonAsync(new
                {
                    message = message,
                    correlationId = context.TraceIdentifier
                });
            }
            catch (Exception ex)
            {
                // Unexpected error: log details, hide them from the client
                _logger.LogError(ex, "Unhandled error. CorrelationId: {Id}", context.TraceIdentifier);

                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Something went wrong.",
                    correlationId = context.TraceIdentifier
                });
            }
        }
    }
}

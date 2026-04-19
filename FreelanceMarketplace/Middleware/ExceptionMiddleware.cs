using Microsoft.AspNetCore.Http;
using System.Net;
using System.Text.Json;

namespace FreelanceMarketplace.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        // This intercepts the web request exactly as it enters the server
        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                // We blindly pass the request down to your Auth/Job Controllers...
                await _next(context);
            }
            catch (Exception ex)
            {
                // IF ANY CONTROLLER CRASHES, we catch the explosion here!
                context.Response.ContentType = "application/json";
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

                var response = new
                {
                    message = "An unexpected server error occurred. Please try again later.",
                    error = ex.Message // (In production, you usually hide the exact error from users)
                };

                var json = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(json);
            }
        }
    }
}

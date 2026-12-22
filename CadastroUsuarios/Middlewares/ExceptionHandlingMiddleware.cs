using CadastroUsuarios.Exceptions;
using System.Text.Json;

namespace CadastroUsuarios.Middlewares
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _requestDelegate;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;


        public ExceptionHandlingMiddleware(RequestDelegate requestDelegate, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _requestDelegate = requestDelegate;
            _logger = logger;
        }



        public async Task InvokeAsync(HttpContext context)
        {
            
            try
            {
                await _requestDelegate.Invoke(context);
            }
            catch(DuplicateCpfException ex)
            {
                _logger.LogWarning(ex, "A duplicate CPF was detected.");

                if (!context.Response.HasStarted)
                {
                    context.Response.Clear();

                    context.Response.StatusCode = StatusCodes.Status409Conflict;

                    context.Response.ContentType = "application/json";

                    var response = new
                    {
                        statusCode = 409,
                        message = ex.Message
                    };

                    var json = JsonSerializer.Serialize(response);

                    await context.Response.WriteAsync(json);

                }
                else
                {
                    throw;
                }
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred.");

                if(!context.Response.HasStarted)
                {
                    context.Response.Clear();

                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;

                    context.Response.ContentType = "application/json";

                    var response = new
                    {
                        statusCode = 500,
                        message = "Internal Server Error"
                    };

                    var json = JsonSerializer.Serialize(response);

                    await context.Response.WriteAsync(json);
 
                }
                else
                {
                    throw;
                }
            }
        }
    }
}

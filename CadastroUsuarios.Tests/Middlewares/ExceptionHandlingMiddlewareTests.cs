using CadastroUsuarios.Exceptions;
using CadastroUsuarios.Middlewares;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;

namespace CadastroUsuarios.Tests.Middlewares
{
    public class ExceptionHandlingMiddlewareTests
    {
        [Fact]
        public async Task InvokeAsync_ReturnsConflict_WhenCpfIsDuplicated()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Response.Body = new MemoryStream();

            var mockLogger = new Mock<ILogger<ExceptionHandlingMiddleware>>();

            RequestDelegate next = (context) =>
            {
                throw new DuplicateCpfException("CPF já cadastrado.");
            };

            var middleware = new ExceptionHandlingMiddleware(next, mockLogger.Object);

            await middleware.InvokeAsync(httpContext);

            Assert.Equal(409, httpContext.Response.StatusCode);
            Assert.Equal("application/json", httpContext.Response.ContentType);

            httpContext.Response.Body.Position = 0;

            using var reader = new StreamReader(httpContext.Response.Body);
            var responseBody = await reader.ReadToEndAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(responseBody);

            Assert.Equal("CPF já cadastrado.", result.GetProperty("message").GetString());

        }


        [Fact]
        public async Task InvokeAsync_ReturnsException_WhenErrorOcurred()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Response.Body = new MemoryStream();

            var mockLogger = new Mock<ILogger<ExceptionHandlingMiddleware>>();

            RequestDelegate next = (context) =>
            {
                throw new Exception("An unexpected error occurred.");
            };

            var middleware = new ExceptionHandlingMiddleware(next, mockLogger.Object);

            await middleware.InvokeAsync(httpContext);

            Assert.Equal(500, httpContext.Response.StatusCode);
            Assert.Equal("application/json", httpContext.Response.ContentType);

            httpContext.Response.Body.Position = 0;

            using var reader = new StreamReader(httpContext.Response.Body);
            var responseBody = await reader.ReadToEndAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(responseBody);

            Assert.Equal("Internal Server Error", result.GetProperty("message").GetString());

        }

    }
}
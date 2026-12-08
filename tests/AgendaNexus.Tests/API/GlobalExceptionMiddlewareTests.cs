using System.Text.Json;
using AgendaNexus.API.Middleware;
using AgendaNexus.Domain.Exceptions;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;

namespace AgendaNexus.Tests.API;

public sealed class GlobalExceptionMiddlewareTests
{
    private static async Task<(int StatusCode, JsonDocument Body)> InvokeMiddlewareAsync(
        Exception exceptionToThrow,
        string environmentName = "Production")
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var envMock = new Mock<IHostEnvironment>();
        envMock.SetupGet(e => e.EnvironmentName).Returns(environmentName);

        var middleware = new GlobalExceptionMiddleware(
            _ => throw exceptionToThrow,
            loggerMock.Object,
            envMock.Object);

        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/contacts";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await JsonDocument.ParseAsync(context.Response.Body);

        return (context.Response.StatusCode, json);
    }

    [Fact]
    public async Task ShouldReturn400BadRequest_ForValidationErrors()
    {
        var exception = new ValidationException(
        [
            new ValidationFailure("Name", "O nome deve possuir pelo menos 3 caracteres.")
        ]);

        var (statusCode, body) = await InvokeMiddlewareAsync(exception);

        statusCode.Should().Be(StatusCodes.Status400BadRequest);
        body.RootElement.GetProperty("errors").GetProperty("Name")[0].GetString()
            .Should().Contain("3 caracteres");
    }

    [Fact]
    public async Task ShouldReturn409Conflict_ForDuplicateValidationErrors()
    {
        var failure = new ValidationFailure("Email", "Já existe um contato cadastrado com este e-mail.")
        {
            ErrorCode = "DuplicateEmail"
        };

        var (statusCode, body) = await InvokeMiddlewareAsync(new ValidationException([failure]));

        statusCode.Should().Be(StatusCodes.Status409Conflict);
        body.RootElement.GetProperty("errors").GetProperty("Email")[0].GetString()
            .Should().Contain("e-mail");
    }

    [Fact]
    public async Task ShouldReturn401Unauthorized_ForUnauthorizedException()
    {
        var (statusCode, body) = await InvokeMiddlewareAsync(new UnauthorizedException("E-mail ou senha inválidos."));

        statusCode.Should().Be(StatusCodes.Status401Unauthorized);
        body.RootElement.GetProperty("title").GetString().Should().Be("Não autorizado.");
    }

    [Fact]
    public async Task ShouldReturn404NotFound_ForNotFoundException()
    {
        var (statusCode, body) = await InvokeMiddlewareAsync(new NotFoundException("Contact", Guid.NewGuid()));

        statusCode.Should().Be(StatusCodes.Status404NotFound);
        body.RootElement.GetProperty("title").GetString().Should().Be("Recurso não encontrado.");
    }

    [Fact]
    public async Task ShouldReturn500AndHideDetailsInProduction_ForUnhandledException()
    {
        var (statusCode, body) = await InvokeMiddlewareAsync(new InvalidOperationException("Segredo interno"), "Production");

        statusCode.Should().Be(StatusCodes.Status500InternalServerError);
        body.RootElement.GetProperty("detail").GetString().Should().NotContain("Segredo interno");
    }

    [Fact]
    public async Task ShouldReturn500AndExposeDetailsInDevelopment_ForUnhandledException()
    {
        var (statusCode, body) = await InvokeMiddlewareAsync(new InvalidOperationException("Detalhe técnico dev"), "Development");

        statusCode.Should().Be(StatusCodes.Status500InternalServerError);
        body.RootElement.GetProperty("detail").GetString().Should().Be("Detalhe técnico dev");
    }
}

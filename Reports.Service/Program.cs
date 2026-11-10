using Microsoft.AspNetCore.Mvc;
using Reports.Service.Classes.Common;
using Reports.Service.Controllers;
using Reports.Service.Middleware;
using Reports.Service.Persistence.Repositories;
using Reports.Service.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(item => item.Value?.Errors.Count > 0)
                .SelectMany(item => item.Value!.Errors.Select(error => new Error(
                    item.Key,
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "The supplied value is invalid."
                        : error.ErrorMessage,
                    ErrorType.Validation)))
                .ToArray();

            return ApiBaseController.ToProblem(errors);
        };
    });

builder.Services.AddScoped<IReportsRepository, ReportsRepository>();
builder.Services.AddScoped<IReportsService, ReportsService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages(async context =>
{
    var error = context.HttpContext.Response.StatusCode switch
    {
        404 => new Error("Endpoint.NotFound", "The requested endpoint was not found.", ErrorType.NotFound),
        405 => new Error("Endpoint.MethodNotAllowed", "This HTTP method is not allowed for this endpoint.", ErrorType.MethodNotAllowed),
        _ => new Error("Server.Error", "The request could not be completed.", ErrorType.Failure)
    };

    var problem = ProblemResponseFactory.Create(new[] { error });
    await Results.Problem(problem).ExecuteAsync(context.HttpContext);
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();

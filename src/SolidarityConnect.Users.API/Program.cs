using Microsoft.EntityFrameworkCore;
using Prometheus;
using SolidarityConnect.Users.API.Extensions;
using SolidarityConnect.Users.API.Extensions.ExtensionsLogs;
using SolidarityConnect.Users.Infrastructure.Connections;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

builder.Services.AddApplicationServices(builder.Configuration);

builder.Services.AddHealthChecks();
LogExtension.InitializeLogger();

var loggerSerialLog = LogExtension.GetLogger();

loggerSerialLog.Information(
    "Logging initialized for SolidarityConnect.Users.API.");

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "SolidarityConnect Users API v1");
    });

    app.UseReDoc(options =>
    {
        options.DocumentTitle = "SolidarityConnect Users API Documentation";
        options.SpecUrl = "/swagger/v1/swagger.json";
        options.RoutePrefix = "api-docs";
    });
}

app.UseRouting();

app.UseHttpMetrics();

app.UseCors("CorsPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

app.MapMetrics();

var runMigrations =
    builder.Configuration.GetValue<bool>("RunMigrations");

if (runMigrations)
{
    await ApplyMigrationsAsync(app);
}

app.Run();

static async Task ApplyMigrationsAsync(WebApplication app)
{
    const int maximumAttempts = 10;
    var delayBetweenAttempts = TimeSpan.FromSeconds(5);
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var context = services.GetRequiredService<DataContext>();

    for (var attempt = 1; attempt <= maximumAttempts; attempt++)
    {
        try
        {
            logger.LogInformation(
                "Applying database migrations. Attempt {Attempt} of {MaximumAttempts}.",
                attempt,
                maximumAttempts);

            await context.Database.MigrateAsync();
            logger.LogInformation("Database migrations applied successfully.");
            return;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Database migration attempt {Attempt} failed.",
                attempt);

            if (attempt == maximumAttempts)
            {
                logger.LogError(
                    exception,
                    "Database migrations failed after {MaximumAttempts} attempts.",
                    maximumAttempts);

                throw;
            }

            await Task.Delay(delayBetweenAttempts);
        }
    }
}
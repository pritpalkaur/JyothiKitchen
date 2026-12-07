using System.Reflection;
using System.Text.Json.Serialization;
using FoodOrdering.Api.Filters;
using FoodOrdering.Api.Middleware;
using FoodOrdering.Application;
using FoodOrdering.Infrastructure;
using FoodOrdering.Infrastructure.Persistence;
using Serilog;

// Startup logger for errors before the host is built; replaced by the configured logger below.
// (Not a reloadable "bootstrap" logger: those can only be frozen once per process, which breaks
// running several in-memory API hosts in parallel in integration tests.)
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, config) => config
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ctx =>
    {
        if (ctx.HttpContext.Items[CorrelationIdMiddleware.ItemKey] is string correlationId)
            ctx.ProblemDetails.Extensions["correlationId"] = correlationId;
    });
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    builder.Services
        .AddControllers(options => options.Filters.Add<FluentValidationFilter>())
        .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new()
        {
            Title = "Jyothi Kitchen API",
            Version = "v1",
            Description = "Online ordering API for Jyothi Kitchen, Singapore. Prices are in SGD and include 9% GST.",
        });
        foreach (var assembly in new[] { Assembly.GetExecutingAssembly(), typeof(FoodOrdering.Application.AssemblyReference).Assembly })
        {
            var xml = Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.xml");
            if (File.Exists(xml)) c.IncludeXmlComments(xml);
        }
        c.SupportNonNullableReferenceTypes();
    });
    builder.Services.AddHealthChecks();

    const string FrontendCors = "Frontend";
    builder.Services.AddCors(options => options.AddPolicy(FrontendCors, policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders(CorrelationIdMiddleware.HeaderName)));

    var app = builder.Build();

    // Order matters: correlation id first so every later log line (incl. errors) carries it.
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        // Production applies migrations via a migration bundle/script in the deployment pipeline.
        await app.Services.InitialiseDatabaseAsync();

        app.UseSwagger();
        app.UseSwaggerUI(c => c.DocumentTitle = "Jyothi Kitchen API");
    }

    app.UseHttpsRedirection();
    app.UseCors(FrontendCors);
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    Environment.ExitCode = 1; // let hosts/scripts detect the failed start
}
finally
{
    await Log.CloseAndFlushAsync();
}

// Exposed for WebApplicationFactory integration tests.
public partial class Program;

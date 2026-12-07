using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FoodOrdering.Api.Common;
using FoodOrdering.Api.Filters;
using FoodOrdering.Api.Middleware;
using FoodOrdering.Application;
using FoodOrdering.Infrastructure;
using FoodOrdering.Infrastructure.Identity;
using FoodOrdering.Infrastructure.Persistence;
using FoodOrdering.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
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

        // Give framework-generated responses (auth challenges, rate limits) the same stable codes as ours.
        if (!ctx.ProblemDetails.Extensions.ContainsKey("code"))
        {
            var code = ctx.ProblemDetails.Status switch
            {
                StatusCodes.Status401Unauthorized => "unauthorized",
                StatusCodes.Status403Forbidden => "forbidden",
                StatusCodes.Status404NotFound => "not_found",
                StatusCodes.Status429TooManyRequests => "too_many_requests",
                _ => null,
            };
            if (code is not null) ctx.ProblemDetails.Extensions["code"] = code;
        }
    });

    // JWT bearer authentication; signing settings come from JwtOptions (validated on start).
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
        .Configure<IOptions<JwtOptions>, TimeProvider>((options, jwt, clock) =>
        {
            var skew = TimeSpan.FromSeconds(30);
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Value.Issuer,
                ValidAudience = jwt.Value.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Value.Key)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                NameClaimType = "name",
                RoleClaimType = "role",
                ClockSkew = skew,
                // Check expiry against the app's TimeProvider (the same clock that issued the token).
                LifetimeValidator = (notBefore, expires, _, _) =>
                {
                    var now = clock.GetUtcNow().UtcDateTime;
                    return expires is not null && expires.Value > now - skew && (notBefore is null || notBefore.Value <= now + skew);
                },
            };
        });
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(AuthPolicies.Admin, policy => policy.RequireAuthenticatedUser().RequireRole(FoodOrdering.Application.Auth.Roles.Admin));

    var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
    var checkoutPermitLimit = builder.Configuration.GetValue("RateLimiting:CheckoutPermitLimit", 10);
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(RateLimitPolicies.Auth, http => RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = authPermitLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        options.AddPolicy(RateLimitPolicies.Checkout, http => RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = checkoutPermitLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    });

    // Uploaded pictures live under the content root unless an absolute path is configured.
    builder.Services.PostConfigure<ImageStorageOptions>(o =>
        o.RootPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, o.RootPath)));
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

        // "Authorize" button: paste the accessToken from POST /api/v1/auth/login.
        c.AddSecurityDefinition("Bearer", new()
        {
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Access token from POST /api/v1/auth/login",
        });
        c.AddSecurityRequirement(new()
        {
            [new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } }] = [],
        });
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

    var storage = app.Services.GetRequiredService<IOptions<ImageStorageOptions>>().Value;
    Directory.CreateDirectory(storage.RootPath);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(storage.RootPath),
        RequestPath = storage.RequestPath,
        ServeUnknownFileTypes = false,
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers.XContentTypeOptions = "nosniff";
            // File names are random and never reused, so they can be cached for a long time.
            ctx.Context.Response.Headers.CacheControl = "public, max-age=2592000, immutable";
        },
    });

    app.UseCors(FrontendCors);
    app.UseRateLimiter();
    app.UseAuthentication();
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

using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OrderIntake.Api.Auth;
using OrderIntake.Api.Consumers;
using OrderIntake.Api.Data;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Services;
using Serilog;
using Swashbuckle.AspNetCore.Filters;

// ── Bootstrap Serilog from appsettings.json (before the host is built) ────────
// Serilog reads its own configuration section, giving us structured logging
// with Console + File sinks from day one, before any service is wired up.
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .AddEnvironmentVariables()
        .Build())
    .Enrich.FromLogContext()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting NCS TPS API...");

    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog: replace ASP.NET's default ILogger with Serilog ───────────
    builder.Host.UseSerilog((ctx, services, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration)
           .ReadFrom.Services(services)
           .Enrich.FromLogContext());

    var isTest = builder.Environment.IsEnvironment("Testing");

    // ── Controllers + JSON options ─────────────────────────────────────────
    builder.Services.AddControllers()
        .AddJsonOptions(opts =>
        {
            opts.JsonSerializerOptions.DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            // Serialize enums as strings throughout the API (e.g. "Purchase" not 0)
            opts.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    // ── Swagger / OpenAPI ──────────────────────────────────────────────────
    // Configured with JWT Bearer support so Swagger UI lets you paste a token
    // and test authenticated endpoints directly.
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "NCS TPS API — Title Production System",
            Version = "v1",
            Description = "Complete 18-stage commercial title production API. " +
                         "Login at /api/auth/login (admin / Demo1234!) and paste the JWT token below.",
            Contact = new OpenApiContact { Name = "NCS Engineering", Email = "ncs-dev@stewart.com" }
        });

        // Allow JWT token to be pasted into Swagger UI's Authorize dialog
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token (without 'Bearer ' prefix)"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });

        // Group endpoints by tag (each stage has its own tag)
        c.TagActionsBy(api => api.GroupName != null ? new[] { api.GroupName } : new[] { api.ActionDescriptor.RouteValues["controller"] ?? "Other" });
        c.DocInclusionPredicate((_, _) => true);
    });

    // ── Database ───────────────────────────────────────────────────────────
    if (!isTest)
    {
        builder.Services.AddDbContext<AppDbContext>(opts =>
            opts.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
    }

    // ── JWT Authentication ─────────────────────────────────────────────────
    // Stateless JWT auth with HS256. Secret lives in appsettings.json (use
    // Azure Key Vault or env var in production).
    builder.Services.AddSingleton<JwtService>();
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(opts =>
        {
            var jwtSecret = builder.Configuration["Jwt:Secret"]
                ?? throw new InvalidOperationException("Jwt:Secret is not configured");

            opts.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                ClockSkew = TimeSpan.FromMinutes(1)   // Allow 1-minute clock drift
            };

            // Log JWT validation errors to aid debugging
            opts.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = ctx =>
                {
                    var logger = ctx.HttpContext.RequestServices
                        .GetRequiredService<ILogger<Program>>();
                    logger.LogDebug("JWT auth failed: {Error}", ctx.Exception.Message);
                    return Task.CompletedTask;
                }
            };
        });

    // ── Authorization policies ─────────────────────────────────────────────
    builder.Services.AddAuthorization();

    // ── Repositories ───────────────────────────────────────────────────────
    builder.Services.AddScoped<IOrderRepository, OrderRepository>();
    builder.Services.AddScoped<IPartyRepository, PartyRepository>();
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IComplianceRepository, ComplianceRepository>();
    builder.Services.AddScoped<ITitleSearchRepository, TitleSearchRepository>();
    builder.Services.AddScoped<ITitleExaminationRepository, TitleExaminationRepository>();
    builder.Services.AddScoped<ICommitmentRepository, CommitmentRepository>();
    builder.Services.AddScoped<IUnderwritingRepository, UnderwritingRepository>();
    builder.Services.AddScoped<IPricingRepository, PricingRepository>();
    builder.Services.AddScoped<IDocumentExchangeRepository, DocumentExchangeRepository>();
    builder.Services.AddScoped<ISigningRepository, SigningRepository>();
    builder.Services.AddScoped<IFundingRepository, FundingRepository>();
    builder.Services.AddScoped<IRecordingRepository, RecordingRepository>();
    builder.Services.AddScoped<IDisbursementRepository, DisbursementRepository>();
    builder.Services.AddScoped<ISettlementRepository, SettlementRepository>();
    builder.Services.AddScoped<IPolicyRepository, PolicyRepository>();
    builder.Services.AddScoped<IDeliveryRepository, DeliveryRepository>();
    builder.Services.AddScoped<IReconciliationRepository, ReconciliationRepository>();

    // ── Services ───────────────────────────────────────────────────────────
    builder.Services.AddScoped<IOrderService, OrderService>();
    builder.Services.AddScoped<IPartyService, PartyService>();
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<IComplianceService, ComplianceService>();
    builder.Services.AddScoped<ITitleSearchService, TitleSearchService>();
    builder.Services.AddScoped<ITitleExaminationService, TitleExaminationService>();
    builder.Services.AddScoped<ICommitmentService, CommitmentService>();
    builder.Services.AddScoped<IUnderwritingService, UnderwritingService>();
    builder.Services.AddScoped<IPricingService, PricingService>();
    builder.Services.AddScoped<IDocumentExchangeService, DocumentExchangeService>();
    builder.Services.AddScoped<ISigningService, SigningService>();
    builder.Services.AddScoped<IFundingService, FundingService>();
    builder.Services.AddScoped<IRecordingService, RecordingService>();
    builder.Services.AddScoped<IDisbursementService, DisbursementService>();
    builder.Services.AddScoped<ISettlementService, SettlementService>();
    builder.Services.AddScoped<IPolicyService, PolicyService>();
    builder.Services.AddScoped<IDeliveryService, DeliveryService>();
    builder.Services.AddScoped<IReconciliationService, ReconciliationService>();

    // ── MassTransit + RabbitMQ ─────────────────────────────────────────────
    // Subscribes to domain events published by Elsa Server.
    // No tight coupling: NCS API reacts to events, never imports Elsa assemblies.
    builder.Services.AddMassTransit(x =>
    {
        x.AddConsumer<OrderIntakeCompleteConsumer>();
        x.UsingRabbitMq((ctx, cfg) =>
        {
            cfg.Host(builder.Configuration["MassTransit:RabbitMq:ConnectionString"]
                ?? "amqp://guest:guest@localhost:5673/");
            cfg.ConfigureEndpoints(ctx);
        });
    });

    // ── CORS ───────────────────────────────────────────────────────────────
    // Permissive for development; lock down to specific origins in production
    builder.Services.AddCors(opts =>
        opts.AddDefaultPolicy(p => p
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod()));

    // ── Health check endpoint ──────────────────────────────────────────────
    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // ── Auto-migrate & seed on startup ────────────────────────────────────
    if (!isTest)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
        await SeedData.SeedAsync(db);
    }

    // ── Middleware pipeline (ORDER MATTERS) ───────────────────────────────
    // 1. Serilog request logging (outermost — catches everything)
    app.UseMiddleware<RequestLoggingMiddleware>();

    // 2. Global exception handler (before routing)
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // 3. Swagger (before auth — public docs endpoint)
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "NCS TPS API v1");
        c.RoutePrefix = string.Empty;    // Swagger at root: http://localhost:xxxx/
        c.DocumentTitle = "NCS TPS API";
        c.DefaultModelsExpandDepth(-1);  // Collapse schemas by default for cleaner view
    });

    // 4. CORS
    app.UseCors();

    // 5. Authentication + Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // 6. Health check endpoint
    app.MapHealthChecks("/health");

    // 7. Controllers
    app.MapControllers();

    Log.Information("NCS TPS API started. Navigate to http://localhost:5001 for Swagger UI.");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "NCS TPS API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }

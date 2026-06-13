using Hangfire;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;
using Npgsql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ProExam.API.Middleware;
using ProExam.API.Services;
using ProExam.Application;
using ProExam.Application.Common.Interfaces;
using ProExam.Infrastructure;
using System.Reflection;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var environment = builder.Environment.EnvironmentName;

// Fail-fast: validate required config in Staging/Production
if (environment is "Staging" or "Production")
{
    var missingKeys = new List<string>();

    var connStr = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connStr))
        missingKeys.Add("ConnectionStrings:DefaultConnection");

    var redis = builder.Configuration.GetConnectionString("Redis");
    if (string.IsNullOrWhiteSpace(redis))
        missingKeys.Add("ConnectionStrings:Redis");

    var jwtKey = builder.Configuration["Jwt:Key"];
    if (string.IsNullOrWhiteSpace(jwtKey))
        missingKeys.Add("Jwt:Key");

    if (missingKeys.Count > 0)
    {
        var msg = $"FATAL: Required configuration values are missing for environment '{environment}'. " +
                  $"Set via environment variables or Secrets Manager: {string.Join(", ", missingKeys)}";
        throw new InvalidOperationException(msg);
    }
}

builder.Services.AddInfrastructure(builder.Configuration, environment == "Development");
builder.Services.AddApplication();

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
              .AllowAnyHeader();
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "ProExam",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "ProExam",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyThatIsAtLeast32BytesLong!"))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("Auth", cfg =>
    {
        cfg.PermitLimit = 5;
        cfg.Window = TimeSpan.FromMinutes(1);
        cfg.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        cfg.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("Default", cfg =>
    {
        cfg.PermitLimit = 100;
        cfg.Window = TimeSpan.FromMinutes(1);
        cfg.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        cfg.QueueLimit = 0;
    });

    options.RejectionStatusCode = 429;
});

builder.Services.AddHealthChecks();

builder.Services.AddControllers();

builder.Services.AddSwaggerGen(c =>
{
    c.CustomSchemaIds(type => type.FullName);
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ProExam Simulator API",
        Version = "v1",
        Description = "REST API for the ProExam nursing licensing exam preparation platform (Qatar/UAE). " +
                      "Supports candidate exam attempts, payment processing via HyperPay, coupon management, " +
                      "and administrative functions."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token. Example: \"eyJhbGciOiJIUzI1NiIs...\""
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    c.UseInlineDefinitionsForEnums();
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionHandler>();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "ProExam API v1");
    c.RoutePrefix = "swagger";
});

app.UseRateLimiter();

app.UseCors("AllowAngularApp");

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.MapControllers();

// Development-only: full database reset + seed on every startup
if (environment == "Development")
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ProExam.Infrastructure.Persistence.ApplicationDbContext>();
    db.Database.EnsureDeleted();
    db.Database.Migrate();
    await ProExam.Infrastructure.Persistence.Seed.DataSeeder.SeedAsync(db);
    await ProExam.Infrastructure.Persistence.Seed.DataSeeder.SeedMathExamAsync(db);

    // Ensure Hangfire tables exist after DB reset
    using var hfConn = new NpgsqlConnection(app.Configuration.GetConnectionString("DefaultConnection"));
    hfConn.Open();
    var hfOptions = new PostgreSqlStorageOptions
    {
        PrepareSchemaIfNecessary = true,
        SchemaName = "hangfire"
    };
    var hfStorage = new PostgreSqlStorage(hfConn, hfOptions);
    hfStorage.GetMonitoringApi().GetStatistics();
}
else if (environment == "Test")
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ProExam.Infrastructure.Persistence.ApplicationDbContext>();
    db.Database.Migrate();
}

app.Run();

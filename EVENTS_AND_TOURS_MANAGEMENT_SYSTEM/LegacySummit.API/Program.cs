using LegacySummit.API.Data;
using LegacySummit.API.Models;        // <-- added for AttendeeType
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;
using System.Data.Common;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
var connectionStringBuilder = new MySqlConnectionStringBuilder(connectionString)
{
    ConnectionTimeout = 5
};

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(connectionStringBuilder.ConnectionString));

// Custom services
builder.Services.AddScoped<ICheckinService, CheckinService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAuthTokenService, AuthTokenService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<ITicketTokenService, TicketTokenService>();
builder.Services.AddScoped<ITicketingService, TicketingService>();
builder.Services.AddScoped<ISupportAssistantService, SupportAssistantService>();
builder.Services.AddHttpClient();
builder.Services.AddHttpClient("knowledge", client =>
{
    client.Timeout = TimeSpan.FromSeconds(8);
    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "SceneryEventsConcierge/1.0 (events@scenery.co.ls)");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("authentication", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// Authentication (JWT)
var jwtSecret = builder.Configuration["JwtSettings:Secret"]
    ?? throw new InvalidOperationException("JwtSettings:Secret is required.");
if (jwtSecret.Length < 32)
    throw new InvalidOperationException("JwtSettings:Secret must contain at least 32 characters.");
var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddCors(options =>
{
    var allowedOrigins = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "http://127.0.0.1:5500",
        "http://localhost:5500",
        "https://legacyleadershipsummit.scenery.co.ls",
        "https://scenery-legacy-summit.netlify.app"
    };

    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
        {
            if (builder.Environment.IsDevelopment() && (string.IsNullOrEmpty(origin) || origin == "null")) return true;
            if (Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                 uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
            return allowedOrigins.Contains(origin);
        })
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});
var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var databaseFailure = IsDatabaseFailure(exception);
    context.Response.StatusCode = databaseFailure
        ? StatusCodes.Status503ServiceUnavailable
        : StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new
    {
        message = databaseFailure
            ? "The data service is temporarily unavailable. Please try again shortly."
            : "The request could not be completed."
    });
}));

// Schema changes are an explicit deployment step for staging and production.
if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();

    if (!dbContext.AttendeeTypes.Any())
    {
        dbContext.AttendeeTypes.AddRange(
            new AttendeeType { TypeId = 1, TypeName = "General", Fee = 250.00m },
            new AttendeeType { TypeId = 2, TypeName = "Partner", Fee = 0.00m },
            new AttendeeType { TypeId = 3, TypeName = "Sponsor", Fee = 0.00m },
            new AttendeeType { TypeId = 4, TypeName = "Speaker", Fee = 0.00m },
            new AttendeeType { TypeId = 5, TypeName = "VIP", Fee = 550.00m },
            new AttendeeType { TypeId = 6, TypeName = "VVIP", Fee = 1500.00m }
        );
        dbContext.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

static bool IsDatabaseFailure(Exception? error)
{
    for (var current = error; current != null; current = current.InnerException)
    {
        if (current is DbException || current is TimeoutException) return true;
    }
    return false;
}

using AlarmManagementAPI.BackGroundService;
using AlarmManagementAPI.Configuration;
using AlarmManagementAPI.Controllers;
using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Helpers;
using AlarmManagementAPI.Repository;
using AlarmManagementAPI.Services;
using AlarmManagementAPI.Services.AlarmKPI;
using AlarmManagementAPI.Services.Automail;
using AlarmManagementAPI.Services.Collector;
using AlarmManagementAPI.Services.ETL;
using AlarmManagementAPI.Services.MasterConfiguration;
using AlarmManagementAPI.Services.ReportAlarmKPI;
using AlarmManagementAPI.Services.SignalRservice;
using AlarmManagementAPI.Services.UserMasterService.IUserService;
using AlarmManagementAPI.Services.UserMasterService.UserService;
using AlarmManagementAPI.SignalR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Data;
using System.Text;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();

// ===================================
// Add CORS
// ===================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("DynamicCors", policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ===================================
// Add Controllers
// ===================================
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;

        options.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddSignalR();
// ===================================
// HttpContextAccessor
// ===================================
builder.Services.AddHttpContextAccessor();

// ===================================
// Entity Framework DbContext
// ===================================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SynfoAlarmConfiguration")));
// add alongside existing AddDbContext for ApplicationDbContext
builder.Services.AddDbContext<DestinationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("SynfoAlarmConfiguration")));

// ===================================
// Register IDbConnection
// ===================================
builder.Services.AddScoped<IDbConnection>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    return new SqlConnection(
        configuration.GetConnectionString("SynfoAlarmConfiguration"));
});
var connectionString = builder.Configuration.GetConnectionString("SynfoAlarmConfiguration")
    ?? throw new InvalidOperationException(
        "Connection string 'SynfoAlarmConfiguration' not found in configuration. " +
        "Add it under ConnectionStrings in appsettings.json.");

var rawDatabaseConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found in configuration. " +
        "Add it under ConnectionStrings in appsettings.json.");
// ===================================
// Register DbSession
// ===================================
builder.Services.AddScoped<IDbConnection>(sp =>
{
    var configuration =
        sp.GetRequiredService<IConfiguration>();

    var connectionString =
        configuration.GetConnectionString("AlarmDatabase");

    return new Microsoft.Data.SqlClient.SqlConnection(
        connectionString);
});
builder.Services.AddScoped<DbSession>();
builder.Services.AddAutoMapper(typeof(CustomMapping));
// ===================================
// Register Application Services
// ===================================
builder.Services.AddScoped<ICollectorService, CollectorService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAlarmKPIRepository, AlarmKPIRepository>();
builder.Services.AddScoped<IReportAlarmKPIService, ReportAlarmKPIService>();
builder.Services.AddScoped<IAlarmService, AlarmService>();
builder.Services.AddSingleton<ICollectorConfigurationRepository>(_ => new CollectorConfigurationRepository(connectionString, rawDatabaseConnectionString));
builder.Services.AddScoped<ICollectorConfigurationService, CollectorConfigurationService>();
builder.Services.AddScoped<IAlarmKpiService, AlarmKpiService>();
builder.Services.AddSingleton<IHubFilter, LoggingHubFilter>();
builder.Services.AddScoped<IPlantMasterConfigurationService, PlantMasterConfigurationService>();
builder.Services.AddScoped<IAreaMasterService, AreaMasterService>();
builder.Services.AddScoped<IConsoleMasterService, ConsoleMasterService>();
builder.Services.AddScoped<ISourceMappingService, SourceMappingService>();
builder.Services.AddScoped<IShiftMasterService, ShiftMasterService>();
builder.Services.AddScoped<IAutomailService, AutoMailService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IcriticalService, CriticalTagService>();
builder.Services.AddScoped<AutomailSchedular>();
builder.Services.AddScoped<EtlExecutionService>();
builder.Services.AddScoped<
    IReportScheduleService,
    ReportScheduleService>();

builder.Services.AddScoped<
    IPlaywrightReportService,
    PlaywrightReportService>();
builder.Services.AddScoped<CollectorConfigurationService>();
builder.Services.AddScoped<AutoMailService>();
builder.Services.AddHostedService<
    AlarmReportBackgroundService>();
builder.Services.AddHostedService<ArchiveWorker>();
builder.Services.AddHostedService<EtlExecutionWork>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<DashboardSubscriptions>();
builder.Services.AddSingleton<IDashboardFeed, CollectorFeed>();
builder.Services.AddHostedService<DashboardPollingService>();
builder.Services.AddHostedService<AutomailBackgroundService>();
builder.Services.AddHostedService<CriticalAlarmNotifier>();
builder.Services.AddScoped<ISourceReader, SqlServerSourceReader>();
builder.Services.AddScoped<TransformationRuleEngine>();
builder.Services.AddScoped<EtlPreviewService>();
builder.Services.AddScoped<EtlConfigurationService>();
builder.Services.AddScoped<ITargetFieldRepository, TargetFieldRepository>();
builder.Services.AddEndpointsApiExplorer();
#region JWT

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                builder.Configuration["JwtConfig:Key"] ?? ""))
    };
});

builder.Services.AddAuthorization(options =>
{
    var policy = new AuthorizationPolicyBuilder(
        JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();

    options.DefaultPolicy = policy;
});

#endregion

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(opt =>
{
    opt.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "My API",
        Version = "v1"
    });

    opt.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter JWT Token",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    opt.AddSecurityRequirement(new OpenApiSecurityRequirement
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
});

var origins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
              ?? new[] { "http://localhost:3000" };

builder.Services.AddCors(o => o.AddPolicy("react", p =>
    p.WithOrigins(origins)
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var app = builder.Build();

app.UseSwagger();

app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
    c.RoutePrefix = "swagger";
});

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();

app.UseCors("DynamicCors");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<AlarmHub>("/hubs/alarms");
app.MapHub<NotificationHub>("/notificationHub");
app.MapRazorPages();
app.MapCollectorConfigurationEndpoints();
var logPath = Path.Combine(
    builder.Environment.ContentRootPath,
    "Logs");

Directory.CreateDirectory(logPath);

app.Run();


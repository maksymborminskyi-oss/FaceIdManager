using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Python;
using FaceIdManager.Api.Services.AccessControl;
using FaceIdManager.Api.Services.Buildings;
using FaceIdManager.Api.Services.FaceRecognition;
using FaceIdManager.Api.Services.Authentication;
using FaceIdManager.Api.Entities;
using FaceIdManager.Api.Services.Python;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

using Microsoft.AspNetCore.Diagnostics;

using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT settings are missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException("JWT secret key is missing.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),

            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var accountIdClaim = context.Principal?
                    .FindFirst("account_id")?.Value;

                var userIdClaim = context.Principal?
                    .FindFirst("user_id")?.Value;

                if (!long.TryParse(accountIdClaim, out var accountId) ||
                    !long.TryParse(userIdClaim, out var userId))
                {
                    context.Fail("Invalid authentication token.");
                    return;
                }

                var dbContext = context.HttpContext.RequestServices
                    .GetRequiredService<AppDbContext>();

                var isActive = await dbContext.Accounts
                    .AnyAsync(account =>
                        account.Id == accountId &&
                        account.UserId == userId &&
                        account.IsActive &&
                        account.User.IsActive,
                        context.HttpContext.RequestAborted);

                if (!isActive)
                {
                    context.Fail("Account is inactive.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Только администратор
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));

    // Администратор или оператор
    options.AddPolicy("AdminOrOperator", policy =>
        policy.RequireRole("Admin", "Operator"));

    // Любой авторизованный пользователь
    options.AddPolicy("AllAuthenticated", policy =>
        policy.RequireAuthenticatedUser());
});

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

builder.Services.AddScoped<JwtTokenService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorWeb", policy =>
    {
        policy
            .WithOrigins("http://localhost:5191")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Swagger configuration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите JWT-токен."
    });

    options.AddSecurityRequirement(document =>
    new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddHttpClient<FaceAnalysisClient>(client =>
{
    var pythonBaseUrl = builder.Configuration["PythonService:BaseUrl"]
        ?? "http://127.0.0.1:8000/";

    client.BaseAddress = new Uri(pythonBaseUrl);
});

builder.Services.AddScoped<FaceMatchingService>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.UseVector()));

builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddScoped<AccessDecisionService>();
builder.Services.AddSingleton<IAccessController, VirtualAccessController>();
builder.Services.Configure<BuildingModelStorageOptions>(
   builder.Configuration.GetSection(
        BuildingModelStorageOptions.SectionName));

builder.Services.AddScoped<BuildingModelStorage>();

builder.Services.AddScoped<GlbParser>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Initialize PostgreSQL, apply migrations and seed default data.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    await db.Database.ExecuteSqlRawAsync(
        "CREATE EXTENSION IF NOT EXISTS vector;");

    await db.Database.MigrateAsync();

    await DatabaseInitializer.InitializeAsync(
        db,
        app.Configuration,
        scope.ServiceProvider.GetRequiredService<IPasswordHasher<Account>>());
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionFeature =
            context.Features.Get<IExceptionHandlerPathFeature>();

        var logger = context.RequestServices
            .GetRequiredService<ILogger<Program>>();

        logger.LogError(
            exceptionFeature?.Error,
            "Unhandled API exception. TraceId: {TraceId}",
            context.TraceIdentifier);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(new
        {
            message = "Произошла внутренняя ошибка сервера. Попробуйте позже.",
            traceId = context.TraceIdentifier
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("BlazorWeb");

app.UseAuthentication();
app.UseAuthorization();

var facesStoragePath = Path.Combine(
    app.Environment.ContentRootPath,
    "Storage",
    "Faces");

Directory.CreateDirectory(facesStoragePath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(facesStoragePath),
    RequestPath = "/Storage/Faces"
});

app.MapControllers();
  
app.MapGet("/api/system/status", () =>
{
    return Results.Ok(new
    {
        status = "ok",
        application = "FaceIdManager.Api"
    });
});

app.Run();

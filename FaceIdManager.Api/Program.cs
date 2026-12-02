using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Python;
using FaceIdManager.Api.Services.AccessControl;
using FaceIdManager.Api.Services.FaceRecognition;
using FaceIdManager.Api.Entities;
using FaceIdManager.Api.Services.Python;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Swagger configuration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient<FaceAnalysisClient>(client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:8000");
});

builder.Services.AddScoped<FaceMatchingService>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.UseVector()));

builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddScoped<AccessDecisionService>();
builder.Services.AddSingleton<IAccessController, VirtualAccessController>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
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
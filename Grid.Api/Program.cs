using Grid.Application.Interfaces;
using Grid.Application.Interfaces.UserInterfaces;
using Grid.Application.Services;
using Grid.Application.Services.UserServices;
using Grid.Domain.Interfaces;
using Grid.Infrastructure.Data;
using Grid.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpContextAccessor();

//====SERVICES====//
builder.Services.AddScoped<ICurrentUser, UserService>();
builder.Services.AddScoped<IRunService, RunService>();
builder.Services.AddScoped<IRouteService, RouteService>();

//====REPOSITORIES====///
builder.Services.AddScoped<IRunRepository, RunRepository>();
builder.Services.AddScoped<IRouteRepository, RouteRepository>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

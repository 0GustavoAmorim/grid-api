using System.Text.Json.Serialization;
using FluentValidation;
using Grid.Api.Middleware;
using Grid.Api.Servicos;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Servicos;
using Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Servicos;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Grid.Infrastructure.Modulos.Corrida.Repositorios;
using Grid.Infrastructure.Modulos.Localizacao.Repositorios;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        connectionString,
        npgsql => npgsql.UseNetTopologySuite()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtualDesenvolvimento>();
builder.Services.AddValidatorsFromAssemblyContaining<IUsuarioAtual>();

builder.Services.AddScoped<IRotaRepository, RotaRepository>();
builder.Services.AddScoped<IRotaService, RotaService>();
builder.Services.AddScoped<ISeedRotasService, SeedRotasService>();
builder.Services.AddScoped<ITentativaRepository, TentativaRepository>();
builder.Services.AddScoped<IVerificadorCercaRotaRepository, VerificadorCercaRotaRepository>();
builder.Services.AddScoped<IVerificadorAderenciaTrajetoRepository, VerificadorAderenciaTrajetoRepository>();
builder.Services.AddScoped<ICalculoMetricasTentativaService, CalculoMetricasTentativaService>();
builder.Services.AddScoped<IRegraAntiTrapaca, RegraAderenciaTrajeto>();
builder.Services.AddScoped<IRegraAntiTrapaca, RegraSaltoGps>();
builder.Services.AddScoped<IRegraAntiTrapaca, RegraDensidadePontos>();
builder.Services.AddScoped<IValidadorAntiTrapacaService, ValidadorAntiTrapacaService>();
builder.Services.AddScoped<ITentativaService, TentativaService>();
builder.Services.AddScoped<IRankingRotaRepository, RankingRotaRepository>();
builder.Services.AddScoped<IRankingRotaService, RankingRotaService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    if (app.Configuration.GetValue("Seed:ExecutarNaInicializacao", false))
    {
        try
        {
            await using var escopo = app.Services.CreateAsyncScope();
            var seedRotasService = escopo.ServiceProvider.GetRequiredService<ISeedRotasService>();
            var inseridas = await seedRotasService.ExecutarAsync(app.Lifetime.ApplicationStopping);
            app.Logger.LogInformation("Seed inicial de rotas concluído. Rotas inseridas: {Quantidade}.", inseridas);
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Não foi possível executar o seed inicial de rotas na inicialização.");
        }
    }
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

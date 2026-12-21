using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using Grid.Api.Configuracoes;
using Grid.Api.Middleware;
using Grid.Api.Servicos;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Servicos;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Servicos;
using Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;
using Grid.Application.Modulos.Localizacao.Configuracoes;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Servicos;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Grid.Infrastructure;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Grid.Infrastructure.Modulos.AuthGaragem.Repositorios;
using Grid.Infrastructure.Modulos.Corrida.Repositorios;
using Grid.Infrastructure.Modulos.Localizacao.Repositorios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada.");

var secaoJwt = builder.Configuration.GetSection(JwtOpcoes.Secao);
builder.Services.Configure<JwtOpcoes>(secaoJwt);
builder.Services.Configure<RotasOpcoes>(builder.Configuration.GetSection(RotasOpcoes.Secao));

var jwtOpcoes = secaoJwt.Get<JwtOpcoes>() ?? new JwtOpcoes();
if (string.IsNullOrWhiteSpace(jwtOpcoes.ChaveAssinatura)
    || Encoding.UTF8.GetByteCount(jwtOpcoes.ChaveAssinatura) < 32)
{
    throw new InvalidOperationException(
        "Configuração 'Jwt:ChaveAssinatura' ausente ou menor que 32 bytes. Configure via User Secrets ou variável de ambiente.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        connectionString,
        npgsql => npgsql.UseNetTopologySuite()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOpcoes.Emissor,
            ValidateAudience = true,
            ValidAudience = jwtOpcoes.Audiencia,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOpcoes.ChaveAssinatura)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtualJwt>();
builder.Services.AddValidatorsFromAssemblyContaining<IUsuarioAtual>();

builder.Services.AddSingleton<ISenhaHasherService, SenhaHasherService>();
builder.Services.AddSingleton<IGeradorTokenAcessoService, GeradorTokenAcessoService>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPilotoRepository, PilotoRepository>();
builder.Services.AddScoped<ITokenAtualizacaoRepository, TokenAtualizacaoRepository>();
builder.Services.AddScoped<ICarroRepository, CarroRepository>();
builder.Services.AddSingleton<ICalculadoraClasseCarroService, CalculadoraClasseCarroService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPilotoService, PilotoService>();
builder.Services.AddScoped<IGaragemService, GaragemService>();

builder.Services.AddScoped<IRotaRepository, RotaRepository>();
builder.Services.AddScoped<IRotaService, RotaService>();
builder.Services.AddScoped<ISeedRotasService, SeedRotasService>();
builder.Services.AdicionarInfraestruturaRoteamento(builder.Configuration);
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
builder.Services.AdicionarInfraestruturaCacheRanking(builder.Configuration);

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
    app.MapOpenApi().AllowAnonymous();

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
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PetCareHub.Api.Infra;
using PetCareHub.Api.Integrations.ViaCep;
using PetCareHub.Api.Services;
using PetCareHub.Data;
using PetCareHub.Data.Seed;
using PetCareHub.Domain.Entidades;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---------- Opções ----------
builder.Services.Configure<JwtOptions>(config.GetSection(JwtOptions.Secao));
builder.Services.Configure<ClinicaOptions>(config.GetSection(ClinicaOptions.Secao));
builder.Services.Configure<ViaCepOptions>(config.GetSection(ViaCepOptions.Secao));
var jwt = config.GetSection(JwtOptions.Secao).Get<JwtOptions>() ?? new JwtOptions();
var viaCep = config.GetSection(ViaCepOptions.Secao).Get<ViaCepOptions>() ?? new ViaCepOptions();

// ---------- Banco (SQL Server) ----------
var connectionString = config.GetConnectionString("PetCareHub")
    ?? throw new InvalidOperationException(
        "Connection string 'PetCareHub' não configurada. Use User Secrets ou a variável ConnectionStrings__PetCareHub (veja o README).");
builder.Services.AddDbContext<PetCareHubDbContext>(o => o.UseSqlServer(connectionString));

// ---------- Serviços de negócio ----------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Relogio>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<UsuarioAtual>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EnderecoService>();
builder.Services.AddScoped<TutorService>();
builder.Services.AddScoped<AnimalService>();
builder.Services.AddScoped<AgendamentoService>();
builder.Services.AddScoped<AtendimentoService>();
builder.Services.AddScoped<HistoricoService>();
builder.Services.AddScoped<FinanceiroService>();
builder.Services.AddScoped<CatalogoService>();

// ---------- Integração externa: ViaCEP ----------
builder.Services.AddHttpClient<IViaCepClient, ViaCepClient>(c =>
{
    c.BaseAddress = new Uri(viaCep.BaseUrl.EndsWith('/') ? viaCep.BaseUrl : viaCep.BaseUrl + "/");
    c.Timeout = TimeSpan.FromSeconds(viaCep.TimeoutSegundos);
    c.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});

// ---------- ASP.NET Core Identity (usuários, senhas, roles e lockout) ----------
// AddIdentityCore (e não AddIdentity): não registra cookie como esquema padrão,
// então 401/403 continuam saindo como ProblemDetails do JWT, sem redirect para /Account/Login.
builder.Services.AddIdentityCore<Usuario>(o =>
    {
        o.User.RequireUniqueEmail = true;
        // Mesma regra já exibida no front e validada nos DTOs: mínimo de 6 caracteres.
        o.Password.RequiredLength = 6;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.AllowedForNewUsers = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole<int>>()
    .AddEntityFrameworkStores<PetCareHubDbContext>()
    .AddSignInManager()
    .AddErrorDescriber<IdentityErrosPtBr>();

// ---------- Autenticação JWT e autorização por perfil ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = TokenService.ChaveDe(jwt),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization(Politicas.Registrar);

// ---------- MVC, erros e CORS ----------
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorExcecoes>();

var origens = config.GetSection("Cors:Origens").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod()));

// ---------- Swagger / OpenAPI com esquema Bearer ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PetCare Hub API",
        Version = "v1",
        Description = "Clínica veterinária: tutores, animais, agenda, atendimentos, vacinas e cobrança. " +
                      "Faça login em POST /api/auth/login e use o token em Authorize."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Cole apenas o token JWT (sem o prefixo 'Bearer')."
    });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
    });
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

var app = builder.Build();

// ---------- Migrations (opcional) e seed idempotente ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PetCareHubDbContext>();
    if (config.GetValue<bool>("Database:AplicarMigrationsAoIniciar"))
        await db.Database.MigrateAsync();

    if (config.GetValue("Database:ExecutarSeed", true))
    {
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        await DbSeeder.SeedAsync(db, usuarios);
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages(); // 401/403/404 sem corpo → ProblemDetails

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PetCare Hub API v1");
    c.DocumentTitle = "PetCare Hub API";
});

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.Run();

public partial class Program;

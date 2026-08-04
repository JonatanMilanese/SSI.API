// Punto de entrada de la API. Configura servicios, autenticación JWT, Swagger y el pipeline HTTP.
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SSI.API.Data;
using SSI.API.Models;
using SSI.API.Interfaces;
using SSI.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SSI.API.Repositories;
using System.Text;
using QuestPDF.Infrastructure;


var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;


// ============================================================
// Base de datos
// ============================================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "No se encontró la cadena de conexión 'DefaultConnection'.");

builder.Services.AddDbContext<SsiContext>(options =>
    options.UseSqlServer(connectionString));

// ============================================================
// ASP.NET Core Identity
// ============================================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Configuración adecuada para el proyecto académico.
        // Más adelante podremos endurecer estas reglas.
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<SsiContext>()
    .AddDefaultTokenProviders();

// ============================================================

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IAutorizacionExportService, AutorizacionExportService>();

builder.Services.AddScoped<IAutorizacionTicketService, AutorizacionTicketService>();

builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();

builder.Services.AddScoped<IUsuarioRolService, UsuarioRolService>();

builder.Services.AddScoped<IUsuarioPasswordService, UsuarioPasswordService>();

builder.Services.AddScoped<IPrestacionRepository, PrestacionRepository>();
builder.Services.AddScoped<IPrestacionService, PrestacionService>();

builder.Services.AddScoped<IPlanRepository, PlanRepository>();
builder.Services.AddScoped<IPlanService, PlanService>();

builder.Services.AddScoped<IInstitucionRepository, InstitucionRepository>();
builder.Services.AddScoped<IInstitucionService, InstitucionService>();

builder.Services.AddScoped<IPrestadorRepository, PrestadorRepository>();
builder.Services.AddScoped<IPrestadorService, PrestadorService>();

builder.Services.AddScoped<IAfiliadoRepository, AfiliadoRepository>();
builder.Services.AddScoped<IAfiliadoService, AfiliadoService>();

builder.Services.AddScoped<ICie10Repository, Cie10Repository>();
builder.Services.AddScoped<ICie10Service, Cie10Service>();

builder.Services.AddScoped<IPrestadorInstitucionRepository, PrestadorInstitucionRepository>();
builder.Services.AddScoped<IPrestadorInstitucionService, PrestadorInstitucionService>();

builder.Services.AddScoped<IPrestadorPrestacionRepository, PrestadorPrestacionRepository>();
builder.Services.AddScoped<IPrestadorPrestacionService, PrestadorPrestacionService>();

builder.Services.AddScoped<IAfiliadoPlanRepository, AfiliadoPlanRepository>();
builder.Services.AddScoped<IAfiliadoPlanService, AfiliadoPlanService>();

builder.Services.AddScoped<IAutorizacionRepository, AutorizacionRepository>();
builder.Services.AddScoped<IAutorizacionService, AutorizacionService>();

builder.Services.AddScoped<IAutorizacionRequerimientoRepository, AutorizacionRequerimientoRepository>();
builder.Services.AddScoped<IAutorizacionRequerimientoService, AutorizacionRequerimientoService>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "No se encontró la configuración Jwt:Key.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "No se encontró la configuración Jwt:Issuer.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "No se encontró la configuración Jwt:Audience.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        // false = acepta tanto HTTP como HTTPS (funciona en SOMEE con o sin certificado)
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey)),

                ClockSkew = TimeSpan.Zero
            };
    });
// ============================================================
// Controllers y Swagger
// ============================================================

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SSI API",
        Version = "v1",
        Description =
            "API REST del Sistema de Salud Integral."
    });

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Ingrese solamente el token JWT."
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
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

var app = builder.Build();

// Crea los usuarios y datos iniciales de prueba
if (app.Environment.IsDevelopment())
{
    await DataSeeder.SeedAsync(app.Services);
}

// ============================================================
// Pipeline HTTP
// ============================================================

// Necesario cuando se corre detrás del proxy/IIS de SOMEE
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders =
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
});

// Swagger disponible siempre (en desarrollo y producción)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SSI API v1");
    c.RoutePrefix = "swagger";
});

// SOMEE soporta HTTP y HTTPS → no forzar redirección
// app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

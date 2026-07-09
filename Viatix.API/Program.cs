using Microsoft.EntityFrameworkCore;
using Viatix.API.Data;
using Viatix.Core.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Viatix.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuración de la conexión a la base de datos SQL Server
builder.Services.AddDbContext<ViatixDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services to the container.
builder.Services.AddSignalR();
builder.Services.AddCors(options => {
    options.AddPolicy("AllowAll", policyBuilder => {
        policyBuilder.AllowAnyHeader()
               .AllowAnyMethod()
               .SetIsOriginAllowed((host) => true)
               .AllowCredentials();
    });
});

// Configuración de JWT (Cero costo, firmas simétricas locales)
var jwtKey = builder.Configuration["Jwt:Key"] ?? "ClaveSuperSecretaDeViatix2026!Prototipo";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ViatixAPI";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ViatixClients";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddHttpClient<GeminiService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Aplicar migraciones automáticamente al iniciar la API
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ViatixDbContext>();
        context.Database.Migrate();

        // Siembra dinámica de miembros para el viaje semilla (MIA123 con Id = 1)
        // para asegurar que eduardo (Id=1) y lia (Id=2) tengan acceso por defecto
        if (!context.TripMembers.Any(m => m.TripId == 1 && m.UserId == 1))
        {
            context.TripMembers.Add(new TripMember { TripId = 1, UserId = 1, Role = "Admin" });
        }
        if (!context.TripMembers.Any(m => m.TripId == 1 && m.UserId == 2))
        {
            context.TripMembers.Add(new TripMember { TripId = 1, UserId = 2, Role = "Editor" });
        }
        context.SaveChanges();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error al aplicar migraciones automáticas.");
    }
}

app.UseCors("AllowAll");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// app.UseHttpsRedirection();

app.UseAuthentication(); // Autenticación ANTES de Autorización
app.UseAuthorization();

app.MapControllers();
app.MapHub<Viatix.API.Hubs.NotificationHub>("/notificationHub");

app.Run();

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using TokenyRefresh.Utils;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configuración de CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy
            .WithOrigins("https://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()); // ⚠️ necesario para cookies
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Inicialización SQLite
SQLitePCL.Batteries.Init();
builder.Services.AddSingleton<SqliteDbService>(new SqliteDbService("Data Source=tokens.db"));

// JWT Bearer: acepta token en header o cookie
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "https://localhost:7047",
            ValidAudience = "https://localhost:5173",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("TuSuperMegaSecretaClaveDe256bitsAqui*tr53ghpoyhgrhjhts5d3sd"))
        };

        // Permite leer token desde cookie si no viene en header
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) && context.Request.Cookies.ContainsKey("accessToken"))
                {
                    context.Token = context.Request.Cookies["accessToken"];
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Middleware
app.UseCors("AllowFrontend");

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseAuthentication(); // debe ir antes de UseAuthorization
app.UseAuthorization();

app.MapControllers();

app.Run();

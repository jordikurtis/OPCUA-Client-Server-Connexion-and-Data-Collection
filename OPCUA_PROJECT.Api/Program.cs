using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using OPCUA_PROJECT.Api.Repositories;
using OPCUA_PROJECT.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// partie ajouter -- ici pour MachineGroupe , PlcConfig , MonitoredVariables , Measurements , Machine
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

const string JwtSecret = "Cp1zW-HMbiEKTdWEtlPlEpYaW7hzTC-_tf0WZmHFHhyitcAMIGKadGPk6P3R3xVa";
const string JwtIssuer = "OPCUA_PROJECT.Api";

builder.Services.AddSingleton<IMachineGroupRepository>(new MachineGroupRepository(connectionString!));
builder.Services.AddSingleton<IPlcConfigRepository>(new PlcConfigRepository(connectionString!));
builder.Services.AddSingleton<IMonitoredVariableRepository>(new MonitoredVariableRepository(connectionString!));
builder.Services.AddSingleton<IMeasurementRepository>(new MeasurementRepository(connectionString!));

builder.Services.AddScoped<IMachineGroupService, MachineGroupService>();
builder.Services.AddScoped<IMonitoredVariableService, MonitoredVariableService>();
builder.Services.AddScoped<IMeasurementService, MeasurementService>();
builder.Services.AddScoped<IPlcConfigService, PlcConfigService>();

builder.Services.AddSingleton<IMachineStatusRepository>(new MachineStatusRepository(connectionString!));
builder.Services.AddScoped<IMachineStatusService, MachineStatusService>();

builder.Services.AddSingleton<IFaultEventRepository>(new FaultEventRepository(connectionString!));

// User repository should be registered before services that depend on it (clarity; order not strictly required)
builder.Services.AddSingleton<IUserRepository>(new UserRepository(connectionString!));

// Fault event service depends on IFaultEventRepository and IUserRepository
builder.Services.AddScoped<IFaultEventService, FaultEventService>();

builder.Services.AddScoped<IAuthService>(sp => new AuthService(sp.GetRequiredService<IUserRepository>(), JwtSecret, JwtIssuer));
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = JwtIssuer,
            ValidateAudience = true,
            ValidAudience = JwtIssuer,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSecret)),
        };
    });

builder.Services.AddAuthorization();

// CORS für Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("ReactPolicy"); // nur definierte Policy verwenden
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

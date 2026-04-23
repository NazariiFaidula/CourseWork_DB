using ADO.Models;
using ADO.Repositories;
using ASP.JWT;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
string envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envPath))
{
	foreach (var line in File.ReadAllLines(envPath))
	{
		string[] parts = line.Split('=', 2);
		Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
	}
}

string? dbHost = Environment.GetEnvironmentVariable("DB_HOST");
string? dbName = Environment.GetEnvironmentVariable("DB_NAME");
string? dbUser = Environment.GetEnvironmentVariable("DB_USER");
string? dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");

NpgsqlDataSourceBuilder dataSourceBuilder = new NpgsqlDataSourceBuilder($"Host={dbHost};Database={dbName};Username={dbUser};Password={dbPassword}");

dataSourceBuilder.MapEnum<AccountType>("account_type_enum");
dataSourceBuilder.MapEnum<CardType>("card_type_enum");
dataSourceBuilder.MapEnum<GoalType>("goal_type_enum");
dataSourceBuilder.MapEnum<LeagueType>("league_type_enum");
dataSourceBuilder.MapEnum<MatchPlayerType>("match_player_type_enum");
dataSourceBuilder.MapEnum<MatchPosition>("match_position_enum");
dataSourceBuilder.MapEnum<MatchStatus>("match_status_enum");
dataSourceBuilder.MapEnum<ADO.Models.MatchType>("match_type_enum");
dataSourceBuilder.MapEnum<PlayerPosition>("position_enum");

NpgsqlDataSource dataSource = dataSourceBuilder.Build();
builder.Services.AddDbContext<PostgresContext>(options => options.UseNpgsql(dataSource));

builder.Services.AddScoped<AccountsRepository>();

JWTManager.InitializeEnvironmentFile();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = false,
			ValidateAudience = false,
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JWTManager.JWT_ISSUER_KEY))
		};
	});

builder.Services.AddAuthorization();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

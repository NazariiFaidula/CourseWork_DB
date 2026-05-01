using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Security.Claims;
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
dataSourceBuilder.MapEnum<SquadPlayerStatus>("squad_player_status_enum");
dataSourceBuilder.MapEnum<ADO.Models.MatchType>("match_type_enum");
dataSourceBuilder.MapEnum<PlayerPosition>("position_enum");

NpgsqlDataSource dataSource = dataSourceBuilder.Build();
builder.Services.AddDbContext<PostgresContext>(options => options.UseNpgsql(dataSource));

builder.Services.AddScoped<AccountsRepository>();
builder.Services.AddScoped<MatchesRepository>();
builder.Services.AddScoped<PlayersRepository>();
builder.Services.AddScoped<ClubsRepository>();
builder.Services.AddScoped<LeaguesRepository>();
builder.Services.AddScoped<SearchRepository>();
builder.Services.AddScoped<CoachesRepository>();
builder.Services.AddScoped<StadiumsRepository>();
builder.Services.AddScoped<GeneratorRepository>();
builder.Services.AddScoped<SquadsRepository>();
builder.Services.AddScoped<PlayerStatisticsRepository>();
builder.Services.AddScoped<EventsRepository>();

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
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JWTManager.JWT_ISSUER_KEY)),
			RoleClaimType = ClaimTypes.Role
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

app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

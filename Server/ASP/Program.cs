using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

string envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envPath))
{
	foreach (var line in File.ReadAllLines(envPath))
	{
		string[] parts = line.Split('=', 2);
		if (parts.Length == 2)
		{
			Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
		}
	}
}

string? dbHost = Environment.GetEnvironmentVariable("DB_HOST");
string? dbName = Environment.GetEnvironmentVariable("DB_NAME");
string? dbUser = Environment.GetEnvironmentVariable("DB_USER");
string? dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");

NpgsqlDataSourceBuilder dataSourceBuilder = new NpgsqlDataSourceBuilder($"Host={dbHost};Database={dbName};Username={dbUser};Password={dbPassword}");

dataSourceBuilder.MapEnum<AccountType>("account_type");
dataSourceBuilder.MapEnum<CardType>("card_type");
dataSourceBuilder.MapEnum<GoalType>("goal_type");
dataSourceBuilder.MapEnum<MatchPlayerType>("match_player_type");
dataSourceBuilder.MapEnum<MatchPosition>("match_position");
dataSourceBuilder.MapEnum<MatchStatus>("match_status");
dataSourceBuilder.MapEnum<PlayerPosition>("player_position");
dataSourceBuilder.MapEnum<SquadPlayerStatus>("squad_player_status");
dataSourceBuilder.MapEnum<TransferWindowStatus>("transfer_window_status");
dataSourceBuilder.MapEnum<TransferAuctionStatus>("transfer_auction_status");

NpgsqlDataSource dataSource = dataSourceBuilder.Build();
builder.Services.AddDbContext<PostgresContext>(options => options.UseNpgsql(dataSource));

builder.Services.AddScoped<AccountsRepository>();
builder.Services.AddScoped<CoachesRepository>();
builder.Services.AddScoped<StadiumsRepository>();
builder.Services.AddScoped<RefereesRepository>();
builder.Services.AddScoped<ClubsRepository>();
builder.Services.AddScoped<PlayersRepository>();
builder.Services.AddScoped<LeaguesRepository>();
builder.Services.AddScoped<LeagueClubsRepository>();
builder.Services.AddScoped<StandingsRepository>();
builder.Services.AddScoped<MatchesRepository>();
builder.Services.AddScoped<MatchStatusHistoriesRepository>();
builder.Services.AddScoped<SquadsRepository>();
builder.Services.AddScoped<SquadPlayerStatusHistoriesRepository>();
builder.Services.AddScoped<GoalsRepository>();
builder.Services.AddScoped<CardsRepository>();
builder.Services.AddScoped<SubstitutionsRepository>();
builder.Services.AddScoped<PlayerStatisticsRepository>();
builder.Services.AddScoped<SearchRepository>();
builder.Services.AddScoped<TransferWindowsRepository>();
builder.Services.AddScoped<TransferAuctionsRepository>();
builder.Services.AddScoped<TransferAuctionStatusHistoriesRepository>();
builder.Services.AddScoped<TransferBidsRepository>();
builder.Services.AddScoped<TransferHistoriesRepository>();
builder.Services.AddScoped<GeneratorRepository>();
builder.Services.AddScoped<DomainHelper>();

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

builder.Services.AddControllers()
	.ConfigureApiBehaviorOptions(options =>
	{
		options.InvalidModelStateResponseFactory = _ =>
			new BadRequestObjectResult(new
			{
				message = "Передано некоректні або неповні дані запиту"
			});
	});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
	errorApp.Run(async context =>
	{
		context.Response.StatusCode = StatusCodes.Status500InternalServerError;
		context.Response.ContentType = "application/json; charset=utf-8";
		await context.Response.WriteAsJsonAsync(new
		{
			message = "Внутрішня помилка сервера. Спробуйте пізніше."
		});
	});
});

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

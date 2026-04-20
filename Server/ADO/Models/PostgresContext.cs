using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ADO.Models;

public partial class PostgresContext : DbContext
{
    public PostgresContext()
    {
    }

    public PostgresContext(DbContextOptions<PostgresContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<Card> Cards { get; set; }

    public virtual DbSet<Club> Clubs { get; set; }

    public virtual DbSet<Coach> Coaches { get; set; }

    public virtual DbSet<Goal> Goals { get; set; }

    public virtual DbSet<League> Leagues { get; set; }

    public virtual DbSet<Match> Matches { get; set; }

    public virtual DbSet<Player> Players { get; set; }

    public virtual DbSet<SquadPlayer> Squadplayers { get; set; }

    public virtual DbSet<Stadium> Stadiums { get; set; }

    public virtual DbSet<Standing> Standings { get; set; }

    public virtual DbSet<Substitution> Substitutions { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
	{
		if (!optionsBuilder.IsConfigured)
		{
			string envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
			if (File.Exists(envPath))
			{
				foreach (var line in File.ReadAllLines(envPath))
				{
					string[] parts = line.Split('=', 2);
					Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
				}
			}

			string dbHost = Environment.GetEnvironmentVariable("DB_HOST");
			string dbName = Environment.GetEnvironmentVariable("DB_NAME");
			string dbUser = Environment.GetEnvironmentVariable("DB_USER");
			string dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");

			var dataSourceBuilder = new NpgsqlDataSourceBuilder($"Host={dbHost};Database={dbName};Username={dbUser};Password={dbPassword}");

			dataSourceBuilder.MapEnum<AccountType>();
			dataSourceBuilder.MapEnum<CardType>();
			dataSourceBuilder.MapEnum<GoalType>();
			dataSourceBuilder.MapEnum<LeagueType>();
			dataSourceBuilder.MapEnum<MatchPlayerType>();
			dataSourceBuilder.MapEnum<MatchPosition>();
			dataSourceBuilder.MapEnum<MatchStatus>();
			dataSourceBuilder.MapEnum<MatchType>();
			dataSourceBuilder.MapEnum<PlayerPosition>();

			var dataSource = dataSourceBuilder.Build();

			optionsBuilder.UseNpgsql(dataSource);
		}
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.HasPostgresEnum<AccountType>("account_type_enum");
		modelBuilder.HasPostgresEnum<CardType>("card_type_enum");
		modelBuilder.HasPostgresEnum<GoalType>("goal_type_enum");
		modelBuilder.HasPostgresEnum<LeagueType>("league_type_enum");
		modelBuilder.HasPostgresEnum<MatchPlayerType>("match_player_type_enum");
		modelBuilder.HasPostgresEnum<MatchPosition>("match_position_enum");
		modelBuilder.HasPostgresEnum<MatchStatus>("match_status_enum");
		modelBuilder.HasPostgresEnum<MatchType>("match_type_enum");
		modelBuilder.HasPostgresEnum<PlayerPosition>("position_enum");

		modelBuilder.Entity<Account>(entity =>
		{
			entity.HasKey(e => e.AccountId).HasName("accounts_pkey");
			entity.ToTable("accounts");
			entity.HasIndex(e => e.Email, "accounts_email_key").IsUnique();

			entity.Property(e => e.AccountId).UseIdentityAlwaysColumn().HasColumnName("account_id");
			entity.Property(e => e.Email).HasColumnName("email");
			entity.Property(e => e.Password).HasColumnName("password");
			entity.Property(e => e.AccountType).HasColumnName("account_type").HasColumnType("account_type_enum");
		});

		modelBuilder.Entity<Card>(entity =>
		{
			entity.HasKey(e => e.CardId).HasName("cards_pkey");
			entity.ToTable("cards");

			entity.Property(e => e.CardId).UseIdentityAlwaysColumn().HasColumnName("card_id");
			entity.Property(e => e.AddedMinute).HasColumnName("added_minute");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.Minute).HasColumnName("minute");
			entity.Property(e => e.Reason).HasColumnName("reason");
			entity.Property(e => e.ReceiverSquadPlayerId).HasColumnName("receiver_squad_player_id");
			entity.Property(e => e.CardType).HasColumnName("card_type").HasColumnType("card_type_enum");

			entity.HasOne(d => d.Match).WithMany(p => p.Cards)
				.HasForeignKey(d => d.MatchId)
				.HasConstraintName("cards_match_id_fkey");

			entity.HasOne(d => d.ReceiverSquadPlayer).WithMany(p => p.Cards)
				.HasForeignKey(d => d.ReceiverSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict)
				.HasConstraintName("cards_receiver_squad_player_id_fkey");
		});

		modelBuilder.Entity<Club>(entity =>
		{
			entity.HasKey(e => e.ClubId).HasName("clubs_pkey");
			entity.ToTable("clubs");
			entity.HasIndex(e => e.CoachId, "clubs_coach_id_key").IsUnique();
			entity.HasIndex(e => e.Name, "clubs_name_key").IsUnique();

			entity.Property(e => e.ClubId).UseIdentityAlwaysColumn().HasColumnName("club_id");
			entity.Property(e => e.CoachId).HasColumnName("coach_id");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
			entity.Property(e => e.LogoPhoto).HasColumnName("logo_photo");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.StadiumId).HasColumnName("stadium_id");

			entity.HasOne(d => d.Coach).WithOne(p => p.Club)
				.HasForeignKey<Club>(d => d.CoachId)
				.OnDelete(DeleteBehavior.Restrict)
				.HasConstraintName("clubs_coach_id_fkey");

			entity.HasOne(d => d.Stadium).WithMany().HasForeignKey(d => d.StadiumId)
				.OnDelete(DeleteBehavior.Restrict)
				.HasConstraintName("clubs_stadium_id_fkey");
		});

		modelBuilder.Entity<Coach>(entity =>
		{
			entity.HasKey(e => e.CoachId).HasName("coaches_pkey");
			entity.ToTable("coaches");
			entity.HasIndex(e => e.AccountId, "coaches_account_id_key").IsUnique();

			entity.Property(e => e.CoachId).UseIdentityAlwaysColumn().HasColumnName("coach_id");
			entity.Property(e => e.AccountId).HasColumnName("account_id");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
			entity.Property(e => e.Name).HasColumnName("name");

			entity.HasOne(d => d.Account).WithOne().HasForeignKey<Coach>(d => d.AccountId)
				.OnDelete(DeleteBehavior.SetNull)
				.HasConstraintName("coaches_account_id_fkey");
		});

		modelBuilder.Entity<Goal>(entity =>
		{
			entity.HasKey(e => e.GoalId).HasName("goals_pkey");
			entity.ToTable("goals");

			entity.Property(e => e.GoalId).UseIdentityAlwaysColumn().HasColumnName("goal_id");
			entity.Property(e => e.AddedMinute).HasColumnName("added_minute");
			entity.Property(e => e.AssisterSquadPlayerId).HasColumnName("assister_squad_player_id");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.Minute).HasColumnName("minute");
			entity.Property(e => e.ScorerSquadPlayerId).HasColumnName("scorer_squad_player_id");
			entity.Property(e => e.GoalType).HasColumnName("goal_type").HasColumnType("goal_type_enum");

			entity.HasOne(d => d.AssisterSquadPlayer).WithMany(p => p.Assists)
				.HasForeignKey(d => d.AssisterSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict)
				.HasConstraintName("goals_assister_squad_player_id_fkey");

			entity.HasOne(d => d.Match).WithMany(p => p.Goals)
				.HasForeignKey(d => d.MatchId)
				.HasConstraintName("goals_match_id_fkey");

			entity.HasOne(d => d.ScorerSquadPlayer).WithMany(p => p.Goals)
				.HasForeignKey(d => d.ScorerSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict)
				.HasConstraintName("goals_scorer_squad_player_id_fkey");
		});

		modelBuilder.Entity<League>(entity =>
		{
			entity.HasKey(e => e.LeagueId).HasName("leagues_pkey");
			entity.ToTable("leagues");

			entity.Property(e => e.LeagueId).UseIdentityAlwaysColumn().HasColumnName("league_id");
			entity.Property(e => e.DateEnd).HasColumnName("date_end");
			entity.Property(e => e.DateStart).HasColumnName("date_start");
			entity.Property(e => e.LogoPhoto).HasColumnName("logo_photo");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.WinnerClubId).HasColumnName("winner_club_id");
			entity.Property(e => e.LeagueType).HasColumnName("league_type").HasColumnType("league_type_enum");

			entity.HasOne(d => d.WinnerClub).WithMany()
				.HasForeignKey(d => d.WinnerClubId)
				.OnDelete(DeleteBehavior.Restrict)
				.HasConstraintName("leagues_winner_club_id_fkey");
		});

		modelBuilder.Entity<Match>(entity =>
		{
			entity.HasKey(e => e.MatchId).HasName("matches_pkey");
			entity.ToTable("matches");

			entity.Property(e => e.MatchId).UseIdentityAlwaysColumn().HasColumnName("match_id");
			entity.Property(e => e.AwayClubId).HasColumnName("away_club_id");
			entity.Property(e => e.AwayCoachId).HasColumnName("away_coach_id");
			entity.Property(e => e.AwayGoalsCount).HasColumnName("away_goals_count");
			entity.Property(e => e.BreakStart).HasColumnName("break_start");
			entity.Property(e => e.HomeClubId).HasColumnName("home_club_id");
			entity.Property(e => e.HomeCoachId).HasColumnName("home_coach_id");
			entity.Property(e => e.HomeGoalsCount).HasColumnName("home_goals_count");
			entity.Property(e => e.LeagueId).HasColumnName("league_id");
			entity.Property(e => e.RefereeFullName).HasColumnName("referee_full_name");
			entity.Property(e => e.Round).HasColumnName("round");
			entity.Property(e => e.StadiumId).HasColumnName("stadium_id");
			entity.Property(e => e.StartDate).HasColumnName("start_date");
			entity.Property(e => e.TimeNumber).HasColumnName("time_number");
			entity.Property(e => e.MatchType).HasColumnName("match_type").HasColumnType("match_type_enum");
			entity.Property(e => e.MatchStatus).HasColumnName("match_status").HasColumnType("match_status_enum");

			entity.HasOne(d => d.AwayClub).WithMany()
				.HasForeignKey(d => d.AwayClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.AwayCoach).WithMany()
				.HasForeignKey(d => d.AwayCoachId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.HomeClub).WithMany()
				.HasForeignKey(d => d.HomeClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.HomeCoach).WithMany()
				.HasForeignKey(d => d.HomeCoachId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.League).WithMany(p => p.Matches)
				.HasForeignKey(d => d.LeagueId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.Stadium).WithMany().HasForeignKey(d => d.StadiumId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<Player>(entity =>
		{
			entity.HasKey(e => e.PlayerId).HasName("players_pkey");
			entity.ToTable("players");

			entity.Property(e => e.PlayerId).UseIdentityAlwaysColumn().HasColumnName("player_id");
			entity.Property(e => e.BirthDate).HasColumnName("birth_date");
			entity.Property(e => e.ClubId).HasColumnName("club_id");
			entity.Property(e => e.ContractEndDate).HasColumnName("contract_end_date");
			entity.Property(e => e.Cost).HasColumnName("cost");
			entity.Property(e => e.Country).HasColumnName("country");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
			entity.Property(e => e.FullName).HasColumnName("full_name");
			entity.Property(e => e.Photo).HasColumnName("photo");
			entity.Property(e => e.ShirtName).HasColumnName("shirt_name");
			entity.Property(e => e.Position).HasColumnName("position").HasColumnType("position_enum");

			entity.HasOne(d => d.Club).WithMany(p => p.Players)
				.HasForeignKey(d => d.ClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<SquadPlayer>(entity =>
		{
			entity.HasKey(e => e.SquadPlayerId).HasName("squadplayers_pkey");
			entity.ToTable("squadplayers");
			entity.HasIndex(e => new { e.MatchId, e.ClubId, e.ShirtNumber }, "squadplayers_match_id_club_id_shirt_number_key").IsUnique();

			entity.Property(e => e.SquadPlayerId).UseIdentityAlwaysColumn().HasColumnName("squad_player_id");
			entity.Property(e => e.ClubId).HasColumnName("club_id");
			entity.Property(e => e.IsCaptain).HasColumnName("is_captain");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.PlayerId).HasColumnName("player_id");
			entity.Property(e => e.ShirtNumber).HasColumnName("shirt_number");
			entity.Property(e => e.MatchPosition).HasColumnName("match_position").HasColumnType("match_position_enum");
			entity.Property(e => e.MatchPlayerType).HasColumnName("match_player_type").HasColumnType("match_player_type_enum");

			entity.HasOne(d => d.Club).WithMany().HasForeignKey(d => d.ClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.Match).WithMany(p => p.SquadPlayers)
				.HasForeignKey(d => d.MatchId);

			entity.HasOne(d => d.Player).WithMany().HasForeignKey(d => d.PlayerId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<Stadium>(entity =>
		{
			entity.HasKey(e => e.StadiumId).HasName("stadiums_pkey");
			entity.ToTable("stadiums");

			entity.Property(e => e.StadiumId).UseIdentityAlwaysColumn().HasColumnName("stadium_id");
			entity.Property(e => e.Capacity).HasColumnName("capacity");
			entity.Property(e => e.City).HasColumnName("city");
			entity.Property(e => e.Country).HasColumnName("country");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
			entity.Property(e => e.Name).HasColumnName("name");
		});

		modelBuilder.Entity<Standing>(entity =>
		{
			entity.HasKey(e => new { e.LeagueId, e.ClubId }).HasName("standings_pkey");
			entity.ToTable("standings");

			entity.Property(e => e.LeagueId).HasColumnName("league_id");
			entity.Property(e => e.ClubId).HasColumnName("club_id");
			entity.Property(e => e.Draws).HasColumnName("draws");
			entity.Property(e => e.GoalsConceded).HasColumnName("goals_conceded");
			entity.Property(e => e.GoalsScored).HasColumnName("goals_scored");
			entity.Property(e => e.Loses).HasColumnName("loses");
			entity.Property(e => e.Wins).HasColumnName("wins");

			entity.HasOne(d => d.Club).WithMany().HasForeignKey(d => d.ClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.League).WithMany(p => p.Standings)
				.HasForeignKey(d => d.LeagueId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<Substitution>(entity =>
		{
			entity.HasKey(e => e.SubstitutionId).HasName("substitutions_pkey");
			entity.ToTable("substitutions");

			entity.Property(e => e.SubstitutionId).UseIdentityAlwaysColumn().HasColumnName("substitution_id");
			entity.Property(e => e.AddedMinute).HasColumnName("added_minute");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.Minute).HasColumnName("minute");
			entity.Property(e => e.SubbedOffSquadPlayerId).HasColumnName("subbed_off_squad_player_id");
			entity.Property(e => e.SubbedOnSquadPlayerId).HasColumnName("subbed_on_squad_player_id");

			entity.HasOne(d => d.Match).WithMany(p => p.Substitutions)
				.HasForeignKey(d => d.MatchId);

			entity.HasOne(d => d.SubbedOffSquadPlayer).WithMany(p => p.SubstitutionsOff)
				.HasForeignKey(d => d.SubbedOffSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.SubbedOnSquadPlayer).WithMany(p => p.SubstitutionsOn)
				.HasForeignKey(d => d.SubbedOnSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		OnModelCreatingPartial(modelBuilder);
	}

	partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

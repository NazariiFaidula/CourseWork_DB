using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Collections.Generic;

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

	public virtual DbSet<FieldPlayerStatistic> FieldPlayerStatistics { get; set; }

	public virtual DbSet<Goal> Goals { get; set; }

	public virtual DbSet<GoalkeeperStatistic> GoalkeeperStatistics { get; set; }

	public virtual DbSet<League> Leagues { get; set; }

	public virtual DbSet<MainEntity> MainEntities { get; set; }

	public virtual DbSet<Match> Matches { get; set; }

	public virtual DbSet<Player> Players { get; set; }

	public virtual DbSet<SquadPlayer> SquadPlayers { get; set; }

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

			string? dbHost = Environment.GetEnvironmentVariable("DB_HOST");
			string? dbName = Environment.GetEnvironmentVariable("DB_NAME");
			string? dbUser = Environment.GetEnvironmentVariable("DB_USER");
			string? dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");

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
			dataSourceBuilder.MapEnum<SquadPlayerStatus>();

			var dataSource = dataSourceBuilder.Build();

			optionsBuilder.UseNpgsql(dataSource);
		}
	}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
		modelBuilder.HasPostgresExtension("pg_trgm");

		modelBuilder.HasPostgresEnum<AccountType>("account_type_enum");
		modelBuilder.HasPostgresEnum<CardType>("card_type_enum");
		modelBuilder.HasPostgresEnum<GoalType>("goal_type_enum");
		modelBuilder.HasPostgresEnum<LeagueType>("league_type_enum");
		modelBuilder.HasPostgresEnum<MatchPlayerType>("match_player_type_enum");
		modelBuilder.HasPostgresEnum<MatchPosition>("match_position_enum");
		modelBuilder.HasPostgresEnum<MatchStatus>("match_status_enum");
		modelBuilder.HasPostgresEnum<MatchType>("match_type_enum");
		modelBuilder.HasPostgresEnum<PlayerPosition>("position_enum");
		modelBuilder.HasPostgresEnum<SquadPlayerStatus>("squad_player_status_enum");

		modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.AccountId).HasName("accounts_pkey");

            entity.ToTable("accounts");

            entity.HasIndex(e => e.Email, "accounts_email_key").IsUnique();

            entity.HasIndex(e => new { e.Email, e.Password }, "idx_accounts_email_lower");

            entity.Property(e => e.AccountId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("account_id");
            entity.Property(e => e.Email).HasColumnName("email");
            entity.Property(e => e.Password).HasColumnName("password");
			entity.Property(e => e.AccountType).HasColumnName("account_type");
		});

        modelBuilder.Entity<Card>(entity =>
        {
            entity.HasKey(e => e.CardId).HasName("cards_pkey");

            entity.ToTable("cards");

            entity.HasIndex(e => e.MatchId, "idx_cards_match_id");

            entity.HasIndex(e => e.ReceiverSquadPlayerId, "idx_cards_receiver_id");

            entity.Property(e => e.CardId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("card_id");
            entity.Property(e => e.AddedMinute).HasColumnName("added_minute");
            entity.Property(e => e.MatchId).HasColumnName("match_id");
            entity.Property(e => e.Minute).HasColumnName("minute");
            entity.Property(e => e.Reason).HasColumnName("reason");
            entity.Property(e => e.ReceiverSquadPlayerId).HasColumnName("receiver_squad_player_id");
			entity.Property(e => e.CardType).HasColumnName("card_type");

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

            entity.HasIndex(e => e.CoachId, "idx_clubs_coach_id");

            entity.HasIndex(e => e.Name, "idx_clubs_name_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" });

            entity.HasIndex(e => e.Name, "idx_clubs_name_unique_active")
                .IsUnique()
                .HasFilter("(deleted_at IS NULL)");

            entity.HasIndex(e => e.StadiumId, "idx_clubs_stadium_id");

            entity.Property(e => e.ClubId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("club_id");
            entity.Property(e => e.CoachId).HasColumnName("coach_id");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.LogoPhoto).HasColumnName("logo_photo");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.StadiumId).HasColumnName("stadium_id");

            entity.HasOne(d => d.Coach).WithOne(p => p.Club)
                .HasForeignKey<Club>(d => d.CoachId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("clubs_coach_id_fkey");

            entity.HasOne(d => d.Stadium).WithMany()
                .HasForeignKey(d => d.StadiumId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("clubs_stadium_id_fkey");
        });

        modelBuilder.Entity<Coach>(entity =>
        {
            entity.HasKey(e => e.CoachId).HasName("coaches_pkey");

            entity.ToTable("coaches");

            entity.HasIndex(e => e.AccountId, "coaches_account_id_key").IsUnique();

            entity.HasIndex(e => e.AccountId, "idx_coaches_account_id");

            entity.Property(e => e.CoachId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("coach_id");
            entity.Property(e => e.AccountId).HasColumnName("account_id");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.Name).HasColumnName("name");
			entity.HasIndex(e => e.Name, "idx_coaches_name_trgm")
				.HasMethod("gin")
				.HasOperators(new[] { "gin_trgm_ops" });

			entity.HasOne(d => d.Account).WithOne()
                .HasForeignKey<Coach>(d => d.AccountId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("coaches_account_id_fkey");
        });

        modelBuilder.Entity<FieldPlayerStatistic>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("fieldplayerstatistics");

            entity.Property(e => e.Assists).HasColumnName("assists");
            entity.Property(e => e.CurrentClubId).HasColumnName("current_club_id");
            entity.Property(e => e.FullName).HasColumnName("full_name");
            entity.Property(e => e.Goals).HasColumnName("goals");
            entity.Property(e => e.MatchClubId).HasColumnName("match_club_id");
            entity.Property(e => e.MatchId).HasColumnName("match_id");
            entity.Property(e => e.MinutesInMatch).HasColumnName("minutes_in_match");
            entity.Property(e => e.PlayerId).HasColumnName("player_id");
            entity.Property(e => e.RedCards).HasColumnName("red_cards");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.WasSubbedOff).HasColumnName("was_subbed_off");
            entity.Property(e => e.YellowCards).HasColumnName("yellow_cards");
        });

        modelBuilder.Entity<Goal>(entity =>
        {
            entity.HasKey(e => e.GoalId).HasName("goals_pkey");

            entity.ToTable("goals");

            entity.HasIndex(e => e.AssisterSquadPlayerId, "idx_goals_assister_id");

            entity.HasIndex(e => e.MatchId, "idx_goals_match_id");

            entity.HasIndex(e => e.ScorerSquadPlayerId, "idx_goals_scorer_id");

            entity.Property(e => e.GoalId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("goal_id");
            entity.Property(e => e.AddedMinute).HasColumnName("added_minute");
            entity.Property(e => e.AssisterSquadPlayerId).HasColumnName("assister_squad_player_id");
            entity.Property(e => e.MatchId).HasColumnName("match_id");
            entity.Property(e => e.Minute).HasColumnName("minute");
            entity.Property(e => e.ScorerSquadPlayerId).HasColumnName("scorer_squad_player_id");
			entity.Property(e => e.GoalType).HasColumnName("goal_type");

			entity.HasOne(d => d.AssisterPlayer).WithMany(p => p.Assists)
                .HasForeignKey(d => d.AssisterSquadPlayerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("goals_assister_squad_player_id_fkey");

            entity.HasOne(d => d.Match).WithMany(p => p.Goals)
                .HasForeignKey(d => d.MatchId)
                .HasConstraintName("goals_match_id_fkey");

            entity.HasOne(d => d.ScorerPlayer).WithMany(p => p.Goals)
                .HasForeignKey(d => d.ScorerSquadPlayerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("goals_scorer_squad_player_id_fkey");
        });

        modelBuilder.Entity<GoalkeeperStatistic>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("goalkeeperstatistics");

            entity.Property(e => e.CurrentClubId).HasColumnName("current_club_id");
            entity.Property(e => e.FullName).HasColumnName("full_name");
            entity.Property(e => e.GoalsConceded).HasColumnName("goals_conceded");
            entity.Property(e => e.IsCleanSheet).HasColumnName("is_clean_sheet");
            entity.Property(e => e.MatchClubId).HasColumnName("match_club_id");
            entity.Property(e => e.MatchId).HasColumnName("match_id");
            entity.Property(e => e.MinutesPlayed).HasColumnName("minutes_played");
            entity.Property(e => e.PlayerId).HasColumnName("player_id");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.WasSubbedOff).HasColumnName("was_subbed_off");
        });

        modelBuilder.Entity<League>(entity =>
        {
            entity.HasKey(e => e.LeagueId).HasName("leagues_pkey");

            entity.ToTable("leagues");

            entity.HasIndex(e => e.Name, "idx_leagues_name_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" });

            entity.HasIndex(e => e.WinnerClubId, "idx_leagues_winner_club_id");

            entity.HasIndex(e => e.LogoPhoto, "leagues_logo_photo_key").IsUnique();

            entity.HasIndex(e => new { e.Name, e.DateStart, e.DateEnd }, "leagues_name_date_start_date_end_key").IsUnique();

            entity.Property(e => e.LeagueId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("league_id");
            entity.Property(e => e.DateEnd).HasColumnName("date_end");
            entity.Property(e => e.DateStart).HasColumnName("date_start");
            entity.Property(e => e.LogoPhoto).HasColumnName("logo_photo");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.WinnerClubId).HasColumnName("winner_club_id");
			entity.Property(e => e.LeagueType).HasColumnName("league_type");

			entity.HasOne(d => d.WinnerClub).WithMany()
                .HasForeignKey(d => d.WinnerClubId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("leagues_winner_club_id_fkey");
        });

        modelBuilder.Entity<MainEntity>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("mainentities");

            entity.Property(e => e.EntityId).HasColumnName("entity_id");
            entity.Property(e => e.EntityName).HasColumnName("entity_name");
            entity.Property(e => e.Photo).HasColumnName("photo");
            entity.Property(e => e.Type).HasColumnName("type");
        });

        modelBuilder.Entity<Match>(entity =>
        {
            entity.HasKey(e => e.MatchId).HasName("matches_pkey");

            entity.ToTable("matches");

            entity.HasIndex(e => e.AwayClubId, "idx_matches_away_club_id");

            entity.HasIndex(e => e.AwayCoachId, "idx_matches_away_coach_id");

            entity.HasIndex(e => e.HomeClubId, "idx_matches_home_club_id");

            entity.HasIndex(e => e.HomeCoachId, "idx_matches_home_coach_id");

            entity.HasIndex(e => e.LeagueId, "idx_matches_league_id");

            entity.HasIndex(e => e.StadiumId, "idx_matches_stadium_id");

            entity.Property(e => e.MatchId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("match_id");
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
			entity.Property(e => e.MatchStatus).HasColumnName("match_status");
			entity.Property(e => e.MatchType).HasColumnName("match_type");

			entity.HasOne(d => d.AwayClub).WithMany()
                .HasForeignKey(d => d.AwayClubId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("matches_away_club_id_fkey");

            entity.HasOne(d => d.AwayCoach).WithMany()
                .HasForeignKey(d => d.AwayCoachId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("matches_away_coach_id_fkey");

            entity.HasOne(d => d.HomeClub).WithMany()
                .HasForeignKey(d => d.HomeClubId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("matches_home_club_id_fkey");

            entity.HasOne(d => d.HomeCoach).WithMany()
                .HasForeignKey(d => d.HomeCoachId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("matches_home_coach_id_fkey");

            entity.HasOne(d => d.League).WithMany(p => p.Matches)
                .HasForeignKey(d => d.LeagueId)
                .HasConstraintName("matches_league_id_fkey");

            entity.HasOne(d => d.Stadium).WithMany()
                .HasForeignKey(d => d.StadiumId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("matches_stadium_id_fkey");
        });

        modelBuilder.Entity<Player>(entity =>
        {
            entity.HasKey(e => e.PlayerId).HasName("players_pkey");

            entity.ToTable("players");

            entity.HasIndex(e => e.ClubId, "idx_players_club_id");

            entity.HasIndex(e => e.FullName, "idx_players_full_name_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" });

            entity.HasIndex(e => e.Photo, "players_photo_key").IsUnique();

            entity.Property(e => e.PlayerId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("player_id");
            entity.Property(e => e.BirthDate).HasColumnName("birth_date");
            entity.Property(e => e.ClubId).HasColumnName("club_id");
            entity.Property(e => e.ContractEndDate).HasColumnName("contract_end_date");
            entity.Property(e => e.Cost).HasColumnName("cost");
            entity.Property(e => e.Country).HasColumnName("country");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.FullName).HasColumnName("full_name");
            entity.Property(e => e.Photo).HasColumnName("photo");
            entity.Property(e => e.ShirtName).HasColumnName("shirt_name");
			entity.Property(e => e.Position).HasColumnName("position");

			entity.HasOne(d => d.Club).WithMany(p => p.Players)
                .HasForeignKey(d => d.ClubId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("players_club_id_fkey");
        });

        modelBuilder.Entity<SquadPlayer>(entity =>
        {
            entity.HasKey(e => e.SquadPlayerId).HasName("squadplayers_pkey");

            entity.ToTable("squadplayers");

            entity.HasIndex(e => new { e.MatchId, e.ClubId }, "idx_one_captain_per_team")
                .IsUnique()
                .HasFilter("(is_captain = true)");

            entity.HasIndex(e => new { e.MatchId, e.ClubId }, "idx_one_main_goalkeeper_per_team")
                .IsUnique()
                .HasFilter("((match_position = 'ВРТ'::match_position_enum) AND (match_player_type = 'Стартовий'::match_player_type_enum))");

            entity.HasIndex(e => e.ClubId, "idx_squad_players_club_id");

            entity.HasIndex(e => e.MatchId, "idx_squad_players_match_id");

            entity.HasIndex(e => e.PlayerId, "idx_squad_players_player_id");

            entity.HasIndex(e => new { e.MatchId, e.ClubId, e.ShirtNumber }, "squadplayers_match_id_club_id_shirt_number_key").IsUnique();

            entity.HasIndex(e => new { e.PlayerId, e.MatchId }, "squadplayers_player_id_match_id_key").IsUnique();

            entity.Property(e => e.SquadPlayerId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("squad_player_id");
            entity.Property(e => e.ClubId).HasColumnName("club_id");
            entity.Property(e => e.PlayerStatus).HasColumnName("squad_player_status");
            entity.Property(e => e.IsCaptain).HasColumnName("is_captain");
            entity.Property(e => e.MatchId).HasColumnName("match_id");
            entity.Property(e => e.PlayerId).HasColumnName("player_id");
            entity.Property(e => e.ShirtNumber).HasColumnName("shirt_number");
			entity.Property(e => e.MatchPlayerType).HasColumnName("match_player_type");
			entity.Property(e => e.MatchPosition).HasColumnName("match_position");

			entity.HasOne(d => d.Club).WithMany()
                .HasForeignKey(d => d.ClubId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("squadplayers_club_id_fkey");

            entity.HasOne(d => d.Match).WithMany(p => p.SquadPlayers)
                .HasForeignKey(d => d.MatchId)
                .HasConstraintName("squadplayers_match_id_fkey");

            entity.HasOne(d => d.Player).WithMany()
                .HasForeignKey(d => d.PlayerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("squadplayers_player_id_fkey");
        });

        modelBuilder.Entity<Stadium>(entity =>
        {
            entity.HasKey(e => e.StadiumId).HasName("stadiums_pkey");

            entity.ToTable("stadiums");

            entity.HasIndex(e => new { e.Name, e.Country, e.City }, "idx_stadiums_name_unique_active")
                .IsUnique()
                .HasFilter("(deleted_at IS NULL)");

            entity.Property(e => e.StadiumId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("stadium_id");
            entity.Property(e => e.Capacity).HasColumnName("capacity");
            entity.Property(e => e.City).HasColumnName("city");
            entity.Property(e => e.Country).HasColumnName("country");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.Name).HasColumnName("name");
			entity.HasIndex(e => e.Name, "idx_stadiums_name_trgm")
				.HasMethod("gin")
				.HasOperators(new[] { "gin_trgm_ops" });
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

            entity.HasOne(d => d.Club).WithMany()
                .HasForeignKey(d => d.ClubId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("standings_club_id_fkey");

            entity.HasOne(d => d.League).WithMany(p => p.Standings)
                .HasForeignKey(d => d.LeagueId)
                .HasConstraintName("standings_league_id_fkey");
        });

        modelBuilder.Entity<Substitution>(entity =>
        {
            entity.HasKey(e => e.SubstitutionId).HasName("substitutions_pkey");

            entity.ToTable("substitutions");

            entity.HasIndex(e => e.SubbedOffSquadPlayerId, "idx_subs_off_player_id");

            entity.HasIndex(e => e.SubbedOnSquadPlayerId, "idx_subs_on_player_id");

            entity.HasIndex(e => e.MatchId, "idx_substitutions_match_id");

            entity.HasIndex(e => new { e.MatchId, e.SubbedOffSquadPlayerId }, "substitutions_match_id_subbed_off_squad_player_id_key").IsUnique();

            entity.HasIndex(e => new { e.MatchId, e.SubbedOnSquadPlayerId }, "substitutions_match_id_subbed_on_squad_player_id_key").IsUnique();

            entity.Property(e => e.SubstitutionId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("substitution_id");
            entity.Property(e => e.AddedMinute).HasColumnName("added_minute");
            entity.Property(e => e.MatchId).HasColumnName("match_id");
            entity.Property(e => e.Minute).HasColumnName("minute");
            entity.Property(e => e.SubbedOffSquadPlayerId).HasColumnName("subbed_off_squad_player_id");
            entity.Property(e => e.SubbedOnSquadPlayerId).HasColumnName("subbed_on_squad_player_id");

            entity.HasOne(d => d.Match).WithMany(p => p.Substitutions)
                .HasForeignKey(d => d.MatchId)
                .HasConstraintName("substitutions_match_id_fkey");

            entity.HasOne(d => d.SubbedOffSquadPlayer).WithMany(p => p.SubstitutionsOff)
                .HasForeignKey(d => d.SubbedOffSquadPlayerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("substitutions_subbed_off_squad_player_id_fkey");

            entity.HasOne(d => d.SubbedOnSquadPlayer).WithMany(p => p.SubstitutionsOn)
                .HasForeignKey(d => d.SubbedOnSquadPlayerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("substitutions_subbed_on_squad_player_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

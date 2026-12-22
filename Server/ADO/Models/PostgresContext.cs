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
	public virtual DbSet<LeagueClub> LeagueClubs { get; set; }
	public virtual DbSet<MainEntity> MainEntities { get; set; }
	public virtual DbSet<MainAdminEntity> MainAdminEntities { get; set; }
	public virtual DbSet<Match> Matches { get; set; }
	public virtual DbSet<MatchStatusHistory> MatchStatusHistories { get; set; }
	public virtual DbSet<Player> Players { get; set; }
	public virtual DbSet<Referee> Referees { get; set; }
	public virtual DbSet<SquadPlayer> SquadPlayers { get; set; }
	public virtual DbSet<SquadPlayerStatusHistory> SquadPlayerStatusHistories { get; set; }
	public virtual DbSet<Stadium> Stadiums { get; set; }
	public virtual DbSet<Standing> Standings { get; set; }
	public virtual DbSet<Substitution> Substitutions { get; set; }
	public virtual DbSet<TransferAuction> TransferAuctions { get; set; }
	public virtual DbSet<TransferAuctionStatusHistory> TransferAuctionStatusHistories { get; set; }
	public virtual DbSet<TransferBid> TransferBids { get; set; }
	public virtual DbSet<TransferHistory> TransferHistories { get; set; }
	public virtual DbSet<TransferWindow> TransferWindows { get; set; }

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

			var dataSourceBuilder = new NpgsqlDataSourceBuilder($"Host={dbHost};Database={dbName};Username={dbUser};Password={dbPassword}");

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

			var dataSource = dataSourceBuilder.Build();

			optionsBuilder.UseNpgsql(dataSource);
		}
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder
			.HasPostgresEnum<AccountType>("account_type")
			.HasPostgresEnum<CardType>("card_type")
			.HasPostgresEnum<GoalType>("goal_type")
			.HasPostgresEnum<MatchPlayerType>("match_player_type")
			.HasPostgresEnum<MatchPosition>("match_position")
			.HasPostgresEnum<MatchStatus>("match_status")
			.HasPostgresEnum<PlayerPosition>("player_position")
			.HasPostgresEnum<SquadPlayerStatus>("squad_player_status")
			.HasPostgresEnum<TransferWindowStatus>("transfer_window_status")
			.HasPostgresEnum<TransferAuctionStatus>("transfer_auction_status")
			.HasPostgresExtension("pg_trgm");

		modelBuilder.Entity<Account>(entity =>
		{
			entity.HasKey(e => e.AccountId);
			entity.ToTable("accounts");

			entity.Property(e => e.AccountId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("account_id");
			entity.Property(e => e.Email).HasColumnName("email");
			entity.Property(e => e.Password).HasColumnName("password");
			entity.Property(e => e.AccountType).HasColumnName("account_type");
		});

		modelBuilder.Entity<Coach>(entity =>
		{
			entity.HasKey(e => e.CoachId);
			entity.ToTable("coaches");

			entity.HasIndex(e => e.AccountId).IsUnique();

			entity.Property(e => e.CoachId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("coach_id");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.AccountId).HasColumnName("account_id");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");

			entity.HasOne(d => d.Account)
				.WithOne()
				.HasForeignKey<Coach>(d => d.AccountId)
				.OnDelete(DeleteBehavior.SetNull);
		});

		modelBuilder.Entity<Stadium>(entity =>
		{
			entity.HasKey(e => e.StadiumId);
			entity.ToTable("stadiums");

			entity.HasIndex(e => new { e.Name, e.Country, e.City }, "idx_stadiums_name_unique_active")
				.IsUnique()
				.HasFilter("(deleted_at IS NULL)");

			entity.Property(e => e.StadiumId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("stadium_id");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.Country).HasColumnName("country");
			entity.Property(e => e.City).HasColumnName("city");
			entity.Property(e => e.Capacity).HasColumnName("capacity");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
		});

		modelBuilder.Entity<Referee>(entity =>
		{
			entity.HasKey(e => e.RefereeId);
			entity.ToTable("referees");

			entity.Property(e => e.RefereeId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("referee_id");
			entity.Property(e => e.FullName).HasColumnName("full_name");
			entity.Property(e => e.Country).HasColumnName("country");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
		});

		modelBuilder.Entity<Club>(entity =>
		{
			entity.HasKey(e => e.ClubId);
			entity.ToTable("clubs");

			entity.HasIndex(e => e.CoachId).IsUnique();
			entity.HasIndex(e => e.LogoPhoto).IsUnique();
			entity.HasIndex(e => e.StadiumId, "idx_clubs_stadium_id");
			entity.HasIndex(e => e.Name, "idx_clubs_name_unique_active")
				.IsUnique()
				.HasFilter("(deleted_at IS NULL)");

			entity.Property(e => e.ClubId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("club_id");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.CoachId).HasColumnName("coach_id");
			entity.Property(e => e.LogoPhoto).IsRequired().HasColumnName("logo_photo");
			entity.Property(e => e.StadiumId).HasColumnName("stadium_id");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");

			entity.HasOne(d => d.Coach)
				.WithOne(p => p.Club)
				.HasForeignKey<Club>(d => d.CoachId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.Stadium)
				.WithMany()
				.HasForeignKey(d => d.StadiumId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<League>(entity =>
		{
			entity.HasKey(e => e.LeagueId);
			entity.ToTable("leagues");

			entity.HasIndex(e => e.LogoPhoto).IsUnique();
			entity.HasIndex(e => e.WinnerClubId, "idx_leagues_winner_club_id");
			entity.HasIndex(e => new { e.Name, e.DateStart, e.DateEnd }).IsUnique();

			entity.Property(e => e.LeagueId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("league_id");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.LogoPhoto).IsRequired().HasColumnName("logo_photo");
			entity.Property(e => e.DateStart).HasColumnName("date_start");
			entity.Property(e => e.DateEnd).HasColumnName("date_end");
			entity.Property(e => e.WinnerClubId).HasColumnName("winner_club_id");

			entity.HasOne(d => d.WinnerClub)
				.WithMany()
				.HasForeignKey(d => d.WinnerClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<LeagueClub>(entity =>
		{
			entity.HasKey(e => new { e.LeagueId, e.ClubId });
			entity.ToTable("leagueclubs");

			entity.HasIndex(e => e.ClubId, "idx_league_clubs_club_id");

			entity.Property(e => e.LeagueId).HasColumnName("league_id");
			entity.Property(e => e.ClubId).HasColumnName("club_id");

			entity.HasOne(d => d.League)
				.WithMany(p => p.LeagueClubs)
				.HasForeignKey(d => d.LeagueId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasOne(d => d.Club)
				.WithMany()
				.HasForeignKey(d => d.ClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<Match>(entity =>
		{
			entity.HasKey(e => e.MatchId);
			entity.ToTable("matches");

			entity.HasIndex(e => e.LeagueId, "idx_matches_league_id");
			entity.HasIndex(e => e.HomeClubId, "idx_matches_home_club_id");
			entity.HasIndex(e => e.AwayClubId, "idx_matches_away_club_id");
			entity.HasIndex(e => e.HomeCoachId, "idx_matches_home_coach_id");
			entity.HasIndex(e => e.AwayCoachId, "idx_matches_away_coach_id");
			entity.HasIndex(e => e.StadiumId, "idx_matches_stadium_id");
			entity.HasIndex(e => e.RefereeId, "idx_matches_referee_id");

			entity.Property(e => e.MatchId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("match_id");
			entity.Property(e => e.LeagueId).HasColumnName("league_id");
			entity.Property(e => e.Round).HasColumnName("round");
			entity.Property(e => e.HomeCoachId).HasColumnName("home_coach_id");
			entity.Property(e => e.HomeClubId).HasColumnName("home_club_id");
			entity.Property(e => e.HomeGoalsCount).HasColumnName("home_goals_count");
			entity.Property(e => e.AwayGoalsCount).HasColumnName("away_goals_count");
			entity.Property(e => e.AwayClubId).HasColumnName("away_club_id");
			entity.Property(e => e.AwayCoachId).HasColumnName("away_coach_id");
			entity.Property(e => e.PlannedDate).HasColumnName("planned_date");
			entity.Property(e => e.StadiumId).HasColumnName("stadium_id");
			entity.Property(e => e.RefereeId).HasColumnName("referee_id");
			entity.Property(e => e.MatchStatus).HasColumnName("match_status");

			entity.HasOne(d => d.League)
				.WithMany(p => p.Matches)
				.HasForeignKey(d => d.LeagueId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasOne(d => d.HomeClub)
				.WithMany()
				.HasForeignKey(d => d.HomeClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.AwayClub)
				.WithMany()
				.HasForeignKey(d => d.AwayClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.HomeCoach)
				.WithMany()
				.HasForeignKey(d => d.HomeCoachId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.AwayCoach)
				.WithMany()
				.HasForeignKey(d => d.AwayCoachId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.Stadium)
				.WithMany()
				.HasForeignKey(d => d.StadiumId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.Referee)
				.WithMany()
				.HasForeignKey(d => d.RefereeId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<MatchStatusHistory>(entity =>
		{
			entity.HasKey(e => e.MatchStatusHistoryId);
			entity.ToTable("matchstatushistory");

			entity.HasIndex(e => e.MatchId, "idx_match_status_history_match_id");
			entity.HasIndex(e => new { e.MatchId, e.MatchStatus }).IsUnique();

			entity.Property(e => e.MatchStatusHistoryId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("match_status_history_id");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.MatchStatus).HasColumnName("match_status");
			entity.Property(e => e.ChangedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("changed_at");

			entity.HasOne(d => d.Match)
				.WithMany(p => p.StatusHistory)
				.HasForeignKey(d => d.MatchId)
				.OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<Player>(entity =>
		{
			entity.HasKey(e => e.PlayerId);
			entity.ToTable("players");

			entity.HasIndex(e => e.Photo).IsUnique();
			entity.HasIndex(e => e.ClubId, "idx_players_club_id");

			entity.Property(e => e.PlayerId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("player_id");
			entity.Property(e => e.ShirtName).HasColumnName("shirt_name");
			entity.Property(e => e.FullName).HasColumnName("full_name");
			entity.Property(e => e.Country).HasColumnName("country");
			entity.Property(e => e.Photo).HasColumnName("photo");
			entity.Property(e => e.BirthDate).HasColumnName("birth_date");
			entity.Property(e => e.ClubId).HasColumnName("club_id");
			entity.Property(e => e.Cost).HasColumnName("cost");
			entity.Property(e => e.ContractEndDate).HasColumnName("contract_end_date");
			entity.Property(e => e.Position).HasColumnName("position");
			entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");

			entity.HasOne(d => d.Club)
				.WithMany(p => p.Players)
				.HasForeignKey(d => d.ClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<SquadPlayer>(entity =>
		{
			entity.HasKey(e => e.SquadPlayerId);
			entity.ToTable("squadplayers");

			entity.HasIndex(e => e.MatchId, "idx_squad_players_match_id");
			entity.HasIndex(e => e.PlayerId, "idx_squad_players_player_id");
			entity.HasIndex(e => e.ClubId, "idx_squad_players_club_id");
			entity.HasIndex(e => new { e.PlayerId, e.MatchId }).IsUnique();
			entity.HasIndex(e => new { e.MatchId, e.ClubId, e.ShirtNumber }).IsUnique();
			entity.HasIndex(e => new { e.MatchId, e.ClubId }, "idx_one_captain_per_team")
				.IsUnique()
				.HasFilter("(is_captain = true)");
			entity.HasIndex(e => new { e.MatchId, e.ClubId }, "idx_one_main_goalkeeper_per_team")
				.IsUnique()
				.HasFilter("((match_position = 'ВРТ'::match_position) AND (match_player_type = 'Стартовий'::match_player_type))");

			entity.Property(e => e.SquadPlayerId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("squad_player_id");
			entity.Property(e => e.PlayerId).HasColumnName("player_id");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.ClubId).HasColumnName("club_id");
			entity.Property(e => e.MatchPosition).HasColumnName("match_position");
			entity.Property(e => e.ShirtNumber).HasColumnName("shirt_number");
			entity.Property(e => e.MatchPlayerType).HasColumnName("match_player_type");
			entity.Property(e => e.IsCaptain).HasColumnName("is_captain");
			entity.Property(e => e.PlayerStatus).HasColumnName("squad_player_status");

			entity.HasOne(d => d.Player)
				.WithMany()
				.HasForeignKey(d => d.PlayerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.Match)
				.WithMany(p => p.SquadPlayers)
				.HasForeignKey(d => d.MatchId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasOne(d => d.Club)
				.WithMany()
				.HasForeignKey(d => d.ClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<SquadPlayerStatusHistory>(entity =>
		{
			entity.HasKey(e => e.SquadPlayerStatusHistoryId);
			entity.ToTable("squadplayerstatushistory");

			entity.HasIndex(e => e.SquadPlayerId, "idx_squad_player_status_history_squad_player_id");

			entity.Property(e => e.SquadPlayerStatusHistoryId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("squad_player_status_history_id");
			entity.Property(e => e.SquadPlayerId).HasColumnName("squad_player_id");
			entity.Property(e => e.SquadPlayerStatus).HasColumnName("squad_player_status");
			entity.Property(e => e.ChangedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("changed_at");

			entity.HasOne(d => d.SquadPlayer)
				.WithMany(p => p.StatusHistory)
				.HasForeignKey(d => d.SquadPlayerId)
				.OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<Card>(entity =>
		{
			entity.HasKey(e => e.CardId);
			entity.ToTable("cards");

			entity.HasIndex(e => e.ReceiverSquadPlayerId, "idx_cards_receiver_id");

			entity.Property(e => e.CardId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("card_id");
			entity.Property(e => e.ReceiverSquadPlayerId).HasColumnName("receiver_squad_player_id");
			entity.Property(e => e.CardType).HasColumnName("card_type");
			entity.Property(e => e.Reason).HasColumnName("reason");
			entity.Property(e => e.Minute).HasColumnName("minute");
			entity.Property(e => e.AddedMinute).HasColumnName("added_minute");

			entity.HasOne(d => d.ReceiverSquadPlayer)
				.WithMany(p => p.Cards)
				.HasForeignKey(d => d.ReceiverSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<Substitution>(entity =>
		{
			entity.HasKey(e => e.SubstitutionId);
			entity.ToTable("substitutions");

			entity.HasIndex(e => e.SubbedOnSquadPlayerId).IsUnique();
			entity.HasIndex(e => e.SubbedOffSquadPlayerId).IsUnique();

			entity.Property(e => e.SubstitutionId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("substitution_id");
			entity.Property(e => e.SubbedOnSquadPlayerId).HasColumnName("subbed_on_squad_player_id");
			entity.Property(e => e.SubbedOffSquadPlayerId).HasColumnName("subbed_off_squad_player_id");
			entity.Property(e => e.Minute).HasColumnName("minute");
			entity.Property(e => e.AddedMinute).HasColumnName("added_minute");

			entity.HasOne(d => d.SubbedOnSquadPlayer)
				.WithMany(p => p.SubstitutionsOn)
				.HasForeignKey(d => d.SubbedOnSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.SubbedOffSquadPlayer)
				.WithMany(p => p.SubstitutionsOff)
				.HasForeignKey(d => d.SubbedOffSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<Goal>(entity =>
		{
			entity.HasKey(e => e.GoalId);
			entity.ToTable("goals");

			entity.HasIndex(e => e.ScorerSquadPlayerId, "idx_goals_scorer_id");
			entity.HasIndex(e => e.AssisterSquadPlayerId, "idx_goals_assister_id");

			entity.Property(e => e.GoalId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("goal_id");
			entity.Property(e => e.ScorerSquadPlayerId).HasColumnName("scorer_squad_player_id");
			entity.Property(e => e.AssisterSquadPlayerId).HasColumnName("assister_squad_player_id");
			entity.Property(e => e.GoalType).HasColumnName("goal_type");
			entity.Property(e => e.IsCancelled)
				.HasDefaultValue(false)
				.HasColumnName("is_cancelled");
			entity.Property(e => e.Minute).HasColumnName("minute");
			entity.Property(e => e.AddedMinute).HasColumnName("added_minute");

			entity.HasOne(d => d.ScorerPlayer)
				.WithMany(p => p.Goals)
				.HasForeignKey(d => d.ScorerSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.AssisterPlayer)
				.WithMany(p => p.Assists)
				.HasForeignKey(d => d.AssisterSquadPlayerId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<TransferWindow>(entity =>
		{
			entity.HasKey(e => e.TransferWindowId);
			entity.ToTable("transferwindows");

			entity.HasIndex(e => e.Status, "idx_one_open_transfer_window")
				.IsUnique()
				.HasFilter("(status = 'Відкрите'::transfer_window_status)");

			entity.Property(e => e.TransferWindowId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("transfer_window_id");
			entity.Property(e => e.Name).HasColumnName("name");
			entity.Property(e => e.Status).HasColumnName("status");
			entity.Property(e => e.OpenedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("opened_at");
			entity.Property(e => e.ClosedAt).HasColumnName("closed_at");
		});

		modelBuilder.Entity<TransferAuction>(entity =>
		{
			entity.HasKey(e => e.TransferAuctionId);
			entity.ToTable("transferauctions");

			entity.HasIndex(e => e.TransferWindowId, "idx_transfer_auctions_window_id");
			entity.HasIndex(e => e.PlayerId, "idx_transfer_auctions_player_id");
			entity.HasIndex(e => e.SellerClubId, "idx_transfer_auctions_seller_club_id");
			entity.HasIndex(e => new { e.TransferWindowId, e.PlayerId }, "idx_unique_active_auction_per_window")
				.IsUnique()
				.HasFilter("(status <> 'Скасований'::transfer_auction_status)");

			entity.Property(e => e.TransferAuctionId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("transfer_auction_id");
			entity.Property(e => e.TransferWindowId).HasColumnName("transfer_window_id");
			entity.Property(e => e.PlayerId).HasColumnName("player_id");
			entity.Property(e => e.SellerClubId).HasColumnName("seller_club_id");
			entity.Property(e => e.StartingPrice).HasColumnName("starting_price");
			entity.Property(e => e.Status).HasColumnName("status");
			entity.Property(e => e.CreatedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("created_at");

			entity.HasOne(d => d.TransferWindow)
				.WithMany(p => p.TransferAuctions)
				.HasForeignKey(d => d.TransferWindowId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasOne(d => d.Player)
				.WithMany()
				.HasForeignKey(d => d.PlayerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.SellerClub)
				.WithMany()
				.HasForeignKey(d => d.SellerClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<TransferAuctionStatusHistory>(entity =>
		{
			entity.HasKey(e => e.TransferAuctionStatusHistoryId);
			entity.ToTable("transferauctionstatushistory");

			entity.HasIndex(e => e.TransferAuctionId, "idx_transfer_auction_status_history_auction_id");
			entity.HasIndex(e => new { e.TransferAuctionId, e.Status }).IsUnique();

			entity.Property(e => e.TransferAuctionStatusHistoryId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("transfer_auction_status_history_id");
			entity.Property(e => e.TransferAuctionId).HasColumnName("transfer_auction_id");
			entity.Property(e => e.Status).HasColumnName("status");
			entity.Property(e => e.ChangedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("changed_at");

			entity.HasOne(d => d.TransferAuction)
				.WithMany(p => p.StatusHistory)
				.HasForeignKey(d => d.TransferAuctionId)
				.OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<TransferBid>(entity =>
		{
			entity.HasKey(e => e.TransferBidId);
			entity.ToTable("transferbids");

			entity.HasIndex(e => e.TransferAuctionId, "idx_transfer_bids_auction_id");
			entity.HasIndex(e => e.BidderClubId, "idx_transfer_bids_bidder_club_id");

			entity.Property(e => e.TransferBidId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("transfer_bid_id");
			entity.Property(e => e.TransferAuctionId).HasColumnName("transfer_auction_id");
			entity.Property(e => e.BidderClubId).HasColumnName("bidder_club_id");
			entity.Property(e => e.Amount).HasColumnName("amount");
			entity.Property(e => e.CreatedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("created_at");

			entity.HasOne(d => d.TransferAuction)
				.WithMany(p => p.TransferBids)
				.HasForeignKey(d => d.TransferAuctionId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasOne(d => d.BidderClub)
				.WithMany()
				.HasForeignKey(d => d.BidderClubId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<TransferHistory>(entity =>
		{
			entity.HasKey(e => e.TransferHistoryId);
			entity.ToTable("transferhistory");

			entity.HasIndex(e => e.TransferAuctionId).IsUnique();
			entity.HasIndex(e => e.PlayerId, "idx_transfer_history_player_id");
			entity.HasIndex(e => e.FromClubId, "idx_transfer_history_from_club_id");
			entity.HasIndex(e => e.ToClubId, "idx_transfer_history_to_club_id");

			entity.Property(e => e.TransferHistoryId)
				.UseIdentityAlwaysColumn()
				.HasColumnName("transfer_history_id");
			entity.Property(e => e.PlayerId).HasColumnName("player_id");
			entity.Property(e => e.FromClubId).HasColumnName("from_club_id");
			entity.Property(e => e.ToClubId).HasColumnName("to_club_id");
			entity.Property(e => e.TransferAuctionId).HasColumnName("transfer_auction_id");
			entity.Property(e => e.TransferFee).HasColumnName("transfer_fee");
			entity.Property(e => e.ContractSignedAt)
				.HasDefaultValueSql("now()")
				.HasColumnName("contract_signed_at");

			entity.HasOne(d => d.Player)
				.WithMany()
				.HasForeignKey(d => d.PlayerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.FromClub)
				.WithMany()
				.HasForeignKey(d => d.FromClubId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.ToClub)
				.WithMany()
				.HasForeignKey(d => d.ToClubId)
				.IsRequired(false)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(d => d.TransferAuction)
				.WithOne(p => p.TransferHistory)
				.HasForeignKey<TransferHistory>(d => d.TransferAuctionId)
				.OnDelete(DeleteBehavior.SetNull);
		});

		modelBuilder.Entity<MainEntity>(entity =>
		{
			entity.HasNoKey();
			entity.ToView("mainentities");

			entity.Property(e => e.EntityId).HasColumnName("entity_id");
			entity.Property(e => e.Photo).HasColumnName("photo");
			entity.Property(e => e.EntityName).HasColumnName("entity_name");
			entity.Property(e => e.Type).HasColumnName("type");
		});

		modelBuilder.Entity<MainAdminEntity>(entity =>
		{
			entity.HasNoKey();
			entity.ToView("mainadminentities");

			entity.Property(e => e.EntityId).HasColumnName("entity_id");
			entity.Property(e => e.EntityName).HasColumnName("entity_name");
			entity.Property(e => e.Type).HasColumnName("type");
		});

		modelBuilder.Entity<Standing>(entity =>
		{
			entity.HasKey(e => new { e.LeagueId, e.ClubId });
			entity.ToView("standings");

			entity.Property(e => e.LeagueId).HasColumnName("league_id");
			entity.Property(e => e.ClubId).HasColumnName("club_id");
			entity.Property(e => e.Wins).HasColumnName("wins");
			entity.Property(e => e.Draws).HasColumnName("draws");
			entity.Property(e => e.Loses).HasColumnName("loses");
			entity.Property(e => e.GoalsScored).HasColumnName("goals_scored");
			entity.Property(e => e.GoalsConceded).HasColumnName("goals_conceded");

			entity.HasOne(d => d.League)
				.WithMany(p => p.Standings)
				.HasForeignKey(d => d.LeagueId);

			entity.HasOne(d => d.Club)
				.WithMany()
				.HasForeignKey(d => d.ClubId);
		});

		modelBuilder.Entity<FieldPlayerStatistic>(entity =>
		{
			entity.HasNoKey();
			entity.ToView("fieldplayerstatistics");

			entity.Property(e => e.PlayerId).HasColumnName("player_id");
			entity.Property(e => e.FullName).HasColumnName("full_name");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.PlannedDate).HasColumnName("planned_date");
			entity.Property(e => e.CurrentClubId).HasColumnName("current_club_id");
			entity.Property(e => e.MatchClubId).HasColumnName("match_club_id");
			entity.Property(e => e.MinutesInMatch).HasColumnName("minutes_in_match");
			entity.Property(e => e.PlayedInMatch).HasColumnName("played_in_match");
			entity.Property(e => e.WasSubbedOff).HasColumnName("was_subbed_off");
			entity.Property(e => e.Goals).HasColumnName("goals");
			entity.Property(e => e.Assists).HasColumnName("assists");
			entity.Property(e => e.YellowCards).HasColumnName("yellow_cards");
			entity.Property(e => e.RedCards).HasColumnName("red_cards");
		});

		modelBuilder.Entity<GoalkeeperStatistic>(entity =>
		{
			entity.HasNoKey();
			entity.ToView("goalkeeperstatistics");

			entity.Property(e => e.PlayerId).HasColumnName("player_id");
			entity.Property(e => e.FullName).HasColumnName("full_name");
			entity.Property(e => e.MatchId).HasColumnName("match_id");
			entity.Property(e => e.PlannedDate).HasColumnName("planned_date");
			entity.Property(e => e.CurrentClubId).HasColumnName("current_club_id");
			entity.Property(e => e.MatchClubId).HasColumnName("match_club_id");
			entity.Property(e => e.MinutesPlayed).HasColumnName("minutes_played");
			entity.Property(e => e.PlayedInMatch).HasColumnName("played_in_match");
			entity.Property(e => e.WasSubbedOff).HasColumnName("was_subbed_off");
			entity.Property(e => e.GoalsConceded).HasColumnName("goals_conceded");
			entity.Property(e => e.IsCleanSheet).HasColumnName("is_clean_sheet");
		});

		OnModelCreatingPartial(modelBuilder);
	}

	partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
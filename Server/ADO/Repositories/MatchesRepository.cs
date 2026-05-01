namespace ADO.Repositories
{
	using ADO.Models;
	using Microsoft.EntityFrameworkCore;
	using Npgsql;

	public class MatchesRepository
	{
		private readonly PostgresContext _context;

		public MatchesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<List<LeagueMatchPreviewDTO>>> GetMatchPreviews(
			DateTime dateFrom,
			DateTime dateTo,
			MatchStatus? matchStatus,
			string scheme,
			string host,
			int page = 1,
			int pageSize = 10)
		{
			try
			{
				DateTime dateFromUtc = dateFrom.ToUniversalTime();
				DateTime dateToUtc = dateTo.ToUniversalTime();

				var leagueKeysQuery = _context.Matches
					.Where(m => m.StartDate >= dateFromUtc && m.StartDate < dateToUtc &&
								(matchStatus == null || m.MatchStatus == matchStatus))
					.Select(m => new { m.LeagueId, m.Round })
					.Distinct();

				var pagedKeys = await leagueKeysQuery
					.OrderBy(x => x.LeagueId)
					.ThenBy(x => x.Round)
					.Skip((page - 1) * pageSize)
					.Take(pageSize)
					.ToListAsync();

				if (!pagedKeys.Any())
					return Result<List<LeagueMatchPreviewDTO>>.Ok(new List<LeagueMatchPreviewDTO>());

				var matches = await _context.Matches
					.Include(m => m.League)
					.Include(m => m.HomeClub)
					.Include(m => m.AwayClub)
					.Where(m => m.StartDate >= dateFromUtc && m.StartDate < dateToUtc &&
								(matchStatus == null || m.MatchStatus == matchStatus))
					.ToListAsync();

				string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

				string? GetFullClubLogoUrl(string? photoName)
				{
					string clubPath = Path.Combine("images", "clubs");
					string defaultClub = "default_club.png";
					return GetPhysicalUrl(photoName, clubPath, defaultClub);
				}

				string? GetFullLeagueLogoUrl(string? photoName)
				{
					string leaguePath = Path.Combine("images", "leagues");
					string defaultLeague = "default_league.png";
					return GetPhysicalUrl(photoName, leaguePath, defaultLeague);
				}

				string? GetPhysicalUrl(string? photoName, string subFolder, string defaultFile)
				{
					string? resultFileName = null;
					if (!string.IsNullOrEmpty(photoName))
					{
						string physicalPath = Path.Combine(webRootPath, subFolder, photoName);
						if (File.Exists(physicalPath)) resultFileName = photoName;
					}

					if (resultFileName == null)
					{
						string defaultPath = Path.Combine(webRootPath, subFolder, defaultFile);
						if (File.Exists(defaultPath)) resultFileName = defaultFile;
					}

					return resultFileName != null ? $"{scheme}://{host}/{subFolder.Replace("\\", "/")}/{resultFileName}" : null;
				}

				var result = pagedKeys.Select(key =>
				{
					var firstMatchInGroup = matches.FirstOrDefault(m => m.LeagueId == key.LeagueId);

					return new LeagueMatchPreviewDTO
					{
						League = new LeaguePreview
						{
							LeagueId = key.LeagueId,
							LeagueName = firstMatchInGroup?.League?.Name ?? "Невідома ліга",
							LogoPhoto = GetFullLeagueLogoUrl(firstMatchInGroup?.League?.LogoPhoto),
							Round = key.Round
						},
						Matches = matches
							.Where(m => m.LeagueId == key.LeagueId && m.Round == key.Round)
							.OrderBy(m => m.StartDate)
							.Select(m => new MatchPreview
							{
								MatchId = m.MatchId,
								HomeGoalsCount = m.HomeGoalsCount,
								AwayGoalsCount = m.AwayGoalsCount,
								StartDate = m.StartDate,

								HomeClubName = m.HomeClub?.Name,
								HomeClubLogo = GetFullClubLogoUrl(m.HomeClub?.LogoPhoto),

								AwayClubName = m.AwayClub?.Name,
								AwayClubLogo = GetFullClubLogoUrl(m.AwayClub?.LogoPhoto),

								MatchStatus = m.MatchStatus,
								MatchType = m.MatchType,
								BreakInfo = (m.BreakStart != null && m.TimeNumber != null)
									? new BreakInfo { BreakStart = m.BreakStart, TimeNumber = m.TimeNumber }
									: null
							})
							.ToList()
					};
				})
				.Where(x => x.Matches.Count > 0)
				.ToList();

				return Result<List<LeagueMatchPreviewDTO>>.Ok(result);
			}
			catch (Exception ex)
			{
				return Result<List<LeagueMatchPreviewDTO>>.Error(ex.Message);
			}
		}

		public async Task<Result<MatchDTO>> GetMatchById(int matchId, string scheme, string host)
		{
			try
			{
				var rawData = await _context.Matches
					.AsNoTracking()
					.Where(m => m.MatchId == matchId)
					.Select(m => new
					{
						Match = m,
						LeagueID = m.League.LeagueId,
						LeagueName = m.League.Name,
						LeagueLogo = m.League.LogoPhoto,
						HomeClubName = m.HomeClub != null ? m.HomeClub.Name : null,
						HomeClubLogo = m.HomeClub != null ? m.HomeClub.LogoPhoto : null,
						AwayClubName = m.AwayClub != null ? m.AwayClub.Name : null,
						AwayClubLogo = m.AwayClub != null ? m.AwayClub.LogoPhoto : null,
						HomeCoachName = m.HomeCoach != null ? m.HomeCoach.Name : null,
						AwayCoachName = m.AwayCoach != null ? m.AwayCoach.Name : null,
						StadiumName = m.Stadium.Name,
						RefereeName = m.RefereeFullName,
						SquadPlayersInternal = m.SquadPlayers.Where(sp => sp.PlayerStatus == SquadPlayerStatus.Accepted).Select(sp => new
						{
							ClubId = sp.ClubId,
							Type = sp.MatchPlayerType,
							Dto = new MatchPlayerPreview
							{
								PlayerId = sp.PlayerId,
								PlayerName = sp.Player.FullName,
								PlayerShirtName = sp.Player.ShirtName,
								PlayerNumber = sp.ShirtNumber,
								Position = sp.MatchPosition
							}
						}).ToList(),

						HomeEvents = new
						{
							Goals = m.Goals.Where(g => g.ScorerPlayer.ClubId == m.HomeClubId)
								.Select(g => new Event { PlayerId = g.ScorerPlayer.PlayerId, PlayerName = g.ScorerPlayer.Player.FullName, PlayerNumber = g.ScorerPlayer.ShirtNumber, EventType = g.GoalType == GoalType.Normal ? EventType.Goal : (g.GoalType == GoalType.Penalty ? EventType.Penalty : EventType.Autogoal), Tooltip = g.GoalType == GoalType.Normal ? (g.AssisterPlayer == null ? null : g.AssisterPlayer.Player.FullName) : (g.GoalType == GoalType.Penalty ? "Пенальті" : "Автогол"), Minute = g.Minute, AddedMinute = g.AddedMinute }).ToList(),
							Cards = m.Cards.Where(c => c.ReceiverSquadPlayer.ClubId == m.HomeClubId)
								.Select(c => new Event { PlayerId = c.ReceiverSquadPlayer.PlayerId, PlayerName = c.ReceiverSquadPlayer.Player.FullName, PlayerNumber = c.ReceiverSquadPlayer.ShirtNumber, EventType = c.CardType == CardType.Yellow ? EventType.Yellow : (c.CardType == CardType.Red ? EventType.Red : EventType.SecondYellow), Tooltip = c.Reason, Minute = c.Minute, AddedMinute = c.AddedMinute }).ToList(),
							Subs = m.Substitutions.Where(s => s.SubbedOnSquadPlayer.ClubId == m.HomeClubId)
								.Select(s => new Event { PlayerId = s.SubbedOnSquadPlayer.PlayerId, PlayerName = s.SubbedOnSquadPlayer.Player.FullName, PlayerNumber = s.SubbedOnSquadPlayer.ShirtNumber, EventType = EventType.Substitution, Tooltip = s.SubbedOffSquadPlayer.Player.FullName, Minute = s.Minute, AddedMinute = s.AddedMinute }).ToList()
						},
						AwayEvents = new
						{
							Goals = m.Goals.Where(g => g.ScorerPlayer.ClubId == m.AwayClubId)
								.Select(g => new Event { PlayerId = g.ScorerPlayer.PlayerId, PlayerName = g.ScorerPlayer.Player.FullName, PlayerNumber = g.ScorerPlayer.ShirtNumber, EventType = g.GoalType == GoalType.Normal ? EventType.Goal : (g.GoalType == GoalType.Penalty ? EventType.Penalty : EventType.Autogoal), Tooltip = g.GoalType == GoalType.Normal ? (g.AssisterPlayer == null ? null : g.AssisterPlayer.Player.FullName) : (g.GoalType == GoalType.Penalty ? "Пенальті" : "Автогол"), Minute = g.Minute, AddedMinute = g.AddedMinute }).ToList(),
							Cards = m.Cards.Where(c => c.ReceiverSquadPlayer.ClubId == m.AwayClubId)
								.Select(c => new Event { PlayerId = c.ReceiverSquadPlayer.PlayerId, PlayerName = c.ReceiverSquadPlayer.Player.FullName, PlayerNumber = c.ReceiverSquadPlayer.ShirtNumber, EventType = c.CardType == CardType.Yellow ? EventType.Yellow : (c.CardType == CardType.Red ? EventType.Red : EventType.SecondYellow), Tooltip = c.Reason, Minute = c.Minute, AddedMinute = c.AddedMinute }).ToList(),
							Subs = m.Substitutions.Where(s => s.SubbedOnSquadPlayer.ClubId == m.AwayClubId)
								.Select(s => new Event { PlayerId = s.SubbedOnSquadPlayer.PlayerId, PlayerName = s.SubbedOnSquadPlayer.Player.FullName, PlayerNumber = s.SubbedOnSquadPlayer.ShirtNumber, EventType = EventType.Substitution, Tooltip = s.SubbedOffSquadPlayer.Player.FullName, Minute = s.Minute, AddedMinute = s.AddedMinute }).ToList()
						}
					})
					.FirstOrDefaultAsync();

				if (rawData == null) return Result<MatchDTO>.Error("Матч не знайдено");

				string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
				string? GetUrl(string? fileName, string folder, string defaultFile)
				{
					string subPath = Path.Combine("images", folder);
					if (!string.IsNullOrEmpty(fileName) && File.Exists(Path.Combine(webRootPath, subPath, fileName)))
						return $"{scheme}://{host}/images/{folder}/{fileName}";
					return $"{scheme}://{host}/images/{folder}/{defaultFile}";
				}

				var m = rawData.Match;

				var matchDto = new MatchDTO
				{
					MatchId = m.MatchId,
					StartDate = m.StartDate,
					MatchStatus = m.MatchStatus,
					MatchType = m.MatchType,
					LeaguePreview = new LeaguePreview
					{
						LeagueId = rawData.LeagueID,
						LeagueName = rawData.LeagueName,
						Round = m.Round,
						LogoPhoto = GetUrl(rawData.LeagueLogo, "leagues", "default_league.png")
					},
					BreakInfo = m.BreakStart != null ? new BreakInfo { BreakStart = m.BreakStart, TimeNumber = m.TimeNumber } : null,
					StadiumName = rawData.StadiumName,
					RefereeName = m.RefereeFullName,
					HomeClubPreview = rawData.HomeClubName == null ? null : new MatchClubPreview
					{
						ClubId = m.HomeClubId ?? 0,
						ClubName = rawData.HomeClubName,
						ClubLogo = GetUrl(rawData.HomeClubLogo, "clubs", "default_club.png"),
						GoalsCount = m.HomeGoalsCount,
						CoachName = rawData.HomeCoachName!,
						MainSquadPlayers = rawData.SquadPlayersInternal.Where(x => x.ClubId == m.HomeClubId && x.Type == MatchPlayerType.Starting).Select(x => x.Dto).ToList(),
						SubSquadPlayers = rawData.SquadPlayersInternal.Where(x => x.ClubId == m.HomeClubId && x.Type == MatchPlayerType.Substitute).Select(x => x.Dto).ToList(),
						Events = rawData.HomeEvents.Goals.Concat(rawData.HomeEvents.Cards).Concat(rawData.HomeEvents.Subs).OrderBy(e => e.Minute).ThenBy(e => e.AddedMinute ?? 0).ToList()
					},
					AwayClubPreview = rawData.AwayClubName == null ? null : new MatchClubPreview
					{
						ClubId = m.AwayClubId ?? 0,
						ClubName = rawData.AwayClubName,
						ClubLogo = GetUrl(rawData.AwayClubLogo, "clubs", "default_club.png"),
						GoalsCount = m.AwayGoalsCount,
						CoachName = rawData.AwayCoachName!,
						MainSquadPlayers = rawData.SquadPlayersInternal.Where(x => x.ClubId == m.AwayClubId && x.Type == MatchPlayerType.Starting).Select(x => x.Dto).ToList(),
						SubSquadPlayers = rawData.SquadPlayersInternal.Where(x => x.ClubId == m.AwayClubId && x.Type == MatchPlayerType.Substitute).Select(x => x.Dto).ToList(),
						Events = rawData.AwayEvents.Goals.Concat(rawData.AwayEvents.Cards).Concat(rawData.AwayEvents.Subs).OrderBy(e => e.Minute).ThenBy(e => e.AddedMinute ?? 0).ToList()
					}
				};

				return Result<MatchDTO>.Ok(matchDto);
			}
			catch (Exception ex)
			{
				return Result<MatchDTO>.Error($"Не вдалося завантажити деталі матчу: {ex.Message}");
			}
		}

		public async Task<List<PendingSquadRequestDTO>> GetPendingSquadRequestsAsync()
		{
			// Отримуємо заявки з таблиці SquadPlayer
			var requests = await _context.SquadPlayers
				.Include(s => s.Player)
				.Include(s => s.Match)
				.ThenInclude(m => m.HomeClub) // Щоб сформувати назву матчу
				.Include(s => s.Match)
				.ThenInclude(m => m.AwayClub)
				// Можна фільтрувати на рівні бази, щоб не тягнути вже прийняті заявки
				.Where(s => s.PlayerStatus != SquadPlayerStatus.Accepted)
				.Select(s => new PendingSquadRequestDTO
				{
					RequestId = s.SquadPlayerId, // Зв'язуємо з вашим PK
					PlayerId = s.PlayerId,
					PlayerName = s.Player.FullName, // Поле з моделі Player
					Position = s.MatchPosition, // Поле з моделі SquadPlayer
					MatchId = s.MatchId,
					MatchName = $"{s.Match.HomeClub.Name} - {s.Match.AwayClub.Name}",
					PlayerStatus = s.PlayerStatus // Ваш enum
				})
				.ToListAsync();

			return requests;
		}

		public async Task<bool> ReviewSquadRequestsAsync(List<PendingSquadRequestDTO> decisions)
		{
			try
			{
				var requestIds = decisions.Select(d => d.RequestId).ToList();

				var entitiesToUpdate = await _context.SquadPlayers
					.Where(s => requestIds.Contains(s.SquadPlayerId))
					.ToListAsync();

				foreach (var entity in entitiesToUpdate)
				{
					var decision = decisions.FirstOrDefault(d => d.RequestId == entity.SquadPlayerId);
					if (decision != null)
					{
						// Оновлюємо статус, використовуючи enum з моделі SquadPlayer
						entity.PlayerStatus = decision.PlayerStatus;
					}
				}

				await _context.SaveChangesAsync();
				return true;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Помилка: {ex.Message}");
				return false;
			}
		}

		public async Task<Result<string>> StartMatchAsync(int matchId, DateTime occurredAt)
		{
			// Використовуємо транзакцію для безпеки, хоча EF робить SaveChanges транзакційним за замовчуванням
			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var match = await _context.Matches
					.Include(m => m.SquadPlayers)
					.FirstOrDefaultAsync(m => m.MatchId == matchId);

				if (match == null) return Result<string>.Error("Матч не знайдено");

				if (match.MatchStatus != MatchStatus.Scheduled)
					return Result<string>.Error("Матч вже розпочато або завершено");

				if (occurredAt > DateTime.UtcNow.AddMinutes(1))
					return Result<string>.Error("Час події не може бути в майбутньому");

				// 1. Зміна статусу гравців з InReview на Accepted для обох команд
				// Це має бути зроблено ДО підрахунку кількості для валідації
				var playersToAccept = match.SquadPlayers
					.Where(p => p.PlayerStatus == SquadPlayerStatus.InReview);

				foreach (var player in playersToAccept)
				{
					player.PlayerStatus = SquadPlayerStatus.Accepted;
				}

				// 2. Отримуємо списки гравців основного складу (вже враховуючи тих, кого щойно змінили)
				var homeStartingCount = match.SquadPlayers
					.Count(p => p.ClubId == match.HomeClubId &&
								p.MatchPlayerType == MatchPlayerType.Starting &&
								p.PlayerStatus == SquadPlayerStatus.Accepted);

				var awayStartingCount = match.SquadPlayers
					.Count(p => p.ClubId == match.AwayClubId &&
								p.MatchPlayerType == MatchPlayerType.Starting &&
								p.PlayerStatus == SquadPlayerStatus.Accepted);

				bool homeNeedsTechLoss = homeStartingCount < 11;
				bool awayNeedsTechLoss = awayStartingCount < 11;

				// 3. Якщо хоча б у однієї команди некомплект
				if (homeNeedsTechLoss || awayNeedsTechLoss)
				{
					ApplyTechnicalResult(match, homeNeedsTechLoss, awayNeedsTechLoss);
					match.MatchStatus = MatchStatus.Finished;

					await _context.SaveChangesAsync();
					await transaction.CommitAsync();
					return Result<string>.Ok("Матч завершено технічною поразкою через некомплект складу");
				}

				// 4. Звичайний початок матчу
				match.MatchStatus = MatchStatus.Live;
				match.StartDate = occurredAt;
				match.HomeGoalsCount = 0;
				match.AwayGoalsCount = 0;
				match.BreakStart = null;
				match.TimeNumber = null;

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();

				return Result<string>.Ok("Матч розпочато");
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Result<string>.Error($"Помилка при запуску матчу: {ex.Message}");
			}
		}

		private void ApplyTechnicalResult(Match match, bool homeLoss, bool awayLoss)
		{
			if (homeLoss && awayLoss)
			{
				// Обом технічна поразка (зазвичай 0:0 або 0:3 обом за правилами ліги)
				match.HomeGoalsCount = 0;
				match.AwayGoalsCount = 0;
			}
			else if (homeLoss)
			{
				match.HomeGoalsCount = 0;
				match.AwayGoalsCount = 3;
			}
			else if (awayLoss)
			{
				match.HomeGoalsCount = 3;
				match.AwayGoalsCount = 0;
			}
		}

		public async Task<Result<string>> StartBreakAsync(int matchId, DateTime occurredAt)
		{
			var match = await _context.Matches.FindAsync(matchId);
			if (match == null) return Result<string>.Error("Матч не знайдено");

			// Перевірка, чи перерва не ставиться раніше, ніж розпочався матч
			if (occurredAt <= match.StartDate)
				return Result<string>.Error("Перерва не може розпочатися раніше старту матчу");

			if(match.MatchStatus != MatchStatus.Live)
			{
				return Result<string>.Error("Перерва не може розпочатись в матчі що не триває зараз");
			}

			match.BreakStart = occurredAt; // Використовуємо час клієнта
			match.TimeNumber = 1;

			await _context.SaveChangesAsync();
			return Result<string>.Ok("Перерва розпочата");
		}

		public async Task<Result<string>> EndMatchAsync(int matchId)
		{
			// Для завершення матчу точний час зазвичай не такий критичний, 
			// але для консистентності можна теж передавати occurredAt
			var match = await _context.Matches.FindAsync(matchId);
			if (match == null) return Result<string>.Error("Матч не знайдено");

			match.MatchStatus = MatchStatus.Finished;
			match.BreakStart = null;
			match.TimeNumber = null;

			await _context.SaveChangesAsync();
			return Result<string>.Ok("Матч завершено");
		}
	}
}
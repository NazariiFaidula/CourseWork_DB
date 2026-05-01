namespace ADO.Repositories
{
	using ADO.Models;
	using Microsoft.EntityFrameworkCore;
	using System.Diagnostics;
	using System.Linq;

	public class LeaguesRepository
	{
		private readonly PostgresContext _context;

		public LeaguesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<LeagueDTO>> GetLeagueById(int leagueId, string scheme, string host)
		{
			try
			{
				// 1. Отримуємо лігу разом зі стендінгами та даними про клуби
				var league = await _context.Leagues
					.AsNoTracking()
					.Include(l => l.WinnerClub)
					.Include(l => l.Standings)
						.ThenInclude(s => s.Club)
					.FirstOrDefaultAsync(l => l.LeagueId == leagueId);

				if (league == null) return Result<LeagueDTO>.Error("Лігу не знайдено");

				// 2. Налаштування базових шляхів
				string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
				string clubImagesPath = Path.Combine("images", "clubs");
				string leagueImagesPath = Path.Combine("images", "leagues");
				string defaultClubImg = "default_club.png";
				string defaultLeagueImg = "default_league.png";

				// --- Логіка для фото ЛІГИ ---
				string? leagueFileName = null;
				if (!string.IsNullOrEmpty(league.LogoPhoto)) // Припускаємо, що в моделі League є поле Photo
				{
					string physicalPath = Path.Combine(webRootPath, leagueImagesPath, league.LogoPhoto);
					if (System.IO.File.Exists(physicalPath)) leagueFileName = league.LogoPhoto;
				}

				if (leagueFileName == null)
				{
					string defaultPath = Path.Combine(webRootPath, leagueImagesPath, defaultLeagueImg);
					if (System.IO.File.Exists(defaultPath)) leagueFileName = defaultLeagueImg;
				}
				string fullLeaguePhotoUrl = $"{scheme}://{host}/images/leagues/{leagueFileName}";

				// 3. Мапінг у LeagueDTO
				var leagueDTO = new LeagueDTO()
				{
					LeagueId = league.LeagueId,
					LeagueName = league.Name,
					StartDate = league.DateStart,
					EndDate = league.DateEnd,
					Winner = league.WinnerClub?.Name,
					LogoPhoto = fullLeaguePhotoUrl, 

					Standings = league.Standings.Select(s =>
					{
						// --- Логіка для фото КЛУБУ в таблиці ---
						string? clubFileName = null;
						if (!string.IsNullOrEmpty(s.Club.LogoPhoto))
						{
							string physicalPath = Path.Combine(webRootPath, clubImagesPath, s.Club.LogoPhoto);
							if (System.IO.File.Exists(physicalPath)) clubFileName = s.Club.LogoPhoto;
						}

						if (clubFileName == null)
						{
							string defaultPath = Path.Combine(webRootPath, clubImagesPath, defaultClubImg);
							if (System.IO.File.Exists(defaultPath)) clubFileName = defaultClubImg;
						}

						return new StandingDTO
						{
							ClubId = s.ClubId,
							Name = s.Club.Name,
							Logo = $"{scheme}://{host}/images/clubs/{clubFileName}",
							Games = s.Wins + s.Draws + s.Loses,
							Wins = s.Wins,
							Draws = s.Draws,
							Loses = s.Loses,
							GoalsScored = s.GoalsScored,
							GoalsConceded = s.GoalsConceded,
							GoalDifference = s.GoalsScored-s.GoalsConceded,
							Points = (s.Wins * 3) + s.Draws
						};
					}).OrderByDescending(s => s.Points)
				.ThenByDescending(s => s.GoalDifference)
				.ThenByDescending(s => s.GoalsScored)
				.ToList()
				};

				return Result<LeagueDTO>.Ok(leagueDTO);
			}
			catch (Exception)
			{
				return Result<LeagueDTO>.Error("Помилка при отриманні даних ліги");
			}
		}

		public async Task<Result<List<LeaguePreviewDTO>>> GetAllLeagues(bool isActive)
		{
			DateOnly today = DateOnly.FromDateTime(DateTime.Today);

			List<LeaguePreviewDTO> leagues = await _context.Leagues.Where(l => !isActive || l.DateEnd >= today)
				.Select(l => new LeaguePreviewDTO
				{
					LeagueId = l.LeagueId,
					LeagueName = $"{l.Name} {l.DateStart.ToString("yy")}/{l.DateEnd.ToString("yy")}"
				})
				.ToListAsync();

			return Result<List<LeaguePreviewDTO>>.Ok(leagues);
		}

		public async Task<Result<List<ProposedMatchDTO>>> GenerateOptimalSchedule(string name, DateOnly startDate, DateOnly endDate, List<int> clubIds)
		{
			DateTime utcStart = DateTime.SpecifyKind(startDate.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
			DateTime utcEnd = DateTime.SpecifyKind(endDate.ToDateTime(new TimeOnly(23, 59)), DateTimeKind.Utc);

			if (utcStart <= DateTime.UtcNow)
				return Result<List<ProposedMatchDTO>>.Error("Дата початку ліги повинна бути у майбутньому");

			if (utcStart >= utcEnd) return Result<List<ProposedMatchDTO>>.Error("Дата початку має бути раніше дати завершення");

			if (await _context.Leagues.AnyAsync(l => EF.Functions.ILike(l.Name, name) && l.DateStart.Year == startDate.Year))
				return Result<List<ProposedMatchDTO>>.Error("Ліга з такою назвою у цьому році вже існує");

			var clubs = await _context.Clubs
				.Where(c => clubIds.Contains(c.ClubId) && c.DeletedAt == null)
				.Select(c => new { c.ClubId, c.Name, c.StadiumId })
				.ToListAsync();

			var existingMatches = await _context.Matches
				.Where(m => (clubIds.Contains(m.HomeClubId!.Value) || clubIds.Contains(m.AwayClubId!.Value))
							&& m.StartDate >= utcStart && m.StartDate <= utcEnd)
				.Select(m => new { m.HomeClubId, m.AwayClubId, m.StadiumId, m.StartDate })
				.ToListAsync();

			var proposedMatches = new List<ProposedMatchDTO>();

			int numClubs = clubs.Count;
			bool hasBye = numClubs % 2 != 0;
			if (hasBye) numClubs++;

			int[] clubIndices = Enumerable.Range(0, numClubs).ToArray();
			int totalRounds = numClubs - 1;

			DateTime roundSearchStart = utcStart;

			for (int cycle = 0; cycle < 2; cycle++)
			{
				for (int round = 0; round < totalRounds; round++)
				{
					int currentRoundNumber = (cycle * totalRounds) + round + 1;
					DateTime maxDateInThisRound = roundSearchStart;

					for (int i = 0; i < numClubs / 2; i++)
					{
						int homeIdx = clubIndices[i];
						int awayIdx = clubIndices[numClubs - 1 - i];

						if (hasBye && (homeIdx == numClubs - 1 || awayIdx == numClubs - 1)) continue;

						var homeClub = clubs[cycle == 0 ? homeIdx : awayIdx];
						var awayClub = clubs[cycle == 0 ? awayIdx : homeIdx];

						DateTime matchDate = FindValidDate(roundSearchStart, utcEnd, homeClub.ClubId, awayClub.ClubId, homeClub.StadiumId, existingMatches, proposedMatches);

						if (matchDate == DateTime.MinValue)
							return Result<List<ProposedMatchDTO>>.Error($"Не вистачає вільних дат для матчу {homeClub.Name} - {awayClub.Name} у {currentRoundNumber} турі");

						proposedMatches.Add(new ProposedMatchDTO
						{
							Round = currentRoundNumber,
							HomeClubId = homeClub.ClubId,
							HomeClubName = homeClub.Name,
							AwayClubId = awayClub.ClubId,
							AwayClubName = awayClub.Name,
							StadiumId = homeClub.StadiumId,
							MatchDate = matchDate
						});

						if (matchDate > maxDateInThisRound) maxDateInThisRound = matchDate;
					}

					roundSearchStart = maxDateInThisRound.AddDays(3);
					if (roundSearchStart > utcEnd) roundSearchStart = utcStart;

					int last = clubIndices[numClubs - 1];
					for (int j = numClubs - 1; j > 1; j--) clubIndices[j] = clubIndices[j - 1];
					clubIndices[1] = last;
				}
			}

			var sortedResult = proposedMatches
				.OrderBy(m => m.Round)
				.ThenBy(m => m.MatchDate)
				.ToList();

			return Result<List<ProposedMatchDTO>>.Ok(sortedResult);
		}

		private DateTime FindValidDate(DateTime startSearchDate, DateTime maxEndDate, int homeId, int awayId, int stadiumId, dynamic existingMatches, List<ProposedMatchDTO> proposed)
		{
			DateTime testDate = startSearchDate.Date;

			while (testDate <= maxEndDate.Date)
			{
				bool isValid = true;

				int matchesOnThisDay = proposed.Count(p => p.MatchDate.Date == testDate);
				if (matchesOnThisDay >= 5)
				{
					testDate = testDate.AddDays(1);
					continue;
				}

				bool HasConflict(DateTime otherMatchDate, int? hId, int? aId, int? sId)
				{
					int daysDiff = Math.Abs((otherMatchDate.Date - testDate).Days);

					bool teamConflict = (hId == homeId || aId == homeId || hId == awayId || aId == awayId) && daysDiff <= 2;
					bool stadiumConflict = sId == stadiumId && daysDiff <= 1;

					return teamConflict || stadiumConflict;
				}

				foreach (var em in existingMatches)
				{
					if (HasConflict(em.StartDate, em.HomeClubId, em.AwayClubId, em.StadiumId))
					{
						isValid = false;
						break;
					}
				}

				if (isValid)
				{
					foreach (var pm in proposed)
					{
						if (HasConflict(pm.MatchDate, pm.HomeClubId, pm.AwayClubId, pm.StadiumId))
						{
							isValid = false;
							break;
						}
					}
				}

				if (isValid)
				{
					int hour = 12 + (matchesOnThisDay * 2);
					DateTime result = new DateTime(testDate.Year, testDate.Month, testDate.Day, hour, 0, 0);
					return DateTime.SpecifyKind(result, DateTimeKind.Utc);
				}

				testDate = testDate.AddDays(1);
			}
			return DateTime.MinValue;
		}

		public async Task<Result<bool>> CreateLeagueWithSchedule(LeagueCreateDTO request)
		{
			var rangeStart = DateTime.SpecifyKind(request.StartDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
			var rangeEnd = DateTime.SpecifyKind(request.EndDate.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc);

			var matchesPerDay = request.ApprovedMatches.GroupBy(m => m.MatchDate.Date);
			if (matchesPerDay.Any(g => g.Count() > 5))
				return Result<bool>.Error("Затверджений розклад містить дні, в які заплановано більше 5 матчів");

			var existingMatches = await _context.Matches
				.Where(m => (request.ClubIds.Contains(m.HomeClubId!.Value) || request.ClubIds.Contains(m.AwayClubId!.Value))
							&& m.StartDate >= rangeStart  // Використовуємо UTC дату
							&& m.StartDate <= rangeEnd)    // Використовуємо UTC дату
				.Select(m => new { m.HomeClubId, m.AwayClubId, m.StadiumId, m.StartDate })
				.ToListAsync();

			for (int i = 0; i < request.ApprovedMatches.Count; i++)
			{
				var match1 = request.ApprovedMatches[i];

				for (int j = i + 1; j < request.ApprovedMatches.Count; j++)
				{
					var match2 = request.ApprovedMatches[j];
					int daysDiff = Math.Abs((match1.MatchDate.Date - match2.MatchDate.Date).Days);

					bool sameTeam = match1.HomeClubId == match2.HomeClubId || match1.HomeClubId == match2.AwayClubId ||
									match1.AwayClubId == match2.HomeClubId || match1.AwayClubId == match2.AwayClubId;

					if (sameTeam && daysDiff <= 2)
						return Result<bool>.Error($"Команди не мають достатньо відпочинку (мінімум 2 дні) між матчами {match1.MatchDate:dd.MM.yyyy} та {match2.MatchDate:dd.MM.yyyy}");

					if (match1.StadiumId == match2.StadiumId && daysDiff <= 1)
						return Result<bool>.Error($"Стадіон перевантажений. Необхідно мінімум 1 день перерви між матчами {match1.MatchDate:dd.MM.yyyy} та {match2.MatchDate:dd.MM.yyyy}");
				}

				foreach (var em in existingMatches)
				{
					int daysDiff = Math.Abs((match1.MatchDate.Date - em.StartDate.Date).Days);

					bool sameTeam = match1.HomeClubId == em.HomeClubId || match1.HomeClubId == em.AwayClubId ||
									match1.AwayClubId == em.HomeClubId || match1.AwayClubId == em.AwayClubId;

					if (sameTeam && daysDiff <= 2)
						return Result<bool>.Error($"Один із клубів має матч в іншій лізі надто близько до дати {match1.MatchDate:dd.MM.yyyy}");

					if (match1.StadiumId == em.StadiumId && daysDiff <= 1)
						return Result<bool>.Error($"Обраний стадіон зайнятий матчем іншої ліги надто близько до {match1.MatchDate:dd.MM.yyyy}");
				}
			}

			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				League newLeague = new League
				{
					Name = request.LeagueName,
					DateStart = request.StartDate,
					DateEnd = request.EndDate,
					LeagueType = LeagueType.Table
				};

				await _context.Leagues.AddAsync(newLeague);
				await _context.SaveChangesAsync();

				var standings = request.ClubIds.Select(clubId => new Standing { LeagueId = newLeague.LeagueId, ClubId = clubId }).ToList();
				await _context.Standings.AddRangeAsync(standings);

				var matches = request.ApprovedMatches.Select(m => new Match
				{
					LeagueId = newLeague.LeagueId,
					Round = (short)m.Round,
					HomeClubId = m.HomeClubId,
					AwayClubId = m.AwayClubId,
					StadiumId = m.StadiumId,
					RefereeFullName = "Пеллегріні",
					StartDate = m.MatchDate.Kind == DateTimeKind.Utc
								? m.MatchDate
								: DateTime.SpecifyKind(m.MatchDate, DateTimeKind.Utc),
					MatchStatus = MatchStatus.Scheduled
				}).ToList();

				await _context.Matches.AddRangeAsync(matches);
				await _context.SaveChangesAsync();

				await transaction.CommitAsync();
				return Result<bool>.Ok(true);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				// Логування помилки допоможе побачити, чи не вилетіло щось інше
				return Result<bool>.Error($"Помилка створення ліги: {ex.Message}");
			}
		}

		public async Task<Result<League>> UpdateLeagueName(int leagueId, string newName)
		{
			var league = await _context.Leagues.FirstOrDefaultAsync(l => l.LeagueId == leagueId);
			if (league == null) return Result<League>.Error("Лігу не знайдено");

			if (league.Name != newName)
			{
				if (await _context.Leagues.AnyAsync(l => EF.Functions.ILike(l.Name, newName) && l.DateStart == league.DateStart && l.DateEnd == league.DateEnd))
					return Result<League>.Error("Ліга з такою назвою та датами проведення вже існує");

				league.Name = newName;
				await _context.SaveChangesAsync();
			}

			return Result<League>.Ok(league);
		}

		public async Task<Result<bool>> DeleteLeague(int leagueId)
		{
			var league = await _context.Leagues
				.Include(l => l.Matches)
				.Include(l => l.Standings)
				.FirstOrDefaultAsync(l => l.LeagueId == leagueId);

			if (league == null) return Result<bool>.Error("Лігу не знайдено");

			if (league.Matches.Any(m => m.MatchStatus == MatchStatus.Live || m.MatchStatus == MatchStatus.Finished))
				return Result<bool>.Error("Неможливо видалити лігу, оскільки в ній вже є активні або завершені матчі");

			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				_context.Matches.RemoveRange(league.Matches);
				_context.Standings.RemoveRange(league.Standings);
				_context.Leagues.Remove(league);

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
				return Result<bool>.Ok(true);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Result<bool>.Error($"Помилка бази даних при видаленні: {ex.Message}");
			}
		}

		public async Task<Result<LeagueGetDTO>> GetFullLeagueById(int leagueId)
		{
			try
			{
				var league = await _context.Leagues
					.AsNoTracking()
					.FirstOrDefaultAsync(l => l.LeagueId == leagueId);

				if (league == null) return Result<LeagueGetDTO>.Error("Лігу не знайдено");

				return Result<LeagueGetDTO>.Ok(new LeagueGetDTO
				{
					LeagueId = league.LeagueId,
					Name = league.Name
				});
			}
			catch (Exception) { return Result<LeagueGetDTO>.Error("Помилка при пошуку ліги"); }
		}
	}
}
using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using ASP;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ADO.Controllers
{
	[ApiController]
	[Route("goalasso-football/leagues")]
	public class LeaguesController : ControllerBase
	{
		private readonly PostgresContext _context;
		private readonly LeaguesRepository _leaguesRepository;
		private readonly LeagueClubsRepository _leagueClubsRepository;
		private readonly StandingsRepository _standingsRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly StadiumsRepository _stadiumsRepository;
		private readonly MatchesRepository _matchesRepository;
		private readonly MatchStatusHistoriesRepository _matchStatusHistoriesRepository;
		private readonly DomainHelper _domainHelper;

		public LeaguesController(
			PostgresContext context,
			LeaguesRepository leaguesRepository,
			LeagueClubsRepository leagueClubsRepository,
			StandingsRepository standingsRepository,
			ClubsRepository clubsRepository,
			StadiumsRepository stadiumsRepository,
			MatchesRepository matchesRepository,
			MatchStatusHistoriesRepository matchStatusHistoriesRepository,
			DomainHelper domainHelper)
		{
			_context = context;
			_leaguesRepository = leaguesRepository;
			_leagueClubsRepository = leagueClubsRepository;
			_standingsRepository = standingsRepository;
			_clubsRepository = clubsRepository;
			_stadiumsRepository = stadiumsRepository;
			_matchesRepository = matchesRepository;
			_matchStatusHistoriesRepository = matchStatusHistoriesRepository;
			_domainHelper = domainHelper;
		}

		[HttpGet]
		public async Task<IActionResult> GetLeagueById([FromQuery] int leagueId)
		{
			var league = await _leaguesRepository.GetById(leagueId);
			if (league == null) return NotFound("Лігу не знайдено");

			var standings = await _standingsRepository.GetByLeagueId(leagueId);
			var matches = await _matchesRepository.GetByLeagueId(leagueId);

			var clubIds = standings.Select(s => s.ClubId)
				.Concat(matches.SelectMany(m => new[] { m.HomeClubId, m.AwayClubId }));

			if (league.WinnerClubId.HasValue)
			{
				clubIds = clubIds.Append(league.WinnerClubId.Value);
			}

			var clubs = await _clubsRepository.GetByIds(clubIds);
			var statusHistories = await _matchStatusHistoriesRepository.GetByMatchIds(matches.Select(m => m.MatchId));

			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			string? winnerName = league.WinnerClubId.HasValue && clubs.TryGetValue(league.WinnerClubId.Value, out var winnerClub)
				? winnerClub.Name
				: null;

			var standingDtos = standings.Select(s =>
			{
				clubs.TryGetValue(s.ClubId, out var club);
				int wins = (int)s.Wins;
				int draws = (int)s.Draws;
				int loses = (int)s.Loses;
				int goalsScored = (int)s.GoalsScored;
				int goalsConceded = (int)s.GoalsConceded;

				return new StandingDTO
				{
					ClubId = s.ClubId,
					Name = club?.Name ?? string.Empty,
					Logo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", club?.LogoPhoto, "default_club.png"),
					Games = wins + draws + loses,
					Wins = wins,
					Draws = draws,
					Loses = loses,
					GoalsScored = goalsScored,
					GoalsConceded = goalsConceded,
					GoalDifference = goalsScored - goalsConceded,
					Points = (wins * 3) + draws
				};
			})
			.OrderByDescending(s => s.Points)
			.ThenByDescending(s => s.GoalDifference)
			.ThenByDescending(s => s.GoalsScored)
			.ToList();

			var matchPreviews = _domainHelper.BuildMatchPreviews(matches, clubs, statusHistories, scheme, host);

			return Ok(new LeagueDTO
			{
				LeagueId = league.LeagueId,
				LeagueName = league.Name,
				StartDate = league.DateStart,
				EndDate = league.DateEnd,
				Winner = winnerName,
				LogoPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "leagues", league.LogoPhoto, "default_league.png"),
				Standings = standingDtos,
				MatchPreviews = matchPreviews
			});
		}

		[HttpGet("previews")]
		public async Task<IActionResult> GetAllLeagues([FromQuery] bool isActive = true)
		{
			var result = await _leaguesRepository.GetAllLeagues(isActive);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpPost("generate-draft-schedule")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GenerateDraft([FromBody] LeagueGenerateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.LeagueName))
				return BadRequest("Назва ліги не може бути порожньою");

			string leagueName = request.LeagueName.Trim();
			DateTime utcStart = DateTime.SpecifyKind(request.StartDate.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
			DateTime utcEnd = DateTime.SpecifyKind(request.EndDate.ToDateTime(new TimeOnly(23, 59)), DateTimeKind.Utc);

			if (utcStart <= DateTime.UtcNow)
				return BadRequest("Дата початку ліги повинна бути у майбутньому");

			if (request.EndDate <= request.StartDate)
				return BadRequest("Дата початку має бути раніше дати завершення");

			var distinctClubIds = request.ClubIds.Distinct().ToList();
			if (distinctClubIds.Count < 2)
				return BadRequest("Для створення ліги потрібно мінімум 2 різні активні клуби");

			if (await _leaguesRepository.ExistsByNameAndYear(leagueName, request.StartDate.Year))
				return BadRequest("Ліга з такою назвою у цьому році вже існує");

			var clubsDict = await _clubsRepository.GetByIds(distinctClubIds, activeOnly: true);
			if (clubsDict.Count != distinctClubIds.Count)
				return BadRequest("Деякі з обраних клубів не знайдено або деактивовано");

			var clubs = distinctClubIds.Select(id => clubsDict[id]).ToList();
			var existingMatches = await _matchesRepository.GetMatchesForClubsInRange(distinctClubIds, utcStart, utcEnd);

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
					short currentRoundNumber = (short)((cycle * totalRounds) + round + 1);
					DateTime maxDateInThisRound = roundSearchStart;

					for (int i = 0; i < numClubs / 2; i++)
					{
						int homeIdx = clubIndices[i];
						int awayIdx = clubIndices[numClubs - 1 - i];

						if (hasBye && (homeIdx == numClubs - 1 || awayIdx == numClubs - 1)) continue;

						var homeClub = clubs[cycle == 0 ? homeIdx : awayIdx];
						var awayClub = clubs[cycle == 0 ? awayIdx : homeIdx];

						DateTime matchDate = FindValidDate(
							roundSearchStart,
							utcEnd,
							homeClub.ClubId,
							awayClub.ClubId,
							homeClub.StadiumId,
							existingMatches,
							proposedMatches);

						if (matchDate == DateTime.MinValue)
						{
							return BadRequest($"Не вистачає вільних дат для матчу {homeClub.Name} - {awayClub.Name} у {currentRoundNumber} турі");
						}

						proposedMatches.Add(new ProposedMatchDTO
						{
							Round = currentRoundNumber,
							HomeClubId = homeClub.ClubId,
							HomeClubName = homeClub.Name,
							AwayClubId = awayClub.ClubId,
							AwayClubName = awayClub.Name,
							StadiumId = homeClub.StadiumId,
							PlannedDate = matchDate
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
				.ThenBy(m => m.PlannedDate)
				.ToList();

			return Ok(sortedResult);
		}

		[HttpPost("finalize-create-league")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> FinalizeCreate([FromBody] LeagueCreateRequest request)
		{
			if (request == null || request.ApprovedMatches == null || request.ApprovedMatches.Count == 0)
				return BadRequest("Розклад не може бути порожнім.");

			if (string.IsNullOrWhiteSpace(request.LeagueName))
				return BadRequest("Назва ліги не може бути порожньою.");

			DateOnly startDate = DateOnly.FromDateTime(request.StartDate);
			DateOnly endDate = DateOnly.FromDateTime(request.EndDate);
			if (endDate <= startDate)
				return BadRequest("Дата завершення ліги має бути пізнішою за дату початку.");

			var distinctClubIds = request.ClubIds.Distinct().ToList();
			if (distinctClubIds.Count < 2)
				return BadRequest("У лізі має бути щонайменше 2 клуби.");

			var clubsDict = await _clubsRepository.GetByIds(distinctClubIds, activeOnly: true);
			if (clubsDict.Count != distinctClubIds.Count)
				return BadRequest("Деякі з обраних клубів не знайдено або деактивовано.");

			var stadiumIds = request.ApprovedMatches.Select(m => m.StadiumId).Distinct().ToList();
			var stadiumsDict = await _stadiumsRepository.GetByIds(stadiumIds, activeOnly: true);
			if (stadiumsDict.Count != stadiumIds.Count)
				return BadRequest("Деякі стадіони з розкладу не знайдено або деактивовано.");

			var clubIdSet = distinctClubIds.ToHashSet();
			var normalizedMatches = new List<ProposedMatchDTO>(request.ApprovedMatches.Count);

			DateTime rangeStart = DateTime.SpecifyKind(startDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
			DateTime rangeEnd = DateTime.SpecifyKind(endDate.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc);

			foreach (var m in request.ApprovedMatches)
			{
				DateTime rawDate = m.GetPlannedDate();
				if (rawDate == default)
					return BadRequest("Кожен матч у розкладі повинен мати дату та час проведення.");

				DateTime plannedUtc = rawDate.Kind == DateTimeKind.Utc
					? rawDate
					: rawDate.ToUniversalTime();

				if (m.HomeClubId == m.AwayClubId)
					return BadRequest("Клуб не може грати сам із собою.");

				if (!clubIdSet.Contains(m.HomeClubId) || !clubIdSet.Contains(m.AwayClubId))
					return BadRequest("Усі клуби в матчах повинні належати до списку клубів ліги.");

				if (plannedUtc < rangeStart || plannedUtc > rangeEnd)
					return BadRequest($"Дата матчу {plannedUtc:dd.MM.yyyy} виходить за межі дат проведення ліги.");

				normalizedMatches.Add(new ProposedMatchDTO
				{
					HomeClubId = m.HomeClubId,
					HomeClubName = m.HomeClubName,
					AwayClubId = m.AwayClubId,
					AwayClubName = m.AwayClubName,
					StadiumId = m.StadiumId,
					Round = m.Round,
					PlannedDate = plannedUtc
				});
			}

			if (normalizedMatches.GroupBy(m => m.PlannedDate.Date).Any(g => g.Count() > 5))
				return BadRequest("Затверджений розклад містить дні, в які заплановано більше 5 матчів.");

			var existingMatches = await _matchesRepository.GetMatchesForClubsInRange(distinctClubIds, rangeStart, rangeEnd);

			for (int i = 0; i < normalizedMatches.Count; i++)
			{
				var match1 = normalizedMatches[i];

				for (int j = i + 1; j < normalizedMatches.Count; j++)
				{
					var match2 = normalizedMatches[j];
					int daysDiff = Math.Abs((match1.PlannedDate.Date - match2.PlannedDate.Date).Days);

					bool sameTeam = match1.HomeClubId == match2.HomeClubId || match1.HomeClubId == match2.AwayClubId ||
									match1.AwayClubId == match2.HomeClubId || match1.AwayClubId == match2.AwayClubId;

					if (sameTeam && daysDiff <= 2)
						return BadRequest($"Команди не мають достатньо відпочинку (мінімум 2 дні) між матчами {match1.PlannedDate:dd.MM.yyyy} та {match2.PlannedDate:dd.MM.yyyy}");

					if (match1.StadiumId == match2.StadiumId && daysDiff <= 1)
						return BadRequest($"Стадіон перевантажений. Необхідно мінімум 1 день перерви між матчами {match1.PlannedDate:dd.MM.yyyy} та {match2.PlannedDate:dd.MM.yyyy}");
				}

				foreach (var em in existingMatches)
				{
					int daysDiff = Math.Abs((match1.PlannedDate.Date - em.PlannedDate.Date).Days);

					bool sameTeam = match1.HomeClubId == em.HomeClubId || match1.HomeClubId == em.AwayClubId ||
									match1.AwayClubId == em.HomeClubId || match1.AwayClubId == em.AwayClubId;

					if (sameTeam && daysDiff <= 2)
						return BadRequest($"Один із клубів має матч в іншій лізі надто близько до дати {match1.PlannedDate:dd.MM.yyyy}");

					if (match1.StadiumId == em.StadiumId && daysDiff <= 1)
						return BadRequest($"Обраний стадіон зайнятий матчем іншої ліги надто близько до {match1.PlannedDate:dd.MM.yyyy}");
				}
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var newLeague = new League
				{
					Name = request.LeagueName.Trim(),
					LogoPhoto = string.IsNullOrWhiteSpace(request.LogoPhoto) ? null : request.LogoPhoto.Trim(),
					DateStart = startDate,
					DateEnd = endDate
				};

				await _leaguesRepository.CreateLeague(newLeague);

				var leagueClubs = distinctClubIds.Select(clubId => new LeagueClub
				{
					LeagueId = newLeague.LeagueId,
					ClubId = clubId
				}).ToList();

				await _leagueClubsRepository.AddRange(leagueClubs);

				DateTime now = DateTime.UtcNow;
				var matches = normalizedMatches.Select(m => new Match
				{
					LeagueId = newLeague.LeagueId,
					Round = m.Round,
					HomeClubId = m.HomeClubId,
					HomeCoachId = clubsDict[m.HomeClubId].CoachId,
					AwayClubId = m.AwayClubId,
					AwayCoachId = clubsDict[m.AwayClubId].CoachId,
					StadiumId = m.StadiumId,
					RefereeFullName = "Пеллегріні",
					PlannedDate = m.PlannedDate,
					MatchStatus = MatchStatus.Scheduled
				}).ToList();

				await _matchesRepository.CreateMatchesRange(matches);

				var statusHistories = matches.Select(m => new MatchStatusHistory
				{
					MatchId = m.MatchId,
					MatchStatus = MatchStatus.Scheduled,
					ChangedAt = now
				}).ToList();

				await _matchStatusHistoriesRepository.AddRange(statusHistories);

				await transaction.CommitAsync();
				return Ok(new { message = "Лігу та розклад успішно створено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення ліги"));
			}
		}

		[HttpPut("update")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateName([FromBody] LeagueUpdateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.Name))
				return BadRequest("Назва ліги не може бути порожньою");

			try
			{
				var league = await _leaguesRepository.GetById(request.LeagueId);
				if (league == null) return BadRequest("Лігу не знайдено");

				var result = await _leaguesRepository.UpdateLeague(league, new LeagueUpdateDTO
				{
					LeagueId = request.LeagueId,
					Name = request.Name.Trim(),
					Logo = string.IsNullOrWhiteSpace(request.Logo) ? null : request.Logo.Trim()
				});

				return result.ErrorMessage == null ? Ok(result.Entity) : BadRequest(result.ErrorMessage);
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення ліги"));
			}
		}

		[HttpDelete("deactivate/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var league = await _leaguesRepository.GetById(id);
				if (league == null) return BadRequest("Лігу не знайдено");

				// Тригер БД trg_league_before_delete перевіряє відсутність активних або завершених матчів
				await _leaguesRepository.DeleteLeague(league);
				return Ok();
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка видалення ліги"));
			}
		}

		[HttpGet("full-info")]
		public async Task<IActionResult> GetFullLeagueById([FromQuery] int leagueId)
		{
			var result = await _leaguesRepository.GetFullLeagueById(leagueId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}

		private static DateTime FindValidDate(
			DateTime startSearchDate,
			DateTime maxEndDate,
			int homeId,
			int awayId,
			int stadiumId,
			List<Match> existingMatches,
			List<ProposedMatchDTO> proposed)
		{
			DateTime testDate = startSearchDate.Date;

			while (testDate <= maxEndDate.Date)
			{
				int matchesOnThisDay = proposed.Count(p => p.PlannedDate.Date == testDate);
				if (matchesOnThisDay >= 5)
				{
					testDate = testDate.AddDays(1);
					continue;
				}

				bool HasConflict(DateTime otherMatchDate, int hId, int aId, int sId)
				{
					int daysDiff = Math.Abs((otherMatchDate.Date - testDate).Days);
					bool teamConflict = (hId == homeId || aId == homeId || hId == awayId || aId == awayId) && daysDiff <= 2;
					bool stadiumConflict = sId == stadiumId && daysDiff <= 1;
					return teamConflict || stadiumConflict;
				}

				bool isValid = !existingMatches.Any(em => HasConflict(em.PlannedDate, em.HomeClubId, em.AwayClubId, em.StadiumId))
							&& !proposed.Any(pm => HasConflict(pm.PlannedDate, pm.HomeClubId, pm.AwayClubId, pm.StadiumId));

				if (isValid)
				{
					int hour = 12 + (matchesOnThisDay * 2);
					return DateTime.SpecifyKind(new DateTime(testDate.Year, testDate.Month, testDate.Day, hour, 0, 0), DateTimeKind.Utc);
				}

				testDate = testDate.AddDays(1);
			}

			return DateTime.MinValue;
		}
	}
}

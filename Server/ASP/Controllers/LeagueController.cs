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
		private readonly RefereesRepository _refereesRepository;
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
			RefereesRepository refereesRepository,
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
			_refereesRepository = refereesRepository;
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

			var matchPreviews = matches
				.GroupBy(m => m.Round)
				.OrderBy(g => g.Key)
				.Select(g =>
				{
					var roundMatches = g.OrderBy(m => m.PlannedDate).ToList();
					return new RoundMatchPreviewDTO
					{
						Round = g.Key,
						Matches = _domainHelper.BuildMatchPreviews(roundMatches, clubs, statusHistories, scheme, host)
					};
				})
				.ToList();

			return Ok(new LeagueDTO
			{
				LeagueId = league.LeagueId,
				LeagueName = league.Name,
				StartDate = league.DateStart,
				EndDate = league.DateEnd,
				WinnerClubId = league.WinnerClubId,
				Winner = winnerName,
				LogoPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "leagues", league.LogoPhoto, "default_league.png"),
				Standings = standingDtos,
				MatchPreviews = matchPreviews
			});
		}

		[HttpPost("generate-draft-schedule")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GenerateDraft([FromBody] LeagueGenerateRequest request)
		{
			string? nameError = InputValidationHelper.ValidateLeagueName(request.LeagueName);
			if (nameError != null)
				return BadRequest(nameError);

			string leagueName = request.LeagueName.Trim();
			DateTime utcStart = DateTime.SpecifyKind(request.StartDate.ToDateTime(new TimeOnly(10, 0)), DateTimeKind.Utc);
			DateTime utcEnd = DateTime.SpecifyKind(request.EndDate.ToDateTime(new TimeOnly(23, 59)), DateTimeKind.Utc);

			if (utcStart <= DateTime.UtcNow)
				return BadRequest("Дата початку ліги повинна бути у майбутньому");

			if (request.EndDate <= request.StartDate)
				return BadRequest("Дата початку має бути раніше дати завершення");

			var distinctClubIds = request.ClubIds.Distinct().ToList();
			if (distinctClubIds.Count < 10)
				return BadRequest("Для створення ліги потрібно мінімум 10 різних активних клубів");

			if (await _leaguesRepository.ExistsByNameAndYear(leagueName, request.StartDate.Year))
				return BadRequest("Ліга з такою назвою у цьому році вже існує");

			var clubsDict = await _clubsRepository.GetByIds(distinctClubIds, activeOnly: true);
			if (clubsDict.Count != distinctClubIds.Count)
				return BadRequest("Деякі з обраних клубів не знайдено або деактивовано");

			var activeReferees = await _refereesRepository.GetAll(activeOnly: true);
			if (activeReferees.Count == 0)
				return BadRequest("У системі немає активних суддів для формування розкладу");

			var clubs = distinctClubIds.Select(id => clubsDict[id]).ToList();
			string scheme = Request.Scheme;
			string host = Request.Host.Value;
			var clubLogos = clubs.ToDictionary(
				c => c.ClubId,
				c => ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", c.LogoPhoto, "default_club.png"));
			var existingMatches = await _matchesRepository.GetMatchesInDateRange(utcStart.AddDays(-5), utcEnd.AddDays(5));

			var proposedMatches = new List<ProposedMatchDTO>();

			int numClubs = clubs.Count;
			bool hasBye = numClubs % 2 != 0;
			if (hasBye) numClubs++;

			int[] clubIndices = Enumerable.Range(0, numClubs).ToArray();
			int totalRounds = numClubs - 1;
			int totalLeagueRounds = totalRounds * 2;
			DateTime roundSearchStart = utcStart.Date;

			for (int cycle = 0; cycle < 2; cycle++)
			{
				for (int round = 0; round < totalRounds; round++)
				{
					short currentRoundNumber = (short)((cycle * totalRounds) + round + 1);
					int remainingRounds = totalLeagueRounds - ((cycle * totalRounds) + round);
					int availableDays = Math.Max(1, (utcEnd.Date - roundSearchStart.Date).Days + 1);
					int spareDays = availableDays - ((remainingRounds - 1) * 3);

					var roundPairings = new List<(Club Home, Club Away)>();
					for (int i = 0; i < numClubs / 2; i++)
					{
						int homeIdx = clubIndices[i];
						int awayIdx = clubIndices[numClubs - 1 - i];

						if (hasBye && (homeIdx == numClubs - 1 || awayIdx == numClubs - 1)) continue;

						var homeClub = clubs[cycle == 0 ? homeIdx : awayIdx];
						var awayClub = clubs[cycle == 0 ? awayIdx : homeIdx];
						roundPairings.Add((homeClub, awayClub));
					}

					int spreadDays = spareDays >= 3 ? Math.Min(3, Math.Max(2, roundPairings.Count / 2)) : 1;
					int preferredMaxPerDay = spreadDays > 1
						? Math.Max(2, (int)Math.Ceiling((double)roundPairings.Count / spreadDays))
						: 6;

					DateTime maxDateInThisRound = roundSearchStart;

					for (int mIdx = 0; mIdx < roundPairings.Count; mIdx++)
					{
						var (homeClub, awayClub) = roundPairings[mIdx];
						DateTime preferredStart = spreadDays > 1
							? roundSearchStart.AddDays(mIdx % spreadDays)
							: roundSearchStart;
						if (preferredStart > utcEnd.Date)
						{
							preferredStart = roundSearchStart;
						}

						var (matchDate, refereeId) = FindValidDateAndReferee(
							roundSearchStart,
							preferredStart,
							utcEnd,
							homeClub.ClubId,
							awayClub.ClubId,
							homeClub.StadiumId,
							activeReferees,
							existingMatches,
							proposedMatches,
							preferredMaxPerDay);

						if (matchDate == DateTime.MinValue || refereeId == 0)
						{
							return BadRequest($"Не вистачає вільних дат або суддів (мін. 5 вихідних днів) для матчу {homeClub.Name} - {awayClub.Name} у {currentRoundNumber} турі");
						}

						proposedMatches.Add(new ProposedMatchDTO
						{
							Round = currentRoundNumber,
							HomeClubId = homeClub.ClubId,
							HomeClubName = homeClub.Name,
							HomeClubLogo = clubLogos[homeClub.ClubId],
							AwayClubId = awayClub.ClubId,
							AwayClubName = awayClub.Name,
							AwayClubLogo = clubLogos[awayClub.ClubId],
							StadiumId = homeClub.StadiumId,
							RefereeId = refereeId,
							PlannedDate = matchDate
						});

						if (matchDate > maxDateInThisRound) maxDateInThisRound = matchDate;
					}

					roundSearchStart = maxDateInThisRound.Date.AddDays(3);
					if (roundSearchStart > utcEnd.Date) roundSearchStart = utcStart.Date;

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
		public async Task<IActionResult> FinalizeCreate([FromForm] LeagueFinalizeFormRequest formRequest)
		{
			if (formRequest == null || string.IsNullOrWhiteSpace(formRequest.PayloadJson))
				return BadRequest("Дані ліги не можуть бути порожніми.");

			LeagueCreateRequest? request;
			try
			{
				request = System.Text.Json.JsonSerializer.Deserialize<LeagueCreateRequest>(
					formRequest.PayloadJson,
					new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			}
			catch (System.Text.Json.JsonException)
			{
				return BadRequest("Некоректний формат даних ліги.");
			}

			if (request == null || request.ApprovedMatches == null || request.ApprovedMatches.Count == 0)
				return BadRequest("Розклад не може бути порожнім.");

			string? nameError = InputValidationHelper.ValidateLeagueName(request.LeagueName);
			if (nameError != null)
				return BadRequest(nameError);

			DateOnly startDate = DateOnly.FromDateTime(request.StartDate);
			DateOnly endDate = DateOnly.FromDateTime(request.EndDate);
			if (endDate <= startDate)
				return BadRequest("Дата завершення ліги має бути пізнішою за дату початку.");

			var distinctClubIds = request.ClubIds.Distinct().ToList();
			if (distinctClubIds.Count < 10)
				return BadRequest("У лізі має бути щонайменше 10 клубів.");

			var clubsDict = await _clubsRepository.GetByIds(distinctClubIds, activeOnly: true);
			if (clubsDict.Count != distinctClubIds.Count)
				return BadRequest("Деякі з обраних клубів не знайдено або деактивовано.");

			var stadiumIds = request.ApprovedMatches.Select(m => m.StadiumId).Distinct().ToList();
			var stadiumsDict = await _stadiumsRepository.GetByIds(stadiumIds, activeOnly: true);
			if (stadiumsDict.Count != stadiumIds.Count)
				return BadRequest("Деякі стадіони з розкладу не знайдено або деактивовано.");

			var activeReferees = await _refereesRepository.GetAll(activeOnly: true);
			if (activeReferees.Count == 0)
				return BadRequest("У системі немає активних суддів для проведення ліги");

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
					RefereeId = m.RefereeId,
					Round = m.Round,
					PlannedDate = plannedUtc
				});
			}

			if (normalizedMatches.GroupBy(m => m.PlannedDate.Date).Any(g => g.Count() > 6))
				return BadRequest("Затверджений розклад містить дні, в які заплановано більше 6 матчів.");

			var existingMatches = await _matchesRepository.GetMatchesInDateRange(rangeStart.AddDays(-5), rangeEnd.AddDays(5));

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

			var activeRefereeIds = activeReferees.Select(r => r.RefereeId).ToHashSet();
			var assignedRefereeIds = new int[normalizedMatches.Count];

			bool CanRefereeWorkMatch(int refId, DateTime matchDate)
			{
				if (existingMatches.Any(em => em.RefereeId == refId && Math.Abs((em.PlannedDate.Date - matchDate.Date).Days) <= 5))
					return false;

				for (int j = 0; j < normalizedMatches.Count; j++)
				{
					if (assignedRefereeIds[j] == refId && Math.Abs((normalizedMatches[j].PlannedDate.Date - matchDate.Date).Days) <= 5)
						return false;
				}

				return true;
			}

			for (int i = 0; i < normalizedMatches.Count; i++)
			{
				int candidateId = normalizedMatches[i].RefereeId;
				if (candidateId > 0 && activeRefereeIds.Contains(candidateId) && CanRefereeWorkMatch(candidateId, normalizedMatches[i].PlannedDate))
				{
					assignedRefereeIds[i] = candidateId;
				}
			}

			for (int i = 0; i < normalizedMatches.Count; i++)
			{
				if (assignedRefereeIds[i] != 0) continue;

				DateTime matchDate = normalizedMatches[i].PlannedDate;
				var eligibleReferees = activeReferees
					.Where(r => CanRefereeWorkMatch(r.RefereeId, matchDate))
					.ToList();

				if (eligibleReferees.Count == 0)
					return BadRequest($"Немає вільного судді з щонайменше 5 вихідними днями для матчу {normalizedMatches[i].HomeClubName} - {normalizedMatches[i].AwayClubName} ({matchDate:dd.MM.yyyy})");

				assignedRefereeIds[i] = eligibleReferees[Random.Shared.Next(eligibleReferees.Count)].RefereeId;
			}

			if (formRequest.LogoFile != null)
			{
				string? pngError = InputValidationHelper.ValidatePngFile(formRequest.LogoFile);
				if (pngError != null) return BadRequest(pngError);
			}

			bool hasLogoFile = formRequest.LogoFile != null && formRequest.LogoFile.Length > 0;
			string? providedLogoPhoto = string.IsNullOrWhiteSpace(request.LogoPhoto) ? null : request.LogoPhoto.Trim();
			if (!hasLogoFile && providedLogoPhoto == null)
				return BadRequest("Логотип ліги є обов'язковим.");

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				string logoFileName = hasLogoFile
					? await ImageManager.SaveImageAsync(formRequest.LogoFile!, "leagues")
					: providedLogoPhoto!;

				var newLeague = new League
				{
					Name = request.LeagueName.Trim(),
					LogoPhoto = logoFileName,
					DateStart = startDate,
					DateEnd = endDate
				};

				var createResult = await _leaguesRepository.CreateLeague(newLeague);
				if (createResult.ErrorMessage != null)
				{
					await transaction.RollbackAsync();
					return BadRequest(createResult.ErrorMessage);
				}

				var leagueClubs = distinctClubIds.Select(clubId => new LeagueClub
				{
					LeagueId = newLeague.LeagueId,
					ClubId = clubId
				}).ToList();

				await _leagueClubsRepository.AddRange(leagueClubs);

				DateTime now = DateTime.UtcNow;
				var matches = normalizedMatches.Select((m, idx) => new Match
				{
					LeagueId = newLeague.LeagueId,
					Round = m.Round,
					HomeClubId = m.HomeClubId,
					HomeCoachId = clubsDict[m.HomeClubId].CoachId,
					AwayClubId = m.AwayClubId,
					AwayCoachId = clubsDict[m.AwayClubId].CoachId,
					StadiumId = m.StadiumId,
					RefereeId = assignedRefereeIds[idx],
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
		public async Task<IActionResult> UpdateName([FromForm] LeagueUpdateRequest request)
		{
			string? nameError = InputValidationHelper.ValidateLeagueName(request.Name);
			if (nameError != null)
				return BadRequest(nameError);

			if (request.LogoFile != null)
			{
				string? pngError = InputValidationHelper.ValidatePngFile(request.LogoFile);
				if (pngError != null) return BadRequest(pngError);
			}

			try
			{
				var league = await _leaguesRepository.GetById(request.LeagueId);
				if (league == null) return BadRequest("Лігу не знайдено");

				string? fileName = null;
				if (request.LogoFile != null && request.LogoFile.Length > 0)
				{
					fileName = await ImageManager.SaveImageAsync(request.LogoFile, "leagues");
				}

				var result = await _leaguesRepository.UpdateLeague(league, new LeagueUpdateDTO
				{
					LeagueId = request.LeagueId,
					Name = request.Name.Trim(),
					Logo = fileName
				});

				if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
				return Ok(new { message = "Дані ліги успішно оновлено", leagueId = result.Entity!.LeagueId });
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

				if (await _matchesRepository.HasActiveOrFinishedMatchesForLeague(id))
				{
					return BadRequest("Неможливо видалити лігу, в якій є активні або завершені матчі");
				}

				await _leaguesRepository.DeleteLeague(league);
				return Ok(new { deleted = true, message = "Лігу успішно видалено" });
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка видалення ліги"));
			}
		}

		[HttpGet("full-info")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetFullLeagueById([FromQuery] int leagueId)
		{
			var result = await _leaguesRepository.GetFullLeagueById(leagueId);
			if (result.ErrorMessage != null) return NotFound(result.ErrorMessage);

			var dto = result.Entity!;
			dto.LogoPhoto = ImageUrlHelper.ResolveImageUrl(
				Request.Scheme,
				Request.Host.Value,
				"leagues",
				dto.LogoPhoto,
				"default_league.png");

			return Ok(dto);
		}

		private static (DateTime MatchDate, int RefereeId) FindValidDateAndReferee(
			DateTime roundSearchStart,
			DateTime preferredSearchStart,
			DateTime maxEndDate,
			int homeId,
			int awayId,
			int stadiumId,
			List<Referee> activeReferees,
			List<Match> existingMatches,
			List<ProposedMatchDTO> proposed,
			int preferredMaxPerDay)
		{
			const int HardMaxMatchesPerDay = 6;

			(DateTime MatchDate, int RefereeId) SearchSlot(DateTime fromDate, DateTime toDate, int dailyCap)
			{
				DateTime testDate = fromDate.Date;

				while (testDate <= toDate.Date)
				{
					int matchesOnThisDay = proposed.Count(p => p.PlannedDate.Date == testDate);
					if (matchesOnThisDay >= dailyCap)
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

					bool isValidSlot = !existingMatches.Any(em => HasConflict(em.PlannedDate, em.HomeClubId, em.AwayClubId, em.StadiumId))
									&& !proposed.Any(pm => HasConflict(pm.PlannedDate, pm.HomeClubId, pm.AwayClubId, pm.StadiumId));

					if (isValidSlot)
					{
						var eligibleReferees = activeReferees
							.Where(r =>
								!existingMatches.Any(em => em.RefereeId == r.RefereeId && Math.Abs((em.PlannedDate.Date - testDate).Days) <= 5) &&
								!proposed.Any(pm => pm.RefereeId == r.RefereeId && Math.Abs((pm.PlannedDate.Date - testDate).Days) <= 5))
							.ToList();

						if (eligibleReferees.Count > 0)
						{
							int chosenRefereeId = eligibleReferees[Random.Shared.Next(eligibleReferees.Count)].RefereeId;
							int hour = 10 + (matchesOnThisDay * 2);
							var dt = DateTime.SpecifyKind(new DateTime(testDate.Year, testDate.Month, testDate.Day, hour, 0, 0), DateTimeKind.Utc);
							return (dt, chosenRefereeId);
						}
					}

					testDate = testDate.AddDays(1);
				}

				return (DateTime.MinValue, 0);
			}

			// 1. Намагаємося рівномірніше розкидати матчі туру по сусідніх днях (до preferredMaxPerDay)
			if (preferredMaxPerDay < HardMaxMatchesPerDay)
			{
				DateTime spreadHorizon = preferredSearchStart.Date.AddDays(3);
				if (spreadHorizon > maxEndDate.Date) spreadHorizon = maxEndDate.Date;

				var spreadResult = SearchSlot(preferredSearchStart, spreadHorizon, preferredMaxPerDay);
				if (spreadResult.MatchDate != DateTime.MinValue)
				{
					return spreadResult;
				}
			}

			// 2. Заповнюємо день до 6 матчів, лише якщо розкидати по днях не вдалося
			return SearchSlot(roundSearchStart, maxEndDate, HardMaxMatchesPerDay);
		}
	}
}

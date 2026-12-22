using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/matches")]
	public class MatchController : Controller
	{
		private readonly PostgresContext _context;
		private readonly MatchesRepository _matchesRepository;
		private readonly MatchStatusHistoriesRepository _matchStatusHistoriesRepository;
		private readonly LeaguesRepository _leaguesRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly CoachesRepository _coachesRepository;
		private readonly StadiumsRepository _stadiumsRepository;
		private readonly RefereesRepository _refereesRepository;
		private readonly PlayersRepository _playersRepository;
		private readonly SquadsRepository _squadsRepository;
		private readonly SquadPlayerStatusHistoriesRepository _squadPlayerStatusHistoriesRepository;
		private readonly GoalsRepository _goalsRepository;
		private readonly CardsRepository _cardsRepository;
		private readonly SubstitutionsRepository _substitutionsRepository;
		private readonly TransferAuctionsRepository _transferAuctionsRepository;
		private readonly DomainHelper _domainHelper;

		public MatchController(
			PostgresContext context,
			MatchesRepository matchesRepository,
			MatchStatusHistoriesRepository matchStatusHistoriesRepository,
			LeaguesRepository leaguesRepository,
			ClubsRepository clubsRepository,
			CoachesRepository coachesRepository,
			StadiumsRepository stadiumsRepository,
			RefereesRepository refereesRepository,
			PlayersRepository playersRepository,
			SquadsRepository squadsRepository,
			SquadPlayerStatusHistoriesRepository squadPlayerStatusHistoriesRepository,
			GoalsRepository goalsRepository,
			CardsRepository cardsRepository,
			SubstitutionsRepository substitutionsRepository,
			TransferAuctionsRepository transferAuctionsRepository,
			DomainHelper domainHelper)
		{
			_context = context;
			_matchesRepository = matchesRepository;
			_matchStatusHistoriesRepository = matchStatusHistoriesRepository;
			_leaguesRepository = leaguesRepository;
			_clubsRepository = clubsRepository;
			_coachesRepository = coachesRepository;
			_stadiumsRepository = stadiumsRepository;
			_refereesRepository = refereesRepository;
			_playersRepository = playersRepository;
			_squadsRepository = squadsRepository;
			_squadPlayerStatusHistoriesRepository = squadPlayerStatusHistoriesRepository;
			_goalsRepository = goalsRepository;
			_cardsRepository = cardsRepository;
			_substitutionsRepository = substitutionsRepository;
			_transferAuctionsRepository = transferAuctionsRepository;
			_domainHelper = domainHelper;
		}

		[HttpGet("match-previews")]
		public async Task<IActionResult> GetMatchPreviews(
			[FromQuery] DateOnly date,
			[FromQuery] int timezoneOffsetMinutes = 0,
			[FromQuery] MatchStatus? matchStatus = null,
			[FromQuery] int page = 1,
			[FromQuery] int pageSize = 20)
		{
			if (page < 1) page = 1;
			if (pageSize < 1 || pageSize > 100) pageSize = 20;
			if (timezoneOffsetMinutes < -720 || timezoneOffsetMinutes > 840)
				return BadRequest("Некоректний зсув часового поясу.");

			DateTime startUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddMinutes(-timezoneOffsetMinutes);
			DateTime endUtc = startUtc.AddDays(1);

			var pagedKeys = await _matchesRepository.GetPagedLeagueRoundKeys(startUtc, endUtc, matchStatus, page, pageSize);
			if (pagedKeys.Count == 0)
			{
				return Ok(new List<LeagueMatchPreviewDTO>());
			}

			var matches = await _matchesRepository.GetMatchesInRange(startUtc, endUtc, matchStatus);
			var leagues = await _leaguesRepository.GetByIds(pagedKeys.Select(k => k.LeagueId));
			var clubs = await _clubsRepository.GetByIds(matches.SelectMany(m => new[] { m.HomeClubId, m.AwayClubId }));
			var statusHistories = await _matchStatusHistoriesRepository.GetByMatchIds(matches.Select(m => m.MatchId));

			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			var result = pagedKeys.Select(key =>
			{
				leagues.TryGetValue(key.LeagueId, out var league);
				var groupMatches = matches
					.Where(m => m.LeagueId == key.LeagueId && m.Round == key.Round)
					.OrderBy(m => m.PlannedDate)
					.ToList();

				return new LeagueMatchPreviewDTO
				{
					League = new LeaguePreview
					{
						LeagueId = key.LeagueId,
						LeagueName = league?.Name ?? "Невідома ліга",
						LogoPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "leagues", league?.LogoPhoto, "default_league.png"),
						Round = key.Round
					},
					Matches = _domainHelper.BuildMatchPreviews(groupMatches, clubs, statusHistories, scheme, host)
				};
			})
			.Where(x => x.Matches.Count > 0)
			.ToList();

			return Ok(result);
		}

		[HttpGet]
		public async Task<IActionResult> GetMatchById([FromQuery] int matchId)
		{
			var match = await _matchesRepository.GetById(matchId);
			if (match == null) return NotFound("Матч не знайдено");

			var league = await _leaguesRepository.GetById(match.LeagueId);
			var clubs = await _clubsRepository.GetByIds(new[] { match.HomeClubId, match.AwayClubId });
			var coaches = await _coachesRepository.GetByIds(new[] { match.HomeCoachId, match.AwayCoachId });
			var stadium = await _stadiumsRepository.GetById(match.StadiumId);
			var referee = await _refereesRepository.GetById(match.RefereeId);
			var statusHistories = await _matchStatusHistoriesRepository.GetByMatchId(matchId);

			var acceptedSquad = await _squadsRepository.GetAcceptedByMatch(matchId);
			var players = await _playersRepository.GetByIds(acceptedSquad.Select(sp => sp.PlayerId));

			var squadPlayerIds = acceptedSquad.Select(sp => sp.SquadPlayerId).ToList();
			var squadPlayerMap = acceptedSquad.ToDictionary(sp => sp.SquadPlayerId);

			var goals = await _goalsRepository.GetBySquadPlayerIds(squadPlayerIds);
			var cards = await _cardsRepository.GetBySquadPlayerIds(squadPlayerIds);
			var substitutions = await _substitutionsRepository.GetBySquadPlayerIds(squadPlayerIds);

			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			clubs.TryGetValue(match.HomeClubId, out var homeClub);
			clubs.TryGetValue(match.AwayClubId, out var awayClub);
			coaches.TryGetValue(match.HomeCoachId, out var homeCoach);
			coaches.TryGetValue(match.AwayCoachId, out var awayCoach);

			DateTime? currentStatusChangedAt = statusHistories
				.Where(h => h.MatchStatus == match.MatchStatus)
				.OrderByDescending(h => h.ChangedAt)
				.Select(h => (DateTime?)h.ChangedAt)
				.FirstOrDefault();

			MatchClubPreview? BuildClubPreview(Club? club, Coach? coach, int? goalsCount, int clubId)
			{
				if (club == null) return null;

				var clubSquad = acceptedSquad.Where(sp => sp.ClubId == clubId).ToList();

				List<MatchPlayerPreview> MapPlayers(MatchPlayerType type) =>
					clubSquad
						.Where(sp => sp.MatchPlayerType == type)
						.Select(sp =>
						{
							players.TryGetValue(sp.PlayerId, out var player);
							return new MatchPlayerPreview
							{
								PlayerId = sp.PlayerId,
								PlayerName = player?.FullName ?? string.Empty,
								PlayerShirtName = player?.ShirtName ?? string.Empty,
								PlayerNumber = sp.ShirtNumber,
								IsCaptain = sp.IsCaptain,
								Position = sp.MatchPosition
							};
						})
						.ToList();

				var clubSquadIds = clubSquad.Select(sp => sp.SquadPlayerId).ToHashSet();

				var goalEvents = goals
					.Where(g => clubSquadIds.Contains(g.ScorerSquadPlayerId))
					.Select(g =>
					{
						var scorerSp = squadPlayerMap[g.ScorerSquadPlayerId];
						players.TryGetValue(scorerSp.PlayerId, out var scorerPlayer);

						string? tooltip = g.GoalType switch
						{
							GoalType.Normal => g.AssisterSquadPlayerId.HasValue &&
											   squadPlayerMap.TryGetValue(g.AssisterSquadPlayerId.Value, out var assisterSp) &&
											   players.TryGetValue(assisterSp.PlayerId, out var assisterPlayer)
								? assisterPlayer.FullName
								: null,
							GoalType.Penalty => "Пенальті",
							GoalType.OwnGoal => "Автогол",
							_ => null
						};

						return new Event
						{
							EventId = g.GoalId,
							PlayerId = scorerSp.PlayerId,
							PlayerName = scorerPlayer?.FullName ?? string.Empty,
							PlayerNumber = scorerSp.ShirtNumber,
							EventType = g.GoalType switch
							{
								GoalType.Normal => EventType.Goal,
								GoalType.Penalty => EventType.Penalty,
								_ => EventType.Autogoal
							},
							IsCancelled = g.IsCancelled,
							Tooltip = tooltip,
							Minute = g.Minute,
							AddedMinute = g.AddedMinute
						};
					});

				var cardEvents = cards
					.Where(c => clubSquadIds.Contains(c.ReceiverSquadPlayerId))
					.Select(c =>
					{
						var receiverSp = squadPlayerMap[c.ReceiverSquadPlayerId];
						players.TryGetValue(receiverSp.PlayerId, out var receiverPlayer);

						return new Event
						{
							EventId = c.CardId,
							PlayerId = receiverSp.PlayerId,
							PlayerName = receiverPlayer?.FullName ?? string.Empty,
							PlayerNumber = receiverSp.ShirtNumber,
							EventType = c.CardType switch
							{
								CardType.Yellow => EventType.Yellow,
								CardType.Red => EventType.Red,
								_ => EventType.SecondYellow
							},
							IsCancelled = false,
							Tooltip = c.Reason,
							Minute = c.Minute,
							AddedMinute = c.AddedMinute
						};
					});

				var subEvents = substitutions
					.Where(s => clubSquadIds.Contains(s.SubbedOnSquadPlayerId))
					.Select(s =>
					{
						var onSp = squadPlayerMap[s.SubbedOnSquadPlayerId];
						players.TryGetValue(onSp.PlayerId, out var onPlayer);

						string? offName = squadPlayerMap.TryGetValue(s.SubbedOffSquadPlayerId, out var offSp) &&
										  players.TryGetValue(offSp.PlayerId, out var offPlayer)
							? offPlayer.FullName
							: null;

						return new Event
						{
							EventId = s.SubstitutionId,
							PlayerId = onSp.PlayerId,
							PlayerName = onPlayer?.FullName ?? string.Empty,
							PlayerNumber = onSp.ShirtNumber,
							EventType = EventType.Substitution,
							IsCancelled = false,
							Tooltip = offName,
							Minute = s.Minute,
							AddedMinute = s.AddedMinute
						};
					});

				return new MatchClubPreview
				{
					ClubId = clubId,
					ClubName = club.Name,
					ClubLogo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", club.LogoPhoto, "default_club.png"),
					GoalsCount = goalsCount,
					CoachId = coach?.CoachId ?? 0,
					CoachName = coach?.Name ?? string.Empty,
					MainSquadPlayers = MapPlayers(MatchPlayerType.Starting),
					SubSquadPlayers = MapPlayers(MatchPlayerType.Substitute),
					Events = goalEvents
						.Concat(cardEvents)
						.Concat(subEvents)
						.OrderBy(e => e.Minute)
						.ThenBy(e => e.AddedMinute ?? 0)
						.ToList()
				};
			}

			return Ok(new MatchDTO
			{
				MatchId = match.MatchId,
				StartDate = match.PlannedDate,
				MatchStatus = match.MatchStatus,
				CurrentStatusChangedAt = currentStatusChangedAt,
				LeaguePreview = new LeaguePreview
				{
					LeagueId = match.LeagueId,
					LeagueName = league?.Name ?? string.Empty,
					Round = match.Round,
					LogoPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "leagues", league?.LogoPhoto, "default_league.png")
				},
				StadiumId = match.StadiumId,
				StadiumName = stadium?.Name ?? string.Empty,
				RefereeId = match.RefereeId,
				RefereeName = referee?.FullName ?? string.Empty,
				RefereeCountry = referee?.Country ?? string.Empty,
				HomeClubPreview = BuildClubPreview(homeClub, homeCoach, match.HomeGoalsCount, match.HomeClubId),
				AwayClubPreview = BuildClubPreview(awayClub, awayCoach, match.AwayGoalsCount, match.AwayClubId)
			});
		}

		[HttpGet("club-players/{clubId}")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> GetClubPlayers(int clubId)
		{
			if (!User.IsInRole("Admin"))
			{
				var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
				if (authError != null) return StatusCode(403, authError);
				if (coachClub!.ClubId != clubId)
					return StatusCode(403, "Доступ дозволено лише до гравців власного клубу");
			}

			var players = await _playersRepository.GetClubPlayers(clubId);
			return Ok(players);
		}

		[HttpGet("existing-squad/{matchId}/{clubId}")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> GetExistingSquad(int matchId, int clubId)
		{
			if (!User.IsInRole("Admin"))
			{
				var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
				if (authError != null) return StatusCode(403, authError);
				if (coachClub!.ClubId != clubId)
					return StatusCode(403, "Доступ дозволено лише до заявки власного клубу");
			}

			var squadEntries = await _squadsRepository.GetByMatchAndClub(matchId, clubId);
			var players = await _playersRepository.GetByIds(squadEntries.Select(sp => sp.PlayerId));

			var result = squadEntries.Select(sp =>
			{
				players.TryGetValue(sp.PlayerId, out var player);
				return new SquadMemberModel
				{
					PlayerId = sp.PlayerId,
					PlayerName = player?.FullName ?? string.Empty,
					Position = sp.MatchPosition,
					ShirtNumber = sp.ShirtNumber,
					IsStarting = sp.MatchPlayerType == MatchPlayerType.Starting,
					IsCaptain = sp.IsCaptain,
					PlayerStatus = sp.PlayerStatus
				};
			}).ToList();

			return Ok(result);
		}

		[HttpPost("submit-squad")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> SubmitSquad([FromBody] SquadRequestDTO squad)
		{
			if (squad == null || squad.Squad.Count == 0)
				return BadRequest("Заявка не може бути порожньою");

			var (coach, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
			if (authError != null) return StatusCode(403, authError);

			if (coachClub!.ClubId != squad.ClubId)
				return StatusCode(403, "Ви можете подавати заявку на матч лише для власного клубу.");

			var match = await _matchesRepository.GetById(squad.MatchId);
			if (match == null || (match.HomeClubId != squad.ClubId && match.AwayClubId != squad.ClubId))
				return BadRequest("Клуб не бере участі в цьому матчі або матч не знайдено.");

			if (match.MatchStatus != MatchStatus.Scheduled)
				return BadRequest("Подавати або змінювати заявку можна лише до початку матчу.");

			var incomingPlayerIds = squad.Squad.Select(m => m.PlayerId).Distinct().ToList();
			if (incomingPlayerIds.Count != squad.Squad.Count)
				return BadRequest("У заявці не повинно бути дублікатів гравців.");
			var clubPlayers = await _playersRepository.GetByIds(incomingPlayerIds, activeOnly: true);

			if (clubPlayers.Count != incomingPlayerIds.Count || clubPlayers.Values.Any(p => p.ClubId != squad.ClubId))
				return BadRequest("У заявці містяться неіснуючі гравці або гравці, які не належать вашому клубу.");

			var suspendedPlayerIds = await GetSuspendedPlayerIdsAsync(match, squad.ClubId, incomingPlayerIds);

			DateOnly matchDay = DateOnly.FromDateTime(match.PlannedDate);
			foreach (var player in clubPlayers.Values)
			{
				if (!player.ContractEndDate.HasValue || matchDay > player.ContractEndDate.Value)
					return BadRequest($"Неможливо подати гравця '{player.FullName}': матч відбудеться після завершення його контракту.");

				if (await _transferAuctionsRepository.HasBlockingAuctionForPlayer(player.PlayerId))
					return BadRequest($"Неможливо подати гравця '{player.FullName}': він зараз виставлений на трансферний аукціон.");

				if (suspendedPlayerIds.Contains(player.PlayerId))
					return BadRequest($"Неможливо подати гравця '{player.FullName}': гравець дискваліфікований через червону або другу жовту картку у попередньому матчі ліги.");
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var existingDbPlayers = await _squadsRepository.GetByMatchAndClub(squad.MatchId, squad.ClubId);
				var acceptedDbByPlayerId = existingDbPlayers
					.Where(db => db.PlayerStatus == SquadPlayerStatus.Accepted)
					.ToDictionary(db => db.PlayerId);
				var acceptedDb = acceptedDbByPlayerId.Values.ToList();
				var incomingEditable = squad.Squad
					.Where(m => !acceptedDbByPlayerId.ContainsKey(m.PlayerId))
					.ToList();

				string? validationError = null;
				int effectiveStartingCount = acceptedDb.Count(p => p.MatchPlayerType == MatchPlayerType.Starting)
					+ incomingEditable.Count(m => m.IsStarting);
				int effectiveStartingGkCount = acceptedDb.Count(p => p.MatchPlayerType == MatchPlayerType.Starting && p.MatchPosition == MatchPosition.GK)
					+ incomingEditable.Count(m => m.IsStarting && m.Position == MatchPosition.GK);
				bool hasAcceptedCaptain = acceptedDb.Any(p => p.IsCaptain);
				int incomingCaptainCount = incomingEditable.Count(m => m.IsCaptain);

				if (effectiveStartingCount > 11)
				{
					validationError = $"У стартовому складі не може бути більше 11 гравців (передано {effectiveStartingCount}).";
				}
				else if (incomingEditable.Any(m => m.ShirtNumber <= 0 || m.ShirtNumber >= 100))
				{
					validationError = "Номери футболок мають бути в межах від 1 до 99.";
				}
				else
				{
					var allShirtNumbers = acceptedDb.Select(p => (int)p.ShirtNumber)
						.Concat(incomingEditable.Select(m => m.ShirtNumber))
						.ToList();
					if (allShirtNumbers.Distinct().Count() != allShirtNumbers.Count)
					{
						validationError = "Номери футболок мають бути унікальними.";
					}
					else if (effectiveStartingGkCount > 1)
					{
						validationError = "У стартовому складі може бути лише один воротар.";
					}
					else if (effectiveStartingCount == 11 && effectiveStartingGkCount == 0)
					{
						validationError = "Відсутній воротар у стартовому складі.";
					}
					else if (hasAcceptedCaptain && incomingCaptainCount > 0)
					{
						validationError = "Неможливо змінити капітана: капітан команди вже затверджений.";
					}
					else if (incomingEditable.Any(m => m.IsCaptain && !m.IsStarting))
					{
						validationError = "Капітаном може бути лише гравець стартового складу.";
					}
					else if (incomingCaptainCount > 1)
					{
						validationError = "У команді може бути лише один капітан.";
					}
				}

				if (validationError != null)
				{
					await transaction.RollbackAsync();
					return BadRequest(validationError);
				}

				var incomingSet = incomingPlayerIds.ToHashSet();

				var playersToRemove = existingDbPlayers
					.Where(db => !incomingSet.Contains(db.PlayerId) && db.PlayerStatus != SquadPlayerStatus.Accepted)
					.ToList();

				if (playersToRemove.Count > 0)
				{
					await _squadsRepository.RemoveRange(playersToRemove);
				}

				DateTime now = DateTime.UtcNow;
				var newlyAddedPlayers = new List<SquadPlayer>();
				var statusHistories = new List<SquadPlayerStatusHistory>();
				var existingUpdates = new List<(SquadPlayer Entity, SquadMemberModel Model)>();

				foreach (var m in squad.Squad)
				{
					var existing = existingDbPlayers.FirstOrDefault(db => db.PlayerId == m.PlayerId);

					if (existing != null)
					{
						if (existing.PlayerStatus == SquadPlayerStatus.Accepted)
						{
							continue;
						}

						existingUpdates.Add((existing, m));
					}
					else
					{
						var newSquadPlayer = new SquadPlayer
						{
							MatchId = squad.MatchId,
							ClubId = squad.ClubId,
							PlayerId = m.PlayerId
						};
						MapSquadMemberToEntity(newSquadPlayer, m);
						newlyAddedPlayers.Add(newSquadPlayer);
					}
				}

				if (existingUpdates.Count > 0)
				{
					var usedNumbers = existingDbPlayers
						.Where(db => !playersToRemove.Contains(db))
						.Select(db => db.ShirtNumber)
						.ToHashSet();

					foreach (var (existing, model) in existingUpdates)
					{
						if (existing.IsCaptain && !model.IsCaptain)
						{
							existing.IsCaptain = false;
						}
						if (existing.MatchPlayerType == MatchPlayerType.Starting &&
							(!model.IsStarting || (existing.MatchPosition == MatchPosition.GK && model.Position != MatchPosition.GK)))
						{
							existing.MatchPlayerType = MatchPlayerType.Substitute;
						}
						if (existing.ShirtNumber != (short)model.ShirtNumber)
						{
							short tempNum = Enumerable.Range(1, 99)
								.Select(n => (short)n)
								.First(n => !usedNumbers.Contains(n));
							usedNumbers.Add(tempNum);
							existing.ShirtNumber = tempNum;
						}
					}

					await _squadsRepository.SaveChangesAsync();

					foreach (var (existing, model) in existingUpdates)
					{
						bool statusChanged = existing.PlayerStatus != SquadPlayerStatus.InReview;
						MapSquadMemberToEntity(existing, model);

						if (statusChanged)
						{
							statusHistories.Add(new SquadPlayerStatusHistory
							{
								SquadPlayerId = existing.SquadPlayerId,
								SquadPlayerStatus = SquadPlayerStatus.InReview,
								ChangedAt = now
							});
						}
					}
				}

				if (newlyAddedPlayers.Count > 0)
				{
					await _squadsRepository.AddRange(newlyAddedPlayers);

					foreach (var sp in newlyAddedPlayers)
					{
						statusHistories.Add(new SquadPlayerStatusHistory
						{
							SquadPlayerId = sp.SquadPlayerId,
							SquadPlayerStatus = SquadPlayerStatus.InReview,
							ChangedAt = now
						});
					}
				}
				else
				{
					await _squadsRepository.SaveChangesAsync();
				}

				if (statusHistories.Count > 0)
				{
					await _squadPlayerStatusHistoriesRepository.AddRange(statusHistories);
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Заявку успішно збережено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Сталася помилка створення складу"));
			}
		}

		[HttpGet("pending-squads")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetPendingSquadRequests()
		{
			var squadEntries = await _squadsRepository.GetNonAccepted();
			if (squadEntries.Count == 0)
			{
				return Ok(new List<PendingSquadRequestDTO>());
			}

			var players = await _playersRepository.GetByIds(squadEntries.Select(s => s.PlayerId));
			var matches = await _matchesRepository.GetByIds(squadEntries.Select(s => s.MatchId));
			var clubs = await _clubsRepository.GetByIds(matches.Values.SelectMany(m => new[] { m.HomeClubId, m.AwayClubId }));

			var requests = squadEntries
				.Where(s => matches.TryGetValue(s.MatchId, out var m) && m.MatchStatus == MatchStatus.Scheduled)
				.Select(s =>
				{
					players.TryGetValue(s.PlayerId, out var player);
					matches.TryGetValue(s.MatchId, out var match);

					string homeName = match != null && clubs.TryGetValue(match.HomeClubId, out var home) ? home.Name : string.Empty;
					string awayName = match != null && clubs.TryGetValue(match.AwayClubId, out var away) ? away.Name : string.Empty;

					return new PendingSquadRequestDTO
					{
						RequestId = s.SquadPlayerId,
						PlayerId = s.PlayerId,
						PlayerName = player?.FullName ?? string.Empty,
						Position = s.MatchPosition,
						PlayerType = s.MatchPlayerType,
						MatchId = s.MatchId,
						MatchName = $"{homeName} - {awayName}",
						MatchPlannedDate = match?.PlannedDate ?? default,
						PlayerStatus = s.PlayerStatus
					};
				})
				.OrderBy(r => r.MatchPlannedDate)
				.ThenBy(r => r.MatchId)
				.ThenBy(r => r.PlayerName)
				.ToList();

			return Ok(requests);
		}

		[HttpPost("review-squads")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> ReviewSquads([FromBody] List<PendingSquadRequestDTO> decisions)
		{
			if (decisions == null || decisions.Count == 0)
			{
				return BadRequest("Не передано жодних рішень для збереження.");
			}

			var updates = decisions.Select(d => new SquadPlayerStatusUpdateDTO
			{
				SquadPlayerId = d.RequestId,
				NewStatus = d.PlayerStatus
			}).ToList();

			var error = await ApplySquadStatusUpdatesAsync(updates);
			if (error != null) return BadRequest(error);

			return Ok();
		}

		[HttpPost("{matchId}/start")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> StartMatch(int matchId, [FromQuery] DateTime? occurredAt = null)
		{
			return await TransitionMatchStatusAsync(matchId, MatchStatus.FirstHalf, occurredAt);
		}

		[HttpPost("{matchId}/break")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> StartBreak(int matchId, [FromQuery] DateTime? occurredAt = null)
		{
			return await TransitionMatchStatusAsync(matchId, MatchStatus.HalfTime, occurredAt);
		}

		[HttpPost("{matchId}/second-half")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> StartSecondHalf(int matchId, [FromQuery] DateTime? occurredAt = null)
		{
			return await TransitionMatchStatusAsync(matchId, MatchStatus.SecondHalf, occurredAt);
		}

		[HttpPost("{matchId}/end")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> EndMatch(int matchId, [FromQuery] DateTime? occurredAt = null)
		{
			return await TransitionMatchStatusAsync(matchId, MatchStatus.Finished, occurredAt);
		}

		private async Task<IActionResult> TransitionMatchStatusAsync(int matchId, MatchStatus newStatus, DateTime? occurredAt)
		{
			DateTime timestamp = occurredAt.HasValue
				? (occurredAt.Value.Kind == DateTimeKind.Utc ? occurredAt.Value : occurredAt.Value.ToUniversalTime())
				: DateTime.UtcNow;

			if (timestamp > DateTime.UtcNow.AddMinutes(1))
			{
				return BadRequest("Час події не може бути в майбутньому");
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var match = await _matchesRepository.GetById(matchId);
				if (match == null) return NotFound("Матч не знайдено");

				if (match.MatchStatus == newStatus)
					return BadRequest("Матч вже перебуває у цьому статусі");

				var previousHistories = await _matchStatusHistoriesRepository.GetByMatchId(matchId);
				if (previousHistories.Count > 0 && timestamp < previousHistories[^1].ChangedAt)
				{
					return BadRequest("Час зміни статусу не може бути меншим за час попереднього статусу матчу");
				}

				if (match.MatchStatus == MatchStatus.Scheduled && newStatus == MatchStatus.FirstHalf)
				{
					var squadPlayers = await _squadsRepository.GetByMatchId(matchId);
					var squadHistories = new List<SquadPlayerStatusHistory>();

					var inReviewPlayers = squadPlayers.Where(p => p.PlayerStatus == SquadPlayerStatus.InReview).ToList();
					var homeSuspended = await GetSuspendedPlayerIdsAsync(
						match,
						match.HomeClubId,
						inReviewPlayers.Where(p => p.ClubId == match.HomeClubId).Select(p => p.PlayerId));
					var awaySuspended = await GetSuspendedPlayerIdsAsync(
						match,
						match.AwayClubId,
						inReviewPlayers.Where(p => p.ClubId == match.AwayClubId).Select(p => p.PlayerId));

					bool clearedSuspendedCaptain = false;
					foreach (var sp in inReviewPlayers)
					{
						bool isSuspended = (sp.ClubId == match.HomeClubId && homeSuspended.Contains(sp.PlayerId))
										   || (sp.ClubId == match.AwayClubId && awaySuspended.Contains(sp.PlayerId));

						var targetStatus = isSuspended ? SquadPlayerStatus.Rejected : SquadPlayerStatus.Accepted;
						sp.PlayerStatus = targetStatus;
						if (isSuspended)
						{
							if (sp.IsCaptain)
							{
								clearedSuspendedCaptain = true;
							}
							sp.IsCaptain = false;
						}

						squadHistories.Add(new SquadPlayerStatusHistory
						{
							SquadPlayerId = sp.SquadPlayerId,
							SquadPlayerStatus = targetStatus,
							ChangedAt = timestamp
						});
					}

					var homeAcceptedStarters = squadPlayers
						.Where(p => p.ClubId == match.HomeClubId &&
									p.MatchPlayerType == MatchPlayerType.Starting &&
									p.PlayerStatus == SquadPlayerStatus.Accepted)
						.ToList();

					var awayAcceptedStarters = squadPlayers
						.Where(p => p.ClubId == match.AwayClubId &&
									p.MatchPlayerType == MatchPlayerType.Starting &&
									p.PlayerStatus == SquadPlayerStatus.Accepted)
						.ToList();

					bool homeHasGk = homeAcceptedStarters.Any(p => p.MatchPosition == MatchPosition.GK);
					bool awayHasGk = awayAcceptedStarters.Any(p => p.MatchPosition == MatchPosition.GK);

					bool homeNeedsTechLoss = homeAcceptedStarters.Count < 11 || !homeHasGk;
					bool awayNeedsTechLoss = awayAcceptedStarters.Count < 11 || !awayHasGk;

					if (homeNeedsTechLoss || awayNeedsTechLoss)
					{
						ApplyTechnicalResult(match, homeNeedsTechLoss, awayNeedsTechLoss);
						match.MatchStatus = MatchStatus.Finished;

						await _matchesRepository.SaveChangesAsync();
						await _squadPlayerStatusHistoriesRepository.AddRange(squadHistories);
						await _matchStatusHistoriesRepository.Add(matchId, MatchStatus.Finished, timestamp);
						await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(match.LeagueId);

						await transaction.CommitAsync();
						return Ok(new { message = "Матч завершено технічною поразкою через некомплект складу або відсутність воротаря" });
					}

					bool hadRejectedCaptain = ClearRejectedCaptains(
						squadPlayers.Where(p => p.ClubId == match.HomeClubId || p.ClubId == match.AwayClubId));

					if (hadRejectedCaptain || clearedSuspendedCaptain)
					{
						await _squadsRepository.SaveChangesAsync();
					}

					EnsureTeamCaptain(squadPlayers.Where(p => p.ClubId == match.HomeClubId), homeAcceptedStarters);
					EnsureTeamCaptain(squadPlayers.Where(p => p.ClubId == match.AwayClubId), awayAcceptedStarters);

					match.MatchStatus = MatchStatus.FirstHalf;
					match.HomeGoalsCount = 0;
					match.AwayGoalsCount = 0;

					await _matchesRepository.SaveChangesAsync();
					await _squadPlayerStatusHistoriesRepository.AddRange(squadHistories);
					await _matchStatusHistoriesRepository.Add(matchId, MatchStatus.FirstHalf, timestamp);

					await transaction.CommitAsync();
					return Ok(new { message = "Матч розпочато (1-й тайм)" });
				}

				if (newStatus == MatchStatus.Finished)
				{
					match.HomeGoalsCount ??= 0;
					match.AwayGoalsCount ??= 0;
				}

				match.MatchStatus = newStatus;
				await _matchesRepository.SaveChangesAsync();
				await _matchStatusHistoriesRepository.Add(matchId, newStatus, timestamp);

				if (newStatus == MatchStatus.Finished)
				{
					await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(match.LeagueId);
				}

				await transaction.CommitAsync();

				string responseMessage = newStatus switch
				{
					MatchStatus.HalfTime => "Перерва розпочата",
					MatchStatus.SecondHalf => "2-й тайм розпочато",
					MatchStatus.Finished => "Матч завершено",
					_ => "Статус матчу оновлено"
				};

				return Ok(new { message = responseMessage });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення статусу матчу"));
			}
		}

		private async Task<string?> ApplySquadStatusUpdatesAsync(IEnumerable<SquadPlayerStatusUpdateDTO> updates)
		{
			var updateList = updates.ToList();
			var entities = await _squadsRepository.GetByIds(updateList.Select(u => u.SquadPlayerId));
			if (entities.Count == 0) return "Заявки гравців не знайдено.";

			var matches = await _matchesRepository.GetByIds(entities.Select(e => e.MatchId));
			var updateMap = updateList.ToDictionary(u => u.SquadPlayerId, u => u.NewStatus);

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				DateTime now = DateTime.UtcNow;
				var histories = new List<SquadPlayerStatusHistory>();

				var acceptedGroups = entities
					.Where(e => updateMap[e.SquadPlayerId] == SquadPlayerStatus.Accepted)
					.GroupBy(e => (e.MatchId, e.ClubId))
					.ToList();

				if (acceptedGroups.Count > 0)
				{
					var playersMap = await _playersRepository.GetByIds(
						acceptedGroups.SelectMany(g => g.Select(e => e.PlayerId)));

					foreach (var group in acceptedGroups)
					{
						if (!matches.TryGetValue(group.Key.MatchId, out var groupMatch))
						{
							continue;
						}

						var suspendedIds = await GetSuspendedPlayerIdsAsync(
							groupMatch,
							group.Key.ClubId,
							group.Select(e => e.PlayerId));

						var suspendedEntity = group.FirstOrDefault(e => suspendedIds.Contains(e.PlayerId));
						if (suspendedEntity != null)
						{
							string playerName = playersMap.TryGetValue(suspendedEntity.PlayerId, out var p)
								? p.FullName
								: $"#{suspendedEntity.PlayerId}";
							await transaction.RollbackAsync();
							return $"Неможливо прийняти заявку гравця '{playerName}': гравець дискваліфікований через червону або другу жовту картку у попередньому матчі ліги.";
						}
					}
				}

				foreach (var entity in entities)
				{
					if (matches.TryGetValue(entity.MatchId, out var match) && match.MatchStatus != MatchStatus.Scheduled)
					{
						await transaction.RollbackAsync();
						return "Неможливо змінювати статус заявки для матчу, що вже розпочався або завершився.";
					}

					var newStatus = updateMap[entity.SquadPlayerId];
					if (entity.PlayerStatus != newStatus)
					{
						entity.PlayerStatus = newStatus;
						if (newStatus == SquadPlayerStatus.Rejected)
						{
							entity.IsCaptain = false;
						}
						histories.Add(new SquadPlayerStatusHistory
						{
							SquadPlayerId = entity.SquadPlayerId,
							SquadPlayerStatus = newStatus,
							ChangedAt = now
						});
					}
				}

				await _squadsRepository.SaveChangesAsync();
				await _squadPlayerStatusHistoriesRepository.AddRange(histories);

				await transaction.CommitAsync();
				return null;
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return DbExceptionHelper.ExtractErrorMessage(ex, "Виникла помилка при збереженні статусів заявок.");
			}
		}

		private async Task<HashSet<int>> GetSuspendedPlayerIdsAsync(Match match, int clubId, IEnumerable<int> playerIds)
		{
			var ids = playerIds.Distinct().ToList();
			if (ids.Count == 0) return new HashSet<int>();

			var previousClubMatch = await _matchesRepository.GetPreviousMatchForClubInLeague(match, clubId);
			return await _cardsRepository.GetSuspendedPlayerIdsForMatch(match, clubId, previousClubMatch, ids);
		}

		private static void MapSquadMemberToEntity(SquadPlayer entity, SquadMemberModel model)
		{
			entity.MatchPlayerType = model.IsStarting ? MatchPlayerType.Starting : MatchPlayerType.Substitute;
			entity.ShirtNumber = (short)model.ShirtNumber;
			entity.IsCaptain = model.IsCaptain;
			entity.MatchPosition = model.Position;
			entity.PlayerStatus = SquadPlayerStatus.InReview;
		}

		private static bool ClearRejectedCaptains(IEnumerable<SquadPlayer> squadPlayers)
		{
			bool changed = false;
			foreach (var rejected in squadPlayers.Where(p => p.IsCaptain && p.PlayerStatus == SquadPlayerStatus.Rejected))
			{
				rejected.IsCaptain = false;
				changed = true;
			}
			return changed;
		}

		private static void EnsureTeamCaptain(IEnumerable<SquadPlayer> allTeamSquad, List<SquadPlayer> acceptedStarters)
		{
			var teamList = allTeamSquad.ToList();
			if (teamList.Any(p => p.IsCaptain && p.PlayerStatus == SquadPlayerStatus.Accepted))
			{
				return;
			}

			if (acceptedStarters.Count > 0)
			{
				acceptedStarters[Random.Shared.Next(acceptedStarters.Count)].IsCaptain = true;
			}
		}

		private static void ApplyTechnicalResult(Match match, bool homeLoss, bool awayLoss)
		{
			if (homeLoss && awayLoss)
			{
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
	}
}

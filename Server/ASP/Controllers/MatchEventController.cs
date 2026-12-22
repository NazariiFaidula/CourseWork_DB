using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controllers
{
	[Route("goalasso-football/matches/{matchId}")]
	[ApiController]
	public class MatchEventsController : Controller
	{
		private readonly PostgresContext _context;
		private readonly MatchesRepository _matchesRepository;
		private readonly MatchStatusHistoriesRepository _matchStatusHistoriesRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly SquadsRepository _squadsRepository;
		private readonly PlayersRepository _playersRepository;
		private readonly GoalsRepository _goalsRepository;
		private readonly CardsRepository _cardsRepository;
		private readonly SubstitutionsRepository _substitutionsRepository;
		private readonly DomainHelper _domainHelper;

		public MatchEventsController(
			PostgresContext context,
			MatchesRepository matchesRepository,
			MatchStatusHistoriesRepository matchStatusHistoriesRepository,
			ClubsRepository clubsRepository,
			SquadsRepository squadsRepository,
			PlayersRepository playersRepository,
			GoalsRepository goalsRepository,
			CardsRepository cardsRepository,
			SubstitutionsRepository substitutionsRepository,
			DomainHelper domainHelper)
		{
			_context = context;
			_matchesRepository = matchesRepository;
			_matchStatusHistoriesRepository = matchStatusHistoriesRepository;
			_clubsRepository = clubsRepository;
			_squadsRepository = squadsRepository;
			_playersRepository = playersRepository;
			_goalsRepository = goalsRepository;
			_cardsRepository = cardsRepository;
			_substitutionsRepository = substitutionsRepository;
			_domainHelper = domainHelper;
		}

		[HttpGet("squad/{clubId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetSquad(int matchId, int clubId)
		{
			var acceptedPlayers = await _squadsRepository.GetAcceptedByMatchAndClub(matchId, clubId);
			if (acceptedPlayers.Count == 0)
			{
				return Ok(new List<SquadPlayerMatchDTO>());
			}

			var squadIds = acceptedPlayers.Select(sp => sp.SquadPlayerId).ToList();
			var players = await _playersRepository.GetByIds(acceptedPlayers.Select(sp => sp.PlayerId));
			var substitutions = await _substitutionsRepository.GetBySquadPlayerIds(squadIds);
			var sentOffIds = await _cardsRepository.GetSentOffSquadPlayerIds(squadIds);

			var subbedOnIds = substitutions.Select(s => s.SubbedOnSquadPlayerId).ToHashSet();
			var subbedOffIds = substitutions.Select(s => s.SubbedOffSquadPlayerId).ToHashSet();

			var result = acceptedPlayers.Select(sp =>
			{
				players.TryGetValue(sp.PlayerId, out var player);
				bool isOnField = !sentOffIds.Contains(sp.SquadPlayerId)
								 && !subbedOffIds.Contains(sp.SquadPlayerId)
								 && (sp.MatchPlayerType == MatchPlayerType.Starting || subbedOnIds.Contains(sp.SquadPlayerId));

				return new SquadPlayerMatchDTO
				{
					SquadPlayerId = sp.SquadPlayerId,
					FullName = player?.FullName ?? string.Empty,
					ShirtNumber = sp.ShirtNumber,
					PlayerType = sp.MatchPlayerType,
					Position = sp.MatchPosition,
					IsOnField = isOnField
				};
			}).ToList();

			return Ok(result);
		}

		[HttpPost("goals")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> AddGoal(int matchId, [FromBody] GoalCreateDTO dto)
		{
			if (dto.MatchId != 0 && dto.MatchId != matchId)
				return BadRequest("Ідентифікатор матчу у маршруті та тілі запиту не збігається.");

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var (match, timeError) = await ValidateActiveHalfAndMinuteAsync(matchId, dto.Minute, dto.AddedMinute);
				if (timeError != null) return BadRequest(timeError);

				var scorer = await _squadsRepository.GetById(dto.ScorerSquadPlayerId);
				if (scorer == null || scorer.MatchId != matchId)
					return BadRequest("Автора голу не знайдено у складі цього матчу");

				string? scorerOnFieldError = await ValidatePlayerOnFieldAtTimeAsync(scorer, dto.Minute, dto.AddedMinute, "Автор голу");
				if (scorerOnFieldError != null) return BadRequest(scorerOnFieldError);

				if (dto.AssisterSquadPlayerId.HasValue)
				{
					if (dto.GoalType != GoalType.Normal)
						return BadRequest("Асистент може бути вказаний лише для звичайного голу");

					if (dto.AssisterSquadPlayerId.Value == dto.ScorerSquadPlayerId)
						return BadRequest("Гравець не може асистувати сам собі");

					var assister = await _squadsRepository.GetById(dto.AssisterSquadPlayerId.Value);
					if (assister == null || assister.MatchId != matchId)
						return BadRequest("Асистента не знайдено у складі цього матчу");

					if (assister.ClubId != scorer.ClubId)
						return BadRequest("Автор голу та асистент повинні належати до одного клубу");

					string? assisterOnFieldError = await ValidatePlayerOnFieldAtTimeAsync(assister, dto.Minute, dto.AddedMinute, "Асистент");
					if (assisterOnFieldError != null) return BadRequest(assisterOnFieldError);
				}

				var goal = new Goal
				{
					ScorerSquadPlayerId = dto.ScorerSquadPlayerId,
					AssisterSquadPlayerId = dto.AssisterSquadPlayerId,
					GoalType = dto.GoalType,
					Minute = dto.Minute,
					AddedMinute = dto.AddedMinute
				};

				await _goalsRepository.Add(goal);

				AdjustMatchScoreForGoal(match!, scorer.ClubId, dto.GoalType, delta: 1);

				await _matchesRepository.SaveChangesAsync();
				if (match!.MatchStatus == MatchStatus.Finished)
				{
					await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(match.LeagueId);
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Гол успішно додано, рахунок оновлено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка додавання голу"));
			}
		}

		[HttpPost("cards")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> AddCard(int matchId, [FromBody] CardCreateDTO dto)
		{
			if (dto.MatchId != 0 && dto.MatchId != matchId)
				return BadRequest("Ідентифікатор матчу у маршруті та тілі запиту не збігається.");

			if (string.IsNullOrWhiteSpace(dto.Reason))
				return BadRequest("Причина картки не може бути порожньою");

			try
			{
				var (_, timeError) = await ValidateActiveHalfAndMinuteAsync(matchId, dto.Minute, dto.AddedMinute);
				if (timeError != null) return BadRequest(timeError);

				var receiver = await _squadsRepository.GetById(dto.ReceiverSquadPlayerId);
				if (receiver == null || receiver.MatchId != matchId)
					return BadRequest("Гравця не знайдено у складі цього матчу");

				string? receiverOnFieldError = await ValidatePlayerOnFieldAtTimeAsync(receiver, dto.Minute, dto.AddedMinute, "Отримувач картки");
				if (receiverOnFieldError != null) return BadRequest(receiverOnFieldError);

				var existingCards = await _cardsRepository.GetByReceiver(dto.ReceiverSquadPlayerId);
				if (existingCards.Any(c => c.CardType == CardType.Red || c.CardType == CardType.SecondYellow))
				{
					return BadRequest("Гравець вже отримав червону або другу жовту картку в цьому матчі");
				}

				var requestedTime = EventTime(dto.Minute, dto.AddedMinute);
				CardType finalType = dto.CardType;
				var firstYellow = existingCards.FirstOrDefault(c => c.CardType == CardType.Yellow);

				if (finalType == CardType.Yellow && firstYellow != null)
				{
					if (CompareEventTime(requestedTime, EventTime(firstYellow.Minute, firstYellow.AddedMinute)) < 0)
					{
						return BadRequest($"Неможливо додати другу жовту картку раніше першої жовтої ({FormatMinute(firstYellow.Minute, firstYellow.AddedMinute)})");
					}
					finalType = CardType.SecondYellow;
				}
				else if (finalType == CardType.SecondYellow)
				{
					if (firstYellow == null)
					{
						return BadRequest("Неможливо видати другу жовту картку гравцю без першої жовтої");
					}
					if (CompareEventTime(requestedTime, EventTime(firstYellow.Minute, firstYellow.AddedMinute)) < 0)
					{
						return BadRequest($"Неможливо додати другу жовту картку раніше першої жовтої ({FormatMinute(firstYellow.Minute, firstYellow.AddedMinute)})");
					}
				}

				if (finalType == CardType.Red || finalType == CardType.SecondYellow)
				{
					var laterEvent = await GetFirstPlayerEventAfterTimeAsync(dto.ReceiverSquadPlayerId, dto.Minute, dto.AddedMinute);
					if (laterEvent.HasValue)
					{
						return BadRequest($"Неможливо вилучити гравця на {FormatMinute(dto.Minute, dto.AddedMinute)}, оскільки у нього вже є подія ({laterEvent.Value.Description}) на {FormatMinute(laterEvent.Value.Minute, laterEvent.Value.AddedMinute)}");
					}
				}

				var card = new Card
				{
					ReceiverSquadPlayerId = dto.ReceiverSquadPlayerId,
					CardType = finalType,
					Reason = dto.Reason.Trim(),
					Minute = dto.Minute,
					AddedMinute = dto.AddedMinute
				};

				await _cardsRepository.Add(card);
				return Ok(new { message = "Картку додано" });
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка додавання картки"));
			}
		}

		[HttpPost("substitutions")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> AddSubstitution(int matchId, [FromBody] SubstitutionCreateDTO dto)
		{
			if (dto.MatchId != 0 && dto.MatchId != matchId)
				return BadRequest("Ідентифікатор матчу у маршруті та тілі запиту не збігається.");

			try
			{
				if (dto.SubbedOffSquadPlayerId == dto.SubbedOnSquadPlayerId)
					return BadRequest("Гравець не може замінити самого себе");

				var (_, timeError) = await ValidateActiveHalfAndMinuteAsync(matchId, dto.Minute, dto.AddedMinute);
				if (timeError != null) return BadRequest(timeError);

				var subbedOff = await _squadsRepository.GetById(dto.SubbedOffSquadPlayerId);
				if (subbedOff == null || subbedOff.MatchId != matchId)
					return BadRequest("Гравця, якого міняють, не знайдено у складі цього матчу");

				var subbedOn = await _squadsRepository.GetById(dto.SubbedOnSquadPlayerId);
				if (subbedOn == null || subbedOn.MatchId != matchId)
					return BadRequest("Гравця, що виходить, не знайдено у складі цього матчу");

				if (subbedOff.ClubId != subbedOn.ClubId)
					return BadRequest("Гравці заміни повинні належати до одного клубу");

				if (subbedOff.PlayerStatus != SquadPlayerStatus.Accepted || subbedOn.PlayerStatus != SquadPlayerStatus.Accepted)
					return BadRequest("Обидва гравці заміни повинні мати статус заявки \"Прийнятий\"");

				if (subbedOn.MatchPlayerType != MatchPlayerType.Substitute)
					return BadRequest("На заміну може вийти лише гравець зі статусом \"На заміні\"");

				var existingSubOn = await _substitutionsRepository.GetSubbedOnEntry(subbedOn.SquadPlayerId);
				if (existingSubOn != null)
					return BadRequest($"Гравець, що виходить, вже виходив на заміну на {FormatMinute(existingSubOn.Minute, existingSubOn.AddedMinute)}");

				var existingSubOff = await _substitutionsRepository.GetSubbedOffEntry(subbedOff.SquadPlayerId);
				if (existingSubOff != null)
					return BadRequest($"Цього гравця вже було замінено у матчі на {FormatMinute(existingSubOff.Minute, existingSubOff.AddedMinute)}");

				string? offFieldError = await ValidatePlayerOnFieldAtTimeAsync(subbedOff, dto.Minute, dto.AddedMinute, "Гравець, якого міняють");
				if (offFieldError != null) return BadRequest(offFieldError);

				if (subbedOff.MatchPlayerType != MatchPlayerType.Starting)
				{
					var subbedOffEntry = await _substitutionsRepository.GetSubbedOnEntry(subbedOff.SquadPlayerId);
					if (subbedOffEntry != null &&
						CompareEventTime(EventTime(dto.Minute, dto.AddedMinute), EventTime(subbedOffEntry.Minute, subbedOffEntry.AddedMinute)) <= 0)
					{
						return BadRequest($"Хвилина зворотної заміни повинна бути більшою за хвилину виходу гравця на поле ({FormatMinute(subbedOffEntry.Minute, subbedOffEntry.AddedMinute)})");
					}
				}

				var laterEvent = await GetFirstPlayerEventAfterTimeAsync(subbedOff.SquadPlayerId, dto.Minute, dto.AddedMinute);
				if (laterEvent.HasValue)
				{
					return BadRequest($"Неможливо замінити гравця на {FormatMinute(dto.Minute, dto.AddedMinute)}, оскільки у нього вже є подія ({laterEvent.Value.Description}) на {FormatMinute(laterEvent.Value.Minute, laterEvent.Value.AddedMinute)}");
				}

				var sub = new Substitution
				{
					SubbedOffSquadPlayerId = dto.SubbedOffSquadPlayerId,
					SubbedOnSquadPlayerId = dto.SubbedOnSquadPlayerId,
					Minute = dto.Minute,
					AddedMinute = dto.AddedMinute
				};

				await _substitutionsRepository.Add(sub);
				return Ok(new { message = "Заміну проведено" });
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка проведення заміни"));
			}
		}

		[HttpPost("goals/{goalId}/cancel")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CancelGoal(int matchId, int goalId)
		{
			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var match = await _matchesRepository.GetById(matchId);
				if (match == null) return NotFound("Матч не знайдено");

				if (match.MatchStatus == MatchStatus.Scheduled)
					return BadRequest("Неможливо змінювати події запланованого матчу");

				var goal = await _goalsRepository.GetByIdWithScorer(goalId);
				if (goal == null || goal.ScorerPlayer.MatchId != matchId)
					return NotFound("Гол у цьому матчі не знайдено");

				if (goal.IsCancelled)
					return BadRequest("Цей гол вже скасовано");

				goal.IsCancelled = true;
				AdjustMatchScoreForGoal(match, goal.ScorerPlayer.ClubId, goal.GoalType, delta: -1);

				await _matchesRepository.SaveChangesAsync();
				if (match.MatchStatus == MatchStatus.Finished)
				{
					await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(match.LeagueId);
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Гол скасовано, рахунок оновлено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка скасування голу"));
			}
		}

		[HttpDelete("goals/{goalId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteGoal(int matchId, int goalId)
		{
			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var match = await _matchesRepository.GetById(matchId);
				if (match == null) return NotFound("Матч не знайдено");

				if (match.MatchStatus == MatchStatus.Scheduled)
					return BadRequest("Неможливо видаляти події запланованого матчу");

				var goal = await _goalsRepository.GetByIdWithScorer(goalId);
				if (goal == null || goal.ScorerPlayer.MatchId != matchId)
					return NotFound("Гол у цьому матчі не знайдено");

				bool shouldRecalculateScore = !goal.IsCancelled;
				if (shouldRecalculateScore)
				{
					AdjustMatchScoreForGoal(match, goal.ScorerPlayer.ClubId, goal.GoalType, delta: -1);
				}

				await _goalsRepository.Remove(goal);
				if (shouldRecalculateScore && match.MatchStatus == MatchStatus.Finished)
				{
					await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(match.LeagueId);
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Гол видалено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка видалення голу"));
			}
		}

		[HttpDelete("cards/{cardId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteCard(int matchId, int cardId)
		{
			try
			{
				var match = await _matchesRepository.GetById(matchId);
				if (match == null) return NotFound("Матч не знайдено");

				if (match.MatchStatus == MatchStatus.Scheduled)
					return BadRequest("Неможливо видаляти події запланованого матчу");

				var card = await _cardsRepository.GetByIdWithReceiver(cardId);
				if (card == null || card.ReceiverSquadPlayer.MatchId != matchId)
					return NotFound("Картку у цьому матчі не знайдено");

				if (card.CardType == CardType.Yellow && await _cardsRepository.HasSecondYellowCard(card.ReceiverSquadPlayerId))
				{
					return BadRequest("Спочатку видаліть другу жовту картку цього гравця");
				}

				await _cardsRepository.Remove(card);
				return Ok(new { message = "Картку видалено" });
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка видалення картки"));
			}
		}

		[HttpDelete("substitutions/{substitutionId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteSubstitution(int matchId, int substitutionId)
		{
			try
			{
				var match = await _matchesRepository.GetById(matchId);
				if (match == null) return NotFound("Матч не знайдено");

				if (match.MatchStatus == MatchStatus.Scheduled)
					return BadRequest("Неможливо видаляти події запланованого матчу");

				var sub = await _substitutionsRepository.GetByIdWithPlayers(substitutionId);
				if (sub == null || sub.SubbedOnSquadPlayer.MatchId != matchId)
					return NotFound("Заміну у цьому матчі не знайдено");

				var onGoals = await _goalsRepository.GetByScorerOrAssister(sub.SubbedOnSquadPlayerId);
				var onCards = await _cardsRepository.GetByReceiver(sub.SubbedOnSquadPlayerId);
				var onReverseSub = await _substitutionsRepository.GetSubbedOffEntry(sub.SubbedOnSquadPlayerId);

				if (onGoals.Count > 0 || onCards.Count > 0 || onReverseSub != null)
				{
					return BadRequest("Неможливо видалити заміну, оскільки гравець, який вийшов на поле, має події або зворотну заміну в цьому матчі");
				}

				await _substitutionsRepository.Remove(sub);
				return Ok(new { message = "Заміну видалено" });
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка видалення заміни"));
			}
		}

		[HttpGet("context")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetMatchContext(int matchId)
		{
			var match = await _matchesRepository.GetById(matchId);
			if (match == null) return NotFound("Матч не знайдено");

			var clubs = await _clubsRepository.GetByIds(new[] { match.HomeClubId, match.AwayClubId });
			clubs.TryGetValue(match.HomeClubId, out var homeClub);
			clubs.TryGetValue(match.AwayClubId, out var awayClub);

			var histories = await _matchStatusHistoriesRepository.GetByMatchId(matchId);
			DateTime? firstHalfStartedAt = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.FirstHalf)?.ChangedAt;
			DateTime? halfTimeStartedAt = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.HalfTime)?.ChangedAt;
			DateTime? secondHalfStartedAt = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.SecondHalf)?.ChangedAt;
			DateTime? finishedAt = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.Finished)?.ChangedAt;

			return Ok(new MatchContextDTO
			{
				HomeClubId = match.HomeClubId,
				HomeClubName = homeClub?.Name ?? string.Empty,
				AwayClubId = match.AwayClubId,
				AwayClubName = awayClub?.Name ?? string.Empty,
				MatchStatus = match.MatchStatus,
				FirstHalfStartedAt = firstHalfStartedAt,
				HalfTimeStartedAt = halfTimeStartedAt,
				SecondHalfStartedAt = secondHalfStartedAt,
				FinishedAt = finishedAt
			});
		}

		private async Task<(Match? Match, string? ErrorMessage)> ValidateActiveHalfAndMinuteAsync(
			int matchId,
			short minute,
			short? addedMinute)
		{
			var match = await _matchesRepository.GetById(matchId);
			if (match == null) return (null, "Матч не знайдено");

			if (match.MatchStatus == MatchStatus.Scheduled)
			{
				return (match, "Події матчу не можна додавати до початку матчу");
			}

			if (minute < 1 || minute > 90)
			{
				return (match, "Хвилина події має бути в межах від 1 до 90");
			}

			if (addedMinute.HasValue && ((minute != 45 && minute != 90) || addedMinute.Value <= 0))
			{
				return (match, "Компенсований час дозволений лише на 45-й або 90-й хвилині і має бути додатним");
			}

			var histories = await _matchStatusHistoriesRepository.GetByMatchId(matchId);
			DateTime? firstHalfStart = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.FirstHalf)?.ChangedAt;
			DateTime? halfTimeStart = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.HalfTime)?.ChangedAt;
			DateTime? secondHalfStart = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.SecondHalf)?.ChangedAt;
			DateTime? finishedAt = histories.LastOrDefault(h => h.MatchStatus == MatchStatus.Finished)?.ChangedAt;

			int requestedAdded = addedMinute ?? 0;

			if (minute <= 45)
			{
				if (!firstHalfStart.HasValue)
				{
					return (match, "Неможливо додати подію 1-го тайму, оскільки 1-й тайм не відбувся");
				}

				DateTime firstHalfEnd = halfTimeStart ?? secondHalfStart ?? finishedAt ?? DateTime.UtcNow;
				string? firstHalfError = ValidateHalfWindow(
					minute,
					requestedAdded,
					baseMinute: 0,
					limitMinute: 45,
					halfLabel: "1-го тайму",
					halfStart: firstHalfStart.Value,
					halfEnd: firstHalfEnd,
					isLiveHalf: match.MatchStatus == MatchStatus.FirstHalf);
				if (firstHalfError != null) return (match, firstHalfError);
			}
			else
			{
				if (match.MatchStatus == MatchStatus.FirstHalf || match.MatchStatus == MatchStatus.HalfTime)
				{
					return (match, "Події 2-го тайму можна додавати лише після початку 2-го тайму");
				}

				if (!secondHalfStart.HasValue)
				{
					return (match, "Неможливо додати подію 2-го тайму, оскільки 2-й тайм не відбувся");
				}

				DateTime secondHalfEnd = finishedAt ?? DateTime.UtcNow;
				string? secondHalfError = ValidateHalfWindow(
					minute,
					requestedAdded,
					baseMinute: 45,
					limitMinute: 90,
					halfLabel: "2-го тайму",
					halfStart: secondHalfStart.Value,
					halfEnd: secondHalfEnd,
					isLiveHalf: match.MatchStatus == MatchStatus.SecondHalf);
				if (secondHalfError != null) return (match, secondHalfError);
			}

			return (match, null);
		}

		private static string? ValidateHalfWindow(
			short minute,
			int requestedAdded,
			int baseMinute,
			int limitMinute,
			string halfLabel,
			DateTime halfStart,
			DateTime halfEnd,
			bool isLiveHalf)
		{
			int elapsedMinutes = Math.Max(1, (int)Math.Ceiling((halfEnd.ToUniversalTime() - halfStart.ToUniversalTime()).TotalMinutes));
			int currentTotal = baseMinute + elapsedMinutes;

			if (isLiveHalf)
			{
				if (currentTotal <= limitMinute)
				{
					if (minute > currentTotal || (minute == limitMinute && requestedAdded > 0))
					{
						return $"Не можна вибрати час матчу, який ще не настав (зараз триває {currentTotal}-а хвилина)";
					}
				}
				else
				{
					int maxAdded = currentTotal - limitMinute;
					if (minute == limitMinute && requestedAdded > maxAdded)
					{
						return $"Не можна вибрати час матчу, який ще не настав (зараз {limitMinute}+{maxAdded}' хвилина)";
					}
				}
			}
			else if (minute == limitMinute && requestedAdded > 0)
			{
				int maxAdded = Math.Max(0, currentTotal - limitMinute);
				if (requestedAdded > maxAdded)
				{
					return maxAdded == 0
						? $"У {halfLabel} не було компенсованого часу"
						: $"Компенсований час {halfLabel} не може перевищувати {maxAdded} хв";
				}
			}

			return null;
		}

		private static void AdjustMatchScoreForGoal(Match match, int scorerClubId, GoalType goalType, int delta)
		{
			bool isHomeScorer = scorerClubId == match.HomeClubId;
			bool isOwnGoal = goalType == GoalType.OwnGoal;
			bool affectsHome = isHomeScorer ^ isOwnGoal;

			if (affectsHome)
			{
				match.HomeGoalsCount = Math.Max(0, (match.HomeGoalsCount ?? 0) + delta);
			}
			else
			{
				match.AwayGoalsCount = Math.Max(0, (match.AwayGoalsCount ?? 0) + delta);
			}
		}

		private static (int Minute, int Added) EventTime(short minute, short? addedMinute) =>
			(minute, addedMinute ?? 0);

		private static int CompareEventTime((int Minute, int Added) a, (int Minute, int Added) b)
		{
			int cmp = a.Minute.CompareTo(b.Minute);
			return cmp != 0 ? cmp : a.Added.CompareTo(b.Added);
		}

		private static string FormatMinute(int minute, short? addedMinute) =>
			addedMinute.HasValue && addedMinute.Value > 0 ? $"{minute}+{addedMinute.Value}'" : $"{minute}'";

		private async Task<string?> ValidatePlayerOnFieldAtTimeAsync(
			SquadPlayer sp,
			short minute,
			short? addedMinute,
			string roleLabel)
		{
			if (sp.PlayerStatus != SquadPlayerStatus.Accepted)
			{
				return $"{roleLabel} не має статусу заявки \"Прийнятий\"";
			}

			var targetTime = EventTime(minute, addedMinute);

			if (sp.MatchPlayerType == MatchPlayerType.Substitute)
			{
				var subOn = await _substitutionsRepository.GetSubbedOnEntry(sp.SquadPlayerId);
				if (subOn == null)
				{
					return $"{roleLabel} перебуває на лаві запасних і ще не виходив на поле";
				}

				if (CompareEventTime(targetTime, EventTime(subOn.Minute, subOn.AddedMinute)) < 0)
				{
					return $"{roleLabel} вийшов на заміну лише на {FormatMinute(subOn.Minute, subOn.AddedMinute)}";
				}
			}

			var subOff = await _substitutionsRepository.GetSubbedOffEntry(sp.SquadPlayerId);
			if (subOff != null && CompareEventTime(targetTime, EventTime(subOff.Minute, subOff.AddedMinute)) > 0)
			{
				return $"{roleLabel} вже був замінений на {FormatMinute(subOff.Minute, subOff.AddedMinute)}";
			}

			var cards = await _cardsRepository.GetByReceiver(sp.SquadPlayerId);
			var sentOffCard = cards.FirstOrDefault(c => c.CardType == CardType.Red || c.CardType == CardType.SecondYellow);
			if (sentOffCard != null && CompareEventTime(targetTime, EventTime(sentOffCard.Minute, sentOffCard.AddedMinute)) > 0)
			{
				return $"{roleLabel} вже був вилучений з поля на {FormatMinute(sentOffCard.Minute, sentOffCard.AddedMinute)}";
			}

			return null;
		}

		private async Task<(int Minute, short? AddedMinute, string Description)?> GetFirstPlayerEventAfterTimeAsync(
			int squadPlayerId,
			short minute,
			short? addedMinute)
		{
			var targetTime = EventTime(minute, addedMinute);
			var laterEvents = new List<(int Minute, short? AddedMinute, string Description)>();

			var goals = await _goalsRepository.GetByScorerOrAssister(squadPlayerId);
			foreach (var g in goals)
			{
				if (CompareEventTime(EventTime(g.Minute, g.AddedMinute), targetTime) > 0)
				{
					laterEvents.Add((g.Minute, g.AddedMinute, g.ScorerSquadPlayerId == squadPlayerId ? "гол" : "асист"));
				}
			}

			var cards = await _cardsRepository.GetByReceiver(squadPlayerId);
			foreach (var c in cards)
			{
				if (CompareEventTime(EventTime(c.Minute, c.AddedMinute), targetTime) > 0)
				{
					laterEvents.Add((c.Minute, c.AddedMinute, "картка"));
				}
			}

			var subOff = await _substitutionsRepository.GetSubbedOffEntry(squadPlayerId);
			if (subOff != null && CompareEventTime(EventTime(subOff.Minute, subOff.AddedMinute), targetTime) > 0)
			{
				laterEvents.Add((subOff.Minute, subOff.AddedMinute, "заміна"));
			}

			if (laterEvents.Count == 0) return null;

			return laterEvents
				.OrderBy(e => e.Minute)
				.ThenBy(e => e.AddedMinute ?? 0)
				.First();
		}
	}
}

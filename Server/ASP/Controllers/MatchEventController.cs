using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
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
		private readonly ClubsRepository _clubsRepository;
		private readonly SquadsRepository _squadsRepository;
		private readonly PlayersRepository _playersRepository;
		private readonly GoalsRepository _goalsRepository;
		private readonly CardsRepository _cardsRepository;
		private readonly SubstitutionsRepository _substitutionsRepository;

		public MatchEventsController(
			PostgresContext context,
			MatchesRepository matchesRepository,
			ClubsRepository clubsRepository,
			SquadsRepository squadsRepository,
			PlayersRepository playersRepository,
			GoalsRepository goalsRepository,
			CardsRepository cardsRepository,
			SubstitutionsRepository substitutionsRepository)
		{
			_context = context;
			_matchesRepository = matchesRepository;
			_clubsRepository = clubsRepository;
			_squadsRepository = squadsRepository;
			_playersRepository = playersRepository;
			_goalsRepository = goalsRepository;
			_cardsRepository = cardsRepository;
			_substitutionsRepository = substitutionsRepository;
		}

		[HttpGet("squad/{clubId}")]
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

				if (!await IsOnFieldAsync(scorer))
					return BadRequest("Автор голу не перебуває на полі");

				string? scorerTimeError = await ValidateTimeAfterSubOnAsync(scorer, dto.Minute, dto.AddedMinute, "Автор голу");
				if (scorerTimeError != null) return BadRequest(scorerTimeError);

				if (dto.AssisterSquadPlayerId.HasValue)
				{
					var assister = await _squadsRepository.GetById(dto.AssisterSquadPlayerId.Value);
					if (assister == null || assister.MatchId != matchId)
						return BadRequest("Асистента не знайдено у складі цього матчу");

					if (!await IsOnFieldAsync(assister))
						return BadRequest("Асистент не перебуває на полі");

					string? assisterTimeError = await ValidateTimeAfterSubOnAsync(assister, dto.Minute, dto.AddedMinute, "Асистент");
					if (assisterTimeError != null) return BadRequest(assisterTimeError);
				}

				var goal = new Goal
				{
					ScorerSquadPlayerId = dto.ScorerSquadPlayerId,
					AssisterSquadPlayerId = dto.AssisterSquadPlayerId,
					GoalType = dto.GoalType,
					Minute = dto.Minute,
					AddedMinute = dto.AddedMinute
				};

				// Тригер БД trg_goals_check_players перевірить статус 'Прийнятий', один матч та один клуб
				await _goalsRepository.Add(goal);

				bool isHomeScorer = scorer.ClubId == match!.HomeClubId;
				bool isOwnGoal = dto.GoalType == GoalType.OwnGoal;

				if (isHomeScorer)
				{
					if (isOwnGoal) match.AwayGoalsCount = (match.AwayGoalsCount ?? 0) + 1;
					else match.HomeGoalsCount = (match.HomeGoalsCount ?? 0) + 1;
				}
				else
				{
					if (isOwnGoal) match.HomeGoalsCount = (match.HomeGoalsCount ?? 0) + 1;
					else match.AwayGoalsCount = (match.AwayGoalsCount ?? 0) + 1;
				}

				await _matchesRepository.SaveChangesAsync();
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

				if (!await IsOnFieldAsync(receiver))
					return BadRequest("Гравець не перебуває на полі");

				string? receiverTimeError = await ValidateTimeAfterSubOnAsync(receiver, dto.Minute, dto.AddedMinute, "Отримувач картки");
				if (receiverTimeError != null) return BadRequest(receiverTimeError);

				bool hasYellow = await _cardsRepository.HasYellowCard(dto.ReceiverSquadPlayerId);
				CardType finalType = dto.CardType;

				if (finalType == CardType.Yellow && hasYellow)
				{
					finalType = CardType.SecondYellow;
				}
				else if (finalType == CardType.SecondYellow && !hasYellow)
				{
					return BadRequest("Неможливо видати другу жовту картку гравцю без першої жовтої");
				}

				var card = new Card
				{
					ReceiverSquadPlayerId = dto.ReceiverSquadPlayerId,
					CardType = finalType,
					Reason = dto.Reason.Trim(),
					Minute = dto.Minute,
					AddedMinute = dto.AddedMinute
				};

				// Тригер БД trg_cards_check_event перевірить статус заявки 'Прийнятий'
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
				var (_, timeError) = await ValidateActiveHalfAndMinuteAsync(matchId, dto.Minute, dto.AddedMinute);
				if (timeError != null) return BadRequest(timeError);

				var subbedOff = await _squadsRepository.GetById(dto.SubbedOffSquadPlayerId);
				if (subbedOff == null || subbedOff.MatchId != matchId)
					return BadRequest("Гравця, якого міняють, не знайдено у складі цього матчу");

				var subbedOn = await _squadsRepository.GetById(dto.SubbedOnSquadPlayerId);
				if (subbedOn == null || subbedOn.MatchId != matchId)
					return BadRequest("Гравця, що виходить, не знайдено у складі цього матчу");

				if (!await IsOnFieldAsync(subbedOff))
					return BadRequest("Гравець, якого міняють, не перебуває на полі");

				if (!await IsOnBenchAsync(subbedOn))
					return BadRequest("Гравець, що виходить, не перебуває на лаві запасних");

				var sub = new Substitution
				{
					SubbedOffSquadPlayerId = dto.SubbedOffSquadPlayerId,
					SubbedOnSquadPlayerId = dto.SubbedOnSquadPlayerId,
					Minute = dto.Minute,
					AddedMinute = dto.AddedMinute
				};

				// Тригер БД trg_substitutions_check_players перевірить статус 'Прийнятий', один клуб та хвилину зворотної заміни
				await _substitutionsRepository.Add(sub);
				return Ok(new { message = "Заміну проведено" });
			}
			catch (Exception ex)
			{
				return BadRequest(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка проведення заміни"));
			}
		}

		[HttpGet("context")]
		public async Task<IActionResult> GetMatchContext(int matchId)
		{
			var match = await _matchesRepository.GetById(matchId);
			if (match == null) return NotFound("Матч не знайдено");

			var clubs = await _clubsRepository.GetByIds(new[] { match.HomeClubId, match.AwayClubId });
			clubs.TryGetValue(match.HomeClubId, out var homeClub);
			clubs.TryGetValue(match.AwayClubId, out var awayClub);

			return Ok(new MatchContextDTO
			{
				HomeClubId = match.HomeClubId,
				HomeClubName = homeClub?.Name ?? string.Empty,
				AwayClubId = match.AwayClubId,
				AwayClubName = awayClub?.Name ?? string.Empty
			});
		}

		private async Task<(Match? Match, string? ErrorMessage)> ValidateActiveHalfAndMinuteAsync(
			int matchId,
			short minute,
			short? addedMinute)
		{
			var match = await _matchesRepository.GetById(matchId);
			if (match == null) return (null, "Матч не знайдено");

			if (match.MatchStatus == MatchStatus.FirstHalf)
			{
				if (minute < 1 || minute > 45)
					return (match, "У 1-му таймі хвилина події має бути в межах від 1 до 45");

				if (addedMinute.HasValue && (minute != 45 || addedMinute.Value <= 0))
					return (match, "Компенсований час у 1-му таймі дозволений лише на 45-й хвилині і має бути додатним");
			}
			else if (match.MatchStatus == MatchStatus.SecondHalf)
			{
				if (minute < 46 || minute > 90)
					return (match, "У 2-му таймі хвилина події має бути в межах від 46 до 90");

				if (addedMinute.HasValue && (minute != 90 || addedMinute.Value <= 0))
					return (match, "Компенсований час у 2-му таймі дозволений лише на 90-й хвилині і має бути додатним");
			}
			else
			{
				return (match, "Події матчу можна додавати лише під час активного тайму (1-й або 2-й тайм)");
			}

			return (match, null);
		}

		private async Task<string?> ValidateTimeAfterSubOnAsync(SquadPlayer sp, short minute, short? addedMinute, string roleLabel)
		{
			if (sp.MatchPlayerType != MatchPlayerType.Substitute) return null;

			var subOn = await _substitutionsRepository.GetSubbedOnEntry(sp.SquadPlayerId);
			if (subOn == null) return null;

			int eventMinute = minute;
			int eventAdded = addedMinute ?? 0;
			int subOnAdded = subOn.AddedMinute ?? 0;

			if (eventMinute < subOn.Minute || (eventMinute == subOn.Minute && eventAdded < subOnAdded))
			{
				return $"{roleLabel} вийшов на заміну лише на {subOn.Minute}-й хвилині";
			}

			return null;
		}

		private async Task<bool> IsOnFieldAsync(SquadPlayer sp)
		{
			if (sp.PlayerStatus != SquadPlayerStatus.Accepted) return false;
			if (await _cardsRepository.HasRedOrSecondYellowCard(sp.SquadPlayerId)) return false;
			if (await _substitutionsRepository.WasSubbedOff(sp.SquadPlayerId)) return false;

			if (sp.MatchPlayerType == MatchPlayerType.Starting) return true;

			return await _substitutionsRepository.WasSubbedOn(sp.SquadPlayerId);
		}

		private async Task<bool> IsOnBenchAsync(SquadPlayer sp)
		{
			if (sp.PlayerStatus != SquadPlayerStatus.Accepted || sp.MatchPlayerType != MatchPlayerType.Substitute)
				return false;

			return !await _substitutionsRepository.WasSubbedOn(sp.SquadPlayerId);
		}
	}
}

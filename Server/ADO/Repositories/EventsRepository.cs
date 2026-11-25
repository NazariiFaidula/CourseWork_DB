using ADO.Models;
using ADO.DTO;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class EventsRepository
	{
		private readonly PostgresContext _context;
		private const int BreakDurationMinutes = 15;
		private const int HalfDurationMinutes = 45;

		public EventsRepository(PostgresContext context) => _context = context;

		public async Task<List<SquadPlayerMatchDTO>> GetSquadPlayersAsync(int matchId, int clubId)
		{
			var players = await _context.SquadPlayers
				.Where(sp => sp.MatchId == matchId && sp.ClubId == clubId && sp.PlayerStatus == SquadPlayerStatus.Accepted)
				.Include(sp => sp.Player)
				.ToListAsync();

			var result = new List<SquadPlayerMatchDTO>();
			foreach (var sp in players)
			{
				result.Add(new SquadPlayerMatchDTO
				{
					SquadPlayerId = sp.SquadPlayerId,
					FullName = sp.Player.FullName,
					ShirtNumber = sp.ShirtNumber,
					PlayerType = sp.MatchPlayerType,
					Position = sp.MatchPosition,
					IsOnField = await IsOnField(matchId, sp.SquadPlayerId)
				});
			}
			return result;
		}

		public async Task<MatchContextDTO?> GetMatchContextAsync(int matchId)
		{
			return await _context.Matches
				.Where(m => m.MatchId == matchId)
				.Select(m => new MatchContextDTO
				{
					HomeClubId = m.HomeClubId!.Value,
					HomeClubName = m.HomeClub!.Name,
					AwayClubId = m.AwayClubId!.Value,
					AwayClubName = m.AwayClub!.Name
				})
				.FirstOrDefaultAsync();
		}

		public async Task<Result<string>> AddGoalAsync(GoalCreateDTO dto, DateTime occurredAt)
		{
			var timeResult = await CalculateAndValidateTime(dto.MatchId, occurredAt);
			if (timeResult.ErrorMessage != null) return Result<string>.Error(timeResult.ErrorMessage);

			// Шукаємо матч, щоб оновити рахунок
			var match = await _context.Matches.FindAsync(dto.MatchId);
			if (match == null) return Result<string>.Error("Матч не знайдено");

			// Шукаємо гравця, щоб зрозуміти, за який клуб він грає
			var scorer = await _context.SquadPlayers
				.AsNoTracking()
				.FirstOrDefaultAsync(sp => sp.SquadPlayerId == dto.ScorerSquadPlayerId);

			if (scorer == null) return Result<string>.Error("Гравця не знайдено");
			if (!await IsOnField(dto.MatchId, dto.ScorerSquadPlayerId))
				return Result<string>.Error("Автор голу не на полі");

			// 1. Створюємо запис про гол
			var goal = new Goal
			{
				MatchId = dto.MatchId,
				ScorerSquadPlayerId = dto.ScorerSquadPlayerId,
				AssisterSquadPlayerId = dto.AssisterSquadPlayerId,
				GoalType = dto.GoalType,
				Minute = timeResult.Entity.Minute,
				AddedMinute = timeResult.Entity.AddedMinute
			};

			// 2. Логіка оновлення рахунку
			bool isHomeScorer = scorer.ClubId == match.HomeClubId;
			bool isOwnGoal = dto.GoalType == GoalType.OwnGoal;

			// Якщо свій забив звичайний гол — प्लस господарю
			// Якщо свій забив автогол — प्लस гостю
			if (isHomeScorer)
			{
				if (isOwnGoal) match.AwayGoalsCount++;
				else match.HomeGoalsCount++;
			}
			else // Забив гравець гостей
			{
				if (isOwnGoal) match.HomeGoalsCount++;
				else match.AwayGoalsCount++;
			}

			_context.Goals.Add(goal);
			// Entity Framework відстежує зміни в об'єкті 'match', тому SaveChangesAsync оновить і рахунок
			await _context.SaveChangesAsync();

			return Result<string>.Ok("Гол успішно додано, рахунок оновлено");
		}

		public async Task<Result<string>> AddCardAsync(CardCreateDTO dto, DateTime occurredAt)
		{
			var timeResult = await CalculateAndValidateTime(dto.MatchId, occurredAt);
			if (timeResult.ErrorMessage != null) return Result<string>.Error(timeResult.ErrorMessage);

			if (!await IsOnField(dto.MatchId, dto.ReceiverSquadPlayerId))
				return Result<string>.Error("Гравець не на полі");

			var finalType = dto.CardType;
			if (finalType == CardType.Yellow && await HasYellowCard(dto.MatchId, dto.ReceiverSquadPlayerId))
				finalType = CardType.SecondYellow;

			var card = new Card
			{
				MatchId = dto.MatchId,
				ReceiverSquadPlayerId = dto.ReceiverSquadPlayerId,
				CardType = finalType,
				Reason = dto.Reason,
				Minute = timeResult.Entity.Minute,
				AddedMinute = timeResult.Entity.AddedMinute
			};

			_context.Cards.Add(card);
			await _context.SaveChangesAsync();
			return Result<string>.Ok("Картку додано");
		}

		public async Task<Result<string>> AddSubstitutionAsync(SubstitutionCreateDTO dto, DateTime occurredAt)
		{
			var timeResult = await CalculateAndValidateTime(dto.MatchId, occurredAt);
			if (timeResult.ErrorMessage != null) return Result<string>.Error(timeResult.ErrorMessage);

			if (!await IsOnField(dto.MatchId, dto.SubbedOffSquadPlayerId))
				return Result<string>.Error("Гравець, якого міняють, не на полі");

			if (!await IsOnBench(dto.MatchId, dto.SubbedOnSquadPlayerId))
				return Result<string>.Error("Гравець, що виходить, не на лавці");

			var sub = new Substitution
			{
				MatchId = dto.MatchId,
				SubbedOffSquadPlayerId = dto.SubbedOffSquadPlayerId,
				SubbedOnSquadPlayerId = dto.SubbedOnSquadPlayerId,
				Minute = timeResult.Entity.Minute,
				AddedMinute = timeResult.Entity.AddedMinute
			};

			_context.Substitutions.Add(sub);
			await _context.SaveChangesAsync();
			return Result<string>.Ok("Заміну проведено");
		}

		// --- Покращена логіка розрахунку часу ---

		private async Task<Result<(short Minute, short? AddedMinute)>> CalculateAndValidateTime(int matchId, DateTime occurredAt)
		{
			var match = await _context.Matches.AsNoTracking().FirstOrDefaultAsync(m => m.MatchId == matchId);

			if (match == null) return Result<(short, short?)>.Error("Матч не знайдено");
			if (match.MatchStatus != MatchStatus.Live)
				return Result<(short, short?)>.Error("Матч не в статусі Live");

			// Перевірка на перерву
			if (match.BreakStart.HasValue)
			{
				var timeSinceBreakStarted = (occurredAt - match.BreakStart.Value).TotalMinutes;
				// Якщо подія сталася в проміжку 15 хвилин після початку перерви
				if (timeSinceBreakStarted >= 0 && timeSinceBreakStarted < BreakDurationMinutes)
					return Result<(short, short?)>.Error("Зараз перерва. Події неможливі");
			}

			double totalMinutesElapsed;
			int timeOffset = (match.TimeNumber ?? 0) * HalfDurationMinutes;

			// Якщо йде другий тайм (TimeNumber >= 1) і була перерва
			if (match.TimeNumber >= 1 && match.BreakStart.HasValue)
			{
				// Відлік від фактичного відновлення гри (початок перерви + 15 хв)
				DateTime secondHalfStart = match.BreakStart.Value.AddMinutes(BreakDurationMinutes);
				totalMinutesElapsed = (occurredAt - secondHalfStart).TotalMinutes;
			}
			else
			{
				// Відлік від початку матчу
				totalMinutesElapsed = (occurredAt - match.StartDate).TotalMinutes;
			}

			int rawMinutes = (int)Math.Floor(totalMinutesElapsed);
			short minute;
			short? addedMinute = null;

			// Розрахунок доданого часу (якщо більше 45 хвилин у межах одного тайму)
			if (rawMinutes >= HalfDurationMinutes)
			{
				minute = (short)(HalfDurationMinutes + timeOffset);
				addedMinute = (short)(rawMinutes - HalfDurationMinutes + 1); // +1 для коректності відображення
			}
			else
			{
				minute = (short)(rawMinutes + timeOffset + 1);
				if (minute < 1) minute = 1;
			}

			return Result<(short, short?)>.Ok((minute, addedMinute));
		}

		// --- Допоміжні методи ---

		private async Task<bool> IsOnField(int matchId, int squadPlayerId)
		{
			var sp = await _context.SquadPlayers.AsNoTracking().FirstOrDefaultAsync(x => x.SquadPlayerId == squadPlayerId);
			if (sp == null) return false;

			// Чи була заміна "з поля"
			bool wasSubbedOff = await _context.Substitutions.AnyAsync(s => s.MatchId == matchId && s.SubbedOffSquadPlayerId == squadPlayerId);
			if (wasSubbedOff) return false;

			// Якщо стартовий і не міняли - він на полі
			if (sp.MatchPlayerType == MatchPlayerType.Starting) return true;

			// Якщо запасний - перевіряємо, чи виходив на заміну
			return await _context.Substitutions.AnyAsync(s => s.MatchId == matchId && s.SubbedOnSquadPlayerId == squadPlayerId);
		}

		private async Task<bool> IsOnBench(int matchId, int squadPlayerId)
		{
			var sp = await _context.SquadPlayers.AsNoTracking().FirstOrDefaultAsync(x => x.SquadPlayerId == squadPlayerId);
			if (sp == null || sp.MatchPlayerType != MatchPlayerType.Substitute) return false;

			// Якщо ще не виходив на поле
			bool alreadySubbedIn = await _context.Substitutions.AnyAsync(s => s.MatchId == matchId && s.SubbedOnSquadPlayerId == squadPlayerId);
			return !alreadySubbedIn;
		}

		private async Task<bool> HasYellowCard(int matchId, int squadPlayerId) =>
			await _context.Cards.AnyAsync(c => c.MatchId == matchId && c.ReceiverSquadPlayerId == squadPlayerId && (c.CardType == CardType.Yellow));
	}
}
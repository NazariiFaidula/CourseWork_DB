namespace ADO.Repositories
{
	using ADO.Models;
	using Microsoft.EntityFrameworkCore;
	using System.Diagnostics;
	using System.Text.RegularExpressions;

	public class SquadsRepository
	{
		private readonly PostgresContext _context;

		public SquadsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<SquadMemberModel>> GetExistingSquad(int matchId, int clubId)
		{
			return await _context.SquadPlayers
				.Where(sp => sp.MatchId == matchId && sp.ClubId == clubId)
				.Include(sp => sp.Player)
				.Select(sp => new SquadMemberModel
				{
					PlayerId = sp.PlayerId,
					PlayerName = sp.Player.FullName,
					Position = sp.MatchPosition,
					ShirtNumber = sp.ShirtNumber,
					IsStarting = sp.MatchPlayerType == MatchPlayerType.Starting,
					IsCaptain = sp.IsCaptain, // Додайте поле в БД, якщо потрібно зберігати капітанство
					PlayerStatus = sp.PlayerStatus  // Логіка підтвердження залежить від ваших бізнес-правил
				})
				.ToListAsync();
		}

		// 3. Зберегти/Оновити заявку (Синхронізація)
		public async Task<Result<bool>> SaveSquad(int matchId, int clubId, List<SquadMemberModel> members)
		{
			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				// 1. ПЕРЕВІРКА: Чи існує матч і чи грає в ньому цей клуб
				var match = await _context.Matches
					.FirstOrDefaultAsync(m => m.MatchId == matchId);

				if (match == null || (match.HomeClubId != clubId && match.AwayClubId != clubId))
				{
					return Result<bool>.Error("Клуб не бере участі в цьому матчі або матч не знайдено.");
				}

				// 2. ОТРИМАННЯ ПОТОЧНИХ ГРАВЦІВ З БАЗИ
				var existingDbPlayers = await _context.SquadPlayers
					.Where(sp => sp.MatchId == matchId && sp.ClubId == clubId)
					.ToListAsync();

				// Створюємо HashSet з ID гравців, які прийшли зі списку для швидкого пошуку
				var incomingPlayerIds = members.Select(m => m.PlayerId).ToHashSet();

				// --- ЛОГІКА ВИДАЛЕННЯ ---
				// Якщо гравець є в БД, але його немає у вхідному списку - видаляємо
				var playersToRemove = existingDbPlayers
					.Where(db => !incomingPlayerIds.Contains(db.PlayerId))
					.ToList();

				if (playersToRemove.Any())
				{
					_context.SquadPlayers.RemoveRange(playersToRemove);
				}

				// --- ЛОГІКА ОНОВЛЕННЯ ТА ДОДАВАННЯ ---
				foreach (var m in members)
				{
					if(m.PlayerStatus == SquadPlayerStatus.Accepted)
					{
						continue;
					}

					var squadPlayer = existingDbPlayers.FirstOrDefault(db => db.PlayerId == m.PlayerId);

					if (squadPlayer != null)
					{
						// ОНОВЛЕННЯ існуючого запису
						MapModelToEntity(squadPlayer, m);
					}
					else
					{
						// ДОДАВАННЯ нового запису
						var newSquadPlayer = new SquadPlayer
						{
							MatchId = matchId,
							ClubId = clubId,
							PlayerId = m.PlayerId
						};
						newSquadPlayer.PlayerStatus = SquadPlayerStatus.InReview;
						MapModelToEntity(newSquadPlayer, m);
						_context.SquadPlayers.Add(newSquadPlayer);
					}
				}

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
				return Result<bool>.Ok(true);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Result<bool>.Error("Сталася помилка створення складу");
			}
		}

		// Допоміжний метод для мапінгу даних з DTO/Model в Entity
		private void MapModelToEntity(SquadPlayer entity, SquadMemberModel model)
		{
			entity.MatchPlayerType = model.IsStarting ? MatchPlayerType.Starting : MatchPlayerType.Substitute;
			entity.ShirtNumber = (short)model.ShirtNumber;
			entity.IsCaptain = model.IsCaptain;
			entity.MatchPosition = model.Position;

			entity.PlayerStatus = SquadPlayerStatus.InReview;
		}
	}
}
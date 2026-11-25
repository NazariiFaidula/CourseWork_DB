using ADO.Models;
using ADO.DTO;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class CoachesRepository
	{
		private readonly PostgresContext _context;
		private readonly AccountsRepository _accountsRepository;

		public CoachesRepository(PostgresContext context, AccountsRepository accountsRepository)
		{
			_context = context;
			_accountsRepository = accountsRepository;
		}

		public async Task<Result<CoachStaticDTO>> GetCoachStatic(int accountId)
		{
			var coach = await _context.Coaches.Include(c => c.Club).FirstOrDefaultAsync(p => p.AccountId == accountId);

			CoachStaticDTO coachStaticDTO = new CoachStaticDTO
			{
				CoachId = coach.CoachId,
				ClubId = coach.Club.ClubId
			};

			return Result<CoachStaticDTO>.Ok(coachStaticDTO);
		}

		public async Task<Result<List<CoachDTO>>> GetAllCoaches(bool isActiveOnly)
		{
			var coaches = await _context.Coaches
				.Where(c => !isActiveOnly || c.DeletedAt == null)
				.Select(c => new CoachDTO
				{
					CoachId = c.CoachId,
					CoachName = c.Name + (c.Account == null ? "" : $" ({c.Account.Email})")
				}).ToListAsync();

			return Result<List<CoachDTO>>.Ok(coaches);
		}

		public async Task<Result<CoachInfoDTO>> GetCoachById(int coachId)
		{
			try
			{
				var coach = await _context.Coaches
					.AsNoTracking()
					.Include(c => c.Club)
					.FirstOrDefaultAsync(p => p.CoachId == coachId && p.DeletedAt == null);

				if (coach == null) return Result<CoachInfoDTO>.Error("Тренера не знайдено");

				return Result<CoachInfoDTO>.Ok(new CoachInfoDTO
				{
					CoachId = coach.CoachId,
					Name = coach.Name,
					CurrentClub = coach.Club == null ? null : new ClubPreviewDTO
					{
						ClubId = coach.Club.ClubId,
						ClubName = coach.Club.Name
					}
				});
			}
			catch (Exception) { return Result<CoachInfoDTO>.Error("Помилка при пошуку тренера"); }
		}

		public async Task<Result<CoachUpdateDTO>> GetFullCoachById(int coachId)
		{
			try
			{
				var coach = await _context.Coaches
					.AsNoTracking()
					.Include(c => c.Account)
					.FirstOrDefaultAsync(p => p.CoachId == coachId && p.DeletedAt == null);

				if (coach == null) return Result<CoachUpdateDTO>.Error("Тренера не знайдено");

				return Result<CoachUpdateDTO>.Ok(new CoachUpdateDTO
				{
					CoachId = coach.CoachId,
					Name = coach.Name,
					Email = coach.Account!.Email
				});
			}
			catch (Exception) { return Result<CoachUpdateDTO>.Error("Помилка при пошуку тренера"); }
		}

		public async Task<Result<Coach>> CreateCoach(string name, string email, string password)
		{
			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				// 2. Створення акаунта через AccountsRepository (він сам перевірить унікальність Email)
				var accountResult = await _accountsRepository.CreateAccount(email, password, AccountType.Coach);
				if (accountResult.ErrorMessage != null) return Result<Coach>.Error(accountResult.ErrorMessage);

				// 3. Створення тренера
				Coach newCoach = new Coach
				{
					Name = name,
					Account = accountResult.Entity
				};

				await _context.Coaches.AddAsync(newCoach);
				await _context.SaveChangesAsync();

				await transaction.CommitAsync();
				return Result<Coach>.Ok(newCoach);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Result<Coach>.Error($"Помилка створення: {ex.Message}");
			}
		}

		public async Task<Result<Coach>> UpdateCoach(CoachUpdateDTO dto)
		{
			var coach = await _context.Coaches
				.Include(c => c.Account)
				.FirstOrDefaultAsync(c => c.CoachId == dto.CoachId);

			if (coach == null) return Result<Coach>.Error("Тренера не знайдено");

			// 1. Оновлення імені з перевіркою на дублікат
			if (coach.Name != dto.Name)
			{
				coach.Name = dto.Name;
			}

			// 2. Оновлення даних акаунта
			if (coach.Account != null)
			{
				if (!string.IsNullOrWhiteSpace(dto.Email))
				{
					string normalizedEmail = dto.Email.ToLower().Trim();
					// Перевіряємо чи Email не зайнятий іншим акаунтом
					if (await _context.Accounts.AnyAsync(a => a.Email == normalizedEmail && a.AccountId != coach.AccountId))
						return Result<Coach>.Error("Цей Email вже використовується іншим користувачем");

					coach.Account.Email = normalizedEmail;
				}

				if (!string.IsNullOrWhiteSpace(dto.Password))
				{
					// Використовуємо метод хешування з акаунт-репозиторію
					coach.Account.Password = _accountsRepository.HashPassword(dto.Password);
				}
			}

			await _context.SaveChangesAsync();
			return Result<Coach>.Ok(coach);
		}

		public async Task<Result<bool>> DeactivateCoach(int coachId)
		{
			var coach = await _context.Coaches
				.Include(c => c.Club)
				.Include(c => c.Account) // Додаємо завантаження акаунта
				.FirstOrDefaultAsync(c => c.CoachId == coachId);

			if (coach == null) return Result<bool>.Error("Тренера не знайдено");
			if (coach.DeletedAt != null) return Result<bool>.Error("Тренера вже деактивовано");

			// Якщо тренер очолює активний клуб — деактивація заборонена
			if (coach.Club != null && coach.Club.DeletedAt == null)
				return Result<bool>.Error($"Неможливо деактивувати: тренер очолює клуб '{coach.Club.Name}'");

			// Зміна типу акаунта на User, якщо акаунт існує
			if (coach.Account != null)
			{
				coach.Account.AccountType = AccountType.User;
			}

			coach.DeletedAt = DateTime.UtcNow;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<CoachStaticDTO?> GetCoachStaticData(int accountId)
		{
			return await _context.Coaches
				.Where(c => c.AccountId == accountId && c.DeletedAt == null)
				.Select(c => new CoachStaticDTO
				{
					CoachId = c.CoachId,
					ClubId = c.Club != null ? c.Club.ClubId : 0
				})
				.FirstOrDefaultAsync();
		}
	}
}
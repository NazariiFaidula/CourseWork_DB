using ADO.Models;
using ADO.DTO;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class ClubsRepository
	{
		private readonly PostgresContext _context;

		public ClubsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<List<ClubPreviewDTO>>> GetAllClubs(bool isActiveOnly)
		{
			var clubs = await _context.Clubs
				.Where(c => !isActiveOnly || c.DeletedAt == null)
				.Select(c => new ClubPreviewDTO
				{
					ClubId = c.ClubId,
					ClubName = c.Name
				})
				.ToListAsync();

			return Result<List<ClubPreviewDTO>>.Ok(clubs);
		}

		public async Task<Result<List<LeagueClubPreviewDTO>>> GetAllLeagueClubs(bool isActiveOnly)
		{
			var clubs = await _context.Clubs
				.Where(c => !isActiveOnly || c.DeletedAt == null)
				.Select(c => new LeagueClubPreviewDTO
				{
					ClubId = c.ClubId,
					ClubName = c.Name
				})
				.ToListAsync();

			return Result<List<LeagueClubPreviewDTO>>.Ok(clubs);
		}

		public async Task<Result<ClubDTO>> GetClubById(int clubId, string scheme, string host)
		{
			var club = await _context.Clubs
				.Include(c => c.Stadium)
				.Include(c => c.Coach)
				.FirstOrDefaultAsync(c => c.ClubId == clubId);

			if (club == null) return Result<ClubDTO>.Error("Клуб не знайдено");

			string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
			string clubImagesPath = Path.Combine("images", "clubs");
			string defaultFileName = "default_club.png";

			string? resultFileName = null;

			// 1. Спробуємо взяти фото з БД
			if (!string.IsNullOrEmpty(club.LogoPhoto))
			{
				string physicalPath = Path.Combine(webRootPath, clubImagesPath, club.LogoPhoto);
				if (System.IO.File.Exists(physicalPath))
				{
					resultFileName = club.LogoPhoto;
				}
			}

			// 2. Якщо фото з БД немає або файл зник, пробуємо дефолтне
			if (resultFileName == null)
			{
				string defaultPhysicalPath = Path.Combine(webRootPath, clubImagesPath, defaultFileName);
				if (System.IO.File.Exists(defaultPhysicalPath))
				{
					resultFileName = defaultFileName;
				}
			}

			// 3. Формуємо повний URL (якщо знайшли хоч щось) або повертаємо null
			string? fullLogoPath = resultFileName != null
				? $"{scheme}://{host}/images/clubs/{resultFileName}"
				: null;

			return Result<ClubDTO>.Ok(new ClubDTO
			{
				ClubId = club.ClubId,
				CoachId = club.CoachId,
				ClubName = club.Name,
				LogoPhoto = fullLogoPath,
				CoachName = club.Coach.Name,
				StadiumInfo = new StadiumInfo
				{
					StadiumName = club.Stadium.Name,
					StadiumId = club.StadiumId,
					Capacity = club.Stadium.Capacity,
					Country = club.Stadium.Country,
					City = club.Stadium.City,
				}
			});
		}

		public async Task<Result<Club>> CreateClub(ClubCreateDTO dto)
		{
			if (await _context.Clubs.AnyAsync(c => EF.Functions.ILike(c.Name, dto.Name) && c.DeletedAt == null))
				return Result<Club>.Error("Клуб з такою назвою вже існує");

			if (await _context.Clubs.AnyAsync(c => c.CoachId == dto.CoachId && c.DeletedAt == null))
				return Result<Club>.Error("Цей тренер вже очолює інший клуб");

			Club newClub = new Club
			{
				Name = dto.Name,
				CoachId = dto.CoachId,
				StadiumId = dto.StadiumId,
				LogoPhoto = dto.LogoPhoto // Сюди приходить або ім'я файлу, або null
			};

			await _context.Clubs.AddAsync(newClub);
			await _context.SaveChangesAsync();
			return Result<Club>.Ok(newClub);
		}

		public async Task<Result<Club>> UpdateClub(ClubUpdateDTO dto)
		{
			try
			{
				var club = await _context.Clubs.FirstOrDefaultAsync(c => c.ClubId == dto.ClubId);
				if (club == null) return Result<Club>.Error("Клуб не знайдено");
				if (club.DeletedAt != null) return Result<Club>.Error("Неможливо редагувати видалений клуб");

				// 1. Перевірка назви (якщо вона змінилася)
				if (club.Name != dto.Name && await _context.Clubs.AnyAsync(c => EF.Functions.ILike(c.Name, dto.Name) && c.DeletedAt == null))
					return Result<Club>.Error("Клуб з такою назвою вже існує");

				// 2. БІЗНЕС-ЛОГІКА: Перевірка тренера
				// Якщо ми призначаємо нового тренера (dto.CoachId != club.CoachId)
				if (club.CoachId != dto.CoachId)
				{
					// Шукаємо, чи очолює цей тренер інший АКТИВНИЙ клуб
					var isCoachOccupied = await _context.Clubs.AnyAsync(c =>
						c.CoachId == dto.CoachId &&
						c.ClubId != dto.ClubId && // Не враховуємо поточний клуб
						c.DeletedAt == null);     // Лише в активних клубах

					if (isCoachOccupied)
						return Result<Club>.Error("Цей тренер уже очолює інший клуб");
				}

				// Оновлюємо дані
				club.Name = dto.Name;
				club.CoachId = dto.CoachId;
				club.StadiumId = dto.StadiumId;

				if (!string.IsNullOrEmpty(dto.LogoPhoto))
				{
					club.LogoPhoto = dto.LogoPhoto;
				}

				await _context.SaveChangesAsync();
				return Result<Club>.Ok(club);
			}
			catch (Exception ex)
			{
				return Result<Club>.Error($"Помилка оновлення: {ex.Message}");
			}
		}

		//TODO: переробити щоб якщо з клубом не має матчів то його можна видалити
		public async Task<Result<bool>> DeleteClub(int clubId)
		{
			using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var club = await _context.Clubs
					.Include(c => c.Players) // Завантажуємо гравців для переприв'язки
					.FirstOrDefaultAsync(c => c.ClubId == clubId);

				if (club == null) return Result<bool>.Error("Клуб не знайдено");
				if (club.DeletedAt != null) return Result<bool>.Error("Клуб вже деактивовано");

				// 1. ПЕРЕВІРКА АКТИВНОСТІ: Чи грає клуб прямо зараз?
				bool hasLiveMatches = await _context.Matches.AnyAsync(m =>
					(m.HomeClubId == clubId || m.AwayClubId == clubId) &&
					m.MatchStatus == MatchStatus.Live);

				if (hasLiveMatches)
					return Result<bool>.Error("Неможливо деактивувати клуб: є матчі, що тривають");

				// 2. ПЕРЕВІРКА ІСТОРІЇ: Чи брав клуб участь у матчах або чи є він у таблицях Standings?
				bool hasAnyHistory = await _context.Matches.AnyAsync(m => m.HomeClubId == clubId || m.AwayClubId == clubId)
									 || await _context.Standings.AnyAsync(s => s.ClubId == clubId);

				if (!hasAnyHistory)
				{
					// --- ФІЗИЧНЕ ВИДАЛЕННЯ ---
					// Спочатку звільняємо гравців (якщо вони є), щоб не порушити FK RESTRICT
					foreach (var player in club.Players)
					{
						player.ClubId = null;
						player.Cost = null;
						player.ContractEndDate = null;
					}

					_context.Clubs.Remove(club);
				}
				else
				{
					// --- SOFT DELETE (ДЕАКТИВАЦІЯ) ---
					// Закриваємо всі заплановані матчі технічними результатами (або як у вашій логіці)
					var scheduledMatches = await _context.Matches
						.Where(m => (m.HomeClubId == clubId || m.AwayClubId == clubId) &&
									 m.MatchStatus == MatchStatus.Scheduled)
						.ToListAsync();

					foreach (var match in scheduledMatches)
					{
						match.MatchStatus = MatchStatus.Finished;
						match.HomeGoalsCount = 0;
						match.AwayGoalsCount = 0;
						// Примітка: тригер trg_matches_update_standings автоматично оновить таблиці
					}

					club.DeletedAt = DateTime.UtcNow;
				}

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
				return Result<bool>.Ok(true);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Result<bool>.Error($"Помилка деактивації: {ex.Message}");
			}
		}
	}
}

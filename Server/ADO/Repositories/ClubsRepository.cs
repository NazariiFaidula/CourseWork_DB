using ADO.DTO;
using ADO.Models;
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
				.AsNoTracking()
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
				.AsNoTracking()
				.Where(c => !isActiveOnly || c.DeletedAt == null)
				.Select(c => new LeagueClubPreviewDTO
				{
					ClubId = c.ClubId,
					ClubName = c.Name,
					LogoPhoto = c.LogoPhoto
				})
				.ToListAsync();

			return Result<List<LeagueClubPreviewDTO>>.Ok(clubs);
		}

		public async Task<Club?> GetById(int clubId, bool activeOnly = false)
		{
			return await _context.Clubs
				.FirstOrDefaultAsync(c => c.ClubId == clubId && (!activeOnly || c.DeletedAt == null));
		}

		public async Task<Dictionary<int, Club>> GetByIds(IEnumerable<int> clubIds, bool activeOnly = false)
		{
			var ids = clubIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Club>();

			return await _context.Clubs
				.AsNoTracking()
				.Where(c => ids.Contains(c.ClubId) && (!activeOnly || c.DeletedAt == null))
				.ToDictionaryAsync(c => c.ClubId);
		}

		public async Task<Club?> GetByCoachId(int coachId, bool activeOnly = true)
		{
			return await _context.Clubs
				.FirstOrDefaultAsync(c => c.CoachId == coachId && (!activeOnly || c.DeletedAt == null));
		}

		public async Task<bool> IsStadiumUsedByActiveClub(int stadiumId)
		{
			return await _context.Clubs.AnyAsync(c => c.StadiumId == stadiumId && c.DeletedAt == null);
		}

		public async Task<bool> HasAnyForCoach(int coachId)
		{
			return await _context.Clubs.AnyAsync(c => c.CoachId == coachId);
		}

		public async Task<bool> HasAnyForStadium(int stadiumId)
		{
			return await _context.Clubs.AnyAsync(c => c.StadiumId == stadiumId);
		}

		public async Task<Result<Club>> CreateClub(ClubCreateDTO dto)
		{
			if (await _context.Clubs.AnyAsync(c => EF.Functions.ILike(c.Name, dto.Name) && c.DeletedAt == null))
				return Result<Club>.Error("Клуб з такою назвою вже існує");

			if (await _context.Clubs.AnyAsync(c => c.CoachId == dto.CoachId && c.DeletedAt == null))
				return Result<Club>.Error("Цей тренер вже очолює інший клуб");

			if (string.IsNullOrWhiteSpace(dto.LogoPhoto))
				return Result<Club>.Error("Логотип клубу не може бути порожнім");

			if (await _context.Clubs.AnyAsync(c => c.LogoPhoto == dto.LogoPhoto))
				return Result<Club>.Error("Такий логотип клубу вже використовується");

			Club newClub = new Club
			{
				Name = dto.Name,
				CoachId = dto.CoachId,
				StadiumId = dto.StadiumId,
				LogoPhoto = dto.LogoPhoto
			};

			await _context.Clubs.AddAsync(newClub);
			await _context.SaveChangesAsync();
			return Result<Club>.Ok(newClub);
		}

		public async Task<Result<Club>> UpdateClub(Club club, ClubUpdateDTO dto)
		{
			if (club.DeletedAt != null)
				return Result<Club>.Error("Неможливо редагувати видалений клуб");

			if (!string.Equals(club.Name, dto.Name, StringComparison.OrdinalIgnoreCase) &&
				await _context.Clubs.AnyAsync(c => EF.Functions.ILike(c.Name, dto.Name) && c.ClubId != club.ClubId && c.DeletedAt == null))
			{
				return Result<Club>.Error("Клуб з такою назвою вже існує");
			}

			if (club.CoachId != dto.CoachId)
			{
				bool isCoachOccupied = await _context.Clubs.AnyAsync(c =>
					c.CoachId == dto.CoachId &&
					c.ClubId != dto.ClubId &&
					c.DeletedAt == null);

				if (isCoachOccupied)
					return Result<Club>.Error("Цей тренер уже очолює інший клуб");
			}

			club.Name = dto.Name;
			club.CoachId = dto.CoachId;
			club.StadiumId = dto.StadiumId;

			if (!string.IsNullOrWhiteSpace(dto.LogoPhoto))
			{
				if (await _context.Clubs.AnyAsync(c => c.LogoPhoto == dto.LogoPhoto && c.ClubId != club.ClubId))
					return Result<Club>.Error("Такий логотип клубу вже використовується");

				club.LogoPhoto = dto.LogoPhoto;
			}

			await _context.SaveChangesAsync();
			return Result<Club>.Ok(club);
		}

		public async Task<Result<bool>> RemoveClub(Club club)
		{
			_context.Clubs.Remove(club);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<bool>> SoftDeleteClub(Club club)
		{
			club.DeletedAt = DateTime.UtcNow;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}
	}
}

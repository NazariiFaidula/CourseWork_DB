using ADO.DTO;
using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class StadiumsRepository
	{
		private readonly PostgresContext _context;

		public StadiumsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<List<StadiumDTO>>> GetAllStadiums(bool isActiveOnly)
		{
			var stadiums = await _context.Stadiums
				.AsNoTracking()
				.Where(s => !isActiveOnly || s.DeletedAt == null)
				.Select(s => new StadiumDTO
				{
					StadiumId = s.StadiumId,
					StadiumName = $"{s.Name} ({s.City}, {s.Country})"
				})
				.ToListAsync();

			return Result<List<StadiumDTO>>.Ok(stadiums);
		}

		public async Task<Stadium?> GetById(int stadiumId, bool activeOnly = false)
		{
			return await _context.Stadiums
				.FirstOrDefaultAsync(s => s.StadiumId == stadiumId && (!activeOnly || s.DeletedAt == null));
		}

		public async Task<Dictionary<int, Stadium>> GetByIds(IEnumerable<int> stadiumIds, bool activeOnly = false)
		{
			var ids = stadiumIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Stadium>();

			return await _context.Stadiums
				.AsNoTracking()
				.Where(s => ids.Contains(s.StadiumId) && (!activeOnly || s.DeletedAt == null))
				.ToDictionaryAsync(s => s.StadiumId);
		}

		public async Task<Result<Stadium>> CreateStadium(StadiumCreateDTO dto)
		{
			bool exists = await _context.Stadiums.AnyAsync(s =>
				EF.Functions.ILike(s.Name, dto.StadiumName) &&
				EF.Functions.ILike(s.City, dto.City) &&
				EF.Functions.ILike(s.Country, dto.Country) &&
				s.DeletedAt == null);

			if (exists) return Result<Stadium>.Error("Стадіон з такою назвою вже існує в цьому місті");

			if (dto.Capacity <= 0) return Result<Stadium>.Error("Місткість має бути додатною");

			Stadium newStadium = new Stadium
			{
				Name = dto.StadiumName,
				Capacity = dto.Capacity,
				Country = dto.Country,
				City = dto.City
			};

			await _context.Stadiums.AddAsync(newStadium);
			await _context.SaveChangesAsync();
			return Result<Stadium>.Ok(newStadium);
		}

		public async Task<Result<Stadium>> UpdateStadium(int id, StadiumUpdateDTO dto)
		{
			var stadium = await _context.Stadiums.FirstOrDefaultAsync(s => s.StadiumId == id && s.DeletedAt == null);
			if (stadium == null) return Result<Stadium>.Error("Стадіон не знайдено");

			if (dto.Capacity <= 0) return Result<Stadium>.Error("Місткість має бути додатною");

			if (!string.Equals(stadium.Name, dto.Name, StringComparison.OrdinalIgnoreCase))
			{
				bool exists = await _context.Stadiums.AnyAsync(s =>
					s.StadiumId != id &&
					EF.Functions.ILike(s.Name, dto.Name) &&
					EF.Functions.ILike(s.City, stadium.City) &&
					EF.Functions.ILike(s.Country, stadium.Country) &&
					s.DeletedAt == null);

				if (exists) return Result<Stadium>.Error("Стадіон з такою назвою вже існує в цьому місті");
			}

			stadium.Name = dto.Name;
			stadium.Capacity = dto.Capacity;

			await _context.SaveChangesAsync();
			return Result<Stadium>.Ok(stadium);
		}

		public async Task<Result<bool>> RemoveStadium(Stadium stadium)
		{
			_context.Stadiums.Remove(stadium);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<bool>> SoftDeleteStadium(Stadium stadium)
		{
			stadium.DeletedAt = DateTime.UtcNow;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<StadiumGetDTO>> GetFullStadiumById(int stadiumId)
		{
			var stadium = await _context.Stadiums
				.AsNoTracking()
				.FirstOrDefaultAsync(s => s.StadiumId == stadiumId);

			if (stadium == null) return Result<StadiumGetDTO>.Error("Стадіон не знайдено");

			return Result<StadiumGetDTO>.Ok(new StadiumGetDTO
			{
				StadiumId = stadium.StadiumId,
				Name = stadium.Name,
				Capacity = stadium.Capacity
			});
		}
	}
}

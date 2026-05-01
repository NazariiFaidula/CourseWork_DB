using ADO.Models;
using ADO.Repositories;
using Microsoft.EntityFrameworkCore;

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
			.Where(s => !isActiveOnly || s.DeletedAt == null)
			.Select(s => new StadiumDTO
			{
				StadiumId = s.StadiumId,
				StadiumName = $"{s.Name} ({s.City}, {s.Country})"
			})
			.ToListAsync();

		return Result<List<StadiumDTO>>.Ok(stadiums);
	}

	public async Task<Result<Stadium>> CreateStadium(StadiumCreateDTO dto)
	{
		// Валідація: Чи немає вже стадіону з такою назвою в цьому місті
		bool exists = await _context.Stadiums.AnyAsync(s =>
			EF.Functions.ILike(s.Name, dto.StadiumName) &&
			EF.Functions.ILike(s.City, dto.City) &&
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

		stadium.Name = dto.Name;
		stadium.Capacity = dto.Capacity;

		await _context.SaveChangesAsync();
		return Result<Stadium>.Ok(stadium);
	}

	public async Task<Result<bool>> DeleteStadium(int id)
	{
		try
		{
			// 1. Знаходимо стадіон
			var stadium = await _context.Stadiums
				.FirstOrDefaultAsync(s => s.StadiumId == id && s.DeletedAt == null);

			if (stadium == null) return Result<bool>.Error("Стадіон не знайдено");

			// 2. НАЙВИЩА УМОВА: Перевіряємо, чи є активні клуби, що використовують цей стадіон
			// Робимо запит безпосередньо до таблиці Clubs
			bool isUsedByAnyClub = await _context.Clubs
				.AnyAsync(c => c.StadiumId == id && c.DeletedAt == null);

			if (isUsedByAnyClub)
			{
				return Result<bool>.Error("Неможливо видалити: стадіон належить одному з активних клубів");
			}

			// 3. ПЕРЕВІРКА МАТЧІВ: Чи проводилися тут ігри?
			bool hasAnyMatches = await _context.Matches.AnyAsync(m => m.StadiumId == id);

			if (!hasAnyMatches)
			{
				// Якщо матчів ніколи не було — видаляємо фізично
				_context.Stadiums.Remove(stadium);
			}
			else
			{
				// Якщо історія матчів є — тільки soft delete
				stadium.DeletedAt = DateTime.UtcNow;
			}

			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}
		catch (Exception ex)
		{
			return Result<bool>.Error($"Помилка при видаленні: {ex.Message}");
		}
	}

	public async Task<Result<StadiumGetDTO>> GetFullStadiumById(int stadiumId)
	{
		try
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
		catch (Exception) { return Result<StadiumGetDTO>.Error("Помилка при пошуку стадіону"); }
	}
}
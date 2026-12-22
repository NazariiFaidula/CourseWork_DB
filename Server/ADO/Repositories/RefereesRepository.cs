using ADO.DTO;
using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class RefereesRepository
	{
		private readonly PostgresContext _context;

		public RefereesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<Referee>> GetAll(bool activeOnly = true)
		{
			return await _context.Referees
				.AsNoTracking()
				.Where(r => !activeOnly || r.DeletedAt == null)
				.OrderBy(r => r.FullName)
				.ThenBy(r => r.RefereeId)
				.ToListAsync();
		}

		public async Task<Referee?> GetById(int refereeId, bool activeOnly = false)
		{
			return await _context.Referees
				.FirstOrDefaultAsync(r => r.RefereeId == refereeId && (!activeOnly || r.DeletedAt == null));
		}

		public async Task<Dictionary<int, Referee>> GetByIds(IEnumerable<int> refereeIds, bool activeOnly = false)
		{
			var ids = refereeIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Referee>();

			return await _context.Referees
				.AsNoTracking()
				.Where(r => ids.Contains(r.RefereeId) && (!activeOnly || r.DeletedAt == null))
				.ToDictionaryAsync(r => r.RefereeId);
		}

		public async Task<Result<Referee>> CreateReferee(RefereeCreateDTO dto)
		{
			var referee = new Referee
			{
				FullName = dto.FullName,
				Country = dto.Country
			};

			await _context.Referees.AddAsync(referee);
			await _context.SaveChangesAsync();
			return Result<Referee>.Ok(referee);
		}

		public async Task<Result<Referee>> UpdateReferee(int id, RefereeUpdateDTO dto)
		{
			var referee = await _context.Referees.FirstOrDefaultAsync(r => r.RefereeId == id && r.DeletedAt == null);
			if (referee == null) return Result<Referee>.Error("Суддю не знайдено або його деактивовано");

			referee.FullName = dto.FullName;
			referee.Country = dto.Country;

			await _context.SaveChangesAsync();
			return Result<Referee>.Ok(referee);
		}

		public async Task<Result<bool>> RemoveReferee(Referee referee)
		{
			_context.Referees.Remove(referee);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<bool>> SoftDeleteReferee(Referee referee)
		{
			referee.DeletedAt = DateTime.UtcNow;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<RefereeDTO>> GetFullRefereeById(int refereeId)
		{
			var referee = await _context.Referees
				.AsNoTracking()
				.FirstOrDefaultAsync(r => r.RefereeId == refereeId);

			if (referee == null) return Result<RefereeDTO>.Error("Суддю не знайдено");

			return Result<RefereeDTO>.Ok(new RefereeDTO
			{
				RefereeId = referee.RefereeId,
				FullName = referee.FullName,
				Country = referee.Country
			});
		}
	}
}

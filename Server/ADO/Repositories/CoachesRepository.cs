using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class CoachesRepository
	{
		private readonly PostgresContext _context;

		public CoachesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Coach?> GetById(int coachId, bool activeOnly = false)
		{
			return await _context.Coaches
				.FirstOrDefaultAsync(c => c.CoachId == coachId && (!activeOnly || c.DeletedAt == null));
		}

		public async Task<Dictionary<int, Coach>> GetByIds(IEnumerable<int> coachIds)
		{
			var ids = coachIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Coach>();

			return await _context.Coaches
				.AsNoTracking()
				.Where(c => ids.Contains(c.CoachId))
				.ToDictionaryAsync(c => c.CoachId);
		}

		public async Task<Coach?> GetByAccountId(int accountId, bool activeOnly = true)
		{
			return await _context.Coaches
				.FirstOrDefaultAsync(c => c.AccountId == accountId && (!activeOnly || c.DeletedAt == null));
		}

		public async Task<List<Coach>> GetAllCoaches(bool isActiveOnly)
		{
			return await _context.Coaches
				.AsNoTracking()
				.Where(c => !isActiveOnly || c.DeletedAt == null)
				.ToListAsync();
		}

		public async Task<Result<Coach>> CreateCoach(string name, int? accountId)
		{
			Coach newCoach = new Coach
			{
				Name = name,
				AccountId = accountId
			};

			await _context.Coaches.AddAsync(newCoach);
			await _context.SaveChangesAsync();
			return Result<Coach>.Ok(newCoach);
		}

		public async Task<Result<Coach>> UpdateCoachName(Coach coach, string name)
		{
			if (coach.Name != name)
			{
				coach.Name = name;
				await _context.SaveChangesAsync();
			}

			return Result<Coach>.Ok(coach);
		}

		public async Task<Result<bool>> RemoveCoach(Coach coach)
		{
			_context.Coaches.Remove(coach);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<bool>> SoftDeleteCoach(Coach coach)
		{
			coach.DeletedAt = DateTime.UtcNow;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}
	}
}

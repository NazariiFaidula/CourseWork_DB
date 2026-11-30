using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class GoalsRepository
	{
		private readonly PostgresContext _context;

		public GoalsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task Add(Goal goal)
		{
			await _context.Goals.AddAsync(goal);
			await _context.SaveChangesAsync();
		}

		public async Task<List<Goal>> GetBySquadPlayerIds(IEnumerable<int> squadPlayerIds)
		{
			var ids = squadPlayerIds.Distinct().ToList();
			if (ids.Count == 0) return new List<Goal>();

			return await _context.Goals
				.AsNoTracking()
				.Where(g => ids.Contains(g.ScorerSquadPlayerId))
				.ToListAsync();
		}
	}
}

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

		public async Task<Goal?> GetByIdWithScorer(int goalId)
		{
			return await _context.Goals
				.Include(g => g.ScorerPlayer)
				.FirstOrDefaultAsync(g => g.GoalId == goalId);
		}

		public async Task Remove(Goal goal)
		{
			_context.Goals.Remove(goal);
			await _context.SaveChangesAsync();
		}

		public async Task<List<Goal>> GetByScorerOrAssister(int squadPlayerId)
		{
			return await _context.Goals
				.AsNoTracking()
				.Where(g => g.ScorerSquadPlayerId == squadPlayerId || g.AssisterSquadPlayerId == squadPlayerId)
				.ToListAsync();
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

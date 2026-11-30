using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class MatchStatusHistoriesRepository
	{
		private readonly PostgresContext _context;

		public MatchStatusHistoriesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task Add(int matchId, MatchStatus status, DateTime changedAt)
		{
			await _context.MatchStatusHistories.AddAsync(new MatchStatusHistory
			{
				MatchId = matchId,
				MatchStatus = status,
				ChangedAt = changedAt
			});
			await _context.SaveChangesAsync();
		}

		public async Task AddRange(IEnumerable<MatchStatusHistory> entries)
		{
			await _context.MatchStatusHistories.AddRangeAsync(entries);
			await _context.SaveChangesAsync();
		}

		public async Task<List<MatchStatusHistory>> GetByMatchId(int matchId)
		{
			return await _context.MatchStatusHistories
				.AsNoTracking()
				.Where(h => h.MatchId == matchId)
				.OrderBy(h => h.ChangedAt)
				.ToListAsync();
		}

		public async Task<List<MatchStatusHistory>> GetByMatchIds(IEnumerable<int> matchIds)
		{
			var ids = matchIds.Distinct().ToList();
			if (ids.Count == 0) return new List<MatchStatusHistory>();

			return await _context.MatchStatusHistories
				.AsNoTracking()
				.Where(h => ids.Contains(h.MatchId))
				.ToListAsync();
		}
	}
}

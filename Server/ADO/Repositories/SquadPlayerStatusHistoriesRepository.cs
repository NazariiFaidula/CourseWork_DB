using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class SquadPlayerStatusHistoriesRepository
	{
		private readonly PostgresContext _context;

		public SquadPlayerStatusHistoriesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task Add(int squadPlayerId, SquadPlayerStatus status, DateTime changedAt)
		{
			await _context.SquadPlayerStatusHistories.AddAsync(new SquadPlayerStatusHistory
			{
				SquadPlayerId = squadPlayerId,
				SquadPlayerStatus = status,
				ChangedAt = changedAt
			});
			await _context.SaveChangesAsync();
		}

		public async Task AddRange(IEnumerable<SquadPlayerStatusHistory> entries)
		{
			var list = entries.ToList();
			if (list.Count == 0) return;

			await _context.SquadPlayerStatusHistories.AddRangeAsync(list);
			await _context.SaveChangesAsync();
		}

		public async Task<List<SquadPlayerStatusHistory>> GetBySquadPlayerId(int squadPlayerId)
		{
			return await _context.SquadPlayerStatusHistories
				.AsNoTracking()
				.Where(h => h.SquadPlayerId == squadPlayerId)
				.OrderBy(h => h.ChangedAt)
				.ToListAsync();
		}
	}
}

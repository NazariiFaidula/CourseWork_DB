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

		public async Task AddRange(IEnumerable<SquadPlayerStatusHistory> entries)
		{
			var list = entries.ToList();
			if (list.Count == 0) return;

			await _context.SquadPlayerStatusHistories.AddRangeAsync(list);
			await _context.SaveChangesAsync();
		}
	}
}

using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class StandingsRepository
	{
		private readonly PostgresContext _context;

		public StandingsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<Standing>> GetByLeagueId(int leagueId)
		{
			return await _context.Standings
				.AsNoTracking()
				.Where(s => s.LeagueId == leagueId)
				.ToListAsync();
		}
	}
}

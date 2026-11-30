using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class LeagueClubsRepository
	{
		private readonly PostgresContext _context;

		public LeagueClubsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task AddRange(IEnumerable<LeagueClub> leagueClubs)
		{
			await _context.LeagueClubs.AddRangeAsync(leagueClubs);
			await _context.SaveChangesAsync();
		}

		public async Task<List<int>> GetClubIdsByLeagueId(int leagueId)
		{
			return await _context.LeagueClubs
				.AsNoTracking()
				.Where(lc => lc.LeagueId == leagueId)
				.Select(lc => lc.ClubId)
				.ToListAsync();
		}

		public async Task<bool> HasAnyForClub(int clubId)
		{
			return await _context.LeagueClubs.AnyAsync(lc => lc.ClubId == clubId);
		}
	}
}

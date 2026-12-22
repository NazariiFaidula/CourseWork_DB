using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class SquadsRepository
	{
		private readonly PostgresContext _context;

		public SquadsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<SquadPlayer?> GetById(int squadPlayerId)
		{
			return await _context.SquadPlayers.FirstOrDefaultAsync(sp => sp.SquadPlayerId == squadPlayerId);
		}

		public async Task<List<SquadPlayer>> GetByIds(IEnumerable<int> squadPlayerIds)
		{
			var ids = squadPlayerIds.Distinct().ToList();
			if (ids.Count == 0) return new List<SquadPlayer>();

			return await _context.SquadPlayers
				.Where(sp => ids.Contains(sp.SquadPlayerId))
				.ToListAsync();
		}

		public async Task<List<SquadPlayer>> GetByMatchId(int matchId)
		{
			return await _context.SquadPlayers
				.Where(sp => sp.MatchId == matchId)
				.ToListAsync();
		}

		public async Task<List<SquadPlayer>> GetByMatchAndClub(int matchId, int clubId)
		{
			return await _context.SquadPlayers
				.Where(sp => sp.MatchId == matchId && sp.ClubId == clubId)
				.ToListAsync();
		}

		public async Task<List<SquadPlayer>> GetAcceptedByMatch(int matchId)
		{
			return await _context.SquadPlayers
				.AsNoTracking()
				.Where(sp => sp.MatchId == matchId && sp.PlayerStatus == SquadPlayerStatus.Accepted)
				.ToListAsync();
		}

		public async Task<List<SquadPlayer>> GetAcceptedByMatchAndClub(int matchId, int clubId)
		{
			return await _context.SquadPlayers
				.AsNoTracking()
				.Where(sp => sp.MatchId == matchId && sp.ClubId == clubId && sp.PlayerStatus == SquadPlayerStatus.Accepted)
				.ToListAsync();
		}

		public async Task<List<SquadPlayer>> GetByPlayerIdAndStatuses(int playerId, params SquadPlayerStatus[] statuses)
		{
			return await _context.SquadPlayers
				.AsNoTracking()
				.Where(sp => sp.PlayerId == playerId && statuses.Contains(sp.PlayerStatus))
				.ToListAsync();
		}

		public async Task<List<SquadPlayer>> GetNonAccepted()
		{
			return await _context.SquadPlayers
				.AsNoTracking()
				.Where(sp => sp.PlayerStatus != SquadPlayerStatus.Accepted)
				.ToListAsync();
		}

		public async Task<bool> HasAnyForPlayer(int playerId)
		{
			return await _context.SquadPlayers.AnyAsync(sp => sp.PlayerId == playerId);
		}

		public async Task<bool> HasAnyForClub(int clubId)
		{
			return await _context.SquadPlayers.AnyAsync(sp => sp.ClubId == clubId);
		}

		public async Task AddRange(IEnumerable<SquadPlayer> entities)
		{
			await _context.SquadPlayers.AddRangeAsync(entities);
			await _context.SaveChangesAsync();
		}

		public async Task RemoveRange(IEnumerable<SquadPlayer> entities)
		{
			_context.SquadPlayers.RemoveRange(entities);
			await _context.SaveChangesAsync();
		}

		public async Task SaveChangesAsync()
		{
			await _context.SaveChangesAsync();
		}
	}
}

using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class TransferHistoriesRepository
	{
		private readonly PostgresContext _context;

		public TransferHistoriesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<TransferHistory>> GetByPlayerId(int playerId)
		{
			return await _context.TransferHistories
				.AsNoTracking()
				.Where(th => th.PlayerId == playerId)
				.OrderByDescending(th => th.ContractSignedAt)
				.ThenByDescending(th => th.TransferHistoryId)
				.ToListAsync();
		}

		public async Task<bool> HasAnyForPlayer(int playerId)
		{
			return await _context.TransferHistories.AnyAsync(th => th.PlayerId == playerId);
		}

		public async Task<bool> HasAnyForClub(int clubId)
		{
			return await _context.TransferHistories.AnyAsync(th =>
				th.FromClubId == clubId || th.ToClubId == clubId);
		}

		public async Task<TransferHistory> Create(TransferHistory history)
		{
			await _context.TransferHistories.AddAsync(history);
			await _context.SaveChangesAsync();
			return history;
		}

		public async Task CreateRange(IEnumerable<TransferHistory> histories)
		{
			var list = histories.ToList();
			if (list.Count == 0) return;

			await _context.TransferHistories.AddRangeAsync(list);
			await _context.SaveChangesAsync();
		}
	}
}

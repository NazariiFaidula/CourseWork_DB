using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class TransferAuctionStatusHistoriesRepository
	{
		private readonly PostgresContext _context;

		public TransferAuctionStatusHistoriesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<TransferAuctionStatusHistory>> GetByAuctionId(int transferAuctionId)
		{
			return await _context.TransferAuctionStatusHistories
				.AsNoTracking()
				.Where(h => h.TransferAuctionId == transferAuctionId)
				.OrderBy(h => h.ChangedAt)
				.ThenBy(h => h.TransferAuctionStatusHistoryId)
				.ToListAsync();
		}

		public async Task Add(int transferAuctionId, TransferAuctionStatus status, DateTime changedAt)
		{
			await _context.TransferAuctionStatusHistories.AddAsync(new TransferAuctionStatusHistory
			{
				TransferAuctionId = transferAuctionId,
				Status = status,
				ChangedAt = changedAt
			});
			await _context.SaveChangesAsync();
		}
	}
}

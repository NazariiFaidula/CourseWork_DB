using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class TransferBidsRepository
	{
		private readonly PostgresContext _context;

		public TransferBidsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<TransferBid?> GetById(int transferBidId)
		{
			return await _context.TransferBids
				.FirstOrDefaultAsync(tb => tb.TransferBidId == transferBidId);
		}

		public async Task<List<TransferBid>> GetByAuctionId(int transferAuctionId)
		{
			return await _context.TransferBids
				.AsNoTracking()
				.Where(tb => tb.TransferAuctionId == transferAuctionId)
				.OrderByDescending(tb => tb.Amount)
				.ThenBy(tb => tb.CreatedAt)
				.ToListAsync();
		}

		public async Task<List<TransferBid>> GetByAuctionIds(IEnumerable<int> auctionIds)
		{
			var ids = auctionIds.Distinct().ToList();
			if (ids.Count == 0) return new List<TransferBid>();

			return await _context.TransferBids
				.AsNoTracking()
				.Where(tb => ids.Contains(tb.TransferAuctionId))
				.OrderByDescending(tb => tb.Amount)
				.ThenBy(tb => tb.CreatedAt)
				.ToListAsync();
		}

		public async Task<TransferBid?> GetHighestBid(int transferAuctionId)
		{
			return await _context.TransferBids
				.AsNoTracking()
				.Where(tb => tb.TransferAuctionId == transferAuctionId)
				.OrderByDescending(tb => tb.Amount)
				.ThenBy(tb => tb.CreatedAt)
				.FirstOrDefaultAsync();
		}

		public async Task<bool> HasAnyForClub(int clubId)
		{
			return await _context.TransferBids.AnyAsync(tb => tb.BidderClubId == clubId);
		}

		public async Task<bool> HasAnyOnAuctionsForClub(int clubId, IEnumerable<int> auctionIds)
		{
			var ids = auctionIds.Distinct().ToList();
			if (ids.Count == 0) return false;

			return await _context.TransferBids.AnyAsync(tb =>
				tb.BidderClubId == clubId && ids.Contains(tb.TransferAuctionId));
		}

		public async Task<TransferBid> Create(TransferBid bid)
		{
			await _context.TransferBids.AddAsync(bid);
			await _context.SaveChangesAsync();
			return bid;
		}
	}
}

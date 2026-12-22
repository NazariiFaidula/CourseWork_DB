using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class TransferAuctionsRepository
	{
		private readonly PostgresContext _context;

		public TransferAuctionsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<TransferAuction?> GetById(int transferAuctionId)
		{
			return await _context.TransferAuctions
				.FirstOrDefaultAsync(ta => ta.TransferAuctionId == transferAuctionId);
		}

		public async Task<List<TransferAuction>> GetByWindowId(
			int transferWindowId,
			TransferAuctionStatus? status = null,
			int? sellerClubId = null,
			int? bidderClubId = null)
		{
			IQueryable<TransferAuction> query = _context.TransferAuctions
				.AsNoTracking()
				.Where(ta => ta.TransferWindowId == transferWindowId && (status == null || ta.Status == status));

			if (sellerClubId.HasValue)
			{
				query = query.Where(ta => ta.SellerClubId == sellerClubId.Value);
			}

			if (bidderClubId.HasValue)
			{
				query = query.Where(ta => _context.TransferBids.Any(tb =>
					tb.TransferAuctionId == ta.TransferAuctionId &&
					tb.BidderClubId == bidderClubId.Value));
			}

			return await query
				.OrderByDescending(ta => ta.CreatedAt)
				.ToListAsync();
		}

		public async Task<Dictionary<int, int>> GetCountsByWindowIds(IEnumerable<int> windowIds)
		{
			var ids = windowIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, int>();

			return await _context.TransferAuctions
				.AsNoTracking()
				.Where(ta => ids.Contains(ta.TransferWindowId))
				.GroupBy(ta => ta.TransferWindowId)
				.Select(g => new { WindowId = g.Key, Count = g.Count() })
				.ToDictionaryAsync(x => x.WindowId, x => x.Count);
		}

		public async Task<bool> HasBlockingAuctionForPlayer(int playerId)
		{
			return await _context.TransferAuctions.AnyAsync(ta =>
				ta.PlayerId == playerId &&
				(ta.Status == TransferAuctionStatus.Active ||
				 ta.Status == TransferAuctionStatus.PendingApproval ||
				 ta.Status == TransferAuctionStatus.Approved));
		}

		public async Task<bool> HasBlockingAuctionForClub(int clubId)
		{
			return await _context.TransferAuctions.AnyAsync(ta =>
				ta.SellerClubId == clubId &&
				(ta.Status == TransferAuctionStatus.Active ||
				 ta.Status == TransferAuctionStatus.PendingApproval ||
				 ta.Status == TransferAuctionStatus.Approved));
		}

		public async Task<List<int>> GetActiveAuctionIds()
		{
			return await _context.TransferAuctions
				.AsNoTracking()
				.Where(ta => ta.Status == TransferAuctionStatus.Active ||
							 ta.Status == TransferAuctionStatus.PendingApproval ||
							 ta.Status == TransferAuctionStatus.Approved)
				.Select(ta => ta.TransferAuctionId)
				.ToListAsync();
		}

		public async Task<bool> HasAnyForPlayer(int playerId)
		{
			return await _context.TransferAuctions.AnyAsync(ta => ta.PlayerId == playerId);
		}

		public async Task<bool> HasAnyForClub(int clubId)
		{
			return await _context.TransferAuctions.AnyAsync(ta => ta.SellerClubId == clubId);
		}

		public async Task<TransferAuction> Create(TransferAuction auction)
		{
			await _context.TransferAuctions.AddAsync(auction);
			await _context.SaveChangesAsync();
			return auction;
		}

		public async Task UpdateStatus(TransferAuction auction, TransferAuctionStatus newStatus)
		{
			auction.Status = newStatus;
			await _context.SaveChangesAsync();
		}
	}
}

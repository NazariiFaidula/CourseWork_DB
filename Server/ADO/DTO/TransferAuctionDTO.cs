using ADO.Models;

namespace ADO.DTO
{
	public class TransferAuctionDTO
	{
		public int TransferAuctionId { get; set; }
		public int TransferWindowId { get; set; }
		public string TransferWindowName { get; set; } = null!;
		public int PlayerId { get; set; }
		public string PlayerName { get; set; } = null!;
		public string? PlayerPhoto { get; set; }
		public PlayerPosition Position { get; set; }
		public int SellerClubId { get; set; }
		public string SellerClubName { get; set; } = null!;
		public string? SellerClubLogo { get; set; }
		public int StartingPrice { get; set; }
		public int? CurrentHighestBid { get; set; }
		public TransferAuctionStatus Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public List<TransferAuctionStatusHistoryDTO> StatusHistory { get; set; } = new();
		public List<TransferBidDTO> Bids { get; set; } = new();
	}

	public class TransferAuctionStatusHistoryDTO
	{
		public TransferAuctionStatus Status { get; set; }
		public DateTime ChangedAt { get; set; }
	}
}
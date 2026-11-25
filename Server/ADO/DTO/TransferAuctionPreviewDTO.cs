using ADO.Models;

namespace ADO.DTO
{
	public class TransferAuctionPreviewDTO
	{
		public int TransferAuctionId { get; set; }
		public int TransferWindowId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; } = null!;
		public string? PlayerPhoto { get; set; }
		public PlayerPosition Position { get; set; }
		public int SellerClubId { get; set; }
		public string SellerClubName { get; set; } = null!;
		public string? SellerClubLogo { get; set; }
		public int StartingPrice { get; set; }
		public int? CurrentHighestBid { get; set; }
		public string? CurrentHighestBidderClubName { get; set; }
		public int BidsCount { get; set; }
		public TransferAuctionStatus Status { get; set; }
		public DateTime CreatedAt { get; set; }
	}
}
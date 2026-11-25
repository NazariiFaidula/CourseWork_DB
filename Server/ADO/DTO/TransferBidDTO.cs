using System;

namespace ADO.DTO
{
	public class TransferBidDTO
	{
		public int TransferBidId { get; set; }
		public int BidderClubId { get; set; }
		public string BidderClubName { get; set; } = null!;
		public string? BidderClubLogo { get; set; }
		public int Amount { get; set; }
		public DateTime CreatedAt { get; set; }
	}
}
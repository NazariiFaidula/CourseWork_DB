using System;

namespace ADO.DTO
{
	public class TransferBidCreateDTO
	{
		public int TransferAuctionId { get; set; }
		public int BidderClubId { get; set; }
		public int Amount { get; set; }
	}
}
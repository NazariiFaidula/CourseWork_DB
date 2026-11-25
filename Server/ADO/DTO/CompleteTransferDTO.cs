using System;

namespace ADO.DTO
{
	public class CompleteTransferDTO
	{
		public int TransferAuctionId { get; set; }
		public int WinningBidId { get; set; }
		public DateOnly ContractEndDate { get; set; }
		public int? NewCost { get; set; }
	}
}
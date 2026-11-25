using ADO.Models;

namespace ADO.DTO
{
	public class TransferAuctionStatusUpdateDTO
	{
		public int TransferAuctionId { get; set; }
		public TransferAuctionStatus Status { get; set; }
	}
}
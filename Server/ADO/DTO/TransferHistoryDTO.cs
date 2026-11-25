using System;

namespace ADO.DTO
{
	public class TransferHistoryDTO
	{
		public int TransferHistoryId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; } = null!;
		public int? FromClubId { get; set; }
		public string? FromClubName { get; set; }
		public int ToClubId { get; set; }
		public string ToClubName { get; set; } = null!;
		public int? TransferAuctionId { get; set; }
		public int TransferFee { get; set; }
		public DateTime ContractSignedAt { get; set; }
	}
}
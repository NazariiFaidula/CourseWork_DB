using System;

namespace ADO.Models;

public partial class TransferAuctionStatusHistory
{
	public int TransferAuctionStatusHistoryId { get; set; }

	public int TransferAuctionId { get; set; }

	public TransferAuctionStatus Status { get; set; }

	public DateTime ChangedAt { get; set; }

	public virtual TransferAuction TransferAuction { get; set; } = null!;
}
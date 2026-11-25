using System;

namespace ADO.Models;

public partial class TransferHistory
{
	public int TransferHistoryId { get; set; }

	public int PlayerId { get; set; }

	public int? FromClubId { get; set; }

	public int ToClubId { get; set; }

	public int? TransferAuctionId { get; set; }

	public int TransferFee { get; set; }

	public DateTime ContractSignedAt { get; set; }

	public virtual Player Player { get; set; } = null!;

	public virtual Club? FromClub { get; set; }

	public virtual Club ToClub { get; set; } = null!;

	public virtual TransferAuction? TransferAuction { get; set; }
}
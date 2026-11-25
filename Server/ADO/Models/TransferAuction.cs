using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class TransferAuction
{
	public int TransferAuctionId { get; set; }

	public int TransferWindowId { get; set; }

	public int PlayerId { get; set; }

	public int SellerClubId { get; set; }

	public int StartingPrice { get; set; }

	public TransferAuctionStatus Status { get; set; }

	public DateTime CreatedAt { get; set; }

	public virtual TransferWindow TransferWindow { get; set; } = null!;

	public virtual Player Player { get; set; } = null!;

	public virtual Club SellerClub { get; set; } = null!;

	public virtual ICollection<TransferAuctionStatusHistory> StatusHistory { get; set; } = new List<TransferAuctionStatusHistory>();

	public virtual ICollection<TransferBid> TransferBids { get; set; } = new List<TransferBid>();

	public virtual TransferHistory? TransferHistory { get; set; }
}
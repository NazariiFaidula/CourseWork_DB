using System;

namespace ADO.Models;

public partial class TransferBid
{
	public int TransferBidId { get; set; }

	public int TransferAuctionId { get; set; }

	public int BidderClubId { get; set; }

	public int Amount { get; set; }

	public DateTime CreatedAt { get; set; }

	public virtual TransferAuction TransferAuction { get; set; } = null!;

	public virtual Club BidderClub { get; set; } = null!;
}
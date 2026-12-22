using System;
using System.Collections.Generic;

namespace DTO
{
	public class TransferWindowPreviewDTO
	{
		public int TransferWindowId { get; set; }
		public string Name { get; set; }
		public TransferWindowStatus Status { get; set; }
		public DateTime OpenedAt { get; set; }
		public DateTime? ClosedAt { get; set; }
		public int AuctionsCount { get; set; }
	}

	public class TransferWindowDTO
	{
		public int TransferWindowId { get; set; }
		public string Name { get; set; }
		public TransferWindowStatus Status { get; set; }
		public DateTime OpenedAt { get; set; }
		public DateTime? ClosedAt { get; set; }
		public List<TransferAuctionPreviewDTO> Auctions { get; set; } = new List<TransferAuctionPreviewDTO>();
	}

	public class TransferWindowCreateDTO
	{
		public string Name { get; set; }
	}

	public class TransferAuctionPreviewDTO
	{
		public int TransferAuctionId { get; set; }
		public int TransferWindowId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public string PlayerPhoto { get; set; }
		public PlayerPosition Position { get; set; }
		public int SellerClubId { get; set; }
		public string SellerClubName { get; set; }
		public string SellerClubLogo { get; set; }
		public int StartingPrice { get; set; }
		public int? CurrentHighestBid { get; set; }
		public string CurrentHighestBidderClubName { get; set; }
		public int BidsCount { get; set; }
		public TransferAuctionStatus Status { get; set; }
		public DateTime CreatedAt { get; set; }
	}

	public class TransferAuctionDTO
	{
		public int TransferAuctionId { get; set; }
		public int TransferWindowId { get; set; }
		public string TransferWindowName { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public string PlayerPhoto { get; set; }
		public PlayerPosition Position { get; set; }
		public int SellerClubId { get; set; }
		public string SellerClubName { get; set; }
		public string SellerClubLogo { get; set; }
		public int StartingPrice { get; set; }
		public int? CurrentHighestBid { get; set; }
		public TransferAuctionStatus Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public List<TransferAuctionStatusHistoryDTO> StatusHistory { get; set; } = new List<TransferAuctionStatusHistoryDTO>();
		public List<TransferBidDTO> Bids { get; set; } = new List<TransferBidDTO>();
	}

	public class TransferAuctionStatusHistoryDTO
	{
		public TransferAuctionStatus Status { get; set; }
		public DateTime ChangedAt { get; set; }
	}

	public class TransferAuctionCreateDTO
	{
		public int PlayerId { get; set; }
		public int SellerClubId { get; set; }
		public int StartingPrice { get; set; }
	}

	public class TransferAuctionStatusUpdateDTO
	{
		public int TransferAuctionId { get; set; }
		public TransferAuctionStatus Status { get; set; }
	}

	public class TransferBidDTO
	{
		public int TransferBidId { get; set; }
		public int BidderClubId { get; set; }
		public string BidderClubName { get; set; }
		public string BidderClubLogo { get; set; }
		public int Amount { get; set; }
		public DateTime CreatedAt { get; set; }
	}

	public class TransferBidCreateDTO
	{
		public int TransferAuctionId { get; set; }
		public int BidderClubId { get; set; }
		public int Amount { get; set; }
	}

	public class CompleteTransferDTO
	{
		public int TransferAuctionId { get; set; }
		public int WinningBidId { get; set; }
		public string ContractEndDate { get; set; }
		public int? NewCost { get; set; }
	}

	public class TransferHistoryDTO
	{
		public int TransferHistoryId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public int? FromClubId { get; set; }
		public string FromClubName { get; set; }
		public int? ToClubId { get; set; }
		public string ToClubName { get; set; }
		public int? TransferAuctionId { get; set; }
		public int TransferFee { get; set; }
		public DateTime ContractSignedAt { get; set; }
	}
}

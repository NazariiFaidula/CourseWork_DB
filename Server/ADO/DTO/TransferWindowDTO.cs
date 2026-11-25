using ADO.Models;

namespace ADO.DTO
{
	public class TransferWindowDTO
	{
		public int TransferWindowId { get; set; }
		public string Name { get; set; } = null!;
		public TransferWindowStatus Status { get; set; }
		public DateTime OpenedAt { get; set; }
		public DateTime? ClosedAt { get; set; }
		public List<TransferAuctionPreviewDTO> Auctions { get; set; } = new();
	}
}
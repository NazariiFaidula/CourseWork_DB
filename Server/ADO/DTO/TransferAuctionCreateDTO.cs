using System;
using System.Collections.Generic;

namespace ADO.DTO
{
	public class TransferAuctionCreateDTO
	{
		public int PlayerId { get; set; }
		public int SellerClubId { get; set; }
		public int StartingPrice { get; set; }
	}
}
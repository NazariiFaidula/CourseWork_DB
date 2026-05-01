using System.Collections.Generic;
using System;

namespace DTO
{
	public class PlayerUpdateDTO
	{
		public int PlayerId { get; set; }
		public string FullName { get; set; }
		public string ShirtName { get; set; }
		public DateTime BirthDate { get; set; }
		public string Country { get; set; }
		public PlayerPosition Position { get; set; }
		public int? ClubId { get; set; }
		public int? MarketValue { get; set; }
		public DateTime? ContractEndDate { get; set; }
		public string Photo { get; set; }
	}
}

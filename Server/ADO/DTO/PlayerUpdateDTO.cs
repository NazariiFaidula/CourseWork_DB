using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class PlayerUpdateDTO
	{
		public int PlayerId { get; set; }
		public string FullName { get; set; }
		public string ShirtName { get; set; }
		public DateOnly BirthDate { get; set; }
		public string Country { get; set; }
		public PlayerPosition Position { get; set; }
		public int? ClubId { get; set; }
		public int? MarketValue { get; set; }
		public DateOnly? ContractEndDate { get; set; }
		public string? Photo { get; set; }
	}
}

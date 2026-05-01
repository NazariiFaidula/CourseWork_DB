using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class PlayerDTO
	{
		public int PlayerId { get; set; }

		public string FullName { get; set; }

		public ClubShortInfo? ClubInfo { get; set; }

		public string Country { get; set; }

		public PlayerPosition Position { get; set; }

		public DateOnly BirthDate { get; set; }

		public int? Cost { get; set; }
		public DateOnly? ContractEndDate { get; set; }
		public string Photo { get; set; }
	}

	public struct ClubShortInfo
	{
		public int ClubId { get; set; }

		public string ClubName { get; set; }
	}
}

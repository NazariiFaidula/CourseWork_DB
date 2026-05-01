using System.Collections.Generic;
using System;

namespace DTO
{
	public class PlayerDTO
	{
		public int PlayerId { get; set; }

		public string FullName { get; set; }

		public ClubShortInfo? ClubInfo { get; set; }

		public string Country { get; set; }

		public PlayerPosition Position { get; set; }

		public DateTime BirthDate { get; set; }

		public int? Cost { get; set; }
		public DateTime? ContractEndDate { get; set; }

		public List<MatchPreview> MatchPreviewsPlayed { get; set; }
		public string Photo { get; set; }
	}

	public struct ClubShortInfo
	{
		public int ClubId { get; set; }

		public string ClubName { get; set; }
	}
}

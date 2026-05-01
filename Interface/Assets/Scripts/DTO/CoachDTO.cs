using System.Collections.Generic;
using System;

namespace DTO
{
	public class CoachDTO
	{
		public int CoachId { get; set; }

		public ClubPreviewDTO CurrentClub { get; set; }

		public string Name { get; set; }

		public List<ClubInfo> ManagedClubs { get; set; }
	}

	public class ClubInfo
	{
		public int ClubId { get; set; }
		public string LogoPhoto { get; set; }
		public string Name { get; set; }
	}
}

using System;
using System.Collections.Generic;

namespace ADO.DTO
{
	public class LeagueCreateDTO
	{
		public string LeagueName { get; set; } = null!;

		public string LogoPhoto { get; set; } = null!;

		public DateOnly StartDate { get; set; }

		public DateOnly EndDate { get; set; }

		public List<int> ClubIds { get; set; } = new();

		public List<ProposedMatchDTO> ApprovedMatches { get; set; } = new();
	}

	public class ProposedMatchDTO
	{
		public int HomeClubId { get; set; }

		public short Round { get; set; }

		public string HomeClubName { get; set; } = null!;

		public string? HomeClubLogo { get; set; }

		public int AwayClubId { get; set; }

		public string AwayClubName { get; set; } = null!;

		public string? AwayClubLogo { get; set; }

		public int StadiumId { get; set; }

		public int RefereeId { get; set; }

		public DateTime PlannedDate { get; set; }
	}
}
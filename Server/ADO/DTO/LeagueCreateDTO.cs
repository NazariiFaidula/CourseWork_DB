using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class LeagueCreateDTO
	{
		public string LeagueName { get; set; }
		public DateOnly StartDate { get; set; }
		public DateOnly EndDate { get; set; }
		public List<int> ClubIds { get; set; }
		public List<ProposedMatchDTO> ApprovedMatches { get; set; }
	}

	public class ProposedMatchDTO
	{
		public int HomeClubId { get; set; }
		public int Round { get; set; }
		public string HomeClubName { get; set; }
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; }
		public int StadiumId { get; set; }
		public DateTime MatchDate { get; set; }
	}
}

using System.Collections.Generic;
using System;

namespace DTO
{
	public class ProposedMatchDTO
	{
		public int Round { get; set; }
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; }
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; }
		public int StadiumId { get; set; }
		public DateTime MatchDate { get; set; }
	}
}

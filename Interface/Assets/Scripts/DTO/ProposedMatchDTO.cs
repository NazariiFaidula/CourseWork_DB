using System;

namespace DTO
{
	public class ProposedMatchDTO
	{
		public short Round { get; set; }
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; }
		public string HomeClubLogo { get; set; }
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; }
		public string AwayClubLogo { get; set; }
		public int StadiumId { get; set; }
		public int RefereeId { get; set; }
		public DateTime PlannedDate { get; set; }
	}
}

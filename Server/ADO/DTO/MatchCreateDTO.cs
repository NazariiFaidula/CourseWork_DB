using ADO.Models;

namespace ADO.DTO
{
	public class MatchCreateDTO
	{
		public int LeagueId { get; set; }

		public int Round { get; set; }

		public int HomeTeamId { get; set; }

		public int AwayTeamId { get; set; }

		public string RefereeName { get; set; } = null!;

		public int StadiumId { get; set; }

		public MatchStatus Status { get; set; }

		public DateTime StartDate { get; set; }

		public int? HomeGoals { get; set; }

		public int? AwayGoals { get; set; }
	}
}
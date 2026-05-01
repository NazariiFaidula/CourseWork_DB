namespace ADO.Models
{
	public class LeagueMatchPreviewDTO
	{
		public LeaguePreview League { get; set; }
		public List<MatchPreview> Matches { get; set; } = new List<MatchPreview>();
	}

	public struct MatchPreview
	{
		public int MatchId { get; set; }

		public int? HomeGoalsCount { get; set; }

		public int? AwayGoalsCount { get; set; }

		public DateTime StartDate { get; set; }

		public string? AwayClubName { get; set; }

		public string? AwayClubLogo { get; set; }

		public string? HomeClubLogo { get; set; }

		public string? HomeClubName { get; set; }

		public MatchStatus MatchStatus { get; set; }
		public ADO.Models.MatchType MatchType { get; set; }

		public BreakInfo? BreakInfo { get; set; }
	}

	public struct LeaguePreview
	{
		public int LeagueId { get; set; }
		public string LeagueName { get; set; }

		public string? LogoPhoto { get; set; }
		public short Round { get; set; }
	}

	public struct BreakInfo
	{
		public DateTime? BreakStart { get; set; }

		public short? TimeNumber { get; set; }
	}
}

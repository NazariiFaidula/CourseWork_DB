namespace ASP
{
	public class LeagueGenerateRequest
	{
		public string LeagueName { get; set; } = null!;
		public DateOnly StartDate { get; set; }
		public DateOnly EndDate { get; set; }
		public List<int> ClubIds { get; set; } = new();
	}

	public class ProposedMatchRequest
	{
		public short Round { get; set; }
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; } = null!;
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; } = null!;
		public int StadiumId { get; set; }
		public DateTime? PlannedDate { get; set; }
		public DateTime? MatchDate { get; set; }

		public DateTime GetPlannedDate() => PlannedDate ?? MatchDate ?? default;
	}

	public class LeagueCreateRequest
	{
		public string LeagueName { get; set; } = null!;
		public string? LogoPhoto { get; set; }
		public DateTime StartDate { get; set; }
		public DateTime EndDate { get; set; }
		public List<int> ClubIds { get; set; } = new();
		public List<ProposedMatchRequest> ApprovedMatches { get; set; } = new();
	}

	public class LeagueUpdateRequest
	{
		public int LeagueId { get; set; }
		public string Name { get; set; } = null!;
		public string? Logo { get; set; }
	}
}

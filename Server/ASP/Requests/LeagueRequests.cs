namespace ASP
{
	public class LeagueGenerateRequest
	{
		public string LeagueName { get; set; }
		public DateOnly StartDate { get; set; }
		public DateOnly EndDate { get; set; }
		public List<int> ClubIds { get; set; }
	}

	// DTO для запропонованого матчу
	public class ProposedMatchRequest
	{
		public int Round { get; set; }
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; }
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; }
		public int StadiumId { get; set; }
		public DateTime MatchDate { get; set; }
	}

	// Запит на фінальне створення ліги (приймає підтверджений розклад)
	public class LeagueCreateRequest
	{
		public string LeagueName { get; set; }
		public DateTime StartDate { get; set; }
		public DateTime EndDate { get; set; }
		public List<int> ClubIds { get; set; }
		public List<ProposedMatchRequest> ApprovedMatches { get; set; }
	}

	public class LeagueUpdateRequest
	{
		public int LeagueId { get; set; }
		public string Name { get; set; }
	}

}

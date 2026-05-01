namespace ADO.DTO
{
	public class ClubAnalyticsDTO
	{
		public List<AggregatedFieldPlayerDTO> FieldPlayerStatistics { get; set; } = new();
		public List<AggregatedGoalkeeperDTO> GoalkeeperStatistics { get; set; } = new();
		public ClubTotalSummary ClubStatistics { get; set; } = new();
	}

	public class AggregatedFieldPlayerDTO
	{
		public int PlayerId { get; set; }
		public string FullName { get; set; }
		public int MatchesPlayed { get; set; }
		public int TotalMinutes { get; set; }
		public long Goals { get; set; }
		public long Assists { get; set; }
		public long YellowCards { get; set; }
		public long RedCards { get; set; }
	}

	public class AggregatedGoalkeeperDTO
	{
		public int PlayerId { get; set; }
		public string FullName { get; set; }
		public int MatchesPlayed { get; set; }
		public int TotalMinutes { get; set; }
		public long GoalsConceded { get; set; }
		public int CleanSheets { get; set; }
	}

	public class ClubTotalSummary
	{
		public long Goals { get; set; }
		public long Assists { get; set; }
		public long YellowCards { get; set; }
		public long RedCards { get; set; }
		public long SubsOffCount { get; set; }
		public long TotalGoalsConceded { get; set; }
		public long CleanSheets { get; set; }
	}
}
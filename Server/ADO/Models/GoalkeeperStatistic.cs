using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class GoalkeeperStatistic
{
	public int? PlayerId { get; set; }

	public string? FullName { get; set; }

	public int? MatchId { get; set; }

	public DateTime? PlannedDate { get; set; }

	public int? CurrentClubId { get; set; }

	public int? MatchClubId { get; set; }

	public int? MinutesPlayed { get; set; }

	public int? PlayedInMatch { get; set; }

	public int? WasSubbedOff { get; set; }

	public long? GoalsConceded { get; set; }

	public int? IsCleanSheet { get; set; }
}
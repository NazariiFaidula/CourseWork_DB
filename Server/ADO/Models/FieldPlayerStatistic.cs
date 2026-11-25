using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class FieldPlayerStatistic
{
	public int? PlayerId { get; set; }

	public string? FullName { get; set; }

	public int? MatchId { get; set; }

	public DateTime? PlannedDate { get; set; }

	public int? CurrentClubId { get; set; }

	public int? MatchClubId { get; set; }

	public int? MinutesInMatch { get; set; }

	public int? PlayedInMatch { get; set; }

	public int? WasSubbedOff { get; set; }

	public long? Goals { get; set; }

	public long? Assists { get; set; }

	public long? YellowCards { get; set; }

	public long? RedCards { get; set; }
}
using System;

namespace ADO.Models;

public partial class MatchStatusHistory
{
	public int MatchStatusHistoryId { get; set; }

	public int MatchId { get; set; }

	public MatchStatus MatchStatus { get; set; }

	public DateTime ChangedAt { get; set; }

	public virtual Match Match { get; set; } = null!;
}
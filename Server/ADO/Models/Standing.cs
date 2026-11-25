using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Standing
{
	public int LeagueId { get; set; }

	public int ClubId { get; set; }

	public long Wins { get; private set; }

	public long Draws { get; private set; }

	public long Loses { get; private set; }

	public long GoalsScored { get; private set; }

	public long GoalsConceded { get; private set; }

	public virtual Club Club { get; set; } = null!;

	public virtual League League { get; set; } = null!;
}
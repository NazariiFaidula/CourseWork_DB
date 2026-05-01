using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Standing
{
	public int LeagueId { get; set; }

	public int ClubId { get; set; }

	public short Wins { get; private set; }

	public short Draws { get; private set; }

	public short Loses { get; private set; }

	public short GoalsScored { get; private set; }

	public short GoalsConceded { get; private set; }

	public virtual Club Club { get; set; } = null!;

	public virtual League League { get; set; } = null!;
}

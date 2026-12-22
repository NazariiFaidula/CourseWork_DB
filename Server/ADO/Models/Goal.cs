using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Goal
{
	public int GoalId { get; set; }

	public int ScorerSquadPlayerId { get; set; }

	public int? AssisterSquadPlayerId { get; set; }

	public short Minute { get; set; }

	public short? AddedMinute { get; set; }

	public GoalType GoalType { get; set; } = GoalType.Normal;

	public bool IsCancelled { get; set; }

	public virtual SquadPlayer? AssisterPlayer { get; set; }

	public virtual SquadPlayer ScorerPlayer { get; set; } = null!;
}
using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Goal
{
    public int GoalId { get; set; }

    public int ScorerSquadPlayerId { get; set; }

    public int? AssisterSquadPlayerId { get; set; }

    public int MatchId { get; set; }

    public short Minute { get; set; }

    public short? AddedMinute { get; set; }

    public virtual SquadPlayer? AssisterSquadPlayer { get; set; }

    public virtual Match Match { get; set; } = null!;

    public virtual SquadPlayer ScorerSquadPlayer { get; set; } = null!;

	public GoalType GoalType { get; set; } = GoalType.Normal;
}

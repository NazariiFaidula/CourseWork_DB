using System;

namespace ADO.Models;

public partial class SquadPlayerStatusHistory
{
	public int SquadPlayerStatusHistoryId { get; set; }

	public int SquadPlayerId { get; set; }

	public SquadPlayerStatus SquadPlayerStatus { get; set; }

	public DateTime ChangedAt { get; set; }

	public virtual SquadPlayer SquadPlayer { get; set; } = null!;
}
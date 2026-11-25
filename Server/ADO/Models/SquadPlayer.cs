using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class SquadPlayer
{
	public int SquadPlayerId { get; set; }

	public int PlayerId { get; set; }

	public int MatchId { get; set; }

	public int ClubId { get; set; }

	public short ShirtNumber { get; set; }

	public bool IsCaptain { get; set; }

	public MatchPlayerType MatchPlayerType { get; set; }

	public MatchPosition MatchPosition { get; set; }

	public SquadPlayerStatus PlayerStatus { get; set; } = SquadPlayerStatus.InReview;

	public virtual ICollection<Card> Cards { get; set; } = new List<Card>();

	public virtual Club Club { get; set; } = null!;

	public virtual ICollection<Goal> Assists { get; set; } = new List<Goal>();

	public virtual ICollection<Goal> Goals { get; set; } = new List<Goal>();

	public virtual Match Match { get; set; } = null!;

	public virtual Player Player { get; set; } = null!;

	public virtual ICollection<SquadPlayerStatusHistory> StatusHistory { get; set; } = new List<SquadPlayerStatusHistory>();

	public virtual ICollection<Substitution> SubstitutionsOff { get; set; } = new List<Substitution>();

	public virtual ICollection<Substitution> SubstitutionsOn { get; set; } = new List<Substitution>();
}
using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Match
{
	public int MatchId { get; set; }

	public int LeagueId { get; set; }

	public short Round { get; set; }

	public int HomeCoachId { get; set; }

	public int HomeClubId { get; set; }

	public int? HomeGoalsCount { get; set; }

	public int? AwayGoalsCount { get; set; }

	public int AwayClubId { get; set; }

	public int AwayCoachId { get; set; }

	public DateTime PlannedDate { get; set; }

	public int StadiumId { get; set; }

	public int RefereeId { get; set; }

	public MatchStatus MatchStatus { get; set; } = MatchStatus.Scheduled;

	public virtual Club AwayClub { get; set; } = null!;

	public virtual Coach AwayCoach { get; set; } = null!;

	public virtual Club HomeClub { get; set; } = null!;

	public virtual Coach HomeCoach { get; set; } = null!;

	public virtual League League { get; set; } = null!;

	public virtual ICollection<MatchStatusHistory> StatusHistory { get; set; } = new List<MatchStatusHistory>();

	public virtual ICollection<SquadPlayer> SquadPlayers { get; set; } = new List<SquadPlayer>();

	public virtual Referee Referee { get; set; } = null!;

	public virtual Stadium Stadium { get; set; } = null!;
}
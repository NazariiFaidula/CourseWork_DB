using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Match
{
    public int MatchId { get; set; }

    public int LeagueId { get; set; }

    public short Round { get; set; }

    public int? HomeCoachId { get; set; }

    public int? HomeClubId { get; set; }

    public int? HomeGoalsCount { get; set; }

    public int? AwayGoalsCount { get; set; }

    public int? AwayClubId { get; set; }

    public int? AwayCoachId { get; set; }

    public DateTime StartDate { get; set; }

    public int StadiumId { get; set; }

    public string RefereeFullName { get; set; } = null!;

    public DateTime? BreakStart { get; set; }

    public short? TimeNumber { get; set; }

    public virtual Club? AwayClub { get; set; }

    public virtual Coach? AwayCoach { get; set; }

    public virtual ICollection<Card> Cards { get; set; } = new List<Card>();

    public virtual ICollection<Goal> Goals { get; set; } = new List<Goal>();

    public virtual Club? HomeClub { get; set; }

    public virtual Coach? HomeCoach { get; set; }

    public virtual League League { get; set; } = null!;

    public virtual ICollection<SquadPlayer> SquadPlayers { get; set; } = new List<SquadPlayer>();

    public virtual Stadium Stadium { get; set; } = null!;

    public virtual ICollection<Substitution> Substitutions { get; set; } = new List<Substitution>();

	public MatchStatus MatchStatus { get; set; } = MatchStatus.Scheduled;
	public MatchType MatchType { get; set; } = MatchType.Table;
}

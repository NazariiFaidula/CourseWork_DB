using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class League
{
	public int LeagueId { get; set; }

	public string Name { get; set; } = null!;

	public string LogoPhoto { get; set; } = null!;

	public DateOnly DateStart { get; set; }

	public DateOnly DateEnd { get; set; }

	public int? WinnerClubId { get; set; }

	public virtual ICollection<LeagueClub> LeagueClubs { get; set; } = new List<LeagueClub>();

	public virtual ICollection<Match> Matches { get; set; } = new List<Match>();

	public virtual ICollection<Standing> Standings { get; set; } = new List<Standing>();

	public virtual Club? WinnerClub { get; set; }
}
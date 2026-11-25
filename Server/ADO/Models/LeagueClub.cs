namespace ADO.Models;

public partial class LeagueClub
{
	public int LeagueId { get; set; }

	public int ClubId { get; set; }

	public virtual League League { get; set; } = null!;

	public virtual Club Club { get; set; } = null!;
}
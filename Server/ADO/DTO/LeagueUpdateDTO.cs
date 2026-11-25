namespace ADO.DTO
{
	public class LeagueUpdateDTO
	{
		public int LeagueId { get; set; }
		public string Name { get; set; } = null!;
		public string? Logo { get; set; }
	}
}
namespace ADO.DTO
{
	public class ClubUpdateDTO
	{
		public int ClubId { get; set; }

		public string Name { get; set; } = null!;

		public int CoachId { get; set; }

		public int StadiumId { get; set; }

		public string? LogoPhoto { get; set; }
	}
}
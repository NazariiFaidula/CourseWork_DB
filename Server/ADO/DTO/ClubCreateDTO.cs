namespace ADO.DTO
{
	public class ClubCreateDTO
	{
		public string Name { get; set; } = null!;

		public int CoachId { get; set; }

		public int StadiumId { get; set; }

		public string LogoPhoto { get; set; } = null!;
	}
}
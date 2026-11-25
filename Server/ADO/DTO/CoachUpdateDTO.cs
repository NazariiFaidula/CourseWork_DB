namespace ADO.DTO
{
	public class CoachUpdateDTO
	{
		public int CoachId { get; set; }

		public string Name { get; set; } = null!;

		public string? Email { get; set; }

		public string? Password { get; set; }
	}
}
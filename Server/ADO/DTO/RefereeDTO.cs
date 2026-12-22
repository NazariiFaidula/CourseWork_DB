namespace ADO.DTO
{
	public class RefereeDTO
	{
		public int RefereeId { get; set; }
		public string FullName { get; set; } = null!;
		public string Country { get; set; } = null!;
	}

	public class RefereeCreateDTO
	{
		public string FullName { get; set; } = null!;
		public string Country { get; set; } = null!;
	}

	public class RefereeUpdateDTO
	{
		public int RefereeId { get; set; }
		public string FullName { get; set; } = null!;
		public string Country { get; set; } = null!;
	}
}

namespace ASP
{
	public class RefereeCreateRequest
	{
		public string FullName { get; set; } = null!;

		public string Country { get; set; } = null!;
	}

	public class RefereeUpdateRequest
	{
		public string FullName { get; set; } = null!;

		public string Country { get; set; } = null!;
	}
}

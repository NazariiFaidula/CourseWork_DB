using System.ComponentModel.DataAnnotations;

namespace ASP
{
	public class CoachCreateRequest
	{
		public string Name { get; set; } = null!;

		public string Email { get; set; } = null!;

		public string Password { get; set; } = null!;
	}

	public class CoachUpdateRequest
	{
		public string Name { get; set; } = null!;

		public string Email { get; set; }

		public string? Password { get; set; }
	}
}

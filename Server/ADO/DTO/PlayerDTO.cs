using ADO.Models;

namespace ADO.DTO
{
	public class PlayerDTO
	{
		public int PlayerId { get; set; }

		public string FullName { get; set; } = null!;

		public ClubShortInfo? ClubInfo { get; set; }

		public string Country { get; set; } = null!;

		public PlayerPosition Position { get; set; }

		public DateOnly BirthDate { get; set; }

		public int? Cost { get; set; }
		public DateOnly? ContractEndDate { get; set; }
		public string? Photo { get; set; }
		public bool IsDeactivated { get; set; }
	}

	public struct ClubShortInfo
	{
		public int ClubId { get; set; }

		public string ClubName { get; set; }
	}
}
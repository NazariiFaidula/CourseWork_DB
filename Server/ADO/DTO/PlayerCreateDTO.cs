using ADO.Models;

namespace ADO.DTO
{
	public class PlayerCreateDTO
	{
		public string FullName { get; set; } = null!;
		public string ShirtName { get; set; } = null!;
		public DateOnly BirthDate { get; set; }
		public string Country { get; set; } = null!;
		public PlayerPosition Position { get; set; }
		public int? ClubId { get; set; }
		public int? MarketValue { get; set; }
		public DateOnly? ContractEndDate { get; set; }
		public string? Photo { get; set; }
	}
}
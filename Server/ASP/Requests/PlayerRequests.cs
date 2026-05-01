using ADO.Models;

namespace ASP
{
	public class PlayerCreateRequest
	{
		public string FullName { get; set; } = null!;
		public string ShirtName { get; set; } = null!;
		public DateTime BirthDate { get; set; }
		public string Country { get; set; } = null!;
		public PlayerPosition Position { get; set; }
		public int? ClubId { get; set; }
		public int? MarketValue { get; set; }
		public DateTime? ContractEndDate { get; set; }
		public IFormFile? PhotoFile { get; set; }
	}

	public class PlayerUpdateRequest
	{
		public string FullName { get; set; } = null!;
		public string ShirtName { get; set; } = null!;
		public string Country { get; set; } = null!;
		public PlayerPosition Position { get; set; }
		public int? ClubId { get; set; }
		public int? MarketValue { get; set; }
		public DateOnly? ContractEndDate { get; set; }
		public IFormFile? PhotoFile { get; set; }
	}

}

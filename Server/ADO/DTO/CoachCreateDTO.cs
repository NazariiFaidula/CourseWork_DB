using ADO.Models;

namespace ADO.DTO
{
	public class CoachCreateDTO
	{
		public string Name { get; set; } = null!;

		public Account? Account { get; set; }
	}
}
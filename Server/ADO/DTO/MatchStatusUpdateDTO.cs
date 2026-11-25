using ADO.Models;

namespace ADO.DTO
{
	public class MatchStatusUpdateDTO
	{
		public int MatchId { get; set; }
		public MatchStatus NewStatus { get; set; }
	}
}
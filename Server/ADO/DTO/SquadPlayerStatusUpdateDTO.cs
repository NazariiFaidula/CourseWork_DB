using ADO.Models;

namespace ADO.DTO
{
	public class SquadPlayerStatusUpdateDTO
	{
		public int SquadPlayerId { get; set; }

		public SquadPlayerStatus NewStatus { get; set; }
	}
}
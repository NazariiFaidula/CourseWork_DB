using ADO.Models;

namespace ADO.DTO
{
	public class PlayerPreviewDTO
	{
		public int PlayerId { get; set; }

		public string PlayerName { get; set; } = null!;

		public PlayerPosition Position { get; set; }
	}

	public class SquadRequestDTO
	{
		public int ClubId { get; set; }
		public int MatchId { get; set; }
		public List<SquadMemberModel> Squad { get; set; } = new();
	}

	public class SquadMemberModel
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; } = null!;
		public int ShirtNumber { get; set; } = 1;
		public MatchPosition Position { get; set; }
		public bool IsStarting { get; set; }
		public bool IsCaptain { get; set; }
		public SquadPlayerStatus PlayerStatus { get; set; }
	}
}
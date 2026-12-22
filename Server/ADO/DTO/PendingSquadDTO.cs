using ADO.Models;
using System;

namespace ADO.DTO
{
	public class PendingSquadRequestDTO
	{
		public int RequestId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; } = null!;
		public MatchPosition Position { get; set; }
		public MatchPlayerType PlayerType { get; set; }
		public int MatchId { get; set; }
		public string MatchName { get; set; } = null!;
		public DateTime MatchPlannedDate { get; set; }
		public SquadPlayerStatus PlayerStatus { get; set; }
	}
}

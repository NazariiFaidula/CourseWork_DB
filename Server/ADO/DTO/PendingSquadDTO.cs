using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class PendingSquadRequestDTO
	{
		public int RequestId { get; set; }
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public MatchPosition Position { get; set; }
		public int MatchId { get; set; }
		public string MatchName { get; set; }
		public SquadPlayerStatus PlayerStatus { get; set; }
	}
}

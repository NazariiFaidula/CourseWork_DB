using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class PlayerPreviewDTO
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public string Position { get; set; } // Додано для зручності
	}

	public class SquadRequestDTO
	{
		public int ClubId { get; set; }
		public int MatchId { get; set; }
		public List<SquadMemberModel> Squad { get; set; }
	}

	public class SquadMemberModel
	{
		public int PlayerId { get; set; }
		public string PlayerName { get; set; }
		public int ShirtNumber { get; set; } = 1;
		public MatchPosition Position { get; set; }
		public bool IsStarting { get; set; }
		public bool IsCaptain { get; set; }
		public SquadPlayerStatus PlayerStatus { get; set; }
	}
}

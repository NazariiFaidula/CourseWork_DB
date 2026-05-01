using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class MatchContextDTO
	{
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; }
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; }
	}

	public class SquadPlayerMatchDTO
	{
		public int SquadPlayerId { get; set; } // ID для створення подій
		public string FullName { get; set; }
		public int ShirtNumber { get; set; }
		public bool IsOnField { get; set; } // Розраховується на сервері: (Starting + SubbedIn - SubbedOff)
		public MatchPosition Position { get; set; } // MatchPosition
		public MatchPlayerType PlayerType { get; set; } // MatchPlayerType (Starting/Substitute)
	}

	// DTO для створення Голу
	public class GoalCreateDTO
	{
		public int MatchId { get; set; }
		public int ScorerSquadPlayerId { get; set; }
		public int? AssisterSquadPlayerId { get; set; }
		public GoalType GoalType { get; set; } // Normal, Penalty, OwnGoal
		public DateTime OccurredAt { get; set; }
	}

	// DTO для створення Картки
	public class CardCreateDTO
	{
		public int MatchId { get; set; }
		public int ReceiverSquadPlayerId { get; set; }
		public CardType CardType { get; set; } // Red, Yellow
		public string Reason { get; set; }
		public DateTime OccurredAt { get; set; }
	}

	// DTO для створення Заміни
	public class SubstitutionCreateDTO
	{
		public int MatchId { get; set; }
		public int SubbedOffSquadPlayerId { get; set; }
		public int SubbedOnSquadPlayerId { get; set; }
		public DateTime OccurredAt { get; set; }
	}
}

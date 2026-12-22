using ADO.Models;

namespace ADO.DTO
{
	public class MatchContextDTO
	{
		public int HomeClubId { get; set; }
		public string HomeClubName { get; set; } = null!;
		public int AwayClubId { get; set; }
		public string AwayClubName { get; set; } = null!;
		public MatchStatus MatchStatus { get; set; }
		public DateTime? FirstHalfStartedAt { get; set; }
		public DateTime? HalfTimeStartedAt { get; set; }
		public DateTime? SecondHalfStartedAt { get; set; }
		public DateTime? FinishedAt { get; set; }
	}

	public class SquadPlayerMatchDTO
	{
		public int SquadPlayerId { get; set; }
		public string FullName { get; set; } = null!;
		public int ShirtNumber { get; set; }
		public bool IsOnField { get; set; }
		public MatchPosition Position { get; set; }
		public MatchPlayerType PlayerType { get; set; }
	}

	public class GoalCreateDTO
	{
		public int MatchId { get; set; }
		public int ScorerSquadPlayerId { get; set; }
		public int? AssisterSquadPlayerId { get; set; }
		public GoalType GoalType { get; set; }
		public short Minute { get; set; }
		public short? AddedMinute { get; set; }
	}

	public class CardCreateDTO
	{
		public int MatchId { get; set; }
		public int ReceiverSquadPlayerId { get; set; }
		public CardType CardType { get; set; }
		public string Reason { get; set; } = null!;
		public short Minute { get; set; }
		public short? AddedMinute { get; set; }
	}

	public class SubstitutionCreateDTO
	{
		public int MatchId { get; set; }
		public int SubbedOffSquadPlayerId { get; set; }
		public int SubbedOnSquadPlayerId { get; set; }
		public short Minute { get; set; }
		public short? AddedMinute { get; set; }
	}
}
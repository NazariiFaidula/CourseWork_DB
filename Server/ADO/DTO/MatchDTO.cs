using ADO.Models;

namespace ADO.DTO
{
	public class MatchDTO
	{
		public int MatchId { get; set; }

		public LeaguePreview LeaguePreview { get; set; }

		public DateTime StartDate { get; set; }

		public MatchClubPreview? HomeClubPreview { get; set; }

		public MatchClubPreview? AwayClubPreview { get; set; }

		public MatchStatus MatchStatus { get; set; }

		public DateTime? CurrentStatusChangedAt { get; set; }

		public int StadiumId { get; set; }

		public string StadiumName { get; set; } = null!;

		public int RefereeId { get; set; }

		public string RefereeName { get; set; } = null!;

		public string RefereeCountry { get; set; } = null!;
	}

	public struct MatchClubPreview
	{
		public int ClubId { get; set; }

		public string ClubName { get; set; }
		public string? ClubLogo { get; set; }

		public int? GoalsCount { get; set; }

		public int CoachId { get; set; }

		public string CoachName { get; set; }

		public List<MatchPlayerPreview>? MainSquadPlayers { get; set; }

		public List<MatchPlayerPreview>? SubSquadPlayers { get; set; }

		public List<Event> Events { get; set; }
	}

	public struct MatchPlayerPreview
	{
		public int PlayerId { get; set; }

		public string PlayerName { get; set; }

		public string PlayerShirtName { get; set; }

		public int PlayerNumber { get; set; }

		public bool IsCaptain { get; set; }

		public MatchPosition Position { get; set; }
	}

	public struct Event
	{
		public int EventId { get; set; }

		public int PlayerId { get; set; }

		public string PlayerName { get; set; }

		public int PlayerNumber { get; set; }

		public EventType EventType { get; set; }

		public bool IsCancelled { get; set; }

		public string? Tooltip { get; set; }

		public int Minute { get; set; }

		public int? AddedMinute { get; set; }
	}

	public enum EventType
	{
		Goal, Penalty, Autogoal, Yellow, SecondYellow, Red, Substitution
	}
}
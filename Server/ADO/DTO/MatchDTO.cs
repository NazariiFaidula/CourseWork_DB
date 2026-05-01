using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class MatchDTO
	{
		public int MatchId { get; set; }

		public LeaguePreview LeaguePreview { get; set; }

		public DateTime StartDate { get; set; }

		public MatchClubPreview? HomeClubPreview { get; set; }

		public MatchClubPreview? AwayClubPreview { get; set; }

		public MatchStatus MatchStatus { get; set; }
		public MatchType MatchType { get; set; }

		public BreakInfo? BreakInfo { get; set; }

		public string StadiumName { get; set; }

		public string RefereeName { get; set; }
	}

	public struct MatchClubPreview
	{
		public int ClubId { get; set; }

		public string ClubName { get; set; }
		public string? ClubLogo { get; set; }

		public int? GoalsCount { get; set; }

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

		public MatchPosition Position { get; set; }
	}

	public struct Event
	{
		public int PlayerId { get; set; }

		public string PlayerName { get; set; }

		public int PlayerNumber { get; set; }

		public EventType EventType { get; set; }

		public string? Tooltip { get; set; }

		public int Minute { get; set; }

		public int? AddedMinute { get; set; }
	}

	public enum EventType
	{
		Goal, Penalty, Autogoal, Yellow, SecondYellow, Red, Substitution
	}
}

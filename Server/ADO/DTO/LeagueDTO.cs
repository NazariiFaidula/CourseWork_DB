using System;
using System.Collections.Generic;

namespace ADO.DTO
{
	public class LeagueDTO
	{
		public int LeagueId { get; set; }

		public string? LogoPhoto { get; set; }

		public string LeagueName { get; set; } = null!;

		public DateOnly StartDate { get; set; }

		public DateOnly EndDate { get; set; }

		public int? WinnerClubId { get; set; }

		public string? Winner { get; set; }

		public List<StandingDTO> Standings { get; set; } = new();

		public List<RoundMatchPreviewDTO> MatchPreviews { get; set; } = new List<RoundMatchPreviewDTO>();
	}

	public class RoundMatchPreviewDTO
	{
		public short Round { get; set; }
		public List<MatchPreview> Matches { get; set; } = new List<MatchPreview>();
	}

	public class StandingDTO
	{
		public int ClubId { get; set; }
		public string Name { get; set; } = null!;
		public string? Logo { get; set; }
		public int Games { get; set; }
		public int Wins { get; set; }
		public int Draws { get; set; }
		public int Loses { get; set; }
		public int GoalsScored { get; set; }
		public int GoalsConceded { get; set; }
		public int GoalDifference { get; set; }
		public int Points { get; set; }
	}
}
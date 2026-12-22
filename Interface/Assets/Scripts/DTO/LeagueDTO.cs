using System;
using System.Collections.Generic;
using UnityEngine;

namespace DTO
{
	public class LeagueDTO
	{
		public int LeagueId { get; set; }
		public string LogoPhoto { get; set; }

		public string LeagueName { get; set; }

		public DateTime StartDate { get; set; }

		public DateTime EndDate { get; set; }

		public int? WinnerClubId { get; set; }

		public string Winner { get; set; }

		public List<StandingDTO> Standings { get; set; }

		public List<RoundMatchPreviewDTO> MatchPreviews { get; set; }
	}

	public class RoundMatchPreviewDTO
	{
		public short Round { get; set; }
		public List<MatchPreview> Matches { get; set; } = new List<MatchPreview>();
	}

	public class StandingDTO
	{
		public int ClubId { get; set; }
		public string Name { get; set; }
		public string Logo { get; set; }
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

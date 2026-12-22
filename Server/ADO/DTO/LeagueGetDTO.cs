using System.Collections.Generic;
using System;

namespace ADO.DTO
{
	public class LeagueGetDTO
	{
		public int LeagueId { get; set; }
		public string Name { get; set; } = null!;
		public string? LogoPhoto { get; set; }
	}
}
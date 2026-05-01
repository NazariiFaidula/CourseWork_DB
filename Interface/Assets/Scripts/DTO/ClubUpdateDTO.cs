using System.Collections.Generic;
using System;

namespace DTO
{
	public class ClubUpdateDTO
	{
		public int ClubId { get; set; }
		public string ClubName { get; set; }
		public string LogoPhoto { get; set; } // URL або шлях до файлу

		// Важливо: ID для випадаючих списків
		public int CoachId { get; set; }
		public string CoachName { get; set; }
		public StadiumInfoDTO StadiumInfo { get; set; }
	}

	public class StadiumInfoDTO
	{
		public string StadiumName { get; set; }
		public int StadiumId { get; set; }
		public int Capacity { get; set; }
		public string City { get; set; }
		public string Country { get; set; }
	}
}

using System.Collections.Generic;
using System;

namespace ADO.DTO
{
	public class CoachInfoDTO
	{
		public int CoachId { get; set; }

		public string Name { get; set; }

		public ClubPreviewDTO? CurrentClub { get; set; }
	}
}

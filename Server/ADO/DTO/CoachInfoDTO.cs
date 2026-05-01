using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class CoachInfoDTO
	{
		public int CoachId { get; set; }

		public string Name { get; set; }

		public ClubPreviewDTO? CurrentClub { get; set; }
	}
}

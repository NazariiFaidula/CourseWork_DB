using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class ClubCreateDTO
	{
		public string Name { get; set; }

		public int CoachId { get; set; }

		public int StadiumId { get; set; }

		public string LogoPhoto { get; set; }
	}
}

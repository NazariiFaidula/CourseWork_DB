using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class CoachCreateDTO
	{
		public string Name { get; set; }

		public string LogoPhoto { get; set; }

		public Account Account { get; set; }
	}
}

using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class CoachUpdateDTO
	{
		public int CoachId { get; set; }

		public string Name { get; set; }

		public string Email { get; set; }

		public string? Password { get; set; }
	}
}

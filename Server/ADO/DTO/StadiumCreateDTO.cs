using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class StadiumCreateDTO
	{
		public string StadiumName { get; set; }

		public int Capacity { get; set; }

		public string Country { get; set; }

		public string City { get; set; }
	}
}

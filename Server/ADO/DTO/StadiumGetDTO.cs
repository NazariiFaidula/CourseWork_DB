using System.Collections.Generic;
using System;

namespace ADO.DTO
{
	public class StadiumGetDTO
	{
		public int StadiumId { get; set; }
		public string Name { get; set; } = null!;
		public int Capacity { get; set; }
	}
}
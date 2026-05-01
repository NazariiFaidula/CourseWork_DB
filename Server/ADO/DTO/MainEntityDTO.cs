using System.Collections.Generic;
using System;

namespace ADO.Models
{
	public class MainEntityDTO
	{
		public int EntityId { get; set; }

		public string EntityName { get; set; }

		public string? Photo { get; set; }

		public string Type { get; set; }
	}
}

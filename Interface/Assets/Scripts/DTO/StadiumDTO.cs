using System.Collections.Generic;
using System;

namespace DTO
{
	public class StadiumDTO
	{
		public int StadiumId { get; set; }

		public string Name { get; set; }

		public string City { get; set; }
		public string Country { get; set; }

		public List<ClubInfo> ConnectedClubs { get; set; }
	}
}

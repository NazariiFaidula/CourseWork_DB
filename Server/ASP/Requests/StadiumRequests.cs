using ADO.Models;

namespace ASP
{
	public class StadiumCreateRequest
	{
		public string StadiumName { get; set; }

		public int Capacity { get; set; }

		public string Country { get; set; }

		public string City { get; set; }
	}

	public class StadiumUpdateRequest
	{
		public string Name { get; set; }

		public int Capacity { get; set; }
	}
}

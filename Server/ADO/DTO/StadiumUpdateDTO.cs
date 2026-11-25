namespace ADO.DTO
{
	public class StadiumUpdateDTO
	{
		public int StadiumId { get; set; }

		public string Name { get; set; } = null!;

		public int Capacity { get; set; }
	}
}
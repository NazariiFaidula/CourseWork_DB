namespace ASP
{
	public class ClubCreateRequest
	{
		public string Name { get; set; } = null!;
		public int CoachId { get; set; }
		public int StadiumId { get; set; }
		public IFormFile? LogoFile { get; set; }
	}

	public class ClubUpdateRequest
	{
		public int ClubId { get; set; }
		public string Name { get; set; } = null!;
		public int CoachId { get; set; }
		public int StadiumId { get; set; }
		public IFormFile? LogoFile { get; set; }
	}
}

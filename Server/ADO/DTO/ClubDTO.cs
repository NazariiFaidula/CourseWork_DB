using ADO.Models;

namespace ADO.DTO
{
	public class ClubDTO
	{
		public int ClubId { get; set; }

		public int CoachId { get; set; }

		public string CoachName { get; set; }

		public string ClubName { get; set; }

		public string? LogoPhoto { get; set; }

		public bool IsDeactivated { get; set; }

		public StadiumInfo StadiumInfo { get; set; }

		public List<MatchPreview>? MatchPreviewsFuture { get; set; }

		public List<MatchPreview>? MatchPreviewsResults { get; set; }

		public List<ClubPlayerPreview>? PlayerPreviews { get; set; }
	}

	public struct ClubPlayerPreview
	{
		public int PlayerId { get; set; }

		public string FullName { get; set; }

		public PlayerPosition PlayerPosition { get; set; }
	}

	public struct StadiumInfo
	{
		public string StadiumName { get; set; }

		public int StadiumId { get; set; }

		public int Capacity { get; set; }

		public string Country { get; set; }

		public string City { get; set; }
	}
}
